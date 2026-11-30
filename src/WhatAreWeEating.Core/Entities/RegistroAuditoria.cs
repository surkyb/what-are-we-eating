namespace WhatAreWeEating.Core.Entities;

/// <summary>
/// Registro del historial de auditoría: quién cambió qué y cuándo (RF-AUD-01). Sus propiedades no tienen
/// modificación pública y solo se crea completo con <see cref="Crear"/> (RF-AUD-06). Identifica la entidad afectada
/// con datos genéricos, así que el Core no depende de ningún módulo de negocio (RD-03).
/// </summary>
public class RegistroAuditoria
{
    /// <summary>Largos máximos; las columnas se declaran con estos mismos valores.</summary>
    public const int LongitudMaximaAccion = 50;
    public const int LongitudMaximaEntidad = 50;

    // Para Entity Framework
    private RegistroAuditoria()
    {
    }

    public Guid Id { get; private set; }
    public Guid UsuarioActorId { get; private set; }
    public string Accion { get; private set; } = string.Empty;
    public string Entidad { get; private set; } = string.Empty;
    public Guid EntidadId { get; private set; }
    public DateTime Fecha { get; private set; }

    /// <summary>JSON con los campos seleccionados antes del cambio.</summary>
    public string ValorAnterior { get; private set; } = string.Empty;

    /// <summary>JSON con los campos seleccionados después del cambio.</summary>
    public string ValorNuevo { get; private set; } = string.Empty;

    /// <summary>Un registro al que le falte un dato no se puede crear: la operación que lo origina falla con él.</summary>
    public static RegistroAuditoria Crear(
        Guid usuarioActorId, string accion, string entidad, Guid entidadId,
        DateTime fecha, string valorAnterior, string valorNuevo)
    {
        Exigir(usuarioActorId != Guid.Empty, nameof(usuarioActorId));
        Exigir(EsTextoValido(accion, LongitudMaximaAccion), nameof(accion));
        Exigir(EsTextoValido(entidad, LongitudMaximaEntidad), nameof(entidad));
        Exigir(entidadId != Guid.Empty, nameof(entidadId));
        Exigir(fecha != default, nameof(fecha));
        Exigir(!string.IsNullOrWhiteSpace(valorAnterior), nameof(valorAnterior));
        Exigir(!string.IsNullOrWhiteSpace(valorNuevo), nameof(valorNuevo));

        return new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioActorId = usuarioActorId,
            Accion = accion,
            Entidad = entidad,
            EntidadId = entidadId,
            Fecha = fecha,
            ValorAnterior = valorAnterior,
            ValorNuevo = valorNuevo
        };
    }

    private static bool EsTextoValido(string? texto, int largoMaximo)
        => !string.IsNullOrWhiteSpace(texto) && texto.Length <= largoMaximo;

    private static void Exigir(bool condicion, string dato)
    {
        if (!condicion)
        {
            throw new ArgumentException($"El registro de auditoría requiere un valor válido en '{dato}'.", dato);
        }
    }
}
