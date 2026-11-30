using System.Globalization;
using System.Security.Claims;
using WhatAreWeEating.Api.Auth;
using WhatAreWeEating.Api.DTOs;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Recetas.Interfaces;

namespace WhatAreWeEating.Api.Endpoints;

/// <summary>
/// Reportes con agregación (RF-REP-01 a 05). Ambos aceptan ?desde=yyyy-MM-dd&amp;hasta=yyyy-MM-dd (hasta inclusiva).
/// El rol de quien consulta se aplica en el servicio: un Estándar solo agrega sus propios datos.
/// </summary>
public static class ReportesEndpoints
{
    public static IEndpointRouteBuilder MapReportesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/reportes").WithTags("Reportes");

        // RF-REP-01: solicitudes de permiso por período y estado (Core)
        group.MapGet("/solicitudes-permiso", async (
            string? desde, string? hasta,
            ClaimsPrincipal user, IReporteService reportes, CancellationToken ct) =>
        {
            if (!user.TryGetUsuarioId(out var usuarioId) || !user.TryGetRol(out var rol)) return Results.Unauthorized();
            if (!TryRango(desde, hasta, out var d, out var h, out var error)) return Results.BadRequest(new MensajeResponse(error));

            return Results.Ok(await reportes.SolicitudesPermisoAsync(usuarioId, rol, d, h, ct));
        })
        .RequiereOperacion(PoliciesCatalogo.Operaciones.ReporteSolicitudesPermiso)
        .WithName("ReporteSolicitudesPermiso")
        .Produces<ReporteSolicitudesPermiso>(StatusCodes.Status200OK)
        .Produces<MensajeResponse>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized);

        // RF-REP-02: tasa de aprobación de recetas por categoría (negocio)
        group.MapGet("/recetas-por-categoria", async (
            string? desde, string? hasta,
            ClaimsPrincipal user, IRecetaService recetas, CancellationToken ct) =>
        {
            if (!user.TryGetUsuarioId(out var usuarioId) || !user.TryGetRol(out var rol)) return Results.Unauthorized();
            if (!TryRango(desde, hasta, out var d, out var h, out var error)) return Results.BadRequest(new MensajeResponse(error));

            return Results.Ok(await recetas.ReporteAprobacionPorCategoriaAsync(usuarioId, rol, d, h, ct));
        })
        .RequiereOperacion(PoliciesCatalogo.Operaciones.ReporteRecetasPorCategoria)
        .WithName("ReporteRecetasPorCategoria")
        .Produces<ReporteAprobacionPorCategoria>(StatusCodes.Status200OK)
        .Produces<MensajeResponse>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized);

        return app;
    }

    // RD-07: fechas mal formadas o rango invertido dan un 400 controlado
    internal static bool TryRango(string? desde, string? hasta, out DateOnly? d, out DateOnly? h, out string error)
    {
        d = null;
        h = null;
        error = string.Empty;

        if (!TryFecha(desde, out d)) { error = "La fecha 'desde' debe tener el formato yyyy-MM-dd."; return false; }
        if (!TryFecha(hasta, out h)) { error = "La fecha 'hasta' debe tener el formato yyyy-MM-dd."; return false; }
        if (d is not null && h is not null && d > h) { error = "'desde' no puede ser posterior a 'hasta'."; return false; }

        return true;
    }

    private static bool TryFecha(string? texto, out DateOnly? fecha)
    {
        fecha = null;
        if (string.IsNullOrWhiteSpace(texto)) return true;

        if (!DateOnly.TryParseExact(texto.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var valor))
        {
            return false;
        }

        fecha = valor;
        return true;
    }
}
