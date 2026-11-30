namespace WhatAreWeEating.Core.Interfaces;

public sealed record NotificacionDto(
    Guid Id, string Tipo, string Titulo, string Mensaje, bool Leida, DateTime FechaCreacion, DateTime? FechaLectura);

public enum ResultadoNotificacion
{
    Ok,
    NoEncontrada,
    NoEsDelUsuario
}

public sealed record NotificacionResultado(ResultadoNotificacion Resultado, NotificacionDto? Notificacion = null)
{
    public bool Exito => Resultado == ResultadoNotificacion.Ok;
}

public enum ResultadoPreferencia
{
    Guardada,
    UsuarioNoEncontrado,
    /// <summary>La cuenta cambió en cada intento; no se guardó nada.</summary>
    NoGuardada
}

public interface INotificacionService
{
    /// <summary>
    /// RF-NOT-01/02/03/06/07: agrega al contexto la notificación interna y, si el destinatario tiene el correo activo,
    /// el correo en cola. NO guarda: lo persiste el SaveChanges de la operación que origina el evento, así que
    /// ambos ocurren o ninguno (RF-NOT-08: nunca se envía nada aquí).
    /// </summary>
    Task NotificarAsync(Guid usuarioId, string tipo, string titulo, string mensaje, CancellationToken cancellationToken = default);

    /// <summary>Notifica a cada Administrador activo, salvo a <paramref name="excluirUsuarioId"/> (quien origina el evento).</summary>
    Task NotificarAAdministradoresAsync(string tipo, string titulo, string mensaje, Guid? excluirUsuarioId = null, CancellationToken cancellationToken = default);

    /// <summary>RF-NOT-04: solo las propias, de la más reciente a la más antigua.</summary>
    Task<IReadOnlyList<NotificacionDto>> ListarAsync(Guid usuarioId, bool soloNoLeidas, CancellationToken cancellationToken = default);

    /// <summary>RF-NOT-05: marca como leída una notificación propia; la de otro usuario se rechaza.</summary>
    Task<NotificacionResultado> MarcarLeidaAsync(Guid usuarioId, Guid notificacionId, CancellationToken cancellationToken = default);

    /// <summary>RF-NOT-07.</summary>
    Task<bool> ObtenerCorreoActivoAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    Task<ResultadoPreferencia> ActualizarCorreoActivoAsync(Guid usuarioId, bool correoActivo, CancellationToken cancellationToken = default);
}
