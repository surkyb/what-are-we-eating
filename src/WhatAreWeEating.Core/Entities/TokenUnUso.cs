using WhatAreWeEating.Core.Enums;

namespace WhatAreWeEating.Core.Entities;

public class TokenUnUso
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public TipoToken Tipo { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    /// <summary>Cuándo se emitió el código o enlace (RF-CA-10).</summary>
    public DateTime FechaEmision { get; set; }
    public DateTime FechaVencimiento { get; set; }
    public bool Usado { get; set; } = false;

    /// <summary>
    /// Solo en códigos de recuperación. Sin valor en los códigos anteriores a la auditoría: su origen es
    /// desconocido y no se infiere.
    /// </summary>
    public OrigenRestablecimiento? Origen { get; set; }

    /// <summary>Administrador que forzó el restablecimiento.</summary>
    public Guid? IniciadoPorAdministradorId { get; set; }
}
