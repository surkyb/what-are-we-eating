using WhatAreWeEating.Core.Enums;

namespace WhatAreWeEating.Core.Interfaces;

/// <summary>RF-NOT-11: lo que un Administrador ve de cada correo de la cola (nunca el cuerpo, que puede llevar tokens).</summary>
public sealed record CorreoColaDto(
    Guid Id, string Destinatario, string Asunto, EstadoCorreo Estado, int Intentos,
    DateTime FechaCreacion, DateTime? FechaUltimoIntento, DateTime? FechaEnvio, string? UltimoError);

public interface ICorreoAdminService
{
    Task<IReadOnlyList<CorreoColaDto>> ListarAsync(EstadoCorreo? estado, CancellationToken cancellationToken = default);
}
