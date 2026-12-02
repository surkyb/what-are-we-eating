using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WhatAreWeEating.Api.Auth;
using WhatAreWeEating.Api.Endpoints;
using WhatAreWeEating.Core.Auditoria;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Consulta del historial: filtros, límites del rango y autorización (RF-AUD-07, RD-06, RD-07). Las pruebas del
/// endpoint ejecutan el manejador real sin levantar la aplicación.
/// </summary>
public class AuditoriaConsultaTests
{
    private static readonly Guid ActorUno = Guid.NewGuid();
    private static readonly Guid ActorDos = Guid.NewGuid();
    private static readonly Guid DocumentoId = Guid.NewGuid();
    private static readonly Guid OtroDocumentoId = Guid.NewGuid();

    [Fact]
    public async Task Consultar_FiltrandoPorUsuario_DevuelveSoloLoQueEseUsuarioHizo()
    {
        // Preparar
        using var contexto = await ConRegistrosAsync();

        // Actuar
        var resultado = await Consultar(contexto, new FiltroAuditoria(UsuarioId: ActorDos));

        // Verificar
        Assert.Equal(["Tercera"], resultado);
    }

    [Fact]
    public async Task Consultar_FiltrandoPorEntidad_DevuelveSoloEsaEntidad()
    {
        // Preparar
        using var contexto = await ConRegistrosAsync();

        // Actuar
        var resultado = await Consultar(contexto, new FiltroAuditoria(Entidad: EntidadesAuditadas.Documento));

        // Verificar
        Assert.Equal(["Segunda"], resultado);
    }

    [Fact]
    public async Task Consultar_FiltrandoPorIdentificador_DevuelveSoloEseElemento()
    {
        // Preparar
        using var contexto = await ConRegistrosAsync();

        // Actuar
        var resultado = await Consultar(contexto, new FiltroAuditoria(EntidadId: DocumentoId));

        // Verificar
        Assert.Equal(["Segunda"], resultado);
    }

