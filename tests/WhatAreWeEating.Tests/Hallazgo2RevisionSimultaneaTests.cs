using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas;
using WhatAreWeEating.Recetas.Entities;
using WhatAreWeEating.Recetas.Enums;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Hallazgo H2: publicar y rechazar la misma receta a la vez se aceptaban las dos y el autor recibía
/// notificaciones contradictorias (RF-NOT-03).
/// </summary>
public class Hallazgo2RevisionSimultaneaTests
{
    private static RecetaService Servicio(AppDbContext contexto)
        => new(contexto, new PermisoService(contexto, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System)), TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System), new NotificacionService(contexto, TimeProvider.System));

    // H2
    [Fact]
    public async Task Revisar_ConUnaLecturaDesactualizada_LaSegundaDecisionSeRechaza()
    {
        // Preparar: dos peticiones leyeron la receta mientras seguía EnRevision
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var autor = new Usuario { Id = Guid.NewGuid(), Nombre = "Ana", Correo = "ana@example.com", PasswordHash = "x", Activo = true };
        var recetaId = Guid.NewGuid();
        using (var siembra = new AppDbContext(opciones))
        {
            var categoria = new Categoria { Id = Guid.NewGuid(), Nombre = "Sopas" };
            siembra.AddRange(autor, categoria, new Receta
            {
                Id = recetaId, Nombre = "Sopa", Instrucciones = "Hervir", AutorId = autor.Id,
                CategoriaId = categoria.Id, Estado = EstadoReceta.EnRevision
            });
            siembra.SaveChanges();
        }

        using var publica = new AppDbContext(opciones);
        using var rechaza = new AppDbContext(opciones);
        await rechaza.Recetas.SingleAsync(r => r.Id == recetaId);
        var administrador = Guid.NewGuid();
        await Servicio(publica).PublicarAsync(administrador, RolUsuario.Administrador, recetaId);

        // Actuar
        var segunda = await Servicio(rechaza).RechazarAsync(administrador, RolUsuario.Administrador, recetaId, "falta sal");

        // Verificar: se rechaza. Que tampoco quede su notificación depende de la transacción de SQL Server
        // (la base en memoria no las tiene) y se comprueba contra el contenedor, ver la bitácora
        Assert.Equal(ResultadoReceta.TransicionNoPermitida, segunda.Codigo);
    }
}
