using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Hallazgo H5: las fechas leídas de la base perdían la marca UTC y la API las devolvía sin "Z", distinto de las
/// recién creadas (RD-11).
/// </summary>
public class Hallazgo5FechasUtcTests
{
    // H5
    [Fact]
    public async Task ListarNotificaciones_FechaLeidaDeLaBase_VieneMarcadaComoUtc()
    {
        // Preparar: SQL Server devuelve las fechas sin zona (Kind Unspecified); así se guarda aquí
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var usuarioId = Guid.NewGuid();
        var guardada = new DateTime(2026, 11, 27, 13, 0, 0, DateTimeKind.Unspecified);
        using (var siembra = new AppDbContext(opciones))
        {
            siembra.Notificaciones.Add(new Notificacion { Id = Guid.NewGuid(), UsuarioId = usuarioId, FechaCreacion = guardada });
            siembra.SaveChanges();
        }

        var servicio = new NotificacionService(new AppDbContext(opciones), TimeProvider.System);

        // Actuar
        var fecha = (await servicio.ListarAsync(usuarioId, soloNoLeidas: false)).Single().FechaCreacion;

        // Verificar: la misma hora, ahora marcada como UTC
        Assert.Equal((DateTimeKind.Utc, guardada.Ticks), (fecha.Kind, fecha.Ticks));
    }
}
