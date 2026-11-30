using System.Security.Claims;
using WhatAreWeEating.Api.Auth;
using WhatAreWeEating.Api.DTOs;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;

namespace WhatAreWeEating.Api.Endpoints;

/// <summary>Notificaciones propias (RF-NOT-04 a 07) y consulta de la cola de correos por el Administrador (RF-NOT-11).</summary>
public static class NotificacionesEndpoints
{
    public static IEndpointRouteBuilder MapNotificacionesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/notificaciones").WithTags("Notificaciones");

        // RF-NOT-04: solo las propias; ?soloNoLeidas=true filtra las pendientes de leer
        group.MapGet("/", async (
            bool? soloNoLeidas,
            ClaimsPrincipal user,
            INotificacionService notificaciones,
            CancellationToken ct) =>
        {
            if (!user.TryGetUsuarioId(out var usuarioId)) return Results.Unauthorized();

            var lista = await notificaciones.ListarAsync(usuarioId, soloNoLeidas ?? false, ct);
            return Results.Ok(lista.Select(ToResponse));
        })
        .RequiereOperacion(PoliciesCatalogo.Operaciones.ListarNotificaciones)
        .WithName("ListarNotificaciones")
        .Produces<IEnumerable<NotificacionResponse>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized);

        // RF-NOT-05: marcar como leída; la de otro usuario se rechaza con 403
        group.MapPost("/{id:guid}/leer", async (
            Guid id,
            ClaimsPrincipal user,
            INotificacionService notificaciones,
            CancellationToken ct) =>
        {
            if (!user.TryGetUsuarioId(out var usuarioId)) return Results.Unauthorized();

            var r = await notificaciones.MarcarLeidaAsync(usuarioId, id, ct);
            return r.Resultado switch
            {
                ResultadoNotificacion.Ok => Results.Ok(ToResponse(r.Notificacion!)),
                ResultadoNotificacion.NoEncontrada => Results.NotFound(new MensajeResponse("La notificación no existe.")),
                _ => Results.Json(new MensajeResponse("La notificación no es suya."), statusCode: StatusCodes.Status403Forbidden)
            };
        })
        .RequiereOperacion(PoliciesCatalogo.Operaciones.MarcarNotificacionLeida)
        .WithName("MarcarNotificacionLeida")
        .Produces<NotificacionResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces<MensajeResponse>(StatusCodes.Status403Forbidden)
        .Produces<MensajeResponse>(StatusCodes.Status404NotFound);

        // RF-NOT-07: el canal de correo se enciende o apaga; el interno no se puede apagar
        group.MapGet("/preferencias", async (ClaimsPrincipal user, INotificacionService notificaciones, CancellationToken ct) =>
        {
            if (!user.TryGetUsuarioId(out var usuarioId)) return Results.Unauthorized();

            return Results.Ok(new PreferenciasNotificacionResponse(await notificaciones.ObtenerCorreoActivoAsync(usuarioId, ct)));
        })
        .RequiereOperacion(PoliciesCatalogo.Operaciones.ConsultarPreferenciasNotificacion)
        .WithName("ConsultarPreferenciasNotificacion")
        .Produces<PreferenciasNotificacionResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized);

        group.MapPut("/preferencias", async (
            PreferenciasNotificacionRequest request,
            ClaimsPrincipal user,
            INotificacionService notificaciones,
            CancellationToken ct) =>
        {
            if (!user.TryGetUsuarioId(out var usuarioId)) return Results.Unauthorized();

            if (request.CorreoActivo is null)
            {
                return Results.BadRequest(new MensajeResponse("Indique correoActivo: true o false."));
            }

            return await notificaciones.ActualizarCorreoActivoAsync(usuarioId, request.CorreoActivo.Value, ct) switch
            {
                ResultadoPreferencia.Guardada => Results.Ok(new PreferenciasNotificacionResponse(request.CorreoActivo.Value)),
                ResultadoPreferencia.NoGuardada => Results.BadRequest(
                    new MensajeResponse("No fue posible guardar la preferencia. Intente de nuevo.")),
                _ => Results.Unauthorized()
            };
        })
        .RequiereOperacion(PoliciesCatalogo.Operaciones.ActualizarPreferenciasNotificacion)
        .WithName("ActualizarPreferenciasNotificacion")
        .Produces<PreferenciasNotificacionResponse>(StatusCodes.Status200OK)
        .Produces<MensajeResponse>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized);

        // RF-NOT-11: el Administrador sabe qué pasó con cualquier correo (sin el cuerpo, que puede llevar tokens)
        app.MapGet("/admin/correos", async (string? estado, ICorreoAdminService correos, CancellationToken ct) =>
        {
            EstadoCorreo? filtro = null;
            if (!string.IsNullOrWhiteSpace(estado))
            {
                if (!TryParseEstadoCorreo(estado, out var parseado))
                {
                    return Results.BadRequest(new MensajeResponse("Estado inválido. Use Pendiente, Enviado o Fallido."));
                }

                filtro = parseado;
            }

            var lista = await correos.ListarAsync(filtro, ct);
            return Results.Ok(lista.Select(c => new CorreoColaResponse(
                c.Id, c.Destinatario, c.Asunto, c.Estado.ToString(), c.Intentos,
                c.FechaCreacion, c.FechaUltimoIntento, c.FechaEnvio, c.UltimoError)));
        })
        .RequiereOperacion(PoliciesCatalogo.Operaciones.ListarCorreosCola)
        .WithTags("Notificaciones")
        .WithName("ListarCorreosCola")
        .Produces<IEnumerable<CorreoColaResponse>>(StatusCodes.Status200OK)
        .Produces<MensajeResponse>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden);

        return app;
    }

    // Solo los nombres del enum: Enum.TryParse sobre el texto recibido también acepta números y listas con comas
    private static bool TryParseEstadoCorreo(string valor, out EstadoCorreo estado)
    {
        var nombre = Enum.GetNames<EstadoCorreo>()
            .FirstOrDefault(n => string.Equals(n, valor.Trim(), StringComparison.OrdinalIgnoreCase));

        estado = nombre is null ? default : Enum.Parse<EstadoCorreo>(nombre);
        return nombre is not null;
    }

    private static NotificacionResponse ToResponse(NotificacionDto n)
        => new(n.Id, n.Tipo, n.Titulo, n.Mensaje, n.Leida, n.FechaCreacion, n.FechaLectura);
}
