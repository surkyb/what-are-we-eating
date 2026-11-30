using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;

namespace WhatAreWeEating.Infrastructure.Services;

public class NotificacionService : INotificacionService
{
    private readonly AppDbContext _context;
    private readonly TimeProvider _reloj;

    public NotificacionService(AppDbContext context, TimeProvider reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    public async Task NotificarAsync(Guid usuarioId, string tipo, string titulo, string mensaje, CancellationToken cancellationToken = default)
    {
        var destinatario = await _context.Usuarios.AsNoTracking()
            .Where(u => u.Id == usuarioId && u.Activo)
            .Select(u => new { u.Id, u.Correo, u.CorreoNotificacionesActivo })
            .FirstOrDefaultAsync(cancellationToken);
        if (destinatario is null)
        {
            return;
        }

        Agregar(destinatario.Id, destinatario.Correo, destinatario.CorreoNotificacionesActivo, tipo, titulo, mensaje);
    }

    public async Task NotificarAAdministradoresAsync(
        string tipo, string titulo, string mensaje, Guid? excluirUsuarioId = null, CancellationToken cancellationToken = default)
    {
        var administradores = await _context.Usuarios.AsNoTracking()
            .Where(u => u.Rol == RolUsuario.Administrador && u.Activo && u.Id != excluirUsuarioId)
            .Select(u => new { u.Id, u.Correo, u.CorreoNotificacionesActivo })
            .ToListAsync(cancellationToken);

        foreach (var admin in administradores)
        {
            Agregar(admin.Id, admin.Correo, admin.CorreoNotificacionesActivo, tipo, titulo, mensaje);
        }
    }

    // RF-NOT-06: canal interno siempre; canal de correo solo si el destinatario no lo desactivó (RF-NOT-07)
    private void Agregar(Guid usuarioId, string correo, bool correoActivo, string tipo, string titulo, string mensaje)
    {
        var ahora = _reloj.GetUtcNow().UtcDateTime;

        _context.Notificaciones.Add(new Notificacion
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Tipo = tipo,
            Titulo = titulo,
            Mensaje = mensaje,
            Leida = false,
            FechaCreacion = ahora
        });

        if (correoActivo)
        {
            _context.CorreosEnCola.Add(new CorreoEnCola
            {
                Id = Guid.NewGuid(),
                Destinatario = correo,
                Asunto = $"WhatAreWeEating: {titulo}",
                Cuerpo = $"{mensaje}\n\nPuedes desactivar estos correos con PUT /notificaciones/preferencias (las notificaciones dentro del sistema se mantienen).",
                Estado = EstadoCorreo.Pendiente,
                FechaCreacion = ahora
            });
        }
    }

    public async Task<IReadOnlyList<NotificacionDto>> ListarAsync(Guid usuarioId, bool soloNoLeidas, CancellationToken cancellationToken = default)
    {
        var consulta = _context.Notificaciones.AsNoTracking().Where(n => n.UsuarioId == usuarioId);
        if (soloNoLeidas)
        {
            consulta = consulta.Where(n => !n.Leida);
        }

        var lista = await consulta.OrderByDescending(n => n.FechaCreacion).ToListAsync(cancellationToken);
        return lista.Select(ADto).ToList();
    }

    public async Task<NotificacionResultado> MarcarLeidaAsync(Guid usuarioId, Guid notificacionId, CancellationToken cancellationToken = default)
    {
        var notificacion = await _context.Notificaciones.FirstOrDefaultAsync(n => n.Id == notificacionId, cancellationToken);
        if (notificacion is null)
        {
            return new NotificacionResultado(ResultadoNotificacion.NoEncontrada);
        }

        // RF-NOT-05: la decisión se toma aquí, en el servidor, no solo en el endpoint (RD-06)
        if (notificacion.UsuarioId != usuarioId)
        {
            return new NotificacionResultado(ResultadoNotificacion.NoEsDelUsuario);
        }

        if (!notificacion.Leida)
        {
            notificacion.Leida = true;
            notificacion.FechaLectura = _reloj.GetUtcNow().UtcDateTime;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return new NotificacionResultado(ResultadoNotificacion.Ok, ADto(notificacion));
    }

    public Task<bool> ObtenerCorreoActivoAsync(Guid usuarioId, CancellationToken cancellationToken = default)
        => _context.Usuarios.AsNoTracking().Where(u => u.Id == usuarioId)
            .Select(u => u.CorreoNotificacionesActivo).FirstOrDefaultAsync(cancellationToken);

    public Task<ResultadoPreferencia> ActualizarCorreoActivoAsync(Guid usuarioId, bool correoActivo, CancellationToken cancellationToken = default)
        => ReintentoPorConflicto.EjecutarAsync(_context,
            () => IntentarActualizarCorreoActivoAsync(usuarioId, correoActivo, cancellationToken),
            () => ResultadoPreferencia.NoGuardada);

    private async Task<ResultadoPreferencia> IntentarActualizarCorreoActivoAsync(
        Guid usuarioId, bool correoActivo, CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId, cancellationToken);
        if (usuario is null)
        {
            return ResultadoPreferencia.UsuarioNoEncontrado;
        }

        usuario.CorreoNotificacionesActivo = correoActivo;
        await _context.SaveChangesAsync(cancellationToken);
        return ResultadoPreferencia.Guardada;
    }

    private static NotificacionDto ADto(Notificacion n)
        => new(n.Id, n.Tipo, n.Titulo, n.Mensaje, n.Leida, n.FechaCreacion, n.FechaLectura);
}
