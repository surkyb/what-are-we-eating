using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Auditoria;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Core.Permisos;

namespace WhatAreWeEating.Infrastructure.Services;

public class PermisoService : IPermisoService
{
    private readonly AppDbContext _context;
    private readonly TimeProvider _reloj;
    private readonly IAuditoriaService _auditoria;
    private readonly INotificacionService? _notificaciones;

    public PermisoService(AppDbContext context, TimeProvider reloj, IAuditoriaService auditoria,
        INotificacionService? notificaciones = null)
    {
        _context = context;
        _reloj = reloj;
        _auditoria = auditoria;
        _notificaciones = notificaciones;
    }

    public async Task<PermisoResultado> CrearAsync(Guid solicitanteId, string? permiso, CancellationToken cancellationToken = default)
    {
        var nombre = permiso?.Trim();
        if (!CatalogoPermisos.Existe(nombre))
        {
            return new PermisoResultado(ResultadoPermiso.PermisoInvalido,
                $"El permiso solicitado no existe. Permisos disponibles: {string.Join(", ", CatalogoPermisos.Todos)}.");
        }

        var yaLoTiene = await _context.PermisosConcedidos
            .AnyAsync(p => p.UsuarioId == solicitanteId && p.Permiso == nombre, cancellationToken);
        var yaPendiente = await _context.SolicitudesPermiso.AnyAsync(s =>
            s.SolicitanteId == solicitanteId && s.Permiso == nombre && s.Estado == EstadoSolicitudPermiso.Pendiente, cancellationToken);
        if (yaLoTiene || yaPendiente)
        {
            return Duplicada();
        }

        var solicitud = SolicitudPermiso.Crear(solicitanteId, nombre!, _reloj.GetUtcNow().UtcDateTime);
        _context.SolicitudesPermiso.Add(solicitud);

        // RF-NOT-01: avisa a los Administradores activos (no al solicitante). Se persiste junto con la solicitud
        if (_notificaciones is not null)
        {
            var nombreSolicitante = await _context.Usuarios.AsNoTracking()
                .Where(u => u.Id == solicitanteId).Select(u => u.Nombre).FirstOrDefaultAsync(cancellationToken) ?? "Un usuario";
            await _notificaciones.NotificarAAdministradoresAsync(
                TiposNotificacion.SolicitudPermisoCreada,
                "Nueva solicitud de permiso",
                $"{nombreSolicitante} solicitó el permiso '{nombre}'. Está pendiente de resolución.",
                excluirUsuarioId: solicitanteId,
                cancellationToken: cancellationToken);
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Si otra petición guardó la misma solicitud entre la comprobación y el guardado, es un duplicado;
            // cualquier otro fallo sigue su curso. Al no guardarse, tampoco quedan sus notificaciones
            var ganoOtra = await _context.SolicitudesPermiso.AsNoTracking().AnyAsync(s =>
                s.SolicitanteId == solicitanteId && s.Permiso == nombre && s.Estado == EstadoSolicitudPermiso.Pendiente
                && s.Id != solicitud.Id, cancellationToken);
            if (!ganoOtra)
            {
                throw;
            }

            return Duplicada();
        }

        return new PermisoResultado(ResultadoPermiso.Ok, Solicitud: ADto(solicitud));
    }

    private static PermisoResultado Duplicada() => new(ResultadoPermiso.SolicitudDuplicada,
        "Ya tiene este permiso o una solicitud pendiente para él.");

    public async Task<IReadOnlyList<SolicitudPermisoDto>> ListarPendientesAsync(CancellationToken cancellationToken = default)
    {
        var solicitudes = await _context.SolicitudesPermiso.AsNoTracking()
            .Where(s => s.Estado == EstadoSolicitudPermiso.Pendiente)
            .OrderBy(s => s.FechaCreacion)
            .ToListAsync(cancellationToken);
        return solicitudes.Select(ADto).ToList();
    }

