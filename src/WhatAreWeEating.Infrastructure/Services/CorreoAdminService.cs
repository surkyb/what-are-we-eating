using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;

namespace WhatAreWeEating.Infrastructure.Services;

public class CorreoAdminService : ICorreoAdminService
{
    private readonly AppDbContext _context;

    public CorreoAdminService(AppDbContext context) => _context = context;

    public async Task<IReadOnlyList<CorreoColaDto>> ListarAsync(EstadoCorreo? estado, CancellationToken cancellationToken = default)
    {
        var consulta = _context.CorreosEnCola.AsNoTracking();
        if (estado is not null)
        {
            consulta = consulta.Where(c => c.Estado == estado);
        }

        var lista = await consulta.OrderByDescending(c => c.FechaCreacion).ToListAsync(cancellationToken);
        return lista.Select(c => new CorreoColaDto(
            c.Id, c.Destinatario, c.Asunto, c.Estado, c.Intentos,
            c.FechaCreacion, c.FechaUltimoIntento, c.FechaEnvio, c.UltimoError)).ToList();
    }
}
