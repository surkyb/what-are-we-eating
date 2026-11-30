using WhatAreWeEating.Core.Enums;

namespace WhatAreWeEating.Core.Entities;

public class Usuario
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool Activo { get; set; } = false;
    public RolUsuario Rol { get; set; } = RolUsuario.Estandar;
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime? FechaActivacion { get; set; }
    public int IntentosFallidos { get; set; } = 0;
    public DateTime? BloqueadoHasta { get; set; }

    /// <summary>RF-NOT-07: canal de correo de las notificaciones. Activo por defecto; el interno no se puede apagar.</summary>
    public bool CorreoNotificacionesActivo { get; set; } = true;

    /// <summary>
    /// Token de concurrencia de los cambios de rol, activación, desactivación, reactivación y restablecimiento
    /// forzado: cada uno le pone un valor nuevo, así que no se guardan dos a partir de la misma lectura.
    /// </summary>
    public Guid VersionAdministracion { get; set; }
}
