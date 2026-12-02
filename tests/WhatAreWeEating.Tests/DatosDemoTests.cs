using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using WhatAreWeEating.Core.Services;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas.Entities;
using WhatAreWeEating.Recetas.Enums;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Datos de demostración (Seed__DatosDemo): una instalación nueva puede empezar con categorías, ingredientes y
/// recetas publicadas, sin tocar nunca una base que ya tenga datos.
/// </summary>
public class DatosDemoTests
{
    private static AppDbContext NuevoContexto(string nombreBase, params IInterceptor[] interceptores)
        => new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(nombreBase).AddInterceptors(interceptores).Options);

    private static DatosDemoSeeder NuevoSeeder(AppDbContext contexto) => new(contexto, new PasswordHasher(), TimeProvider.System);

    private static async Task<AppDbContext> BaseConDemoAsync()
    {
        var contexto = NuevoContexto(Guid.NewGuid().ToString());
        await NuevoSeeder(contexto).SembrarAsync(activado: true);
        return contexto;
    }

    [Fact]
    public async Task Sembrar_EnUnaBaseSinCatalogo_DejaRecetasPublicadasConIngredientes()
    {
        // Preparar
        var contexto = NuevoContexto(Guid.NewGuid().ToString());

        // Actuar
        await NuevoSeeder(contexto).SembrarAsync(activado: true);

        // Verificar
        var recetas = await contexto.Recetas.Include(r => r.RecetaIngredientes).ToListAsync();
        Assert.True(recetas.Count >= 6
            && recetas.All(r => r.Estado == EstadoReceta.Publicada && r.RecetaIngredientes.Count > 0));
    }

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }

    [Fact]
    public async Task Sembrar_FijaLaFechaDeCreacionDeRecetasYAutorConElRelojDelSistema()
    {
        // Preparar
        var instante = new DateTimeOffset(2026, 12, 1, 15, 30, 0, TimeSpan.Zero);
        var contexto = NuevoContexto(Guid.NewGuid().ToString());
        var seeder = new DatosDemoSeeder(contexto, new PasswordHasher(), new RelojFijo(instante));

        // Actuar
        await seeder.SembrarAsync(activado: true);

        // Verificar
        var fechas = await contexto.Recetas.Select(r => r.FechaCreacion).Distinct().ToListAsync();
        var autor = await contexto.Usuarios.SingleAsync();
        Assert.Equal([instante.UtcDateTime], fechas);
        Assert.Equal(instante.UtcDateTime, autor.FechaCreacion);
    }

    [Fact]
    public async Task Sembrar_SinActivarlo_NoAgregaNada()
    {
        // Preparar
        var contexto = NuevoContexto(Guid.NewGuid().ToString());

        // Actuar
        await NuevoSeeder(contexto).SembrarAsync(activado: false);

        // Verificar
        Assert.Equal((0, 0, 0, 0), (await contexto.Categorias.CountAsync(), await contexto.Ingredientes.CountAsync(),
            await contexto.Recetas.CountAsync(), await contexto.Usuarios.CountAsync()));
    }

    [Theory]
    [InlineData("categoria")]
    [InlineData("ingrediente")]
    public async Task Sembrar_ConDatosPropiosEnElCatalogo_NoAgregaRecetas(string existente)
    {
        // Preparar
        var contexto = NuevoContexto(Guid.NewGuid().ToString());
        if (existente == "categoria") contexto.Categorias.Add(new Categoria { Id = Guid.NewGuid(), Nombre = "Propia" });
        else contexto.Ingredientes.Add(new Ingrediente { Id = Guid.NewGuid(), Nombre = "Propio" });
        await contexto.SaveChangesAsync();

        // Actuar
        await NuevoSeeder(contexto).SembrarAsync(activado: true);

        // Verificar
        Assert.Equal(0, await contexto.Recetas.CountAsync());
    }

    [Fact]
    public async Task Sembrar_DosVeces_NoDuplicaLasRecetas()
    {
        // Preparar
        var contexto = await BaseConDemoAsync();
        var antes = await contexto.Recetas.CountAsync();

        // Actuar
        await NuevoSeeder(contexto).SembrarAsync(activado: true);

        // Verificar
        Assert.Equal(antes, await contexto.Recetas.CountAsync());
    }

    /// <summary>Justo antes de guardar, otra instancia deja sus filas (si se indica) y la base rechaza las nuestras.</summary>
    private sealed class LaBaseRechazaElGuardado(Func<Task>? otraInstancia) : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (otraInstancia is not null) await otraInstancia();
            throw new DbUpdateException("La base rechazó el guardado.");
        }
    }

    [Fact]
    public async Task Sembrar_CuandoOtraInstanciaLosCargaAntes_TerminaSinError()
    {
        // Preparar
        var nombreBase = Guid.NewGuid().ToString();
        await using var contexto = NuevoContexto(nombreBase, new LaBaseRechazaElGuardado(async () =>
        {
            await using var otra = NuevoContexto(nombreBase);
            await NuevoSeeder(otra).SembrarAsync(activado: true);
        }));

        // Actuar
        var mensaje = await NuevoSeeder(contexto).SembrarAsync(activado: true);

        // Verificar
        Assert.Equal(DatosDemoSeeder.MensajeCargadosPorOtra, mensaje);
    }

    [Fact]
    public async Task Sembrar_CuandoLaBaseFallaSinOtraInstancia_NoOcultaElError()
    {
        // Preparar
        await using var contexto = NuevoContexto(Guid.NewGuid().ToString(), new LaBaseRechazaElGuardado(null));

        // Actuar
        var accion = () => NuevoSeeder(contexto).SembrarAsync(activado: true);

        // Verificar
        await Assert.ThrowsAsync<DbUpdateException>(accion);
    }

    [Theory]
    [InlineData(32)]
    [InlineData(10)]
    public async Task Sembrar_DejaPlatosParaElClima(int temperatura)
    {
        // Preparar
        var contexto = await BaseConDemoAsync();
        var (palabras, _) = SugerenciaRecetasService.Clasificar(temperatura);

        // Actuar
        var recetas = await contexto.Recetas.Include(r => r.Categoria).ToListAsync();

        // Verificar
        Assert.Contains(recetas, r => palabras!.Any(p =>
            r.Nombre.Contains(p, StringComparison.OrdinalIgnoreCase)
            || r.Categoria.Nombre.Contains(p, StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public async Task Sembrar_ElAutorDeDemostracionNoPuedeIniciarSesion()
    {
        // Preparar
        var contexto = await BaseConDemoAsync();

        // Actuar
        var autor = await contexto.Usuarios.SingleAsync();

        // Verificar
        Assert.False(autor.Activo);
    }

    /// <summary>La base en memoria no impone largos: se comparan los textos con los que declara el modelo.</summary>
    [Fact]
    public async Task Sembrar_TodosLosTextosCabenEnSusColumnas()
    {
        // Preparar
        var contexto = await BaseConDemoAsync();
        var modelo = contexto.GetService<IDesignTimeModel>().Model;

        // Actuar
        var excedidos = contexto.ChangeTracker.Entries()
            .SelectMany(entrada => modelo.FindEntityType(entrada.Metadata.ClrType)!.GetProperties()
                .Where(p => p.ClrType == typeof(string) && p.GetMaxLength() is int maximo
                    && ((string?)entrada.Property(p.Name).CurrentValue)?.Length > maximo)
                .Select(p => $"{entrada.Metadata.ClrType.Name}.{p.Name}"))
            .ToList();

        // Verificar
        Assert.Empty(excedidos);
    }
}
