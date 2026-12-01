using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WhatAreWeEating.Api.Auth;
using WhatAreWeEating.Api.Endpoints;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas.Enums;
using WhatAreWeEating.Recetas.Interfaces;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Las rutas de editar y borrar una receta y de quitar un ingrediente de la despensa: ejecutan el manejador real
/// con una sesión simulada y comprueban el código HTTP y el mensaje. La autorización por rol vive en
/// PoliciesCatalogo y se comprueba aparte.
/// </summary>
public class RecetaEditarBorrarRutaTests
{
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Beto = Guid.NewGuid();

    /// <summary>Un DefaultHttpContext no declara que la petición trae cuerpo y el manejador responde 400 sin leerlo.</summary>
    private sealed class ConCuerpo : Microsoft.AspNetCore.Http.Features.IHttpRequestBodyDetectionFeature { public bool CanHaveBody => true; }

    private sealed record Entorno(Guid Receta, Guid Harina, Guid Categoria);

    private sealed record Peticion(string? Id = null, string? IngredienteId = null, string? Json = null);

    private static async Task<(int Codigo, string Cuerpo)> EjecutarAsync(
        string operacion, Guid usuario, Func<Entorno, Peticion> peticion, EstadoReceta? estado = null, string? motivo = null,
        decimal? enDespensa = null)
    {
        var builder = WebApplication.CreateBuilder();
        var nombreBase = Guid.NewGuid().ToString();
        builder.Services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(nombreBase));
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<IAuditoriaService, AuditoriaService>();
        builder.Services.AddScoped<IPermisoService, PermisoService>();
        builder.Services.AddScoped<IRecetaService, RecetaService>();
        // La ruta de sugerencias por clima se mapea en el mismo grupo; aquí no se invoca, solo debe poder construirse
        builder.Services.AddScoped<ISugerenciaRecetasService>(_ => null!);
        await using var app = builder.Build();
        app.MapRecetasEndpoints();

        Entorno entorno;
        using (var preparacion = app.Services.CreateScope())
        {
            var servicio = preparacion.ServiceProvider.GetRequiredService<IRecetaService>();
            var contexto = preparacion.ServiceProvider.GetRequiredService<AppDbContext>();
            var harina = (await servicio.CrearIngredienteAsync("Harina", "g")).Valor!.Id;
            var categoria = (await servicio.CrearCategoriaAsync("Panes")).Valor!.Id;
            var receta = (await servicio.CrearAsync(Ana, new RecetaNueva("Pan", null, "Hornear.", categoria, [new IngredienteNuevo(harina, 100m, "g")]))).Valor!.Id;
            if (estado is not null || motivo is not null)
            {
                var guardada = await contexto.Recetas.SingleAsync(r => r.Id == receta);
                if (estado is not null) guardada.Estado = estado.Value;
                guardada.MotivoRechazo = motivo;
                await contexto.SaveChangesAsync();
            }

            if (enDespensa is not null)
            {
                await servicio.GuardarEnDespensaAsync(Ana, harina, enDespensa.Value, "g");
            }

            entorno = new Entorno(receta, harina, categoria);
        }

        var datos = peticion(entorno);
        using var alcance = app.Services.CreateScope();
        var http = new DefaultHttpContext { RequestServices = alcance.ServiceProvider, User = Principal(usuario) };
        http.Request.Method = datos.Json is null ? HttpMethods.Delete : HttpMethods.Put;
        if (datos.Id is not null) http.Request.RouteValues["id"] = datos.Id;
        if (datos.IngredienteId is not null) http.Request.RouteValues["ingredienteId"] = datos.IngredienteId;
        if (datos.Json is not null)
        {
            http.Request.ContentType = "application/json";
            var bytes = Encoding.UTF8.GetBytes(datos.Json);
            http.Request.Body = new MemoryStream(bytes);
            http.Request.ContentLength = bytes.Length;
            http.Features.Set<Microsoft.AspNetCore.Http.Features.IHttpRequestBodyDetectionFeature>(new ConCuerpo());
        }

