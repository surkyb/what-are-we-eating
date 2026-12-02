using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Permisos;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas;
using WhatAreWeEating.Recetas.Interfaces;

namespace WhatAreWeEating.Tests;

/// <summary>Recetas «casi preparables»: lo que le falta al usuario, con servicios reales sobre base en memoria.</summary>
public class CasiPreparablesTests
{
    private sealed record Escenario(
        RecetaService Recetas, PermisoService Permisos, Guid Usuario, Guid Admin, Guid CategoriaId,
        ElementoCatalogoDto Harina, ElementoCatalogoDto Huevo, ElementoCatalogoDto Leche);

    private static async Task<Escenario> NuevoEscenarioAsync(bool conPermiso = true)
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var contexto = new AppDbContext(opciones);
        var permisos = new PermisoService(contexto, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System));
        var recetas = new RecetaService(contexto, permisos, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System));
        var usuario = Guid.NewGuid();
        var admin = Guid.NewGuid();

        var categoria = (await recetas.CrearCategoriaAsync("Postres")).Valor!;
        var e = new Escenario(recetas, permisos, usuario, admin, categoria.Id,
            (await recetas.CrearIngredienteAsync("Harina", "g")).Valor!,
            (await recetas.CrearIngredienteAsync("Huevo", "u")).Valor!,
            (await recetas.CrearIngredienteAsync("Leche", "ml")).Valor!);

        if (conPermiso)
        {
            var solicitud = (await permisos.CrearAsync(usuario, CatalogoPermisos.ConsultarRecetasPreparables)).Solicitud!;
            await permisos.AprobarAsync(admin, solicitud.Id);
        }

        return e;
    }

    private static async Task<RecetaDto> PublicarAsync(Escenario e, string nombre, params IngredienteNuevo[] ingredientes)
    {
        var autor = Guid.NewGuid();
        var receta = (await e.Recetas.CrearAsync(autor, new RecetaNueva(nombre, null, "Preparar.", e.CategoriaId, ingredientes))).Valor!;
        await e.Recetas.EnviarARevisionAsync(autor, RolUsuario.Estandar, receta.Id);
        return (await e.Recetas.PublicarAsync(e.Admin, RolUsuario.Administrador, receta.Id)).Valor!;
    }

    [Fact]
    public async Task ListarCasiPreparables_SinElPermiso_SeRechaza()
    {
        // Preparar
        var e = await NuevoEscenarioAsync(conPermiso: false);

        // Actuar
        var resultado = await e.Recetas.ListarCasiPreparablesAsync(e.Usuario);

        // Verificar
        Assert.Equal(ResultadoReceta.PermisoRequerido, resultado.Codigo);
    }

    [Fact]
    public async Task ListarCasiPreparables_IngredienteAusente_IndicaLaCantidadCompletaYElMotivo()
    {
        // Preparar
        var e = await NuevoEscenarioAsync();
        await PublicarAsync(e, "Panqueque", new IngredienteNuevo(e.Harina.Id, 200, "g"), new IngredienteNuevo(e.Huevo.Id, 2, "u"));
        await e.Recetas.GuardarEnDespensaAsync(e.Usuario, e.Harina.Id, 500, "g");

        // Actuar
        var resultado = await e.Recetas.ListarCasiPreparablesAsync(e.Usuario);

        // Verificar
        var casi = Assert.Single(resultado.Valor!);
        var falta = Assert.Single(casi.Faltantes);
        Assert.Equal("Huevo", falta.Nombre);
        Assert.Equal(2, falta.Falta);
        Assert.Equal("u", falta.Unidad);
        Assert.Equal(MotivoFaltante.Ausente, falta.Motivo);
    }

    [Fact]
    public async Task ListarCasiPreparables_CantidadInsuficiente_IndicaSoloLoQueFalta()
    {
        // Preparar
        var e = await NuevoEscenarioAsync();
        await PublicarAsync(e, "Pan", new IngredienteNuevo(e.Harina.Id, 500, "g"));
        await e.Recetas.GuardarEnDespensaAsync(e.Usuario, e.Harina.Id, 350, "g");

        // Actuar
        var resultado = await e.Recetas.ListarCasiPreparablesAsync(e.Usuario);

        // Verificar
        var falta = Assert.Single(Assert.Single(resultado.Valor!).Faltantes);
        Assert.Equal(150, falta.Falta);
        Assert.Equal(MotivoFaltante.CantidadInsuficiente, falta.Motivo);
    }

    [Fact]
    public async Task ListarCasiPreparables_UnidadDistinta_SeReportaConLaUnidadDeLaReceta()
    {
        // Preparar
        var e = await NuevoEscenarioAsync();
        await PublicarAsync(e, "Crema", new IngredienteNuevo(e.Leche.Id, 250, "ml"));
        await e.Recetas.GuardarEnDespensaAsync(e.Usuario, e.Leche.Id, 1, "l");

        // Actuar
        var resultado = await e.Recetas.ListarCasiPreparablesAsync(e.Usuario);

        // Verificar
        var falta = Assert.Single(Assert.Single(resultado.Valor!).Faltantes);
        Assert.Equal(MotivoFaltante.UnidadDistinta, falta.Motivo);
        Assert.Equal("ml", falta.Unidad);
        Assert.Equal(250, falta.Falta);
    }

    [Fact]
    public async Task ListarCasiPreparables_RecetaYaPreparable_NoAparece()
    {
        // Preparar
        var e = await NuevoEscenarioAsync();
        await PublicarAsync(e, "Pan", new IngredienteNuevo(e.Harina.Id, 500, "g"));
        await e.Recetas.GuardarEnDespensaAsync(e.Usuario, e.Harina.Id, 500, "g");

        // Actuar
        var resultado = await e.Recetas.ListarCasiPreparablesAsync(e.Usuario);

        // Verificar
        Assert.Empty(resultado.Valor!);
    }

    [Fact]
    public async Task ListarCasiPreparables_OrdenaDeMenosAMasFaltantes()
    {
        // Preparar
        var e = await NuevoEscenarioAsync();
        await PublicarAsync(e, "Torta", new IngredienteNuevo(e.Harina.Id, 300, "g"), new IngredienteNuevo(e.Huevo.Id, 3, "u"), new IngredienteNuevo(e.Leche.Id, 200, "ml"));
        await PublicarAsync(e, "Galleta", new IngredienteNuevo(e.Harina.Id, 300, "g"), new IngredienteNuevo(e.Huevo.Id, 1, "u"));
        await e.Recetas.GuardarEnDespensaAsync(e.Usuario, e.Harina.Id, 300, "g");

        // Actuar
        var resultado = await e.Recetas.ListarCasiPreparablesAsync(e.Usuario);

        // Verificar
        Assert.Equal(["Galleta", "Torta"], resultado.Valor!.Select(c => c.Receta.Nombre));
        Assert.Equal([1, 2], resultado.Valor!.Select(c => c.Faltantes.Count));
    }

    [Fact]
    public async Task ListarCasiPreparables_RecetaNoPublicada_NoAparece()
    {
        // Preparar
        var e = await NuevoEscenarioAsync();
        await e.Recetas.CrearAsync(Guid.NewGuid(), new RecetaNueva("Borrador", null, "x", e.CategoriaId, [new IngredienteNuevo(e.Harina.Id, 100, "g")]));

        // Actuar
        var resultado = await e.Recetas.ListarCasiPreparablesAsync(e.Usuario);

        // Verificar
        Assert.Empty(resultado.Valor!);
    }
}
