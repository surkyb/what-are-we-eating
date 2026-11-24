namespace WhatAreWeEating.Core.Entities;

/// <summary>
/// Notificación dentro del sistema (RF-NOT-06). Cada una pertenece a un solo destinatario; el canal de correo
/// se resuelve aparte, encolando un <see cref="CorreoEnCola"/> cuando el destinatario lo tiene activo.
/// </summary>
public class Notificacion
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public bool Leida { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaLectura { get; set; }
}

/// <summary>Tipos de notificación que emite el sistema.</summary>
public static class TiposNotificacion
{
    public const string SolicitudPermisoCreada = "SolicitudPermisoCreada";
    public const string SolicitudPermisoAprobada = "SolicitudPermisoAprobada";
    public const string SolicitudPermisoRechazada = "SolicitudPermisoRechazada";
    public const string RecetaEnRevision = "RecetaEnRevision";
    public const string RecetaPublicada = "RecetaPublicada";
    public const string RecetaRechazada = "RecetaRechazada";
}
