using System.Security.Claims;
using WhatAreWeEating.Api.Auth;
using WhatAreWeEating.Api.DTOs;
using WhatAreWeEating.Core.Interfaces;

namespace WhatAreWeEating.Api.Endpoints;

public sealed record ConsultaAsistenteRequest(string? Mensaje);

public sealed record AsistenteResponse(string Respuesta, IReadOnlyList<AccionPropuesta> AccionesPropuestas);

/// <summary>
/// Asistente de cocina. Solo propone cambios: para aplicar una acción propuesta, el cliente llama a la ruta que
/// indica la propuesta, que sigue aplicando su propia autorización, sus reglas de estado y su auditoría.
/// </summary>
public static class AsistenteEndpoints
{
    public static IEndpointRouteBuilder MapAsistenteEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/asistente").WithTags("Asistente");

        grupo.MapPost("/consultar", async (
            ConsultaAsistenteRequest? request, ClaimsPrincipal user, IAsistenteService asistente, CancellationToken ct) =>
        {
            if (!user.TryGetUsuarioId(out var usuarioId) || !user.TryGetRol(out var rol)) return Results.Unauthorized();

            var r = await asistente.ConsultarAsync(usuarioId, rol, request?.Mensaje, ct);
            if (r.Exito) return Results.Ok(new AsistenteResponse(r.Texto ?? string.Empty, r.Acciones ?? []));

            var cuerpo = new MensajeResponse(r.Mensaje ?? "No fue posible atender la consulta.");
            return r.Resultado switch
            {
                ResultadoAsistente.MensajeInvalido => Results.BadRequest(cuerpo),
                ResultadoAsistente.RolNoPermitido => Results.Json(cuerpo, statusCode: StatusCodes.Status403Forbidden),
                ResultadoAsistente.LimiteExcedido => Results.Json(cuerpo, statusCode: StatusCodes.Status429TooManyRequests),
                _ => Results.Json(cuerpo, statusCode: StatusCodes.Status503ServiceUnavailable)
            };
        })
        .RequiereOperacion(PoliciesCatalogo.Operaciones.ConsultarAsistente)
        .WithName("ConsultarAsistente")
        .Produces<AsistenteResponse>(StatusCodes.Status200OK)
        .Produces<MensajeResponse>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces<MensajeResponse>(StatusCodes.Status403Forbidden)
        .Produces<MensajeResponse>(StatusCodes.Status429TooManyRequests)
        .Produces<MensajeResponse>(StatusCodes.Status503ServiceUnavailable);

        return app;
    }
}
