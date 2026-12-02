namespace WhatAreWeEating.Recetas;

/// <summary>Resultado tipado de las operaciones del negocio; las rechazadas no modifican nada.</summary>
public enum ResultadoReceta
{
    Ok,
    NoEncontrada,
    TransicionNoPermitida,
    RolNoPermitido,
    NoEsAutor,
    DatosIncompletos,
    MotivoRequerido,
    DatosInvalidos,
    PermisoRequerido,
    MotivoDemasiadoLargo,
    GuardadoSimultaneo,

    /// <summary>La receta ya pasó por una decisión del Administrador (tiene motivo de rechazo): no se borra.</summary>
    ConDecisionRegistrada,

    /// <summary>La categoría o el ingrediente que se quiere borrar lo usan recetas o despensas: no se borra.</summary>
    EnUso
}
