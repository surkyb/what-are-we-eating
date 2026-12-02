using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WhatAreWeEating.Api.Endpoints;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas.Interfaces;

namespace WhatAreWeEating.Tests;

/// <summary>
/// POST /recetas con «ingredientes: [null]» daba un error 500 en lugar de un rechazo controlado (RD-07).
/// Se ejecuta el manejador real del endpoint, sin levantar la aplicación.
/// </summary>
public class RecetaIngredienteNuloTests
{
    [Fact]
    public async Task CrearReceta_ConUnIngredienteNulo_RespondeSolicitudIncorrecta()
    {
        // Preparar
        var nombreBase = Guid.NewGuid().ToString();
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(nombreBase));
        builder.Services.AddScoped<IRecetaService>(s =>
        {
            var contexto = s.GetRequiredService<AppDbContext>();
            return new RecetaService(contexto,
                new PermisoService(contexto, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System)), TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System));
        });
        // Solo se registra para que se puedan mapear los demás endpoints del grupo; esta ruta no lo usa
        builder.Services.AddSingleton<ISugerenciaRecetasService>(_ => throw new NotSupportedException());
        await using var app = builder.Build();
        app.MapRecetasEndpoints();

        var endpoint = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(fuente => fuente.Endpoints)
            .OfType<RouteEndpoint>()
            .Single(e => e.RoutePattern.RawText == "/recetas/"
                && e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Contains(HttpMethods.Post));

        using var alcance = app.Services.CreateScope();
        var categoria = (await alcance.ServiceProvider.GetRequiredService<IRecetaService>().CrearCategoriaAsync("Platos")).Valor!;
        var cuerpo = Encoding.UTF8.GetBytes(
            $$"""{"nombre":"Pan","instrucciones":"Hornear.","categoriaId":"{{categoria.Id}}","ingredientes":[null]}""");
        var peticion = new DefaultHttpContext
        {
            RequestServices = alcance.ServiceProvider,
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("sub", Guid.NewGuid().ToString())], "prueba"))
        };
        peticion.Features.Set<IHttpRequestBodyDetectionFeature>(new ConCuerpo());
        peticion.Request.Method = HttpMethods.Post;
        peticion.Request.ContentType = "application/json";
        peticion.Request.ContentLength = cuerpo.Length;
        peticion.Request.Body = new MemoryStream(cuerpo);
        peticion.Response.Body = new MemoryStream();

        // Actuar
        await endpoint.RequestDelegate!(peticion);

        // Verificar
        Assert.Equal(StatusCodes.Status400BadRequest, peticion.Response.StatusCode);
    }

    private sealed class ConCuerpo : IHttpRequestBodyDetectionFeature
    {
        public bool CanHaveBody => true;
    }
}
