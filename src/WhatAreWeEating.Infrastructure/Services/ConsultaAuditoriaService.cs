using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;

namespace WhatAreWeEating.Infrastructure.Services;

public class ConsultaAuditoriaService : IConsultaAuditoriaService
{
    private readonly AppDbContext _context;

    public ConsultaAuditoriaService(AppDbContext context) => _context = context;

    public async Task<ResultadoConsultaAuditoria> ConsultarAsync(
        RolUsuario rol, FiltroAuditoria filtro, CancellationToken cancellationToken = default)
    {
        if (rol != RolUsuario.Administrador)
        {
            return new ResultadoConsultaAuditoria(false, []);
        }

        var consulta = _context.RegistrosAuditoria.AsNoTracking();

        if (filtro.UsuarioId is { } usuarioId) consulta = consulta.Where(r => r.UsuarioActorId == usuarioId);
        if (filtro.Entidad is { } entidad) consulta = consulta.Where(r => r.Entidad == entidad);
        if (filtro.EntidadId is { } entidadId) consulta = consulta.Where(r => r.EntidadId == entidadId);

        if (filtro.Desde is { } desde)
        {
            var inicio = InicioDelDia(desde);
            consulta = consulta.Where(r => r.Fecha >= inicio);
        }

        // Hasta es inclusiva: se compara con el inicio del día siguiente. Después del último día posible no hay nada
        if (filtro.Hasta is { } hasta && hasta < DateOnly.MaxValue)
        {
            var fin = InicioDelDia(hasta.AddDays(1));
            consulta = consulta.Where(r => r.Fecha < fin);
        }

        var registros = await consulta
            .OrderByDescending(r => r.Fecha).ThenByDescending(r => r.Id)
            .Select(r => new RegistroAuditoriaDto(
                r.Id, r.UsuarioActorId, r.Accion, r.Entidad, r.EntidadId, r.Fecha, r.ValorAnterior, r.ValorNuevo))
            .ToListAsync(cancellationToken);

        return new ResultadoConsultaAuditoria(true, registros);
    }

    private static DateTime InicioDelDia(DateOnly dia) => dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
}
