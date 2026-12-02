using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas;
using WhatAreWeEating.Recetas.Entities;
using WhatAreWeEating.Recetas.Enums;
using WhatAreWeEating.Recetas.Interfaces;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Editar y borrar una receta propia en Borrador. Las reglas viven en la entidad (PuedeEditar, PuedeBorrar); el
/// servicio las aplica y traduce a un resultado tipado las carreras con otra petición.
/// </summary>
public class RecetaEditarBorrarTests
{
    private static readonly Guid Autor = Guid.NewGuid();
    private static readonly Guid Otro = Guid.NewGuid();
    private static readonly Guid Admin = Guid.NewGuid();

    // ---- Reglas de la entidad ----

    private static Receta Entidad(EstadoReceta estado, string? motivo = null)
        => new() { Id = Guid.NewGuid(), Nombre = "Sopa", Instrucciones = "Hervir", AutorId = Autor, Estado = estado, MotivoRechazo = motivo };

    [Fact]
    public void PuedeEditar_ElAutorEnBorrador_Permite()
    {
        // Preparar
        var receta = Entidad(EstadoReceta.Borrador);

        // Actuar
        var resultado = receta.PuedeEditar(Autor);

        // Verificar
        Assert.Equal(ResultadoReceta.Ok, resultado);
    }

    [Fact]
    public void PuedeEditar_OtroUsuario_NoEsAutor()
    {
        // Preparar
        var receta = Entidad(EstadoReceta.Borrador);

        // Actuar
        var resultado = receta.PuedeEditar(Otro);

        // Verificar
        Assert.Equal(ResultadoReceta.NoEsAutor, resultado);
    }

    [Theory]
    [InlineData(EstadoReceta.EnRevision)]
    [InlineData(EstadoReceta.Publicada)]
    [InlineData(EstadoReceta.Rechazada)]
    [InlineData(EstadoReceta.Archivada)]
    public void PuedeEditar_ElAutorFueraDeBorrador_NoPermite(EstadoReceta estado)
    {
        // Preparar
        var receta = Entidad(estado);

        // Actuar
        var resultado = receta.PuedeEditar(Autor);

        // Verificar
        Assert.Equal(ResultadoReceta.TransicionNoPermitida, resultado);
    }

    [Fact]
    public void PuedeBorrar_ElAutorEnBorradorNuncaRechazado_Permite()
    {
        // Preparar
        var receta = Entidad(EstadoReceta.Borrador);

        // Actuar
        var resultado = receta.PuedeBorrar(Autor);

        // Verificar
        Assert.Equal(ResultadoReceta.Ok, resultado);
    }

    [Fact]
    public void PuedeBorrar_OtroUsuario_NoEsAutor()
    {
        // Preparar
        var receta = Entidad(EstadoReceta.Borrador);

        // Actuar
        var resultado = receta.PuedeBorrar(Otro);

        // Verificar
        Assert.Equal(ResultadoReceta.NoEsAutor, resultado);
    }

    [Theory]
    [InlineData(EstadoReceta.EnRevision)]
    [InlineData(EstadoReceta.Publicada)]
    [InlineData(EstadoReceta.Rechazada)]
    [InlineData(EstadoReceta.Archivada)]
    public void PuedeBorrar_ElAutorFueraDeBorrador_NoPermite(EstadoReceta estado)
    {
        // Preparar
        var receta = Entidad(estado);

        // Actuar
        var resultado = receta.PuedeBorrar(Autor);

        // Verificar
        Assert.Equal(ResultadoReceta.TransicionNoPermitida, resultado);
    }

    [Fact]
    public void PuedeBorrar_BorradorRetomadoTrasUnRechazo_ConservaLaDecision()
    {
        // Preparar
        var receta = Entidad(EstadoReceta.Borrador, motivo: "falta sal");

        // Actuar
        var resultado = receta.PuedeBorrar(Autor);

        // Verificar
        Assert.Equal(ResultadoReceta.ConDecisionRegistrada, resultado);
    }

    // ---- Servicio: editar ----

