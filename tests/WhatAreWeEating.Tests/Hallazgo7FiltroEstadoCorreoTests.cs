using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using WhatAreWeEating.Api.Endpoints;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Hallazgo H7: GET /admin/correos?estado= aceptaba números y listas separadas por comas y devolvía correos como
/// si el filtro fuera válido (RF-NOT-11, RD-07). Se ejecuta el manejador real del endpoint, sin levantar la
/// aplicación: no hay servidor, base de datos ni autenticación.
/// </summary>
public class Hallazgo7FiltroEstadoCorreoTests
{
    // H7
    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("2")]
    [InlineData("Pendiente,Enviado")]
    [InlineData("Pendiente,Fallido")]
    public async Task ListarCorreos_EstadoQueNoEsUnNombrePermitido_RespondeSolicitudIncorrecta(string estado)
    {
        // Preparar
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddSingleton<ICorreoAdminService, ColaVacia>();
        // Solo se registra para que se puedan mapear los demás endpoints del grupo; esta ruta no lo usa
        builder.Services.AddSingleton<INotificacionService>(_ => throw new NotSupportedException());
        await using var app = builder.Build();
        app.MapNotificacionesEndpoints();

        var endpoint = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(fuente => fuente.Endpoints)
            .OfType<RouteEndpoint>()
            .Single(e => e.RoutePattern.RawText == "/admin/correos");

        using var alcance = app.Services.CreateScope();
        var peticion = new DefaultHttpContext { RequestServices = alcance.ServiceProvider };
        peticion.Request.Method = HttpMethods.Get;
        peticion.Request.QueryString = QueryString.Create("estado", estado);
        peticion.Response.Body = new MemoryStream();

        // Actuar
        await endpoint.RequestDelegate!(peticion);

        // Verificar
        Assert.Equal(StatusCodes.Status400BadRequest, peticion.Response.StatusCode);
    }

    private sealed class ColaVacia : ICorreoAdminService
    {
        public Task<IReadOnlyList<CorreoColaDto>> ListarAsync(EstadoCorreo? estado, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CorreoColaDto>>([]);
    }
}
