using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas;
using WhatAreWeEating.Recetas.Entities;
using WhatAreWeEating.Recetas.Interfaces;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Cantidades que la columna decimal(10,2) no puede guardar tal como llegan: una muy grande producía un 500
/// y una con más de dos decimales se redondeaba en silencio (0.001 quedaba en 0). La base en memoria no
/// impone la precisión, así que estas pruebas comprueban la regla que la protege.
/// </summary>
public class CantidadesExtremasTests
{
    private sealed record Escenario(AppDbContext Contexto, RecetaService Recetas, Guid CategoriaId, Guid IngredienteId);

    private static async Task<Escenario> NuevoEscenarioAsync()
    {
        var contexto = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        var permisos = new PermisoService(contexto, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System));
        var recetas = new RecetaService(contexto, permisos, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System));
        var categoria = (await recetas.CrearCategoriaAsync("Platos")).Valor!;
        var ingrediente = (await recetas.CrearIngredienteAsync("Harina", "g")).Valor!;
        return new Escenario(contexto, recetas, categoria.Id, ingrediente.Id);
    }

    private static Task<Resultado<RecetaDto>> CrearConCantidadAsync(Escenario e, decimal cantidad)
        => e.Recetas.CrearAsync(Guid.NewGuid(), new RecetaNueva("Pan", null, "Hornear.", e.CategoriaId,
            [new IngredienteNuevo(e.IngredienteId, cantidad, "g")]));

    [Theory]
    [InlineData("100000000")]
    [InlineData("1000000000000")]
    [InlineData("0.001")]
    [InlineData("1.005")]
    public async Task Crear_ConCantidadQueNoCabeEnLaColumna_SeRechazaSinGuardar(string texto)
    {
        // Preparar
        var e = await NuevoEscenarioAsync();

        // Actuar
        var resultado = await CrearConCantidadAsync(e, decimal.Parse(texto, System.Globalization.CultureInfo.InvariantCulture));

        // Verificar
        Assert.Equal((ResultadoReceta.DatosInvalidos, ReglasCantidad.MensajeFueraDeRango, 0),
            (resultado.Codigo, resultado.Mensaje, await e.Contexto.Recetas.CountAsync()));
    }

    [Theory]
    [InlineData("0.01")]
    [InlineData("1.500")]
    [InlineData("99999999.99")]
    public async Task Crear_ConCantidadEnElLimite_SeAcepta(string texto)
    {
        // Preparar
        var e = await NuevoEscenarioAsync();

        // Actuar
        var resultado = await CrearConCantidadAsync(e, decimal.Parse(texto, System.Globalization.CultureInfo.InvariantCulture));

        // Verificar
        Assert.Equal(ResultadoReceta.Ok, resultado.Codigo);
    }

    [Theory]
    [InlineData("100000000")]
    [InlineData("0.001")]
    public async Task GuardarEnDespensa_ConCantidadQueNoCabeEnLaColumna_SeRechazaSinGuardar(string texto)
    {
        // Preparar
        var e = await NuevoEscenarioAsync();

        // Actuar
        var resultado = await e.Recetas.GuardarEnDespensaAsync(Guid.NewGuid(), e.IngredienteId,
            decimal.Parse(texto, System.Globalization.CultureInfo.InvariantCulture), "g");

        // Verificar
        Assert.Equal((ResultadoReceta.DatosInvalidos, ReglasCantidad.MensajeFueraDeRango, 0),
            (resultado.Codigo, resultado.Mensaje, await e.Contexto.DespensaIngredientes.CountAsync()));
    }
}