    [Fact]
    public async Task Editar_ElAutorEnBorrador_ReemplazaElContenidoYLosIngredientes()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, sal, azucar, categoria, otraCategoria) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m), (sal, 5m));
        var cambios = new RecetaNueva("Pan dulce", "Con azúcar", "Mezclar y hornear.", otraCategoria,
            [new IngredienteNuevo(harina, 250m, "g"), new IngredienteNuevo(azucar, 40m, "g")]);

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).EditarAsync(Autor, receta, cambios);

        // Verificar
        Assert.Equal(ResultadoReceta.Ok, resultado.Codigo);
        await using var lectura = Ctx(b);
        var guardada = await lectura.Recetas.Include(r => r.RecetaIngredientes).SingleAsync(r => r.Id == receta);
        Assert.Equal("Pan dulce", guardada.Nombre);
        Assert.Equal("Con azúcar", guardada.Descripcion);
        Assert.Equal("Mezclar y hornear.", guardada.Instrucciones);
        Assert.Equal(otraCategoria, guardada.CategoriaId);
        Assert.Equal(EstadoReceta.Borrador, guardada.Estado);
        Assert.Equal(2, guardada.RecetaIngredientes.Count);
        Assert.Equal(250m, guardada.RecetaIngredientes.Single(i => i.IngredienteId == harina).Cantidad);
        Assert.Equal(40m, guardada.RecetaIngredientes.Single(i => i.IngredienteId == azucar).Cantidad);
        Assert.DoesNotContain(guardada.RecetaIngredientes, i => i.IngredienteId == sal);
    }

    [Fact]
    public async Task Editar_ConElMismoIngredienteYOtraCantidad_LaActualizaSinDuplicarla()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));
        var cambios = new RecetaNueva("Pan", null, "Hornear.", categoria, [new IngredienteNuevo(harina, 300m, "g")]);

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).EditarAsync(Autor, receta, cambios);

        // Verificar
        Assert.Equal(ResultadoReceta.Ok, resultado.Codigo);
        await using var lectura = Ctx(b);
        var linea = await lectura.RecetaIngredientes.SingleAsync(ri => ri.RecetaId == receta);
        Assert.Equal(300m, linea.Cantidad);
    }

    [Fact]
    public async Task Editar_SinIngredientes_DejaLaRecetaSinLineas()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));
        var cambios = new RecetaNueva("Pan", null, "Hornear.", categoria, []);

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).EditarAsync(Autor, receta, cambios);

        // Verificar
        Assert.Equal(ResultadoReceta.Ok, resultado.Codigo);
        await using var lectura = Ctx(b);
        Assert.Empty(await lectura.RecetaIngredientes.Where(ri => ri.RecetaId == receta).ToListAsync());
    }

    [Fact]
    public async Task Editar_UnBorradorRetomadoTrasUnRechazo_ConservaElMotivoDelRechazo()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));
        await RechazarYRetomarAsync(b, receta, "falta sal");
        var cambios = new RecetaNueva("Pan con sal", null, "Hornear con sal.", categoria, [new IngredienteNuevo(harina, 100m, "g")]);

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).EditarAsync(Autor, receta, cambios);

        // Verificar
        Assert.Equal(ResultadoReceta.Ok, resultado.Codigo);
        Assert.Equal("falta sal", resultado.Valor!.MotivoRechazo);
    }

    [Fact]
    public async Task Editar_ConOtroUsuario_NoEsAutorYNoCambiaNada()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));
        var cambios = new RecetaNueva("Robada", null, "Otra.", categoria, [new IngredienteNuevo(harina, 1m, "g")]);

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).EditarAsync(Otro, receta, cambios);

        // Verificar
        Assert.Equal(ResultadoReceta.NoEsAutor, resultado.Codigo);
        await using var lectura = Ctx(b);
        Assert.Equal("Pan", (await lectura.Recetas.SingleAsync(r => r.Id == receta)).Nombre);
    }

    [Fact]
    public async Task Editar_UnaRecetaEnRevision_SeRechazaYNoCambiaNada()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));
        await using (var c = Ctx(b)) await Srv(c).EnviarARevisionAsync(Autor, RolUsuario.Estandar, receta);
        var cambios = new RecetaNueva("Cambiada", null, "Otra.", categoria, [new IngredienteNuevo(harina, 1m, "g")]);

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).EditarAsync(Autor, receta, cambios);

        // Verificar
        Assert.Equal(ResultadoReceta.TransicionNoPermitida, resultado.Codigo);
        await using var lectura = Ctx(b);
        Assert.Equal("Pan", (await lectura.Recetas.SingleAsync(r => r.Id == receta)).Nombre);
    }

    [Fact]
    public async Task Editar_UnaRecetaQueNoExiste_RespondeNoEncontrada()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (_, _, _, categoria, _) = await SembrarAsync(b);

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).EditarAsync(Autor, Guid.NewGuid(), new RecetaNueva("X", null, "Y", categoria, []));

        // Verificar
        Assert.Equal(ResultadoReceta.NoEncontrada, resultado.Codigo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Editar_ConNombreVacio_RespondeDatosInvalidosYNoCambiaNada(string nombre)
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).EditarAsync(Autor, receta, new RecetaNueva(nombre, null, "Hornear.", categoria, [new IngredienteNuevo(harina, 1m, "g")]));

        // Verificar
        Assert.Equal(ResultadoReceta.DatosInvalidos, resultado.Codigo);
        await using var lectura = Ctx(b);
        Assert.Equal("Pan", (await lectura.Recetas.SingleAsync(r => r.Id == receta)).Nombre);
    }

    [Fact]
    public async Task Editar_ConNombreMasLargoQueLaColumna_RespondeDatosInvalidos()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).EditarAsync(Autor, receta, new RecetaNueva(new string('a', 201), null, "Hornear.", categoria, []));

        // Verificar
        Assert.Equal(ResultadoReceta.DatosInvalidos, resultado.Codigo);
    }

    [Fact]
    public async Task Editar_ConUnaCategoriaQueNoExiste_RespondeDatosInvalidos()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).EditarAsync(Autor, receta, new RecetaNueva("Pan", null, "Hornear.", Guid.NewGuid(), []));

        // Verificar
        Assert.Equal(ResultadoReceta.DatosInvalidos, resultado.Codigo);
    }

    [Fact]
    public async Task Editar_ConUnIngredienteRepetido_RespondeDatosInvalidosYConservaLasLineas()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));
        var cambios = new RecetaNueva("Pan", null, "Hornear.", categoria, [new IngredienteNuevo(harina, 1m, "g"), new IngredienteNuevo(harina, 2m, "g")]);

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).EditarAsync(Autor, receta, cambios);

        // Verificar
        Assert.Equal(ResultadoReceta.DatosInvalidos, resultado.Codigo);
        await using var lectura = Ctx(b);
        Assert.Equal(100m, (await lectura.RecetaIngredientes.SingleAsync(ri => ri.RecetaId == receta)).Cantidad);
    }

    [Fact]
    public async Task Editar_ConUnaCantidadFueraDeRango_RespondeDatosInvalidos()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));
        var cambios = new RecetaNueva("Pan", null, "Hornear.", categoria, [new IngredienteNuevo(harina, 100_000_000m, "g")]);

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).EditarAsync(Autor, receta, cambios);

        // Verificar
        Assert.Equal(ResultadoReceta.DatosInvalidos, resultado.Codigo);
    }

    [Fact]
    public async Task Editar_ConUnElementoNuloEnLosIngredientes_RespondeDatosInvalidos()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).EditarAsync(Autor, receta, new RecetaNueva("Pan", null, "Hornear.", categoria, [null]));

        // Verificar
        Assert.Equal(ResultadoReceta.DatosInvalidos, resultado.Codigo);
    }

    // ---- Servicio: borrar ----

    [Fact]
    public async Task Borrar_ElAutorEnBorrador_EliminaLaRecetaYSusLineas()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, sal, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m), (sal, 5m));

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).BorrarAsync(Autor, receta);

        // Verificar
        Assert.Equal(ResultadoReceta.Ok, resultado.Codigo);
        await using var lectura = Ctx(b);
        Assert.Empty(await lectura.Recetas.Where(r => r.Id == receta).ToListAsync());
        Assert.Empty(await lectura.RecetaIngredientes.Where(ri => ri.RecetaId == receta).ToListAsync());
    }

    [Fact]
    public async Task Borrar_NoTocaLosIngredientesDelCatalogoNiLasDemasRecetas()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var aBorrar = await CrearAsync(b, categoria, (harina, 100m));
        var queSeQueda = await CrearAsync(b, categoria, (harina, 50m));

        // Actuar
        await using (var c = Ctx(b)) await Srv(c).BorrarAsync(Autor, aBorrar);

        // Verificar
        await using var lectura = Ctx(b);
        Assert.Single(await lectura.Recetas.ToListAsync());
        Assert.Equal(queSeQueda, (await lectura.Recetas.SingleAsync()).Id);
        Assert.Equal(50m, (await lectura.RecetaIngredientes.SingleAsync()).Cantidad);
        Assert.Contains(await lectura.Ingredientes.ToListAsync(), i => i.Id == harina);
    }

    [Fact]
    public async Task Borrar_ConOtroUsuario_NoEsAutorYLaRecetaSigue()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).BorrarAsync(Otro, receta);

        // Verificar
        Assert.Equal(ResultadoReceta.NoEsAutor, resultado.Codigo);
        await using var lectura = Ctx(b);
        Assert.Single(await lectura.Recetas.ToListAsync());
    }

    [Theory]
    [InlineData(EstadoReceta.EnRevision)]
    [InlineData(EstadoReceta.Publicada)]
    [InlineData(EstadoReceta.Archivada)]
    public async Task Borrar_UnaRecetaFueraDeBorrador_SeRechazaYLaRecetaSigue(EstadoReceta estado)
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));
        await using (var c = Ctx(b)) { (await c.Recetas.SingleAsync(r => r.Id == receta)).Estado = estado; await c.SaveChangesAsync(); }

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).BorrarAsync(Autor, receta);

        // Verificar
        Assert.Equal(ResultadoReceta.TransicionNoPermitida, resultado.Codigo);
        await using var lectura = Ctx(b);
        Assert.Single(await lectura.Recetas.ToListAsync());
    }

    [Fact]
    public async Task Borrar_UnBorradorQueYaFueRechazado_SeRechazaYElRechazoSigueEnElReporte()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));
        await RechazarYRetomarAsync(b, receta, "falta sal");

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).BorrarAsync(Autor, receta);

        // Verificar
        Assert.Equal(ResultadoReceta.ConDecisionRegistrada, resultado.Codigo);
        await using var lectura = Ctx(b);
        var reporte = await Srv(lectura).ReporteAprobacionPorCategoriaAsync(Autor, RolUsuario.Estandar, null, null);
        Assert.Equal(1, reporte.Filas.Single().Rechazadas);
    }

    [Fact]
    public async Task Borrar_UnBorradorNuncaEnviado_NoAparecePorDecisionEnElReporte()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));

        // Actuar
        await using (var c = Ctx(b)) await Srv(c).BorrarAsync(Autor, receta);

        // Verificar
        await using var lectura = Ctx(b);
        var reporte = await Srv(lectura).ReporteAprobacionPorCategoriaAsync(Autor, RolUsuario.Estandar, null, null);
        Assert.Equal(0, reporte.Total);
    }

    [Fact]
    public async Task Borrar_UnaRecetaQueNoExiste_RespondeNoEncontrada()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        await SembrarAsync(b);

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b)) resultado = await Srv(c).BorrarAsync(Autor, Guid.NewGuid());

        // Verificar
        Assert.Equal(ResultadoReceta.NoEncontrada, resultado.Codigo);
    }

    // ---- Dos ejecuciones a la vez (la otra termina por completo entre la lectura y el guardado) ----

    [Fact]
    public async Task Editar_CuandoOtraPeticionLaEnviaARevisionAntesDeGuardar_RespondeGuardadoSimultaneoYNoPisaLaRevision()
    {
        // Preparar: solo cambian las líneas, la fila de la receta no cambiaría sin forzar la comprobación del estado
        var b = Guid.NewGuid().ToString();
        var (harina, sal, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));
        var otra = new AntesDeGuardar(async () => { await using var c = Ctx(b); await Srv(c).EnviarARevisionAsync(Autor, RolUsuario.Estandar, receta); });
        var cambios = new RecetaNueva("Pan", null, "Hornear.", categoria, [new IngredienteNuevo(harina, 100m, "g"), new IngredienteNuevo(sal, 5m, "g")]);

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b, otra)) resultado = await Srv(c).EditarAsync(Autor, receta, cambios);

        // Verificar
        Assert.Equal(ResultadoReceta.GuardadoSimultaneo, resultado.Codigo);
        await using var lectura = Ctx(b);
        Assert.Equal(EstadoReceta.EnRevision, (await lectura.Recetas.SingleAsync(r => r.Id == receta)).Estado);
        // Que tampoco queden las líneas nuevas depende de la transacción de SQL Server (la base en memoria no las
        // tiene): se comprueba contra el contenedor, ver la bitácora
    }

    [Fact]
    public async Task Editar_CuandoOtraPeticionLaBorraAntesDeGuardar_RespondeNoEncontrada()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));
        var otra = new AntesDeGuardar(async () => { await using var c = Ctx(b); await Srv(c).BorrarAsync(Autor, receta); });

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b, otra)) resultado = await Srv(c).EditarAsync(Autor, receta, new RecetaNueva("Pan 2", null, "Hornear.", categoria, [new IngredienteNuevo(harina, 1m, "g")]));

        // Verificar
        Assert.Equal(ResultadoReceta.NoEncontrada, resultado.Codigo);
        await using var lectura = Ctx(b);
        Assert.Empty(await lectura.Recetas.ToListAsync());
    }

    [Fact]
    public async Task Borrar_CuandoOtraPeticionLaEnviaARevisionAntesDeGuardar_RespondeGuardadoSimultaneoYLaRecetaSigue()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));
        var otra = new AntesDeGuardar(async () => { await using var c = Ctx(b); await Srv(c).EnviarARevisionAsync(Autor, RolUsuario.Estandar, receta); });

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b, otra)) resultado = await Srv(c).BorrarAsync(Autor, receta);

        // Verificar
        Assert.Equal(ResultadoReceta.GuardadoSimultaneo, resultado.Codigo);
        await using var lectura = Ctx(b);
        Assert.Equal(EstadoReceta.EnRevision, (await lectura.Recetas.SingleAsync(r => r.Id == receta)).Estado);
    }

    [Fact]
    public async Task Borrar_CuandoOtraEjecucionLaEnviaRechazaYRetomaAntesDeGuardar_NoBorraLaDecision()
    {
        // Preparar: el estado vuelve a Borrador, así que solo el motivo de rechazo delata el cambio
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));
        var otra = new AntesDeGuardar(async () =>
        {
            await using (var c = Ctx(b)) await Srv(c).EnviarARevisionAsync(Autor, RolUsuario.Estandar, receta);
            await RechazarYRetomarSinEnviarAsync(b, receta, "falta sal");
        });

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b, otra)) resultado = await Srv(c).BorrarAsync(Autor, receta);

        // Verificar
        Assert.Equal(ResultadoReceta.GuardadoSimultaneo, resultado.Codigo);
        await using var lectura = Ctx(b);
        var guardada = await lectura.Recetas.SingleAsync(r => r.Id == receta);
        Assert.Equal(EstadoReceta.Borrador, guardada.Estado);
        Assert.Equal("falta sal", guardada.MotivoRechazo);
    }

    [Fact]
    public async Task Borrar_CuandoOtraPeticionYaLaBorroAntesDeGuardar_RespondeNoEncontradaYNoFalla()
    {
        // Preparar
        var b = Guid.NewGuid().ToString();
        var (harina, _, _, categoria, _) = await SembrarAsync(b);
        var receta = await CrearAsync(b, categoria, (harina, 100m));
        var otra = new AntesDeGuardar(async () => { await using var c = Ctx(b); await Srv(c).BorrarAsync(Autor, receta); });

        // Actuar
        Resultado<RecetaDto> resultado;
        await using (var c = Ctx(b, otra)) resultado = await Srv(c).BorrarAsync(Autor, receta);

        // Verificar
        Assert.Equal(ResultadoReceta.NoEncontrada, resultado.Codigo);
    }

    // ---- Apoyo ----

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

    private static async Task<(Guid Harina, Guid Sal, Guid Azucar, Guid Categoria, Guid OtraCategoria)> SembrarAsync(string b)
    {
        await using var c = Ctx(b);
        var s = Srv(c);
        return ((await s.CrearIngredienteAsync("Harina", "g")).Valor!.Id,
            (await s.CrearIngredienteAsync("Sal", "g")).Valor!.Id,
            (await s.CrearIngredienteAsync("Azúcar", "g")).Valor!.Id,
            (await s.CrearCategoriaAsync("Panes")).Valor!.Id,
            (await s.CrearCategoriaAsync("Postres")).Valor!.Id);
    }

    private static async Task<Guid> CrearAsync(string b, Guid categoria, params (Guid Ingrediente, decimal Cantidad)[] lineas)
    {
        await using var c = Ctx(b);
        var r = await Srv(c).CrearAsync(Autor, new RecetaNueva("Pan", null, "Hornear.", categoria,
            lineas.Select(l => new IngredienteNuevo(l.Ingrediente, l.Cantidad, "g")).ToList()));
        return r.Valor!.Id;
    }

    private static async Task RechazarYRetomarAsync(string b, Guid receta, string motivo)
    {
        await using (var c = Ctx(b)) await Srv(c).EnviarARevisionAsync(Autor, RolUsuario.Estandar, receta);
        await RechazarYRetomarSinEnviarAsync(b, receta, motivo);
    }

    private static async Task RechazarYRetomarSinEnviarAsync(string b, Guid receta, string motivo)
    {
        await using (var c = Ctx(b)) await Srv(c).RechazarAsync(Admin, RolUsuario.Administrador, receta, motivo);
        await using (var c = Ctx(b)) await Srv(c).RetomarAsync(Autor, RolUsuario.Estandar, receta);
    }
}
