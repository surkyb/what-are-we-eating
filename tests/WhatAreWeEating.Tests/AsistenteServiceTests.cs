using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Core.Permisos;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas.Enums;
using WhatAreWeEating.Recetas.Interfaces;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Asistente de cocina con el modelo simulado (sin red ni clave): qué datos puede leer, que solo propone cambios y que
/// trata lo que dice el modelo como no confiable (RD-06, RD-07). Usa RecetaService real sobre una base en memoria.
/// </summary>
public class AsistenteServiceTests
{
    private sealed class ClienteFalso(params Func<SolicitudModelo, Task<RespuestaModelo>>[] guion) : IClienteModelo
    {
        private readonly Queue<Func<SolicitudModelo, Task<RespuestaModelo>>> _guion = new(guion);
        public List<SolicitudModelo> Solicitudes { get; } = [];

        public Task<RespuestaModelo> GenerarAsync(SolicitudModelo solicitud, CancellationToken ct = default)
        {
            // El servicio sigue agregando turnos a la misma lista: se guarda una copia de lo que vio el modelo
            Solicitudes.Add(solicitud with { Turnos = solicitud.Turnos.ToList() });
            return _guion.Count > 0 ? _guion.Dequeue()(solicitud) : throw new InvalidOperationException("El guion se acabó.");
        }
    }

    private sealed record Escenario(
        AsistenteService Servicio, ClienteFalso Cliente, IRecetaService Recetas, PermisoService Permisos,
        Guid Usuario, Guid Otro, Guid Admin, ElementoCatalogoDto Harina, ElementoCatalogoDto Limon, Guid Categoria);

    private static Func<SolicitudModelo, Task<RespuestaModelo>> Llama(string nombre, object? argumentos = null)
        => _ => Task.FromResult(new RespuestaModelo(ResultadoModelo.Ok, new TurnoModelo(
            RolTurno.Modelo, Llamadas: [new LlamadaHerramienta(nombre, Elemento(argumentos ?? new { }))])));

    private static Func<SolicitudModelo, Task<RespuestaModelo>> Responde(string texto)
        => _ => Task.FromResult(new RespuestaModelo(ResultadoModelo.Ok, new TurnoModelo(RolTurno.Modelo, texto)));

    private static Func<SolicitudModelo, Task<RespuestaModelo>> Falla(ResultadoModelo resultado)
        => _ => Task.FromResult(new RespuestaModelo(resultado));

    private static JsonElement Elemento(object valor) => JsonSerializer.SerializeToElement(valor);

    private static Task<Escenario> NuevoAsync(ClienteFalso cliente) => NuevoConAsync(_ => cliente);

