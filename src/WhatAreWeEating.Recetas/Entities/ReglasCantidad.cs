namespace WhatAreWeEating.Recetas.Entities;

/// <summary>
/// Límites de las cantidades de recetas y despensa. Corresponden a las columnas decimal(10,2): un valor mayor
/// no cabe y uno con más decimales se redondearía al guardarlo (0.001 quedaría en 0).
/// </summary>
public static class ReglasCantidad
{
    public const int Decimales = 2;
    public const decimal Maxima = 99_999_999.99m;
    public const string MensajeFueraDeRango = "La cantidad admite como máximo 99999999.99 y dos decimales.";

    public static bool SePuedeGuardar(decimal cantidad)
        => cantidad <= Maxima && decimal.Round(cantidad, Decimales) == cantidad;
}
