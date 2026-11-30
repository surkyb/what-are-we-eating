using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Core.Permisos;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Hallazgo H6: dos peticiones simultáneas dejaban dos solicitudes pendientes iguales, notificaban dos veces a los
/// Administradores y aprobar la segunda daba un error 500 (RF-NOT-01, RD-07). La base en memoria no aplica índices:
/// se comprueba que el modelo lo declare y que el servicio traduzca el rechazo de la base.
/// </summary>
public class Hallazgo6SolicitudDuplicadaTests
{
    // H6
    [Fact]
    public void Modelo_SolicitudesPermiso_ImpideDosPendientesDelMismoPermisoYUsuario()
    {
        // Preparar
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var contexto = new AppDbContext(opciones);

        // Actuar
        var indice = contexto.GetService<Microsoft.EntityFrameworkCore.Metadata.IDesignTimeModel>().Model
            .FindEntityType(typeof(SolicitudPermiso))!.GetIndexes()
            .SingleOrDefault(i => i.IsUnique
                && i.Properties.Select(p => p.Name).SequenceEqual([nameof(SolicitudPermiso.SolicitanteId), nameof(SolicitudPermiso.Permiso)]));

        // Verificar
        Assert.Equal("[Estado] = 'Pendiente'", indice?.GetFilter());
    }

    /// <summary>Justo antes del primer guardado, otra petición inserta la misma solicitud y la base rechaza la nuestra.</summary>
    private sealed class OtraPeticionGanaLaCarrera(DbContextOptions<AppDbContext> opciones, Guid solicitante) : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            using var otra = new AppDbContext(opciones);
            otra.SolicitudesPermiso.Add(SolicitudPermiso.Crear(solicitante, CatalogoPermisos.ConsultarDirectorio, DateTime.UtcNow));
            otra.SaveChanges();
            throw new DbUpdateException("Violación del índice único.");
        }
    }

    // H6
    [Fact]
    public async Task CrearSolicitud_CuandoOtraIgualSeGuardaAntes_RespondeDuplicada()
    {
        // Preparar
        var nombreBase = Guid.NewGuid().ToString();
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(nombreBase).Options;
        var solicitante = Guid.NewGuid();
        var conCarrera = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(nombreBase)
            .AddInterceptors(new OtraPeticionGanaLaCarrera(opciones, solicitante)).Options;
        var contexto = new AppDbContext(conCarrera);
        var servicio = new PermisoService(contexto, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System));

        // Actuar
        var resultado = await servicio.CrearAsync(solicitante, CatalogoPermisos.ConsultarDirectorio);

        // Verificar
        Assert.Equal(ResultadoPermiso.SolicitudDuplicada, resultado.Resultado);
    }
}