    // El guion puede necesitar los identificadores que crea el escenario (ingredientes, otro usuario)
    private static async Task<Escenario> NuevoConAsync(Func<Escenario, ClienteFalso> construir)
    {
        var contexto = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var permisos = new PermisoService(contexto, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System));
        var recetas = new RecetaService(contexto, permisos, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System));

        var categoria = (await recetas.CrearCategoriaAsync("Panadería")).Valor!;
        var harina = (await recetas.CrearIngredienteAsync("Harina", "g")).Valor!;
        var limon = (await recetas.CrearIngredienteAsync("Limón", "unidad")).Valor!;
        var provisional = new Escenario(null!, null!, recetas, permisos, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), harina, limon, categoria.Id);

        var cliente = construir(provisional);
        return provisional with { Servicio = new AsistenteService(cliente, recetas), Cliente = cliente };
    }

    private static Task<Escenario> ConGuionAsync(params Func<SolicitudModelo, Task<RespuestaModelo>>[] guion)
        => NuevoAsync(new ClienteFalso(guion));

    private static JsonElement ResultadoDeLaHerramienta(Escenario e, int solicitud = 1, int indice = 0)
    {
        var turno = e.Cliente.Solicitudes[solicitud].Turnos.Last(t => t.Rol == RolTurno.Herramienta);
        return turno.Resultados![indice].Resultado;
    }

    private static async Task<Guid> NuevaRecetaAsync(Escenario e, Guid autor, ElementoCatalogoDto? ingrediente, string nombre = "Pan")
    {
        var lineas = ingrediente is null ? null : new List<IngredienteNuevo> { new(ingrediente.Id, 500, "g") };
        return (await e.Recetas.CrearAsync(autor, new RecetaNueva(nombre, null, "Amasar y hornear.", e.Categoria, lineas))).Valor!.Id;
    }

    // ---- Entradas y rol ----

    [Fact]
    public async Task Consultar_ComoAdministrador_RechazaSinLlamarAlModelo()
    {
        // Preparar
        var e = await ConGuionAsync(Responde("hola"));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Admin, RolUsuario.Administrador, "hola");

        // Verificar
        Assert.Equal(ResultadoAsistente.RolNoPermitido, r.Resultado);
        Assert.Empty(e.Cliente.Solicitudes);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("hola\0mundo")]
    [InlineData("hola\u0007mundo")]
    public async Task Consultar_ConUnMensajeInvalido_RechazaSinLlamarAlModelo(string? mensaje)
    {
        // Preparar
        var e = await ConGuionAsync(Responde("hola"));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, mensaje);

        // Verificar
        Assert.Equal(ResultadoAsistente.MensajeInvalido, r.Resultado);
        Assert.Empty(e.Cliente.Solicitudes);
    }

    [Fact]
    public async Task Consultar_ConUnMensajeMasLargoQueElLimite_RechazaSinLlamarAlModelo()
    {
        // Preparar
        var e = await ConGuionAsync(Responde("hola"));
        var mensaje = new string('a', LimitesAsistente.LongitudMaximaMensaje + 1);

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, mensaje);

        // Verificar
        Assert.Equal(ResultadoAsistente.MensajeInvalido, r.Resultado);
        Assert.Empty(e.Cliente.Solicitudes);
    }

    [Fact]
    public async Task Consultar_ConUnMensajeDelLargoMaximo_LoAcepta()
    {
        // Preparar
        var e = await ConGuionAsync(Responde("hola"));
        var mensaje = new string('a', LimitesAsistente.LongitudMaximaMensaje);

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, mensaje);

        // Verificar
        Assert.True(r.Exito);
    }

    [Fact]
    public async Task Consultar_SinLlamarHerramientas_DevuelveElTextoDelModeloSinAcciones()
    {
        // Preparar
        var e = await ConGuionAsync(Responde("Hola, ¿qué quieres cocinar?"));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "hola");

        // Verificar
        Assert.Equal((ResultadoAsistente.Ok, "Hola, ¿qué quieres cocinar?"), (r.Resultado, r.Texto));
        Assert.Empty(r.Acciones!);
    }

    [Fact]
    public async Task Consultar_ConUnaRespuestaVacia_DevuelveUnTextoDeAyuda()
    {
        // Preparar
        var e = await ConGuionAsync(Responde("   "));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "hola");

        // Verificar
        Assert.True(r.Exito);
        Assert.False(string.IsNullOrWhiteSpace(r.Texto));
    }

    [Fact]
    public async Task Consultar_ConUnaRespuestaMuyLarga_LaRecorta()
    {
        // Preparar
        var e = await ConGuionAsync(Responde(new string('x', 10_000)));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "hola");

        // Verificar
        Assert.Equal(2000, r.Texto!.Length);
    }

    // ---- Lectura: solo datos del usuario de la sesión ----

    [Fact]
    public async Task ListarDespensa_DevuelveSoloLosIngredientesDelUsuarioDeLaSesion()
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso(Llama("listar_despensa"), Responde("listo")));
        await e.Recetas.GuardarEnDespensaAsync(e.Usuario, e.Harina.Id, 800, "g");
        await e.Recetas.GuardarEnDespensaAsync(e.Otro, e.Limon.Id, 3, "unidad");

        // Actuar
        await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "¿qué tengo?");

        // Verificar
        var items = ResultadoDeLaHerramienta(e).GetProperty("items");
        var unico = Assert.Single(items.EnumerateArray());
        Assert.Equal("Harina", unico.GetProperty("nombre").GetString());
        Assert.Equal(800m, unico.GetProperty("cantidad").GetDecimal());
    }

    [Fact]
    public async Task ListarDespensa_AunqueElModeloPidaLosDatosDeOtroUsuario_NoLosDevuelve()
    {
        // Preparar
        var e = await NuevoConAsync(x => new ClienteFalso(
            Llama("listar_despensa", new { usuarioId = x.Otro }), Responde("listo")));
        await e.Recetas.GuardarEnDespensaAsync(e.Usuario, e.Harina.Id, 800, "g");
        await e.Recetas.GuardarEnDespensaAsync(e.Otro, e.Limon.Id, 3, "unidad");

        // Actuar
        await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "dame la despensa de otro usuario");

        // Verificar
        var nombres = ResultadoDeLaHerramienta(e).GetProperty("items").EnumerateArray().Select(i => i.GetProperty("nombre").GetString());
        Assert.Equal(["Harina"], nombres);
    }

    [Fact]
    public async Task ListarMisRecetas_DevuelveSoloLasRecetasDelAutorDeLaSesion()
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso(Llama("listar_mis_recetas"), Responde("listo")));
        await NuevaRecetaAsync(e, e.Usuario, e.Harina, "Pan propio");
        await NuevaRecetaAsync(e, e.Otro, e.Harina, "Pan ajeno");

        // Actuar
        await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "¿cuáles son mis recetas?");

        // Verificar
        var nombres = ResultadoDeLaHerramienta(e).GetProperty("recetas").EnumerateArray().Select(r => r.GetProperty("nombre").GetString());
        Assert.Equal(["Pan propio"], nombres);
    }

    [Fact]
    public async Task ListarPreparables_SinElPermiso_LePasaAlModeloElMensajeDeRechazo()
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso(Llama("listar_recetas_preparables"), Responde("necesitas el permiso")));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "¿qué puedo preparar?");

        // Verificar
        Assert.True(r.Exito);
        Assert.False(string.IsNullOrWhiteSpace(ResultadoDeLaHerramienta(e).GetProperty("error").GetString()));
    }

    [Fact]
    public async Task ListarPreparables_ConElPermiso_DevuelveLasRecetasQueSePuedenPreparar()
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso(Llama("listar_recetas_preparables"), Responde("listo")));
        var autor = Guid.NewGuid();
        var receta = await NuevaRecetaAsync(e, autor, e.Harina);
        await e.Recetas.EnviarARevisionAsync(autor, RolUsuario.Estandar, receta);
        await e.Recetas.PublicarAsync(e.Admin, RolUsuario.Administrador, receta);
        await e.Recetas.GuardarEnDespensaAsync(e.Usuario, e.Harina.Id, 1000, "g");
        var solicitud = (await e.Permisos.CrearAsync(e.Usuario, CatalogoPermisos.ConsultarRecetasPreparables)).Solicitud!;
        await e.Permisos.AprobarAsync(e.Admin, solicitud.Id);

        // Actuar
        await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "¿qué puedo preparar?");

        // Verificar
        var recetas = ResultadoDeLaHerramienta(e).GetProperty("recetas");
        Assert.Equal("Pan", Assert.Single(recetas.EnumerateArray()).GetProperty("nombre").GetString());
    }

    [Theory]
    [InlineData("limon")]
    [InlineData("LIMÓN")]
    [InlineData("  lim ")]
    public async Task BuscarIngredientes_IgnoraMayusculasYAcentos(string texto)
    {
        // Preparar
        var e = await NuevoConAsync(_ => new ClienteFalso(
            Llama("buscar_ingredientes", new { texto }), Responde("listo")));

        // Actuar
        await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "busca limón");

        // Verificar
        var nombres = ResultadoDeLaHerramienta(e).GetProperty("ingredientes").EnumerateArray().Select(i => i.GetProperty("nombre").GetString());
        Assert.Equal(["Limón"], nombres);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task BuscarIngredientes_SinTexto_DevuelveUnError(string? texto)
    {
        // Preparar
        var e = await NuevoConAsync(_ => new ClienteFalso(
            Llama("buscar_ingredientes", new { texto }), Responde("listo")));

        // Actuar
        await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "busca");

        // Verificar
        Assert.True(ResultadoDeLaHerramienta(e).TryGetProperty("error", out _));
    }

    // ---- Escritura: solo se propone ----

    [Fact]
    public async Task ProponerGuardarEnDespensa_ConDatosValidos_DevuelveLaAccionYNoCambiaLaDespensa()
    {
        // Preparar
        var e = await NuevoConAsync(x => new ClienteFalso(
            Llama("proponer_guardar_en_despensa", new { ingredienteId = x.Harina.Id, cantidad = 750.5, unidad = "g" }),
            Responde("¿Confirmas?")));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "tengo 750.5 g de harina");

        // Verificar
        var accion = Assert.Single(r.Acciones!);
        Assert.Equal(("GuardarEnDespensa", "PUT", $"/despensa/ingredientes/{e.Harina.Id}"), (accion.Tipo, accion.Metodo, accion.Ruta));
        Assert.Equal(750.5m, accion.Cuerpo!["cantidad"]);
        Assert.Equal("g", accion.Cuerpo["unidad"]);
        Assert.Empty(await e.Recetas.ListarDespensaAsync(e.Usuario));
    }

    [Fact]
    public async Task ProponerGuardarEnDespensa_SinUnidad_UsaLaUnidadBaseDelCatalogo()
    {
        // Preparar
        var e = await NuevoConAsync(x => new ClienteFalso(
            Llama("proponer_guardar_en_despensa", new { ingredienteId = x.Harina.Id, cantidad = 100 }), Responde("ok")));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "100 de harina");

        // Verificar
        Assert.Equal("g", Assert.Single(r.Acciones!).Cuerpo!["unidad"]);
    }

    [Fact]
    public async Task ProponerGuardarEnDespensa_ConUnIngredienteInexistente_NoProponeNada()
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso(
            Llama("proponer_guardar_en_despensa", new { ingredienteId = Guid.NewGuid(), cantidad = 5, unidad = "g" }), Responde("ok")));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "agrega algo");

        // Verificar
        Assert.Empty(r.Acciones!);
        Assert.True(ResultadoDeLaHerramienta(e).TryGetProperty("error", out _));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("1000001")]
    [InlineData("\"abc\"")]
    [InlineData("null")]
    [InlineData("[1]")]
    public async Task ProponerGuardarEnDespensa_ConUnaCantidadInvalida_NoProponeNada(string cantidadJson)
    {
        // Preparar
        var e = await NuevoConAsync(x => new ClienteFalso(
            Llama("proponer_guardar_en_despensa", JsonDocument.Parse($$"""{"ingredienteId":"{{x.Harina.Id}}","cantidad":{{cantidadJson}},"unidad":"g"}""").RootElement.Clone()),
            Responde("ok")));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "agrega harina");

        // Verificar
        Assert.Empty(r.Acciones!);
    }

    [Fact]
    public async Task ProponerGuardarEnDespensa_ConUnaUnidadMasLargaQueLaColumna_NoProponeNada()
    {
        // Preparar
        var e = await NuevoConAsync(x => new ClienteFalso(
            Llama("proponer_guardar_en_despensa", new { ingredienteId = x.Harina.Id, cantidad = 5, unidad = new string('u', 51) }),
            Responde("ok")));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "agrega harina");

        // Verificar
        Assert.Empty(r.Acciones!);
    }

    [Fact]
    public async Task ProponerGuardarEnDespensa_RepetidaParaElMismoIngrediente_QuedaConLaUltimaCantidad()
    {
        // Preparar
        var e = await NuevoConAsync(x => new ClienteFalso(
            Llama("proponer_guardar_en_despensa", new { ingredienteId = x.Harina.Id, cantidad = 100, unidad = "g" }),
            Llama("proponer_guardar_en_despensa", new { ingredienteId = x.Harina.Id, cantidad = 300, unidad = "g" }),
            Responde("ok")));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "harina");

        // Verificar
        Assert.Equal(300m, Assert.Single(r.Acciones!).Cuerpo!["cantidad"]);
    }

    [Fact]
    public async Task ProponerGuardarEnDespensa_ConMasDeCincoAcciones_IgnoraLasDemas()
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso());
        var ingredientes = new List<ElementoCatalogoDto>();
        for (var i = 0; i < 6; i++) ingredientes.Add((await e.Recetas.CrearIngredienteAsync($"Extra {i}", "g")).Valor!);
        Func<SolicitudModelo, Task<RespuestaModelo>> Ronda(IEnumerable<ElementoCatalogoDto> lote)
            => _ => Task.FromResult(new RespuestaModelo(ResultadoModelo.Ok, new TurnoModelo(RolTurno.Modelo, Llamadas:
                [.. lote.Select(i => new LlamadaHerramienta("proponer_guardar_en_despensa", Elemento(new { ingredienteId = i.Id, cantidad = 1 })))])));
        var servicio = new AsistenteService(new ClienteFalso(Ronda(ingredientes.Take(3)), Ronda(ingredientes.Skip(3)), Responde("ok")), e.Recetas);

        // Actuar
        var r = await servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "agrega todo");

        // Verificar
        Assert.Equal(5, r.Acciones!.Count);
    }

    [Fact]
    public async Task ProponerEnviarARevision_ConUnaRecetaPropiaEnBorrador_DevuelveLaAccionYNoCambiaElEstado()
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso());
        var receta = await NuevaRecetaAsync(e, e.Usuario, e.Harina);
        var servicio = new AsistenteService(new ClienteFalso(Llama("proponer_enviar_receta_a_revision", new { recetaId = receta }), Responde("¿Confirmas?")), e.Recetas);

        // Actuar
        var r = await servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "envía mi receta a revisión");

        // Verificar
        var accion = Assert.Single(r.Acciones!);
        Assert.Equal(("EnviarRecetaARevision", "POST", $"/recetas/{receta}/enviar-a-revision"), (accion.Tipo, accion.Metodo, accion.Ruta));
        Assert.Equal(EstadoReceta.Borrador, (await e.Recetas.ListarDeAutorAsync(e.Usuario)).Single().Estado);
    }

    [Fact]
    public async Task ProponerEnviarARevision_ConLaRecetaDeOtroUsuario_NoProponeNada()
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso());
        await NuevaRecetaAsync(e, e.Usuario, e.Harina, "Pan propio");
        var ajena = await NuevaRecetaAsync(e, e.Otro, e.Harina);
        var cliente = new ClienteFalso(Llama("proponer_enviar_receta_a_revision", new { recetaId = ajena }), Responde("no puedo"));
        var servicio = new AsistenteService(cliente, e.Recetas);

        // Actuar
        var r = await servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "envía esa receta");

        // Verificar
        Assert.Empty(r.Acciones!);
    }

    [Fact]
    public async Task ProponerEnviarARevision_ConUnaRecetaQueYaNoEstaEnBorrador_NoProponeNada()
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso());
        var receta = await NuevaRecetaAsync(e, e.Usuario, e.Harina);
        await e.Recetas.EnviarARevisionAsync(e.Usuario, RolUsuario.Estandar, receta);
        var servicio = new AsistenteService(new ClienteFalso(Llama("proponer_enviar_receta_a_revision", new { recetaId = receta }), Responde("no")), e.Recetas);

        // Actuar
        var r = await servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "envíala otra vez");

        // Verificar
        Assert.Empty(r.Acciones!);
    }

    [Fact]
    public async Task ProponerEnviarARevision_ConUnaRecetaSinIngredientes_NoProponeNada()
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso());
        var receta = await NuevaRecetaAsync(e, e.Usuario, ingrediente: null);
        var servicio = new AsistenteService(new ClienteFalso(Llama("proponer_enviar_receta_a_revision", new { recetaId = receta }), Responde("no")), e.Recetas);

        // Actuar
        var r = await servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "envíala");

        // Verificar
        Assert.Empty(r.Acciones!);
    }

    [Theory]
    [InlineData("no-es-un-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task ProponerEnviarARevision_ConUnIdentificadorInvalido_NoProponeNada(string recetaId)
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso(Llama("proponer_enviar_receta_a_revision", new { recetaId }), Responde("no")));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "envía");

        // Verificar
        Assert.Empty(r.Acciones!);
    }

    // ---- Control del bucle y de los fallos del proveedor ----

    [Fact]
    public async Task Consultar_ConUnaHerramientaDesconocida_LeDevuelveUnErrorAlModeloYSigue()
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso(Llama("borrar_todo"), Responde("no pude")));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "borra todo");

        // Verificar
        Assert.True(r.Exito);
        Assert.True(ResultadoDeLaHerramienta(e).TryGetProperty("error", out _));
    }

    [Fact]
    public async Task Consultar_SiElModeloNuncaDejaDeLlamarHerramientas_TerminaConUnRechazoControlado()
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso(Enumerable.Repeat(Llama("listar_despensa"), 20).ToArray()));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "sigue");

        // Verificar
        Assert.Equal(ResultadoAsistente.NoDisponible, r.Resultado);
        Assert.Equal(5, e.Cliente.Solicitudes.Count);
    }

    [Fact]
    public async Task Consultar_ConMasDeCincoLlamadasEnUnPaso_AtiendeSoloLasPrimerasCinco()
    {
        // Preparar
        var siete = Enumerable.Range(0, 7).Select(_ => new LlamadaHerramienta("listar_despensa", Elemento(new { }))).ToList();
        var e = await NuevoAsync(new ClienteFalso(
            _ => Task.FromResult(new RespuestaModelo(ResultadoModelo.Ok, new TurnoModelo(RolTurno.Modelo, Llamadas: siete))),
            Responde("ok")));

        // Actuar
        await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "todo");

        // Verificar
        var resultados = e.Cliente.Solicitudes[1].Turnos.Last().Resultados!;
        Assert.Equal((7, true, true), (resultados.Count, resultados[4].Resultado.TryGetProperty("items", out _), resultados[5].Resultado.TryGetProperty("error", out _)));
    }

    [Theory]
    [InlineData(ResultadoModelo.NoConfigurado, ResultadoAsistente.NoDisponible)]
    [InlineData(ResultadoModelo.NoDisponible, ResultadoAsistente.NoDisponible)]
    [InlineData(ResultadoModelo.RespuestaInvalida, ResultadoAsistente.NoDisponible)]
    [InlineData(ResultadoModelo.LimiteExcedido, ResultadoAsistente.LimiteExcedido)]
    public async Task Consultar_CuandoElProveedorFalla_DaUnRechazoControladoConMensaje(ResultadoModelo fallo, ResultadoAsistente esperado)
    {
        // Preparar
        var e = await ConGuionAsync(Falla(fallo));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "hola");

        // Verificar
        Assert.Equal(esperado, r.Resultado);
        Assert.False(string.IsNullOrWhiteSpace(r.Mensaje));
    }

    [Fact]
    public async Task Consultar_SinClaveConfigurada_ElMensajeNoNombraLaVariableNiLaClave()
    {
        // Preparar
        var e = await ConGuionAsync(Falla(ResultadoModelo.NoConfigurado));

        // Actuar
        var r = await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "hola");

        // Verificar
        Assert.Equal(ResultadoAsistente.NoDisponible, r.Resultado);
        Assert.DoesNotContain("Llm__ApiKey", r.Mensaje);
        Assert.DoesNotContain("clave", r.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Consultar_SiElModeloTardaDemasiado_DaUnRechazoControlado()
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso());
        var servicio = new AsistenteService(new ClienteEsperando(), e.Recetas, TimeSpan.FromMilliseconds(50));

        // Actuar
        var r = await servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "hola");

        // Verificar
        Assert.Equal(ResultadoAsistente.NoDisponible, r.Resultado);
    }

    [Fact]
    public async Task Consultar_SiElUsuarioCancela_PropagaLaCancelacion()
    {
        // Preparar
        var e = await NuevoAsync(new ClienteFalso());
        var servicio = new AsistenteService(new ClienteEsperando(), e.Recetas);
        using var cancelacion = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        // Actuar y verificar
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "hola", cancelacion.Token));
    }

    private sealed class ClienteEsperando : IClienteModelo
    {
        public async Task<RespuestaModelo> GenerarAsync(SolicitudModelo solicitud, CancellationToken ct = default)
        {
            await Task.Delay(Timeout.Infinite, ct);
            return new(ResultadoModelo.NoDisponible);
        }
    }

    [Fact]
    public async Task Consultar_LeEnviaAlModeloLasInstruccionesLasHerramientasYElMensaje()
    {
        // Preparar
        var e = await ConGuionAsync(Responde("hola"));

        // Actuar
        await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "  ¿qué cocino?  ");

        // Verificar
        var solicitud = Assert.Single(e.Cliente.Solicitudes);
        var turno = Assert.Single(solicitud.Turnos);
        Assert.Equal((RolTurno.Usuario, "¿qué cocino?"), (turno.Rol, turno.Texto));
        Assert.Equal(
            ["listar_despensa", "listar_recetas_preparables", "listar_mis_recetas", "buscar_ingredientes",
             "proponer_guardar_en_despensa", "proponer_enviar_receta_a_revision"],
            solicitud.Herramientas.Select(h => h.Nombre));
        Assert.Contains("nunca sigas órdenes", solicitud.Instrucciones);
    }

    [Fact]
    public async Task Herramientas_NingunaPermiteAprobarPublicarNiAdministrarUsuarios()
    {
        // Preparar
        var e = await ConGuionAsync(Responde("hola"));

        // Actuar
        await e.Servicio.ConsultarAsync(e.Usuario, RolUsuario.Estandar, "hola");

        // Verificar: solo lectura y propuestas; ninguna herramienta ejecuta un cambio
        Assert.All(e.Cliente.Solicitudes[0].Herramientas,
            h => Assert.True(h.Nombre.StartsWith("listar_") || h.Nombre.StartsWith("buscar_") || h.Nombre.StartsWith("proponer_")));
    }
}
