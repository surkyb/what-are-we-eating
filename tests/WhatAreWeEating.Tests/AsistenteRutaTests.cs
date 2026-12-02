using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WhatAreWeEating.Api.Auth;
using WhatAreWeEating.Api.Endpoints;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;

namespace WhatAreWeEating.Tests;

/// <summary>Ruta POST /asistente/consultar: autorización por rol, códigos de respuesta y datos que entrega al servicio (RD-06, RD-07).</summary>
public class AsistenteRutaTests
{
    private sealed class AsistenteFalso(RespuestaAsistente respuesta) : IAsistenteService
    {
        public List<(Guid Usuario, RolUsuario Rol, string? Mensaje)> Llamadas { get; } = [];

        public Task<RespuestaAsistente> ConsultarAsync(Guid usuarioId, RolUsuario rol, string? mensaje, CancellationToken ct = default)
        {
            Llamadas.Add((usuarioId, rol, mensaje));
            return Task.FromResult(respuesta);
        }
    }

    [Theory]
    [InlineData(RolUsuario.Estandar, true)]
    [InlineData(RolUsuario.Administrador, false)]
    public async Task Ruta_SegunElRol_LaPoliticaPermiteSoloAlEstandar(RolUsuario rol, bool esperado)
    {
        // Preparar: la política que exige la ruta real, evaluada con el servicio de autorización de ASP.NET
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddAuthorization(PoliciesCatalogo.Registrar);
        builder.Services.AddSingleton<IAsistenteService>(_ => throw new NotSupportedException());
        await using var app = builder.Build();
        app.MapAsistenteEndpoints();
        var politica = Assert.Single(Ruta(app).Metadata.GetOrderedMetadata<IAuthorizeData>()).Policy!;
        using var alcance = app.Services.CreateScope();

        // Actuar
        var resultado = await alcance.ServiceProvider.GetRequiredService<IAuthorizationService>()
            .AuthorizeAsync(Principal(rol), resource: null, politica);

        // Verificar
        Assert.Equal(esperado, resultado.Succeeded);
    }

    [Fact]
    public async Task Ruta_ConUnaRespuestaCorrecta_DevuelveElTextoYLasAccionesPropuestas()
    {
        // Preparar
        var accion = new AccionPropuesta("GuardarEnDespensa", "Guardar harina", "PUT", "/despensa/ingredientes/1",
            new Dictionary<string, object?> { ["cantidad"] = 5m });
        var asistente = new AsistenteFalso(new(ResultadoAsistente.Ok, "Listo", [accion]));

        // Actuar
        var (codigo, cuerpo) = await EjecutarAsync(asistente, Principal(RolUsuario.Estandar), """{"mensaje":"hola"}""");

        // Verificar
        using var json = JsonDocument.Parse(cuerpo);
        var propuesta = json.RootElement.GetProperty("accionesPropuestas")[0];
        Assert.Equal((StatusCodes.Status200OK, "Listo", "PUT", "/despensa/ingredientes/1"),
            (codigo, json.RootElement.GetProperty("respuesta").GetString(), propuesta.GetProperty("metodo").GetString(),
             propuesta.GetProperty("ruta").GetString()));
    }

    [Fact]
    public async Task Ruta_LeEntregaAlServicioElUsuarioYElRolDeLaSesionYElMensajeDelCuerpo()
    {
        // Preparar
        var asistente = new AsistenteFalso(new(ResultadoAsistente.Ok, "ok", []));
        var usuario = Principal(RolUsuario.Estandar);
        var id = Guid.Parse(usuario.FindFirstValue("sub")!);

        // Actuar
        await EjecutarAsync(asistente, usuario, """{"mensaje":"¿qué cocino?","usuarioId":"11111111-1111-1111-1111-111111111111"}""");

        // Verificar: el identificador sale de la sesión, aunque el cuerpo traiga otro
        Assert.Equal((id, RolUsuario.Estandar, "¿qué cocino?"), Assert.Single(asistente.Llamadas));
    }

    [Theory]
    [InlineData(ResultadoAsistente.MensajeInvalido, StatusCodes.Status400BadRequest)]
    [InlineData(ResultadoAsistente.RolNoPermitido, StatusCodes.Status403Forbidden)]
    [InlineData(ResultadoAsistente.LimiteExcedido, StatusCodes.Status429TooManyRequests)]
    [InlineData(ResultadoAsistente.NoDisponible, StatusCodes.Status503ServiceUnavailable)]
    public async Task Ruta_CuandoElServicioRechaza_RespondeConSuCodigoYUnMensaje(ResultadoAsistente resultado, int esperado)
    {
        // Preparar
        var asistente = new AsistenteFalso(new(resultado, Mensaje: "Motivo del rechazo."));

        // Actuar
        var (codigo, cuerpo) = await EjecutarAsync(asistente, Principal(RolUsuario.Estandar), """{"mensaje":"hola"}""");

        // Verificar
        using var json = JsonDocument.Parse(cuerpo);
        Assert.Equal((esperado, "Motivo del rechazo."), (codigo, json.RootElement.GetProperty("mensaje").GetString()));
    }

