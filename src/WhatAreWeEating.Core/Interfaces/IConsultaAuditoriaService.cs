using WhatAreWeEating.Core.Enums;

namespace WhatAreWeEating.Core.Interfaces;

/// <summary>
/// Filtros de la consulta (RF-AUD-07), todos opcionales y combinables. <paramref name="UsuarioId"/> es quien actuó.
/// Las fechas son días UTC y <paramref name="Hasta"/> incluye el día completo.
/// </summary>
public sealed record FiltroAuditoria(
    Guid? UsuarioId = null, string? Entidad = null, Guid? EntidadId = null, DateOnly? Desde = null, DateOnly? Hasta = null);

public sealed record RegistroAuditoriaDto(
    Guid Id, Guid UsuarioActorId, string Accion, string Entidad, Guid EntidadId, DateTime Fecha,
    string ValorAnterior, string ValorNuevo);

public sealed record ResultadoConsultaAuditoria(bool AccesoPermitido, IReadOnlyList<RegistroAuditoriaDto> Registros);

/// <summary>Consulta del historial, solo de lectura y reservada al Administrador.</summary>
public interface IConsultaAuditoriaService
{
    /// <summary>La autorización se decide también aquí, no solo en el endpoint (RD-06). Del más reciente al más antiguo.</summary>
    Task<ResultadoConsultaAuditoria> ConsultarAsync(RolUsuario rol, FiltroAuditoria filtro, CancellationToken cancellationToken = default);
}
