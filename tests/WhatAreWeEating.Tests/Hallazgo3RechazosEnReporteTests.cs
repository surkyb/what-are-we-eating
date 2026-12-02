using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas.Entities;
using WhatAreWeEating.Recetas.Enums;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Hallazgo H3: al retomar y publicar una receta rechazada, el reporte por categoría olvidaba el rechazo y
/// mostraba 100 % de aprobación (RF-REP-02).
/// </summary>
public class Hallazgo3RechazosEnReporteTests
{
    // H3
    [Fact]
    public async Task RecetasPorCategoria_RecetaRechazadaYLuegoPublicada_SigueContandoElRechazo()
    {
        // Preparar: el historial se construye con las transiciones reales de la receta
        var contexto = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var autor = Guid.NewGuid();
        var admin = Guid.NewGuid();
        var categoria = new Categoria { Id = Guid.NewGuid(), Nombre = "Sopas" };
        var receta = new Receta { Id = Guid.NewGuid(), Nombre = "Sopa", Instrucciones = "Hervir", AutorId = autor, CategoriaId = categoria.Id };
        receta.RecetaIngredientes.Add(new RecetaIngrediente { RecetaId = receta.Id, IngredienteId = Guid.NewGuid(), Cantidad = 1, Unidad = "g" });
        receta.Transicionar(EstadoReceta.EnRevision, autor, RolUsuario.Estandar);
        receta.Transicionar(EstadoReceta.Rechazada, admin, RolUsuario.Administrador, "falta sal");
        receta.Transicionar(EstadoReceta.Borrador, autor, RolUsuario.Estandar);
        receta.Transicionar(EstadoReceta.EnRevision, autor, RolUsuario.Estandar);
        receta.Transicionar(EstadoReceta.Publicada, admin, RolUsuario.Administrador);
        contexto.AddRange(categoria, receta);
        contexto.SaveChanges();
        var servicio = new RecetaService(contexto, new PermisoService(contexto, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System)), TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System));

        // Actuar
        var reporte = await servicio.ReporteAprobacionPorCategoriaAsync(admin, RolUsuario.Administrador, null, null);

        // Verificar: una aprobada que además fue rechazada
        var fila = Assert.Single(reporte.Filas);
        Assert.Equal((1, 1, 0.5m), (fila.Publicadas, fila.Rechazadas, fila.TasaAprobacion!.Value));
    }
}