    [Fact]
    public async Task Ruta_SinCuerpo_LlegaAlServicioSinMensaje()
    {
        // Preparar
        var asistente = new AsistenteFalso(new(ResultadoAsistente.MensajeInvalido, Mensaje: "Escriba un mensaje."));

        // Actuar
        var (codigo, _) = await EjecutarAsync(asistente, Principal(RolUsuario.Estandar), cuerpo: null);

        // Verificar
        Assert.Equal((StatusCodes.Status400BadRequest, (string?)null), (codigo, Assert.Single(asistente.Llamadas).Mensaje));
    }

    [Fact]
    public async Task Ruta_SinIdentificadorEnLaSesion_RespondeNoAutorizado()
    {
        // Preparar
        var asistente = new AsistenteFalso(new(ResultadoAsistente.Ok, "ok", []));
        var sinId = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, "Estandar")], "prueba"));

        // Actuar
        var (codigo, _) = await EjecutarAsync(asistente, sinId, """{"mensaje":"hola"}""");

        // Verificar
        Assert.Equal((StatusCodes.Status401Unauthorized, 0), (codigo, asistente.Llamadas.Count));
    }

    [Fact]
    public void Infraestructura_RegistraElAsistenteYSuClienteDelModelo()
    {
        // Preparar
        var servicios = new ServiceCollection();
        servicios.AddLogging();
        var configuracion = new ConfigurationBuilder().Build();
        servicios.AddSingleton<IConfiguration>(configuracion);
        servicios.AddInfrastructure(configuracion);
        servicios.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        using var proveedor = servicios.BuildServiceProvider();
        using var alcance = proveedor.CreateScope();

        // Actuar
        var asistente = alcance.ServiceProvider.GetRequiredService<IAsistenteService>();

        // Verificar
        Assert.IsType<AsistenteService>(asistente);
        Assert.IsType<GeminiClienteModelo>(alcance.ServiceProvider.GetRequiredService<IClienteModelo>());
    }

    [Fact]
    public void CatalogoDePermisos_LaOperacionDelAsistenteSoloLaTieneElEstandar()
    {
        // Preparar y actuar
        var roles = PoliciesCatalogo.RolesPorOperacion[PoliciesCatalogo.Operaciones.ConsultarAsistente];

        // Verificar
        Assert.Equal([RolUsuario.Estandar], roles);
    }

    private sealed class ConCuerpo : IHttpRequestBodyDetectionFeature
    {
        public bool CanHaveBody => true;
    }

    private static async Task<(int Codigo, string Cuerpo)> EjecutarAsync(IAsistenteService asistente, ClaimsPrincipal usuario, string? cuerpo)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddSingleton(asistente);
        await using var app = builder.Build();
        app.MapAsistenteEndpoints();

        using var alcance = app.Services.CreateScope();
        var peticion = new DefaultHttpContext { RequestServices = alcance.ServiceProvider, User = usuario };
        peticion.Request.Method = HttpMethods.Post;
        if (cuerpo is not null)
        {
            peticion.Request.ContentType = "application/json";
            peticion.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(cuerpo));
            // Kestrel avisa así de que la petición trae cuerpo; sin ello el enlace de un cuerpo opcional no lo lee
            peticion.Features.Set<IHttpRequestBodyDetectionFeature>(new ConCuerpo());
        }

        peticion.Response.Body = new MemoryStream();
        await Ruta(app).RequestDelegate!(peticion);
        peticion.Response.Body.Position = 0;
        return (peticion.Response.StatusCode, await new StreamReader(peticion.Response.Body).ReadToEndAsync());
    }

    private static RouteEndpoint Ruta(IEndpointRouteBuilder app)
        => app.DataSources.SelectMany(f => f.Endpoints).OfType<RouteEndpoint>().Single();

    private static ClaimsPrincipal Principal(RolUsuario rol)
        => new(new ClaimsIdentity(
            [new Claim("sub", Guid.NewGuid().ToString()), new Claim(ClaimTypes.Role, rol.ToString())],
            "prueba"));
}
