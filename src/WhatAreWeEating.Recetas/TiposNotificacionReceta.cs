namespace WhatAreWeEating.Recetas;

/// <summary>Tipos de notificación que emite el módulo de recetas (RF-NOT-03). El Core solo recibe el texto.</summary>
public static class TiposNotificacionReceta
{
    public const string EnRevision = "RecetaEnRevision";
    public const string Publicada = "RecetaPublicada";
    public const string Rechazada = "RecetaRechazada";
}