        http.Response.Body = new MemoryStream();
        var endpoint = ((IEndpointRouteBuilder)app).DataSources.SelectMany(f => f.Endpoints).OfType<RouteEndpoint>()
            .Single(e => e.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName == operacion);
        await endpoint.RequestDelegate!(http);
        http.Response.Body.Position = 0;
        return (http.Response.StatusCode, await new StreamReader(http.Response.Body).ReadToEndAsync());
    }

    private static ClaimsPrincipal Principal(Guid usuario)
        => new(new ClaimsIdentity(
            [new Claim("sub", usuario.ToString()), new Claim(ClaimTypes.Role, nameof(RolUsuario.Estandar))], "prueba"));

    private static string Cambios(Entorno e, string nombre = "Pan integral")
        => $$"""{"nombre":"{{nombre}}","descripcion":null,"instrucciones":"Hornear más.","categoriaId":"{{e.Categoria}}","ingredientes":[{"ingredienteId":"{{e.Harina}}","cantidad":200,"unidad":"g"}]}""";

    private static Peticion Editar(Entorno e, string nombre = "Pan integral") => new(Id: e.Receta.ToString(), Json: Cambios(e, nombre));

    // ---- PUT /recetas/{id} ----

    [Fact]
    public async Task Editar_ElAutor_Responde200ConLaRecetaCambiada()
    {
        // Preparar y actuar
        var (codigo, cuerpo) = await EjecutarAsync("EditarReceta", Ana, e => Editar(e));

        // Verificar
        Assert.Equal(StatusCodes.Status200OK, codigo);
        Assert.Contains("Pan integral", cuerpo);
        Assert.Contains("Borrador", cuerpo);
    }

    [Fact]
    public async Task Editar_OtroUsuario_Responde403ConMensaje()
    {
        // Preparar y actuar
        var (codigo, cuerpo) = await EjecutarAsync("EditarReceta", Beto, e => Editar(e));

        // Verificar
        Assert.Equal(StatusCodes.Status403Forbidden, codigo);
        Assert.Contains("autor", cuerpo);
    }

    [Fact]
    public async Task Editar_UnaRecetaQueNoExiste_Responde404()
    {
        // Preparar y actuar
        var (codigo, _) = await EjecutarAsync("EditarReceta", Ana, e => Editar(e) with { Id = Guid.NewGuid().ToString() });

        // Verificar
        Assert.Equal(StatusCodes.Status404NotFound, codigo);
    }

    [Fact]
    public async Task Editar_UnaRecetaEnRevision_Responde409ConMensaje()
    {
        // Preparar y actuar
        var (codigo, cuerpo) = await EjecutarAsync("EditarReceta", Ana, e => Editar(e), estado: EstadoReceta.EnRevision);

        // Verificar
        Assert.Equal(StatusCodes.Status409Conflict, codigo);
        Assert.Contains("Borrador", cuerpo);
    }

    [Fact]
    public async Task Editar_ConNombreVacio_Responde400ConMensaje()
    {
        // Preparar y actuar
        var (codigo, cuerpo) = await EjecutarAsync("EditarReceta", Ana, e => Editar(e, nombre: ""));

        // Verificar
        Assert.Equal(StatusCodes.Status400BadRequest, codigo);
        Assert.Contains("nombre", cuerpo);
    }

    // ---- DELETE /recetas/{id} ----

    [Fact]
    public async Task Borrar_ElAutor_Responde204SinCuerpo()
    {
        // Preparar y actuar
        var (codigo, cuerpo) = await EjecutarAsync("BorrarReceta", Ana, e => new Peticion(Id: e.Receta.ToString()));

        // Verificar
        Assert.Equal(StatusCodes.Status204NoContent, codigo);
        Assert.Equal(string.Empty, cuerpo);
    }

    [Fact]
    public async Task Borrar_OtroUsuario_Responde403ConMensaje()
    {
        // Preparar y actuar
        var (codigo, cuerpo) = await EjecutarAsync("BorrarReceta", Beto, e => new Peticion(Id: e.Receta.ToString()));

        // Verificar
        Assert.Equal(StatusCodes.Status403Forbidden, codigo);
        Assert.Contains("autor", cuerpo);
    }

    [Fact]
    public async Task Borrar_UnaRecetaQueNoExiste_Responde404()
    {
        // Preparar y actuar
        var (codigo, _) = await EjecutarAsync("BorrarReceta", Ana, _ => new Peticion(Id: Guid.NewGuid().ToString()));

        // Verificar
        Assert.Equal(StatusCodes.Status404NotFound, codigo);
    }

    [Fact]
    public async Task Borrar_UnaRecetaEnRevision_Responde409ConMensaje()
    {
        // Preparar y actuar
        var (codigo, cuerpo) = await EjecutarAsync("BorrarReceta", Ana, e => new Peticion(Id: e.Receta.ToString()), estado: EstadoReceta.EnRevision);

        // Verificar
        Assert.Equal(StatusCodes.Status409Conflict, codigo);
        Assert.Contains("Borrador", cuerpo);
    }

    [Fact]
    public async Task Borrar_UnBorradorYaRechazado_Responde409ExplicandoQueLaDecisionCuenta()
    {
        // Preparar y actuar
        var (codigo, cuerpo) = await EjecutarAsync("BorrarReceta", Ana, e => new Peticion(Id: e.Receta.ToString()),
            estado: EstadoReceta.Borrador, motivo: "falta sal");

        // Verificar
        Assert.Equal(StatusCodes.Status409Conflict, codigo);
        Assert.Contains("reportes", cuerpo);
    }

    // ---- DELETE /despensa/ingredientes/{ingredienteId} ----

    [Fact]
    public async Task QuitarDeDespensa_UnIngredienteGuardado_Responde204()
    {
        // Preparar y actuar
        var (codigo, _) = await EjecutarAsync("QuitarDeDespensa", Ana, e => new Peticion(IngredienteId: e.Harina.ToString()), enDespensa: 800m);

        // Verificar
        Assert.Equal(StatusCodes.Status204NoContent, codigo);
    }

    [Fact]
    public async Task QuitarDeDespensa_UnIngredienteQueNoTiene_Responde404ConMensaje()
    {
        // Preparar y actuar
        var (codigo, cuerpo) = await EjecutarAsync("QuitarDeDespensa", Ana, e => new Peticion(IngredienteId: e.Harina.ToString()));

        // Verificar
        Assert.Equal(StatusCodes.Status404NotFound, codigo);
        Assert.Contains("despensa", cuerpo);
    }

    [Fact]
    public async Task QuitarDeDespensa_ElIngredienteDeOtroUsuario_Responde404()
    {
        // Preparar y actuar
        var (codigo, _) = await EjecutarAsync("QuitarDeDespensa", Beto, e => new Peticion(IngredienteId: e.Harina.ToString()), enDespensa: 800m);

        // Verificar
        Assert.Equal(StatusCodes.Status404NotFound, codigo);
    }

    // ---- Roles: solo el Estándar edita, borra y quita; el Administrador no ----

    [Theory]
    [InlineData(PoliciesCatalogo.Operaciones.EditarReceta)]
    [InlineData(PoliciesCatalogo.Operaciones.BorrarReceta)]
    [InlineData(PoliciesCatalogo.Operaciones.QuitarDeDespensa)]
    public void Operacion_SoloLaPuedeEjecutarElEstandar(string operacion)
    {
        // Preparar y actuar
        var roles = PoliciesCatalogo.RolesPorOperacion[operacion];

        // Verificar
        Assert.Equal([RolUsuario.Estandar], roles);
    }
}
