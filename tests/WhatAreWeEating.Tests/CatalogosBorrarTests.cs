using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using WhatAreWeEating.Api.Auth;
using WhatAreWeEating.Api.Endpoints;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas;
using WhatAreWeEating.Recetas.Entities;
using WhatAreWeEating.Recetas.Interfaces;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Borrar categorías e ingredientes del catálogo: solo si nadie los usa, 404 si no existen, 409 si están en uso
/// (también cuando el uso aparece entre la comprobación y el guardado) y solo el Administrador.
/// La base en memoria no aplica claves foráneas: la carrera se simula con un interceptor que, justo antes de guardar,
/// hace lo que haría la otra petición y lanza el DbUpdateException que lanzaría SQL Server.
/// </summary>
public class CatalogosBorrarTests
{
    private static readonly Guid Ana = Guid.NewGuid();

    /// <summary>Antes de guardar ejecuta la acción de "la otra petición" y falla como falla la clave foránea.</summary>
    private sealed class OtraPeticionInterceptor : SaveChangesInterceptor
    {
        public Func<Task>? Accion { get; set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Accion is { } accion)
            {
                Accion = null;
                await accion();
                throw new DbUpdateException("FK simulada: la otra petición ganó.");
            }

            return result;
        }
    }

    private sealed record Entorno(
        DbContextOptions<AppDbContext> Opciones, OtraPeticionInterceptor Interceptor, Guid Categoria, Guid Ingrediente, Guid Libre);

    private static async Task<Entorno> NuevoEntornoAsync()
    {
        var interceptor = new OtraPeticionInterceptor();
        var opciones = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).AddInterceptors(interceptor).Options;
        await using var contexto = new AppDbContext(opciones);
        var servicio = Servicio(contexto);
        var categoria = (await servicio.CrearCategoriaAsync("Panes")).Valor!.Id;
        var ingrediente = (await servicio.CrearIngredienteAsync("Harina", "g")).Valor!.Id;
        var libre = (await servicio.CrearIngredienteAsync("Sal", "g")).Valor!.Id;
        return new Entorno(opciones, interceptor, categoria, ingrediente, libre);
    }

    private static RecetaService Servicio(AppDbContext contexto)
    {
        var reloj = TimeProvider.System;
        var auditoria = new AuditoriaService(contexto, reloj);
        return new RecetaService(contexto, new PermisoService(contexto, reloj, auditoria), reloj, auditoria);
    }

    private static async Task CrearRecetaAsync(Entorno e)
    {
        await using var contexto = new AppDbContext(e.Opciones);
        var r = await Servicio(contexto).CrearAsync(Ana,
            new RecetaNueva("Pan", null, "Hornear.", e.Categoria, [new IngredienteNuevo(e.Ingrediente, 100m, "g")]));
        Assert.True(r.Exito);
    }

    private static async Task<bool> ExisteCategoriaAsync(Entorno e)
    {
        await using var contexto = new AppDbContext(e.Opciones);
        return await contexto.Categorias.AnyAsync(c => c.Id == e.Categoria);
    }

    private static async Task<bool> ExisteIngredienteAsync(Entorno e, Guid id)
    {
        await using var contexto = new AppDbContext(e.Opciones);
        return await contexto.Ingredientes.AnyAsync(i => i.Id == id);
    }

    // ---- Servicio: categorías ----

    [Fact]
    public async Task BorrarCategoria_SinRecetas_LaBorra()
    {
        // Preparar
        var e = await NuevoEntornoAsync();
        await using var contexto = new AppDbContext(e.Opciones);

        // Actuar
        var r = await Servicio(contexto).BorrarCategoriaAsync(e.Categoria);

        // Verificar
        Assert.True(r.Exito);
        Assert.False(await ExisteCategoriaAsync(e));
    }

    [Fact]
    public async Task BorrarCategoria_ConRecetas_RespondeEnUsoYLaConserva()
    {
        // Preparar
        var e = await NuevoEntornoAsync();
        await CrearRecetaAsync(e);
        await using var contexto = new AppDbContext(e.Opciones);

        // Actuar
        var r = await Servicio(contexto).BorrarCategoriaAsync(e.Categoria);

        // Verificar
        Assert.Equal(ResultadoReceta.EnUso, r.Codigo);
        Assert.True(await ExisteCategoriaAsync(e));
    }

    [Fact]
    public async Task BorrarCategoria_QueNoExiste_RespondeNoEncontrada()
    {
        // Preparar
        var e = await NuevoEntornoAsync();
        await using var contexto = new AppDbContext(e.Opciones);

        // Actuar
        var r = await Servicio(contexto).BorrarCategoriaAsync(Guid.NewGuid());

        // Verificar
        Assert.Equal(ResultadoReceta.NoEncontrada, r.Codigo);
    }

    [Fact]
    public async Task BorrarCategoria_SiOtraPeticionCreaUnaRecetaAlMismoTiempo_RespondeEnUsoEnVezDeFallar()
    {
        // Preparar: entre la comprobación y el guardado entra una receta; la clave foránea rechaza el borrado
        var e = await NuevoEntornoAsync();
        e.Interceptor.Accion = () => CrearRecetaAsync(e);
        await using var contexto = new AppDbContext(e.Opciones);

        // Actuar
        var r = await Servicio(contexto).BorrarCategoriaAsync(e.Categoria);

        // Verificar
        Assert.Equal(ResultadoReceta.EnUso, r.Codigo);
    }

    [Fact]
    public async Task BorrarCategoria_SiOtraPeticionYaLaBorro_RespondeNoEncontrada()
    {
        // Preparar: la otra petición borra la fila y la nuestra encuentra 0 filas afectadas
        var e = await NuevoEntornoAsync();
        e.Interceptor.Accion = async () =>
        {
            await using var otro = new AppDbContext(e.Opciones);
            otro.Categorias.Remove(await otro.Categorias.SingleAsync(c => c.Id == e.Categoria));
            await otro.SaveChangesAsync();
        };
        await using var contexto = new AppDbContext(e.Opciones);

        // Actuar
        var r = await Servicio(contexto).BorrarCategoriaAsync(e.Categoria);

        // Verificar
        Assert.Equal(ResultadoReceta.NoEncontrada, r.Codigo);
    }

    // ---- Servicio: ingredientes ----

    [Fact]
    public async Task BorrarIngrediente_Libre_LoBorra()
    {
        // Preparar
        var e = await NuevoEntornoAsync();
        await using var contexto = new AppDbContext(e.Opciones);

        // Actuar
        var r = await Servicio(contexto).BorrarIngredienteAsync(e.Libre);

        // Verificar
        Assert.True(r.Exito);
        Assert.False(await ExisteIngredienteAsync(e, e.Libre));
    }

    [Fact]
    public async Task BorrarIngrediente_EnUnaReceta_RespondeEnUsoYLoConserva()
    {
        // Preparar
        var e = await NuevoEntornoAsync();
        await CrearRecetaAsync(e);
        await using var contexto = new AppDbContext(e.Opciones);

        // Actuar
        var r = await Servicio(contexto).BorrarIngredienteAsync(e.Ingrediente);

        // Verificar
        Assert.Equal(ResultadoReceta.EnUso, r.Codigo);
        Assert.True(await ExisteIngredienteAsync(e, e.Ingrediente));
    }

    [Fact]
    public async Task BorrarIngrediente_EnLaDespensaDeAlguien_RespondeEnUso()
    {
        // Preparar
        var e = await NuevoEntornoAsync();
        await using (var otro = new AppDbContext(e.Opciones))
        {
            await Servicio(otro).GuardarEnDespensaAsync(Ana, e.Libre, 50m, "g");
        }

        await using var contexto = new AppDbContext(e.Opciones);

        // Actuar
        var r = await Servicio(contexto).BorrarIngredienteAsync(e.Libre);

        // Verificar
        Assert.Equal(ResultadoReceta.EnUso, r.Codigo);
    }

    [Fact]
    public async Task BorrarIngrediente_QueNoExiste_RespondeNoEncontrada()
    {
        // Preparar
        var e = await NuevoEntornoAsync();
        await using var contexto = new AppDbContext(e.Opciones);

        // Actuar
        var r = await Servicio(contexto).BorrarIngredienteAsync(Guid.NewGuid());

        // Verificar
        Assert.Equal(ResultadoReceta.NoEncontrada, r.Codigo);
    }

    [Fact]
    public async Task BorrarIngrediente_SiOtraPeticionLoGuardaEnUnaDespensaAlMismoTiempo_RespondeEnUso()
    {
        // Preparar
        var e = await NuevoEntornoAsync();
        e.Interceptor.Accion = async () =>
        {
            await using var otro = new AppDbContext(e.Opciones);
            await Servicio(otro).GuardarEnDespensaAsync(Ana, e.Libre, 10m, "g");
        };
        await using var contexto = new AppDbContext(e.Opciones);

        // Actuar
        var r = await Servicio(contexto).BorrarIngredienteAsync(e.Libre);

        // Verificar
        Assert.Equal(ResultadoReceta.EnUso, r.Codigo);
    }

    // ---- La otra mitad de la carrera: usar un elemento que se borra justo antes de guardar ----

    [Fact]
    public async Task CrearReceta_SiLaCategoriaSeBorraAntesDeGuardar_RespondeDatosInvalidosEnVezDeFallar()
    {
        // Preparar
        var e = await NuevoEntornoAsync();
        e.Interceptor.Accion = async () =>
        {
            await using var otro = new AppDbContext(e.Opciones);
            otro.Categorias.Remove(await otro.Categorias.SingleAsync(c => c.Id == e.Categoria));
            await otro.SaveChangesAsync();
        };
        await using var contexto = new AppDbContext(e.Opciones);

        // Actuar
        var r = await Servicio(contexto).CrearAsync(Ana,
            new RecetaNueva("Pan", null, "Hornear.", e.Categoria, [new IngredienteNuevo(e.Ingrediente, 100m, "g")]));

        // Verificar
        Assert.Equal(ResultadoReceta.DatosInvalidos, r.Codigo);
    }

    [Fact]
    public async Task GuardarEnDespensa_SiElIngredienteSeBorraAntesDeGuardar_RespondeDatosInvalidosEnVezDeFallar()
    {
        // Preparar
        var e = await NuevoEntornoAsync();
        e.Interceptor.Accion = async () =>
        {
            await using var otro = new AppDbContext(e.Opciones);
            otro.Ingredientes.Remove(await otro.Ingredientes.SingleAsync(i => i.Id == e.Libre));
            await otro.SaveChangesAsync();
        };
        await using var contexto = new AppDbContext(e.Opciones);

        // Actuar
        var r = await Servicio(contexto).GuardarEnDespensaAsync(Ana, e.Libre, 10m, "g");

        // Verificar
        Assert.Equal(ResultadoReceta.DatosInvalidos, r.Codigo);
    }

    // ---- Rutas: código HTTP ----

    private static async Task<(int Codigo, string Cuerpo)> EjecutarRutaAsync(string operacion, Func<(Guid Categoria, Guid Ingrediente, Guid Libre), Guid> id, bool conReceta = false)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<IAuditoriaService, AuditoriaService>();
        builder.Services.AddScoped<IPermisoService, PermisoService>();
        builder.Services.AddScoped<IRecetaService, RecetaService>();
        builder.Services.AddScoped<ISugerenciaRecetasService>(_ => null!);
        await using var app = builder.Build();
        app.MapRecetasEndpoints();

        // La ruta usa su propia base; se siembra ahí con los mismos datos que el entorno
        using var alcance = app.Services.CreateScope();
        var servicio = alcance.ServiceProvider.GetRequiredService<IRecetaService>();
        var categoria = (await servicio.CrearCategoriaAsync("Panes")).Valor!.Id;
        var ingrediente = (await servicio.CrearIngredienteAsync("Harina", "g")).Valor!.Id;
        var libre = (await servicio.CrearIngredienteAsync("Sal", "g")).Valor!.Id;
        if (conReceta)
        {
            await servicio.CrearAsync(Ana, new RecetaNueva("Pan", null, "Hornear.", categoria, [new IngredienteNuevo(ingrediente, 100m, "g")]));
        }

        var http = new DefaultHttpContext { RequestServices = alcance.ServiceProvider };
        http.Request.Method = HttpMethods.Delete;
        http.Request.RouteValues["id"] = id((categoria, ingrediente, libre)).ToString();
        http.Response.Body = new MemoryStream();
        var endpoint = ((IEndpointRouteBuilder)app).DataSources.SelectMany(f => f.Endpoints).OfType<RouteEndpoint>()
            .Single(x => x.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName == operacion);
        await endpoint.RequestDelegate!(http);
        http.Response.Body.Position = 0;
        return (http.Response.StatusCode, await new StreamReader(http.Response.Body).ReadToEndAsync());
    }

    [Theory]
    [InlineData("BorrarCategoria")]
    [InlineData("BorrarIngrediente")]
    public async Task Ruta_ConUnElementoLibre_Responde204(string operacion)
    {
        // Preparar y actuar: la categoría libre es la que no tiene recetas; el ingrediente libre es "Sal"
        var (codigo, _) = await EjecutarRutaAsync(operacion, e => operacion == "BorrarCategoria" ? e.Categoria : e.Libre);

        // Verificar
        Assert.Equal(StatusCodes.Status204NoContent, codigo);
    }

    [Theory]
    [InlineData("BorrarCategoria")]
    [InlineData("BorrarIngrediente")]
    public async Task Ruta_ConUnElementoEnUso_Responde409ConMensaje(string operacion)
    {
        // Preparar y actuar
        var (codigo, cuerpo) = await EjecutarRutaAsync(operacion,
            e => operacion == "BorrarCategoria" ? e.Categoria : e.Ingrediente, conReceta: true);

        // Verificar
        Assert.Equal(StatusCodes.Status409Conflict, codigo);
        Assert.Contains("No se puede borrar", cuerpo);
    }

    [Theory]
    [InlineData("BorrarCategoria")]
    [InlineData("BorrarIngrediente")]
    public async Task Ruta_ConUnIdQueNoExiste_Responde404(string operacion)
    {
        // Preparar y actuar
        var (codigo, _) = await EjecutarRutaAsync(operacion, _ => Guid.NewGuid());

        // Verificar
        Assert.Equal(StatusCodes.Status404NotFound, codigo);
    }

    // ---- Autorización: solo el Administrador ----

    [Theory]
    [InlineData("BorrarCategoria", RolUsuario.Administrador, true)]
    [InlineData("BorrarCategoria", RolUsuario.Estandar, false)]
    [InlineData("BorrarIngrediente", RolUsuario.Administrador, true)]
    [InlineData("BorrarIngrediente", RolUsuario.Estandar, false)]
    public async Task Ruta_SegunElRol_LaPoliticaPermiteSoloAlAdministrador(string operacion, RolUsuario rol, bool esperado)
    {
        // Preparar: la política que exige la ruta real, evaluada con el servicio de autorización de ASP.NET
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddAuthorization(PoliciesCatalogo.Registrar);
        builder.Services.AddScoped<IRecetaService>(_ => null!);
        builder.Services.AddScoped<ISugerenciaRecetasService>(_ => null!);
        await using var app = builder.Build();
        app.MapRecetasEndpoints();
        var ruta = ((IEndpointRouteBuilder)app).DataSources.SelectMany(f => f.Endpoints).OfType<RouteEndpoint>()
            .Single(x => x.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName == operacion);
        var politica = Assert.Single(ruta.Metadata.GetOrderedMetadata<IAuthorizeData>()).Policy!;
        var usuario = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("sub", Guid.NewGuid().ToString()), new Claim(ClaimTypes.Role, rol.ToString())], "prueba"));
        using var alcance = app.Services.CreateScope();

        // Actuar
        var resultado = await alcance.ServiceProvider.GetRequiredService<IAuthorizationService>()
            .AuthorizeAsync(usuario, resource: null, politica);

        // Verificar
        Assert.Equal(esperado, resultado.Succeeded);
    }

    [Theory]
    [InlineData(PoliciesCatalogo.Operaciones.BorrarCategoria)]
    [InlineData(PoliciesCatalogo.Operaciones.BorrarIngrediente)]
    public void Operacion_SoloLaPuedeEjecutarElAdministrador(string operacion)
    {
        // Preparar y actuar
        var roles = PoliciesCatalogo.RolesPorOperacion[operacion];

        // Verificar
        Assert.Equal([RolUsuario.Administrador], roles);
    }
}
