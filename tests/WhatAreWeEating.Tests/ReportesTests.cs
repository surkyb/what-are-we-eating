using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas.Entities;
using WhatAreWeEating.Recetas.Enums;

namespace WhatAreWeEating.Tests;

/// <summary>Reportes con agregación (RF-REP-01 a 05) sobre una base en memoria.</summary>
public class ReportesTests
{
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Beto = Guid.NewGuid();
    private static readonly Guid Admin = Guid.NewGuid();

    private static AppDbContext NuevoContexto()
        => new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static SolicitudPermiso Solicitud(Guid solicitante, EstadoSolicitudPermiso estado, DateTime fecha) => new()
    {
        Id = Guid.NewGuid(), SolicitanteId = solicitante, Permiso = "directorio.consultar", Estado = estado, FechaCreacion = fecha
    };

    private static AppDbContext ContextoConSolicitudes()
    {
        var c = NuevoContexto();
        c.SolicitudesPermiso.AddRange(
            Solicitud(Ana, EstadoSolicitudPermiso.Aplicada, new DateTime(2026, 10, 5)),
            Solicitud(Ana, EstadoSolicitudPermiso.Aplicada, new DateTime(2026, 10, 20)),
            Solicitud(Ana, EstadoSolicitudPermiso.Rechazada, new DateTime(2026, 11, 2)),
            Solicitud(Beto, EstadoSolicitudPermiso.Aplicada, new DateTime(2026, 10, 9)),
            Solicitud(Beto, EstadoSolicitudPermiso.Pendiente, new DateTime(2026, 11, 3)),
            Solicitud(Beto, EstadoSolicitudPermiso.Pendiente, new DateTime(2026, 11, 4)));
        c.SaveChanges();
        return c;
    }

    // RF-REP-01, RF-REP-03
    [Fact]
    public async Task SolicitudesPermiso_Administrador_DevuelveValoresAgrupadosConMenosFilasQueRegistros()
    {
        // Preparar
        var servicio = new ReporteService(ContextoConSolicitudes());

        // Actuar
        var reporte = await servicio.SolicitudesPermisoAsync(Admin, RolUsuario.Administrador, null, null);

        // Verificar
        Assert.Equal(6, reporte.Total);
        Assert.Equal(3, reporte.Filas.Count);
        Assert.Equal(3, reporte.Filas.Single(f => f.Mes == 10 && f.Estado == "Aplicada").Cantidad);
        Assert.Equal(2, reporte.Filas.Single(f => f.Mes == 11 && f.Estado == "Pendiente").Cantidad);
    }

    // RF-REP-04
    [Fact]
    public async Task SolicitudesPermiso_Estandar_SoloCuentaLasPropias()
    {
        // Preparar
        var servicio = new ReporteService(ContextoConSolicitudes());

        // Actuar
        var reporte = await servicio.SolicitudesPermisoAsync(Ana, RolUsuario.Estandar, null, null);

        // Verificar
        Assert.Equal(3, reporte.Total);
        Assert.DoesNotContain(reporte.Filas, f => f.Estado == "Pendiente");
    }

