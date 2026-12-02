using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas;
using WhatAreWeEating.Recetas.Interfaces;

namespace WhatAreWeEating.Tests;

/// <summary>Quitar un ingrediente de la despensa propia, incluidas las carreras con guardar y con otro quitar.</summary>
public class DespensaQuitarTests
{
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Beto = Guid.NewGuid();

    private sealed class AntesDeGuardar(Func<Task> otraPeticion) : SaveChangesInterceptor
    {
        private bool _hecho;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!_hecho)
            {
                _hecho = true;
                await otraPeticion();
            }

            return result;
        }
    }

    private static AppDbContext Ctx(string nombreBase, params IInterceptor[] interceptores)
        => new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(nombreBase).AddInterceptors(interceptores).Options);

    private static RecetaService Srv(AppDbContext contexto)
        => new(contexto, new PermisoService(contexto, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System)), TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System));

    private static async Task<(Guid Harina, Guid Sal)> SembrarAsync(string b)
    {
        await using var c = Ctx(b);
        return ((await Srv(c).CrearIngredienteAsync("Harina", "g")).Valor!.Id, (await Srv(c).CrearIngredienteAsync("Sal", "g")).Valor!.Id);
    }

    private static async Task GuardarAsync(string b, Guid usuario, Guid ingrediente, decimal cantidad)
    {
        await using var c = Ctx(b);
        await Srv(c).GuardarEnDespensaAsync(usuario, ingrediente, cantidad, "g");
    }

    [Fact]
    public async Task Quitar_UnIngredienteDeSuDespensa_LoEliminaYDevuelveLoQueHabia()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _) = await SembrarAsync(b);
        await GuardarAsync(b, Ana, harina, 800m);

        // Actuar
        Resultado<DespensaItemDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).QuitarDeDespensaAsync(Ana, harina);

        // Verificar
        Assert.Equal(ResultadoReceta.Ok, resultado.Codigo);
        Assert.Equal(800m, resultado.Valor!.CantidadDisponible);
        await using var lectura = Ctx(b);
        Assert.Empty(await Srv(lectura).ListarDespensaAsync(Ana));
    }

    [Fact]
    public async Task Quitar_UnIngredienteAgotado_LoEliminaTambien()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _) = await SembrarAsync(b);
        await GuardarAsync(b, Ana, harina, 0m);

        // Actuar
        Resultado<DespensaItemDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).QuitarDeDespensaAsync(Ana, harina);

        // Verificar
        Assert.Equal(ResultadoReceta.Ok, resultado.Codigo);
    }

    [Fact]
    public async Task Quitar_UnIngrediente_ConservaLosDemasDeLaDespensa()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, sal) = await SembrarAsync(b);
        await GuardarAsync(b, Ana, harina, 800m);
        await GuardarAsync(b, Ana, sal, 50m);

        // Actuar
        await using (var c = Ctx(b)) await Srv(c).QuitarDeDespensaAsync(Ana, harina);

        // Verificar
        await using var lectura = Ctx(b);
        Assert.Equal(sal, Assert.Single(await Srv(lectura).ListarDespensaAsync(Ana)).IngredienteId);
    }

    [Fact]
    public async Task Quitar_ElIngredienteDeOtroUsuario_RespondeNoEncontradaYNoLoToca()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _) = await SembrarAsync(b);
        await GuardarAsync(b, Beto, harina, 800m);

        // Actuar
        Resultado<DespensaItemDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).QuitarDeDespensaAsync(Ana, harina);

        // Verificar
        Assert.Equal(ResultadoReceta.NoEncontrada, resultado.Codigo);
        await using var lectura = Ctx(b);
        Assert.Single(await Srv(lectura).ListarDespensaAsync(Beto));
    }

    [Fact]
    public async Task Quitar_UnIngredienteQueNuncaGuardo_RespondeNoEncontrada()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _) = await SembrarAsync(b);

        // Actuar
        Resultado<DespensaItemDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).QuitarDeDespensaAsync(Ana, harina);

        // Verificar
        Assert.Equal(ResultadoReceta.NoEncontrada, resultado.Codigo);
    }

    [Fact]
    public async Task Quitar_DosVecesElMismoIngrediente_LaSegundaRespondeNoEncontrada()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _) = await SembrarAsync(b);
        await GuardarAsync(b, Ana, harina, 800m);
        await using (var c = Ctx(b)) await Srv(c).QuitarDeDespensaAsync(Ana, harina);

        // Actuar
        Resultado<DespensaItemDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).QuitarDeDespensaAsync(Ana, harina);

        // Verificar
        Assert.Equal(ResultadoReceta.NoEncontrada, resultado.Codigo);
    }

    [Fact]
    public async Task Quitar_CuandoOtraPeticionYaLoQuitoAntesDeGuardar_RespondeNoEncontradaSinFallar()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _) = await SembrarAsync(b);
        await GuardarAsync(b, Ana, harina, 800m);
        var otra = new AntesDeGuardar(async () => { await using var c = Ctx(b); await Srv(c).QuitarDeDespensaAsync(Ana, harina); });

        // Actuar
        Resultado<DespensaItemDto> resultado;
        await using (var c = Ctx(b, otra)) resultado = await Srv(c).QuitarDeDespensaAsync(Ana, harina);

        // Verificar
        Assert.Equal(ResultadoReceta.NoEncontrada, resultado.Codigo);
    }

    [Fact]
    public async Task Guardar_CuandoOtraPeticionQuitaElIngredienteAntesDeGuardar_RespondeGuardadoSimultaneoSinFallar()
    {
        // Preparar: la actualización apunta a una fila que otra petición acaba de eliminar
        var b = Guid.NewGuid().ToString();
        var (harina, _) = await SembrarAsync(b);
        await GuardarAsync(b, Ana, harina, 800m);
        var otra = new AntesDeGuardar(async () => { await using var c = Ctx(b); await Srv(c).QuitarDeDespensaAsync(Ana, harina); });

        // Actuar
        Resultado<DespensaItemDto> resultado;
        await using (var c = Ctx(b, otra)) resultado = await Srv(c).GuardarEnDespensaAsync(Ana, harina, 500m, "g");

        // Verificar
        Assert.Equal(ResultadoReceta.GuardadoSimultaneo, resultado.Codigo);
        await using var lectura = Ctx(b);
        Assert.Empty(await Srv(lectura).ListarDespensaAsync(Ana));
    }

    [Fact]
    public async Task Quitar_CuandoOtraPeticionCambiaLaCantidadAntesDeGuardar_LoQuitaDeTodosModos()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _) = await SembrarAsync(b);
        await GuardarAsync(b, Ana, harina, 800m);
        var otra = new AntesDeGuardar(() => GuardarAsync(b, Ana, harina, 100m));

        // Actuar
        Resultado<DespensaItemDto> resultado;
        await using (var c = Ctx(b, otra)) resultado = await Srv(c).QuitarDeDespensaAsync(Ana, harina);

        // Verificar
        Assert.Equal(ResultadoReceta.Ok, resultado.Codigo);
        await using var lectura = Ctx(b);
        Assert.Empty(await Srv(lectura).ListarDespensaAsync(Ana));
    }
}