    [Fact]
    public async Task Consultar_PorRangoDeFechas_IncluyeElUltimoDiaCompletoYExcluyeElSiguiente()
    {
        // Preparar: registros en el primer y último instante del rango y justo fuera de él
        using var contexto = NuevoContexto();
        Agregar(contexto, "Antes", new DateTime(2026, 11, 9, 23, 59, 59, DateTimeKind.Utc));
        Agregar(contexto, "PrimerInstante", new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc));
        Agregar(contexto, "UltimoInstante", new DateTime(2026, 11, 11, 23, 59, 59, DateTimeKind.Utc));
        Agregar(contexto, "Despues", new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc));
        await contexto.SaveChangesAsync();

        // Actuar
        var resultado = await Consultar(contexto,
            new FiltroAuditoria(Desde: new DateOnly(2026, 11, 10), Hasta: new DateOnly(2026, 11, 11)));

        // Verificar: del más reciente al más antiguo
        Assert.Equal(["UltimoInstante", "PrimerInstante"], resultado);
    }

    [Fact]
    public async Task Consultar_ConLaUltimaFechaPosibleComoHasta_DevuelveLosRegistros()
    {
        // Preparar
        using var contexto = await ConRegistrosAsync();

        // Actuar
        var resultado = await Consultar(contexto, new FiltroAuditoria(Hasta: DateOnly.MaxValue));

        // Verificar
        Assert.Equal(3, resultado.Count);
    }

    [Fact]
    public async Task Consultar_ComoEstandar_ElServicioNiegaElAccesoYNoDevuelveRegistros()
    {
        // Preparar
        using var contexto = await ConRegistrosAsync();

        // Actuar
        var resultado = await new ConsultaAuditoriaService(contexto).ConsultarAsync(RolUsuario.Estandar, new FiltroAuditoria());

        // Verificar
        Assert.Equal((false, 0), (resultado.AccesoPermitido, resultado.Registros.Count));
    }

    [Theory]
    [InlineData(RolUsuario.Estandar, false)]
    [InlineData(RolUsuario.Administrador, true)]
    public async Task RutaDeConsulta_SegunElRol_LaPoliticaPermiteSoloAlAdministrador(RolUsuario rol, bool esperado)
    {
        // Preparar: la política que exige la ruta real, evaluada con el servicio de autorización de ASP.NET
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddAuthorization(PoliciesCatalogo.Registrar);
        builder.Services.AddSingleton<IConsultaAuditoriaService>(_ => throw new NotSupportedException());
        await using var app = builder.Build();
        app.MapAuditoriaEndpoints();
        var politica = Assert.Single(Ruta(app).Metadata.GetOrderedMetadata<IAuthorizeData>()).Policy!;
        var usuario = Principal(rol);
        using var alcance = app.Services.CreateScope();

        // Actuar
        var resultado = await alcance.ServiceProvider.GetRequiredService<IAuthorizationService>()
            .AuthorizeAsync(usuario, resource: null, politica);

        // Verificar
        Assert.Equal(esperado, resultado.Succeeded);
    }

    [Theory]
    [InlineData("usuarioId", "abc")]
    [InlineData("entidadId", "123")]
    [InlineData("entidad", "Categoria")]
    [InlineData("entidad", "1")]
    [InlineData("entidad", "Usuario,Documento")]
    [InlineData("desde", "10-11-2026")]
    [InlineData("hasta", "2026-13-01")]
    public async Task RutaDeConsulta_ConUnFiltroInvalido_RespondeSolicitudIncorrecta(string filtro, string valor)
    {
        // Preparar
        var consulta = QueryString.Create(filtro, valor);

        // Actuar
        var codigo = await InvocarAsync(consulta, RolUsuario.Administrador);

        // Verificar
        Assert.Equal(StatusCodes.Status400BadRequest, codigo);
    }

    [Fact]
    public async Task RutaDeConsulta_ConElRangoInvertido_RespondeSolicitudIncorrecta()
    {
        // Preparar
        var consulta = QueryString.Create("desde", "2026-11-12").Add("hasta", "2026-11-11");

        // Actuar
        var codigo = await InvocarAsync(consulta, RolUsuario.Administrador);

        // Verificar
        Assert.Equal(StatusCodes.Status400BadRequest, codigo);
    }

    [Theory]
    [InlineData(RolUsuario.Administrador, StatusCodes.Status200OK)]
    [InlineData(RolUsuario.Estandar, StatusCodes.Status403Forbidden)]
    public async Task ManejadorDeConsulta_InvocadoDirectamente_RespondeSegunElRol(RolUsuario rol, int esperado)
    {
        // Preparar: sin el middleware de autorización, decide el servicio (RD-06)
        var consulta = QueryString.Create("entidad", "usuario");

        // Actuar
        var codigo = await InvocarAsync(consulta, rol);

        // Verificar
        Assert.Equal(esperado, codigo);
    }

    // Cada registro se distingue de «Buscado» en una sola cosa: si la ruta pierde un filtro, ese registro aparece.
    // {actor}, {otroActor}, {elemento} y {otroElemento} se reemplazan por sus identificadores.
    [Theory]
    // Sin filtros
    [InlineData("", "Despues,Buscado,OtroElemento,OtraEntidad,OtroActor,Antes")]
    // Cada filtro por separado
    [InlineData("usuarioId={actor}", "Despues,Buscado,OtroElemento,OtraEntidad,Antes")]
    [InlineData("usuarioId={otroActor}", "OtroActor")]
    [InlineData("entidad=documento", "Despues,Buscado,OtroElemento,OtroActor,Antes")]
    [InlineData("entidad=Usuario", "OtraEntidad")]
    [InlineData("entidadId={elemento}", "Despues,Buscado,OtraEntidad,OtroActor,Antes")]
    [InlineData("entidadId={otroElemento}", "OtroElemento")]
    [InlineData("desde=2026-11-11", "Despues,Buscado,OtroElemento,OtraEntidad,OtroActor")]
    [InlineData("hasta=2026-11-11", "Buscado,OtroElemento,OtraEntidad,OtroActor,Antes")]
    [InlineData("desde=2026-11-11&hasta=2026-11-11", "Buscado,OtroElemento,OtraEntidad,OtroActor")]
    // Todos juntos
    [InlineData("usuarioId={actor}&entidad=Documento&entidadId={elemento}&desde=2026-11-11&hasta=2026-11-11", "Buscado")]
    // Todos menos uno: reaparece solo el registro que ese filtro descartaba
    [InlineData("entidad=Documento&entidadId={elemento}&desde=2026-11-11&hasta=2026-11-11", "Buscado,OtroActor")]
    [InlineData("usuarioId={actor}&entidadId={elemento}&desde=2026-11-11&hasta=2026-11-11", "Buscado,OtraEntidad")]
    [InlineData("usuarioId={actor}&entidad=Documento&desde=2026-11-11&hasta=2026-11-11", "Buscado,OtroElemento")]
    [InlineData("usuarioId={actor}&entidad=Documento&entidadId={elemento}&hasta=2026-11-11", "Buscado,Antes")]
    [InlineData("usuarioId={actor}&entidad=Documento&entidadId={elemento}&desde=2026-11-11", "Despues,Buscado")]
    // Una combinación que nadie cumple
    [InlineData("usuarioId={otroActor}&entidad=Usuario", "")]
    public async Task RutaDeConsulta_ConFiltros_DevuelveExactamenteLosRegistrosQueLosCumplen(string filtros, string esperados)
    {
        // Preparar
        var consulta = filtros
            .Replace("{actor}", ActorUno.ToString())
            .Replace("{otroActor}", ActorDos.ToString())
            .Replace("{elemento}", DocumentoId.ToString())
            .Replace("{otroElemento}", OtroDocumentoId.ToString());

        // Actuar
        var (codigo, cuerpo) = await EjecutarRutaAsync(
            new QueryString(consulta.Length == 0 ? "" : "?" + consulta), RolUsuario.Administrador, SembrarParaLaRuta);

        // Verificar: también el orden, del más reciente al más antiguo
        using var json = JsonDocument.Parse(cuerpo);
        var devueltos = string.Join(",", json.RootElement.EnumerateArray().Select(r => r.GetProperty("accion").GetString()));
        Assert.Equal((StatusCodes.Status200OK, esperados), (codigo, devueltos));
    }

    private static void SembrarParaLaRuta(AppDbContext contexto)
    {
        static DateTime Noviembre(int dia, int hora, int minuto = 0, int segundo = 0)
            => new(2026, 11, dia, hora, minuto, segundo, DateTimeKind.Utc);

        void Documento(string etiqueta, DateTime fecha, Guid? actor = null, Guid? id = null,
            string entidad = EntidadesAuditadas.Documento)
            => Agregar(contexto, etiqueta, fecha, actor, entidad, id ?? DocumentoId);

        Documento("Antes", Noviembre(10, 23, 59, 59));
        Documento("OtroActor", Noviembre(11, 0), actor: ActorDos);
        Documento("OtraEntidad", Noviembre(11, 8), entidad: EntidadesAuditadas.Usuario);
        Documento("OtroElemento", Noviembre(11, 16), id: OtroDocumentoId);
        Documento("Buscado", Noviembre(11, 23, 59, 59));
        Documento("Despues", Noviembre(12, 0));
    }

    private static async Task<int> InvocarAsync(QueryString consulta, RolUsuario rol)
        => (await EjecutarRutaAsync(consulta, rol)).Codigo;

    private static async Task<(int Codigo, string Cuerpo)> EjecutarRutaAsync(
        QueryString consulta, RolUsuario rol, Action<AppDbContext>? sembrar = null)
    {
        var builder = WebApplication.CreateBuilder();
        var nombreBase = Guid.NewGuid().ToString();
        builder.Services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(nombreBase));
        builder.Services.AddScoped<IConsultaAuditoriaService, ConsultaAuditoriaService>();
        await using var app = builder.Build();
        app.MapAuditoriaEndpoints();

        if (sembrar is not null)
        {
            using var preparacion = app.Services.CreateScope();
            var contexto = preparacion.ServiceProvider.GetRequiredService<AppDbContext>();
            sembrar(contexto);
            await contexto.SaveChangesAsync();
        }

        using var alcance = app.Services.CreateScope();
        var peticion = new DefaultHttpContext { RequestServices = alcance.ServiceProvider, User = Principal(rol) };
        peticion.Request.Method = HttpMethods.Get;
        peticion.Request.QueryString = consulta;
        peticion.Response.Body = new MemoryStream();

        await Ruta(app).RequestDelegate!(peticion);
        peticion.Response.Body.Position = 0;
        return (peticion.Response.StatusCode, await new StreamReader(peticion.Response.Body).ReadToEndAsync());
    }

    private static RouteEndpoint Ruta(IEndpointRouteBuilder app)
        => app.DataSources.SelectMany(f => f.Endpoints).OfType<RouteEndpoint>().Single();

    private static ClaimsPrincipal Principal(RolUsuario rol)
        => new(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()), new Claim(ClaimTypes.Role, rol.ToString())],
            "prueba"));

    private static AppDbContext NuevoContexto()
        => new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static async Task<AppDbContext> ConRegistrosAsync()
    {
        var contexto = NuevoContexto();
        var dia = new DateTime(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);
        Agregar(contexto, "Primera", dia, ActorUno, EntidadesAuditadas.Usuario);
        Agregar(contexto, "Segunda", dia.AddDays(1), ActorUno, EntidadesAuditadas.Documento, DocumentoId);
        Agregar(contexto, "Tercera", dia.AddDays(2), ActorDos, EntidadesAuditadas.SolicitudPermiso);
        await contexto.SaveChangesAsync();
        return contexto;
    }

    // La acción sirve de etiqueta para reconocer cada registro
    private static void Agregar(AppDbContext contexto, string etiqueta, DateTime fecha,
        Guid? actor = null, string entidad = EntidadesAuditadas.Usuario, Guid? entidadId = null)
        => contexto.RegistrosAuditoria.Add(RegistroAuditoria.Crear(
            actor ?? ActorUno, etiqueta, entidad, entidadId ?? Guid.NewGuid(), fecha, "{}", "{}"));

    private static async Task<List<string>> Consultar(AppDbContext contexto, FiltroAuditoria filtro)
        => (await new ConsultaAuditoriaService(contexto).ConsultarAsync(RolUsuario.Administrador, filtro))
            .Registros.Select(r => r.Accion).ToList();
}
