using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Guardar a la vez en la despensa daba un error 500: dos peticiones creaban el mismo registro y la base
/// rechazaba la segunda. La base en memoria no aplica índices: se simula el rechazo y se comprueba cómo lo
/// traduce el servicio.
/// </summary>
public class DespensaSimultaneaTests
{
    /// <summary>Justo antes de guardar, otra petición deja sus filas (si se indica) y la base rechaza la nuestra.</summary>
    private sealed class LaBaseRechazaElGuardado(Func<Task>? otraPeticion) : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (otraPeticion is not null) await otraPeticion();
            throw new DbUpdateException("La base rechazó el guardado.");
        }
    }

    private static AppDbContext NuevoContexto(string nombreBase, params IInterceptor[] interceptores)
        => new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(nombreBase).AddInterceptors(interceptores).Options);

    private static RecetaService NuevoServicio(AppDbContext contexto)
        => new(contexto, new PermisoService(contexto, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System)), TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System));

    private static async Task<Guid> CrearIngredienteAsync(string nombreBase, string nombre)
    {
        await using var contexto = NuevoContexto(nombreBase);
        return (await NuevoServicio(contexto).CrearIngredienteAsync(nombre, "g")).Valor!.Id;
    }

    private static async Task GuardarAsync(string nombreBase, Guid usuario, Guid ingrediente)
    {
        await using var contexto = NuevoContexto(nombreBase);
        await NuevoServicio(contexto).GuardarEnDespensaAsync(usuario, ingrediente, 1, "g");
    }

    [Fact]
    public async Task GuardarEnDespensa_CuandoOtraPeticionAgregaElMismoIngredienteAntes_RespondeGuardadoSimultaneo()
    {
        // Preparar
        var nombreBase = Guid.NewGuid().ToString();
        var usuario = Guid.NewGuid();
        var harina = await CrearIngredienteAsync(nombreBase, "Harina");
        var sal = await CrearIngredienteAsync(nombreBase, "Sal");
        await GuardarAsync(nombreBase, usuario, sal);
        await using var contexto = NuevoContexto(nombreBase,
            new LaBaseRechazaElGuardado(() => GuardarAsync(nombreBase, usuario, harina)));

        // Actuar
        var resultado = await NuevoServicio(contexto).GuardarEnDespensaAsync(usuario, harina, 2, "g");

        // Verificar
        Assert.Equal(ResultadoReceta.GuardadoSimultaneo, resultado.Codigo);
    }

    [Fact]
    public async Task GuardarEnDespensa_CuandoOtraPeticionCreaLaDespensaAntes_RespondeGuardadoSimultaneo()
    {
        // Preparar
        var nombreBase = Guid.NewGuid().ToString();
        var usuario = Guid.NewGuid();
        var harina = await CrearIngredienteAsync(nombreBase, "Harina");
        var sal = await CrearIngredienteAsync(nombreBase, "Sal");
        await using var contexto = NuevoContexto(nombreBase,
            new LaBaseRechazaElGuardado(() => GuardarAsync(nombreBase, usuario, sal)));

        // Actuar
        var resultado = await NuevoServicio(contexto).GuardarEnDespensaAsync(usuario, harina, 2, "g");

        // Verificar
        Assert.Equal(ResultadoReceta.GuardadoSimultaneo, resultado.Codigo);
    }

    [Fact]
    public async Task GuardarEnDespensa_CuandoLaBaseFallaSinOtraPeticion_NoOcultaElError()
    {
        // Preparar
        var nombreBase = Guid.NewGuid().ToString();
        var harina = await CrearIngredienteAsync(nombreBase, "Harina");
        await using var contexto = NuevoContexto(nombreBase, new LaBaseRechazaElGuardado(null));

        // Actuar
        var accion = () => NuevoServicio(contexto).GuardarEnDespensaAsync(Guid.NewGuid(), harina, 2, "g");

        // Verificar
        await Assert.ThrowsAsync<DbUpdateException>(accion);
    }
}
