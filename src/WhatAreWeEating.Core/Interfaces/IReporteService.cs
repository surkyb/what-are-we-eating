using WhatAreWeEating.Core.Enums;

namespace WhatAreWeEating.Core.Interfaces;

public sealed record FilaSolicitudesPermiso(int Anio, int Mes, string Estado, int Cantidad);

public sealed record ReporteSolicitudesPermiso(
    DateOnly? Desde, DateOnly? Hasta, int Total, IReadOnlyList<FilaSolicitudesPermiso> Filas);

public interface IReporteService
{
    /// <summary>
    /// RF-REP-01/03/04/05: solicitudes de permiso agrupadas por período (mes) y estado. La agregación se hace en la
    /// consulta. Un Estándar solo cuenta las suyas; el Administrador, las de todos. <paramref name="hasta"/> es inclusiva.
    /// </summary>
    Task<ReporteSolicitudesPermiso> SolicitudesPermisoAsync(
        Guid usuarioId, RolUsuario rol, DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken = default);
}