    public async Task<IReadOnlyList<SolicitudPermisoDto>> ListarDeUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var solicitudes = await _context.SolicitudesPermiso.AsNoTracking()
            .Where(s => s.SolicitanteId == usuarioId)
            .OrderBy(s => s.FechaCreacion)
            .ToListAsync(cancellationToken);
        return solicitudes.Select(ADto).ToList();
    }

    public async Task<PermisoResultado> AprobarAsync(Guid adminId, Guid solicitudId, CancellationToken cancellationToken = default)
    {
        var solicitud = await _context.SolicitudesPermiso.FirstOrDefaultAsync(s => s.Id == solicitudId, cancellationToken);
        if (solicitud is null)
        {
            return new PermisoResultado(ResultadoPermiso.NoEncontrado, "La solicitud no existe.");
        }

        // El valor anterior se captura antes de que la transición modifique la solicitud
        var anterior = ValoresAuditados(solicitud);
        var ahora = _reloj.GetUtcNow().UtcDateTime;
        var aprobada = solicitud.Aprobar(adminId, ahora);
        if (aprobada != ResultadoTransicion.Ok)
        {
            return Rechazo(aprobada);
        }

        // RF-GP-05: la aplicación ocurre en la misma operación; nadie interviene a mano
        solicitud.Aplicar(ahora);
        _context.PermisosConcedidos.Add(new PermisoConcedido
        {
            Id = Guid.NewGuid(),
            UsuarioId = solicitud.SolicitanteId,
            Permiso = solicitud.Permiso,
            SolicitudId = solicitud.Id,
            FechaConcesion = ahora
        });

        // RF-AUD-02: un solo registro con el estado que queda guardado (Pendiente -> Aplicada)
        _auditoria.Registrar(adminId, AccionesAuditoria.AprobarSolicitud, EntidadesAuditadas.SolicitudPermiso,
            solicitud.Id, anterior, ValoresAuditados(solicitud));

        // RF-NOT-02: el solicitante recibe el resultado (solo si la resolución llega a guardarse)
        if (_notificaciones is not null)
        {
            await _notificaciones.NotificarAsync(
                solicitud.SolicitanteId,
                TiposNotificacion.SolicitudPermisoAprobada,
                "Solicitud de permiso aprobada",
                $"Tu solicitud del permiso '{solicitud.Permiso}' fue aprobada.",
                cancellationToken);
        }

        return await GuardarAsync(solicitud, cancellationToken);
    }

    public async Task<PermisoResultado> RechazarAsync(Guid adminId, Guid solicitudId, string? motivo, CancellationToken cancellationToken = default)
    {
        var solicitud = await _context.SolicitudesPermiso.FirstOrDefaultAsync(s => s.Id == solicitudId, cancellationToken);
        if (solicitud is null)
        {
            return new PermisoResultado(ResultadoPermiso.NoEncontrado, "La solicitud no existe.");
        }

        var anterior = ValoresAuditados(solicitud, incluirMotivo: true);
        var rechazada = solicitud.Rechazar(adminId, motivo, _reloj.GetUtcNow().UtcDateTime);
        if (rechazada != ResultadoTransicion.Ok)
        {
            return Rechazo(rechazada);
        }

        // RF-AUD-02
        _auditoria.Registrar(adminId, AccionesAuditoria.RechazarSolicitud, EntidadesAuditadas.SolicitudPermiso,
            solicitud.Id, anterior, ValoresAuditados(solicitud, incluirMotivo: true));

        // RF-NOT-02: el solicitante recibe el resultado y el motivo
        if (_notificaciones is not null)
        {
            await _notificaciones.NotificarAsync(
                solicitud.SolicitanteId,
                TiposNotificacion.SolicitudPermisoRechazada,
                "Solicitud de permiso rechazada",
                $"Tu solicitud del permiso '{solicitud.Permiso}' fue rechazada. Motivo: {solicitud.MotivoRechazo}",
                cancellationToken);
        }

        return await GuardarAsync(solicitud, cancellationToken);
    }

    public Task<bool> TienePermisoAsync(Guid usuarioId, string permiso, CancellationToken cancellationToken = default)
        => _context.PermisosConcedidos.AnyAsync(p => p.UsuarioId == usuarioId && p.Permiso == permiso, cancellationToken);

    private async Task<PermisoResultado> GuardarAsync(SolicitudPermiso solicitud, CancellationToken cancellationToken)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra resolución ganó la carrera: la solicitud ya no estaba Pendiente
            return YaResuelta();
        }
        catch (DbUpdateException)
        {
            // Dos aprobaciones a la vez: la que pierde puede chocar con el índice único del permiso concedido antes de
            // que se compruebe la versión de la solicitud. Solo es un cruce si la solicitud ya no está Pendiente;
            // cualquier otro fallo (por ejemplo, del historial) sigue su curso
            var siguePendiente = await _context.SolicitudesPermiso.AsNoTracking().AnyAsync(
                s => s.Id == solicitud.Id && s.Estado == EstadoSolicitudPermiso.Pendiente, cancellationToken);
            if (siguePendiente)
            {
                throw;
            }

            return YaResuelta();
        }

        return new PermisoResultado(ResultadoPermiso.Ok, Solicitud: ADto(solicitud));
    }

    private static PermisoResultado YaResuelta() => new(ResultadoPermiso.TransicionNoPermitida,
        "La solicitud ya fue resuelta por otra operación.");

    private static Dictionary<string, object?> ValoresAuditados(SolicitudPermiso s, bool incluirMotivo = false)
    {
        var valores = new Dictionary<string, object?>
        {
            ["estado"] = s.Estado,
            ["solicitanteId"] = s.SolicitanteId,
            ["permiso"] = s.Permiso
        };
        if (incluirMotivo) valores["motivoRechazo"] = s.MotivoRechazo;
        return valores;
    }

    private static PermisoResultado Rechazo(ResultadoTransicion transicion) => transicion switch
    {
        ResultadoTransicion.AutoResolucion => new PermisoResultado(ResultadoPermiso.AutoResolucion,
            "Nadie puede resolver su propia solicitud."),
        ResultadoTransicion.MotivoRequerido => new PermisoResultado(ResultadoPermiso.MotivoRequerido,
            "El rechazo requiere un motivo escrito."),
        ResultadoTransicion.MotivoDemasiadoLargo => new PermisoResultado(ResultadoPermiso.MotivoDemasiadoLargo,
            $"El motivo del rechazo admite como máximo {SolicitudPermiso.LongitudMaximaMotivo} caracteres."),
        _ => new PermisoResultado(ResultadoPermiso.TransicionNoPermitida,
            "La transición no está permitida desde el estado actual de la solicitud.")
    };

    private static SolicitudPermisoDto ADto(SolicitudPermiso s) => new(
        s.Id, s.SolicitanteId, s.Permiso, s.Estado, s.FechaCreacion,
        s.ResueltaPorId, s.FechaResolucion, s.MotivoRechazo, s.FechaAplicacion);
}
