using System.Security.Claims;
using System.Text.Json;
using WhatAreWeEating.Api.Auth;
using WhatAreWeEating.Api.DTOs;
using WhatAreWeEating.Core.Auditoria;
using WhatAreWeEating.Core.Interfaces;

namespace WhatAreWeEating.Api.Endpoints;

/// <summary>Registro del historial tal como lo devuelve la API: los valores salen como objetos JSON.</summary>
public sealed record RegistroAuditoriaResponse(
    Guid Id, Guid UsuarioActorId, string Accion, string Entidad, Guid EntidadId, DateTime Fecha,
    JsonElement ValorAnterior, JsonElement ValorNuevo);

/// <summary>
/// Consulta del historial de auditoría (RF-AUD-07). Es la única ruta sobre el historial y es de solo lectura
/// (RF-AUD-06).
/// </summary>
public static class AuditoriaEndpoints
{
    public static IEndpointRouteBuilder MapAuditoriaEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/admin/auditoria").WithTags("Auditoría");

        // Los filtros llegan como texto para que cualquier valor inválido dé un 400 con mensaje (RD-07)
        group.MapGet("/", async (
            string? usuarioId, string? entidad, string? entidadId, string? desde, string? hasta,
            ClaimsPrincipal user, IConsultaAuditoriaService auditoria, CancellationToken ct) =>
        {
            if (!user.TryGetRol(out var rol)) return Results.Unauthorized();

            if (!TryId(usuarioId, out var usuario)) return Invalido("El filtro 'usuarioId' debe ser un identificador válido.");
            if (!TryId(entidadId, out var afectado)) return Invalido("El filtro 'entidadId' debe ser un identificador válido.");
            if (!TryEntidad(entidad, out var nombreEntidad))
            {
                return Invalido($"Entidad inválida. Use {string.Join(", ", EntidadesAuditadas.Todas)}.");
            }
            if (!ReportesEndpoints.TryRango(desde, hasta, out var d, out var h, out var error)) return Invalido(error);

            var resultado = await auditoria.ConsultarAsync(rol, new FiltroAuditoria(usuario, nombreEntidad, afectado, d, h), ct);
            return resultado.AccesoPermitido
                ? Results.Ok(resultado.Registros.Select(ToResponse))
                : Results.Json(new MensajeResponse("Solo un Administrador puede consultar el historial."),
                    statusCode: StatusCodes.Status403Forbidden);
        })
        .RequiereOperacion(PoliciesCatalogo.Operaciones.ConsultarAuditoria)
        .WithName("ConsultarAuditoria")
        .Produces<IEnumerable<RegistroAuditoriaResponse>>(StatusCodes.Status200OK)
        .Produces<MensajeResponse>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden);

        return app;
    }

    private static IResult Invalido(string mensaje) => Results.BadRequest(new MensajeResponse(mensaje));

    private static bool TryId(string? texto, out Guid? id)
    {
        id = null;
        if (string.IsNullOrWhiteSpace(texto)) return true;
        if (!Guid.TryParse(texto.Trim(), out var valor)) return false;
        id = valor;
        return true;
    }

    // Lista cerrada: solo se admite un nombre de EntidadesAuditadas
    private static bool TryEntidad(string? texto, out string? entidad)
    {
        entidad = null;
        if (string.IsNullOrWhiteSpace(texto)) return true;
        entidad = EntidadesAuditadas.Todas.FirstOrDefault(e => e.Equals(texto.Trim(), StringComparison.OrdinalIgnoreCase));
        return entidad is not null;
    }

    private static RegistroAuditoriaResponse ToResponse(RegistroAuditoriaDto r) => new(
        r.Id, r.UsuarioActorId, r.Accion, r.Entidad, r.EntidadId, r.Fecha, Json(r.ValorAnterior), Json(r.ValorNuevo));

    private static JsonElement Json(string texto)
    {
        using var documento = JsonDocument.Parse(texto);
        return documento.RootElement.Clone();
    }
}
