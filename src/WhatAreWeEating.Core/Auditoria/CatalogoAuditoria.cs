namespace WhatAreWeEating.Core.Auditoria;

/// <summary>Entidades auditadas. <see cref="Todas"/> es la lista cerrada que admite el filtro por entidad.</summary>
public static class EntidadesAuditadas
{
    public const string SolicitudPermiso = "SolicitudPermiso";
    public const string Documento = "Documento";
    public const string Usuario = "Usuario";
    public const string Receta = "Receta";

    public static readonly IReadOnlyList<string> Todas = [SolicitudPermiso, Documento, Usuario, Receta];
}

/// <summary>Acciones que quedan registradas en el historial (RF-AUD-02 a 05).</summary>
public static class AccionesAuditoria
{
    public const string AprobarSolicitud = "AprobarSolicitud";
    public const string RechazarSolicitud = "RechazarSolicitud";
    public const string SubirDocumento = "SubirDocumento";
    public const string EliminarDocumento = "EliminarDocumento";
    public const string CambiarRol = "CambiarRol";
    public const string DesactivarUsuario = "DesactivarUsuario";
    public const string ReactivarUsuario = "ReactivarUsuario";
    public const string RestablecerPassword = "RestablecerPassword";
    public const string ForzarRestablecimientoPassword = "ForzarRestablecimientoPassword";
    public const string PublicarReceta = "PublicarReceta";
    public const string RechazarReceta = "RechazarReceta";
    public const string ArchivarReceta = "ArchivarReceta";
}