    // RF-REP-05
    [Fact]
    public async Task SolicitudesPermiso_DosRangosDistintos_DanResultadosDistintos()
    {
        // Preparar
        var servicio = new ReporteService(ContextoConSolicitudes());

        // Actuar
        var octubre = await servicio.SolicitudesPermisoAsync(Admin, RolUsuario.Administrador, new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31));
        var noviembre = await servicio.SolicitudesPermisoAsync(Admin, RolUsuario.Administrador, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));

        // Verificar
        Assert.Equal(3, octubre.Total);
        Assert.Equal(3, noviembre.Total);
        Assert.NotEqual(octubre.Filas, noviembre.Filas);
        Assert.All(octubre.Filas, f => Assert.Equal(10, f.Mes));
    }

    // RF-REP-05: la fecha "hasta" es inclusiva
    [Fact]
    public async Task SolicitudesPermiso_HastaEsInclusiva()
    {
        // Preparar
        var servicio = new ReporteService(ContextoConSolicitudes());

        // Actuar
        var reporte = await servicio.SolicitudesPermisoAsync(Admin, RolUsuario.Administrador, new DateOnly(2026, 10, 20), new DateOnly(2026, 10, 20));

        // Verificar
        Assert.Equal(1, reporte.Total);
    }

    // RF-REP-05, RD-07: la última fecha posible es válida y no provoca un error
    [Fact]
    public async Task SolicitudesPermiso_HastaLaUltimaFechaPosible_CuentaTodo()
    {
        // Preparar
        var servicio = new ReporteService(ContextoConSolicitudes());

        // Actuar
        var reporte = await servicio.SolicitudesPermisoAsync(Admin, RolUsuario.Administrador, null, DateOnly.MaxValue);

        // Verificar
        Assert.Equal(6, reporte.Total);
    }

    // RF-REP-05, RD-07
    [Fact]
    public async Task RecetasPorCategoria_HastaLaUltimaFechaPosible_CuentaTodo()
    {
        // Preparar
        var (servicio, _, _) = ContextoConRecetas();

        // Actuar
        var reporte = await servicio.ReporteAprobacionPorCategoriaAsync(Admin, RolUsuario.Administrador, null, DateOnly.MaxValue);

        // Verificar
        Assert.Equal(6, reporte.Total);
    }

    private static (RecetaService Servicio, Guid CategoriaSopas, Guid CategoriaPostres) ContextoConRecetas()
    {
        var c = NuevoContexto();
        var sopas = new Categoria { Id = Guid.NewGuid(), Nombre = "Sopas" };
        var postres = new Categoria { Id = Guid.NewGuid(), Nombre = "Postres" };
        c.Categorias.AddRange(sopas, postres);

        Receta R(Guid autor, Categoria cat, EstadoReceta estado, DateTime fecha) => new()
        {
            Id = Guid.NewGuid(), Nombre = "r", Instrucciones = "i", AutorId = autor, CategoriaId = cat.Id,
            Estado = estado, FechaCreacion = fecha
        };

        c.Recetas.AddRange(
            R(Ana, sopas, EstadoReceta.Publicada, new DateTime(2026, 10, 5)),
            R(Ana, sopas, EstadoReceta.Publicada, new DateTime(2026, 10, 6)),
            R(Ana, sopas, EstadoReceta.Rechazada, new DateTime(2026, 10, 7)),
            R(Beto, sopas, EstadoReceta.Borrador, new DateTime(2026, 11, 7)),
            R(Beto, postres, EstadoReceta.Rechazada, new DateTime(2026, 11, 8)),
            R(Beto, postres, EstadoReceta.EnRevision, new DateTime(2026, 11, 9)));
        c.SaveChanges();

        return (new RecetaService(c, new PermisoService(c, TimeProvider.System, new AuditoriaService(c, TimeProvider.System)), TimeProvider.System, new AuditoriaService(c, TimeProvider.System)), sopas.Id, postres.Id);
    }

    // RF-REP-02, RF-REP-03
    [Fact]
    public async Task RecetasPorCategoria_Administrador_UnaFilaPorCategoriaConTasaDeAprobacion()
    {
        // Preparar
        var (servicio, sopas, postres) = ContextoConRecetas();

        // Actuar
        var reporte = await servicio.ReporteAprobacionPorCategoriaAsync(Admin, RolUsuario.Administrador, null, null);

        // Verificar
        Assert.Equal(6, reporte.Total);
        Assert.Equal(2, reporte.Filas.Count);
        var filaSopas = reporte.Filas.Single(f => f.CategoriaId == sopas);
        Assert.Equal(4, filaSopas.Total);
        Assert.Equal(2, filaSopas.Publicadas);
        Assert.Equal(1, filaSopas.Rechazadas);
        Assert.Equal(0.6667m, filaSopas.TasaAprobacion);
        Assert.Equal(0m, reporte.Filas.Single(f => f.CategoriaId == postres).TasaAprobacion);
    }

    // RF-REP-02: archivar una receta aprobada no le quita la aprobación
    [Fact]
    public async Task RecetasPorCategoria_RecetaArchivada_SigueContandoComoAprobada()
    {
        // Preparar
        var contexto = NuevoContexto();
        var sopas = new Categoria { Id = Guid.NewGuid(), Nombre = "Sopas" };
        contexto.Categorias.Add(sopas);
        foreach (var estado in new[] { EstadoReceta.Archivada, EstadoReceta.Rechazada })
        {
            contexto.Recetas.Add(new Receta
            {
                Id = Guid.NewGuid(), Nombre = "r", Instrucciones = "i", AutorId = Ana, CategoriaId = sopas.Id, Estado = estado
            });
        }

        contexto.SaveChanges();
        var servicio = new RecetaService(contexto, new PermisoService(contexto, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System)), TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System));

        // Actuar
        var reporte = await servicio.ReporteAprobacionPorCategoriaAsync(Admin, RolUsuario.Administrador, null, null);

        // Verificar
        var fila = Assert.Single(reporte.Filas);
        Assert.Equal((1, 1, 0.5m), (fila.Publicadas, fila.Rechazadas, fila.TasaAprobacion!.Value));
    }

    // RF-REP-04
    [Fact]
    public async Task RecetasPorCategoria_Estandar_SoloCuentaSusRecetas()
    {
        // Preparar
        var (servicio, _, _) = ContextoConRecetas();

        // Actuar
        var reporte = await servicio.ReporteAprobacionPorCategoriaAsync(Beto, RolUsuario.Estandar, null, null);

        // Verificar
        Assert.Equal(3, reporte.Total);
        Assert.Equal(0, reporte.Filas.Sum(f => f.Publicadas));
    }

    // RF-REP-05
    [Fact]
    public async Task RecetasPorCategoria_DosRangosDistintos_DanResultadosDistintos()
    {
        // Preparar
        var (servicio, _, _) = ContextoConRecetas();

        // Actuar
        var octubre = await servicio.ReporteAprobacionPorCategoriaAsync(Admin, RolUsuario.Administrador, new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31));
        var noviembre = await servicio.ReporteAprobacionPorCategoriaAsync(Admin, RolUsuario.Administrador, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));

        // Verificar
        Assert.Equal(3, octubre.Total);
        Assert.Single(octubre.Filas);
        Assert.Equal(3, noviembre.Total);
        Assert.Equal(2, noviembre.Filas.Count);
    }
}
