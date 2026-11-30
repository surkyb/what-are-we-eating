using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;

namespace WhatAreWeEating.Infrastructure.Services;

public class ReporteService : IReporteService
{
    private readonly AppDbContext _context;

    public ReporteService(AppDbContext context) => _context = context;

    public async Task<ReporteSolicitudesPermiso> SolicitudesPermisoAsync(
        Guid usuarioId, RolUsuario rol, DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken = default)
    {
        var consulta = _context.SolicitudesPermiso.AsNoTracking().AsQueryable();

        // RF-REP-04: el rol se aplica aquí, en el servicio. Un Estándar nunca agrega datos ajenos
        if (rol != RolUsuario.Administrador)
        {
            consulta = consulta.Where(s => s.SolicitanteId == usuarioId);
        }

        // RF-REP-05: rango inclusivo [desde, hasta]
        if (desde is not null)
        {
            var inicio = desde.Value.ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(s => s.FechaCreacion >= inicio);
        }

        if (hasta is not null && hasta < DateOnly.MaxValue)  // el último día posible no tiene "día siguiente": no hay nada que recortar
        {
            var finExclusivo = hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(s => s.FechaCreacion < finExclusivo);
        }

        // RF-REP-01/03: la agrupación la hace el motor de datos; no se trae el listado
        var filas = await consulta
            .GroupBy(s => new { s.FechaCreacion.Year, s.FechaCreacion.Month, s.Estado })
            .Select(g => new { g.Key.Year, g.Key.Month, g.Key.Estado, Cantidad = g.Count() })
            .ToListAsync(cancellationToken);

        var resultado = filas
            .OrderBy(f => f.Year).ThenBy(f => f.Month).ThenBy(f => f.Estado.ToString())
            .Select(f => new FilaSolicitudesPermiso(f.Year, f.Month, f.Estado.ToString(), f.Cantidad))
            .ToList();
        return new ReporteSolicitudesPermiso(desde, hasta, resultado.Sum(f => f.Cantidad), resultado);
    }
}
