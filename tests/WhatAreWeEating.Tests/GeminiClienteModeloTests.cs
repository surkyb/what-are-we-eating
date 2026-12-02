using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using WhatAreWeEating.Infrastructure.Services;

namespace WhatAreWeEating.Tests;

/// <summary>Cliente de Gemini sin red: el HttpClient usa un manejador falso. La clave nunca debe verse fuera de su cabecera.</summary>
public class GeminiClienteModeloTests
{
    private const string Clave = "clave-secreta-de-prueba";

    private sealed class ManejadorFalso(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public List<(Uri? Url, string? Clave, string Cuerpo)> Peticiones { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            request.Headers.TryGetValues("x-goog-api-key", out var valores);
            Peticiones.Add((request.RequestUri, valores?.SingleOrDefault(), request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct)));
            return responder(request);
        }
    }

    private static GeminiClienteModelo Nuevo(ManejadorFalso manejador, string? clave = Clave, string? modelo = null)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Llm:ApiKey"] = clave, ["Llm:Model"] = modelo })
            .Build();
        return new GeminiClienteModelo(new HttpClient(manejador) { BaseAddress = new Uri(GeminiClienteModelo.UrlBase) }, config);
    }

    private static HttpResponseMessage Json(HttpStatusCode codigo, string json)
        => new(codigo) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static SolicitudModelo Solicitud(params TurnoModelo[] turnos)
        => new("Eres un asistente.", turnos.Length > 0 ? turnos : [new TurnoModelo(RolTurno.Usuario, "hola")],
            [new DeclaracionHerramienta("buscar", "Busca.", [new ParametroHerramienta("texto", "string", "Texto."),
                new ParametroHerramienta("opcional", "number", "Otro.", false)])]);

    private const string RespuestaTexto =
        """{"candidates":[{"content":{"role":"model","parts":[{"text":"Hola"}]}}]}""";

    private const string RespuestaLlamada =
        """{"candidates":[{"content":{"role":"model","parts":[{"functionCall":{"name":"buscar","args":{"texto":"harina"}},"thoughtSignature":"firma-opaca"}]}}]}""";

    [Fact]
    public async Task Generar_SinClave_NoLlamaALaApi()
    {
        // Preparar
        var manejador = new ManejadorFalso(_ => Json(HttpStatusCode.OK, RespuestaTexto));

        // Actuar
        var r = await Nuevo(manejador, clave: null).GenerarAsync(Solicitud());

        // Verificar
        Assert.Equal((ResultadoModelo.NoConfigurado, 0), (r.Resultado, manejador.Peticiones.Count));
    }

    [Theory]
    [InlineData("gemini/../otro")]
    [InlineData("modelo con espacios")]
    [InlineData("a?b=c")]
    public async Task Generar_ConUnNombreDeModeloInvalido_NoLlamaALaApi(string modelo)
    {
        // Preparar
        var manejador = new ManejadorFalso(_ => Json(HttpStatusCode.OK, RespuestaTexto));

        // Actuar
        var r = await Nuevo(manejador, modelo: modelo).GenerarAsync(Solicitud());

        // Verificar
        Assert.Equal((ResultadoModelo.NoConfigurado, 0), (r.Resultado, manejador.Peticiones.Count));
    }

    [Fact]
    public async Task Generar_EnviaLaClaveEnLaCabeceraYNuncaEnLaUrl()
    {
        // Preparar
        var manejador = new ManejadorFalso(_ => Json(HttpStatusCode.OK, RespuestaTexto));

        // Actuar
        await Nuevo(manejador).GenerarAsync(Solicitud());

        // Verificar
        var peticion = Assert.Single(manejador.Peticiones);
        Assert.Equal(Clave, peticion.Clave);
        Assert.DoesNotContain(Clave, peticion.Url!.ToString());
        Assert.DoesNotContain(Clave, peticion.Cuerpo);
    }

    [Fact]
    public async Task Generar_SinModeloConfigurado_UsaElModeloPorDefecto()
    {
        // Preparar
        var manejador = new ManejadorFalso(_ => Json(HttpStatusCode.OK, RespuestaTexto));

        // Actuar
        await Nuevo(manejador, modelo: "  ").GenerarAsync(Solicitud());

        // Verificar
        Assert.EndsWith($"/v1beta/models/{GeminiClienteModelo.ModeloPorDefecto}:generateContent", Assert.Single(manejador.Peticiones).Url!.AbsolutePath);
    }

    [Fact]
    public async Task Generar_ConUnModeloConfigurado_LoUsaEnLaRuta()
    {
        // Preparar
        var manejador = new ManejadorFalso(_ => Json(HttpStatusCode.OK, RespuestaTexto));

        // Actuar
        await Nuevo(manejador, modelo: "gemini-prueba-1.5").GenerarAsync(Solicitud());

        // Verificar
        Assert.EndsWith("/v1beta/models/gemini-prueba-1.5:generateContent", Assert.Single(manejador.Peticiones).Url!.AbsolutePath);
    }

    [Fact]
    public async Task Generar_ArmaLasInstruccionesLosTurnosYLasHerramientas()
    {
        // Preparar
        var manejador = new ManejadorFalso(_ => Json(HttpStatusCode.OK, RespuestaTexto));

        // Actuar
        await Nuevo(manejador).GenerarAsync(Solicitud());

        // Verificar
        using var cuerpo = JsonDocument.Parse(Assert.Single(manejador.Peticiones).Cuerpo);
        var raiz = cuerpo.RootElement;
        Assert.Equal("Eres un asistente.", raiz.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString());
        var contenido = raiz.GetProperty("contents")[0];
        Assert.Equal(("user", "hola"), (contenido.GetProperty("role").GetString(), contenido.GetProperty("parts")[0].GetProperty("text").GetString()));
        var declaracion = raiz.GetProperty("tools")[0].GetProperty("functionDeclarations")[0];
        Assert.Equal("buscar", declaracion.GetProperty("name").GetString());
        var parametros = declaracion.GetProperty("parameters");
        Assert.Equal(("STRING", "NUMBER"), (parametros.GetProperty("properties").GetProperty("texto").GetProperty("type").GetString(),
            parametros.GetProperty("properties").GetProperty("opcional").GetProperty("type").GetString()));
        Assert.Equal(["texto"], parametros.GetProperty("required").EnumerateArray().Select(x => x.GetString()));
    }

    [Fact]
    public async Task Generar_ConUnaRespuestaDeTexto_DevuelveElTexto()
    {
        // Preparar
        var manejador = new ManejadorFalso(_ => Json(HttpStatusCode.OK, RespuestaTexto));

        // Actuar
        var r = await Nuevo(manejador).GenerarAsync(Solicitud());

        // Verificar
        Assert.Equal((ResultadoModelo.Ok, "Hola"), (r.Resultado, r.Turno!.Texto));
        Assert.Empty(r.Turno.Llamadas!);
    }

    [Fact]
    public async Task Generar_IgnoraElTextoDePensamientoDelModelo()
    {
        // Preparar
        const string respuesta = """{"candidates":[{"content":{"parts":[{"text":"razonando","thought":true},{"text":"Respuesta"}]}}]}""";
        var manejador = new ManejadorFalso(_ => Json(HttpStatusCode.OK, respuesta));

        // Actuar
        var r = await Nuevo(manejador).GenerarAsync(Solicitud());

        // Verificar
        Assert.Equal("Respuesta", r.Turno!.Texto);
    }

    [Fact]
    public async Task Generar_ConUnaLlamadaAHerramienta_LaDevuelveConSusArgumentos()
    {
        // Preparar
        var manejador = new ManejadorFalso(_ => Json(HttpStatusCode.OK, RespuestaLlamada));

        // Actuar
        var r = await Nuevo(manejador).GenerarAsync(Solicitud());

        // Verificar
        var llamada = Assert.Single(r.Turno!.Llamadas!);
        Assert.Equal(("buscar", "harina"), (llamada.Nombre, llamada.Argumentos.GetProperty("texto").GetString()));
    }

    [Fact]
    public async Task Generar_AlResponderUnaHerramienta_DevuelveElTurnoDelModeloTalComoLlego()
    {
        // Preparar
        var manejador = new ManejadorFalso(_ => Json(HttpStatusCode.OK, RespuestaLlamada));
        var cliente = Nuevo(manejador);
        var primero = await cliente.GenerarAsync(Solicitud());
        var resultado = JsonSerializer.SerializeToElement(new { ingredientes = Array.Empty<string>() });
        var turnos = new[]
        {
            new TurnoModelo(RolTurno.Usuario, "hola"), primero.Turno!,
            new TurnoModelo(RolTurno.Herramienta, Resultados: [new ResultadoHerramienta("buscar", resultado)])
        };

        // Actuar
        await cliente.GenerarAsync(Solicitud(turnos));

        // Verificar: se conserva la firma opaca y se agrega la respuesta de la herramienta
        using var cuerpo = JsonDocument.Parse(manejador.Peticiones[1].Cuerpo);
        var contenidos = cuerpo.RootElement.GetProperty("contents");
        Assert.Equal(3, contenidos.GetArrayLength());
        Assert.Equal("firma-opaca", contenidos[1].GetProperty("parts")[0].GetProperty("thoughtSignature").GetString());
        var respuesta = contenidos[2].GetProperty("parts")[0].GetProperty("functionResponse");
        Assert.Equal(("user", "buscar"), (contenidos[2].GetProperty("role").GetString(), respuesta.GetProperty("name").GetString()));
        Assert.True(respuesta.GetProperty("response").TryGetProperty("ingredientes", out _));
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, ResultadoModelo.LimiteExcedido)]
    [InlineData(HttpStatusCode.Unauthorized, ResultadoModelo.NoDisponible)]
    [InlineData(HttpStatusCode.BadRequest, ResultadoModelo.NoDisponible)]
    [InlineData(HttpStatusCode.InternalServerError, ResultadoModelo.NoDisponible)]
    [InlineData(HttpStatusCode.ServiceUnavailable, ResultadoModelo.NoDisponible)]
    public async Task Generar_ConUnErrorHttp_DaUnResultadoControlado(HttpStatusCode estado, ResultadoModelo esperado)
    {
        // Preparar
        var manejador = new ManejadorFalso(_ => Json(estado, """{"error":{"message":"API key not valid: clave-secreta-de-prueba"}}"""));

        // Actuar
        var r = await Nuevo(manejador).GenerarAsync(Solicitud());

        // Verificar
        Assert.Equal((esperado, null), (r.Resultado, r.Turno));
    }

    [Theory]
    [InlineData("""{"candidates":[]}""")]
    [InlineData("""{"promptFeedback":{"blockReason":"SAFETY"}}""")]
    [InlineData("""{"candidates":[{"finishReason":"SAFETY"}]}""")]
    [InlineData("""{"candidates":[{"content":{"parts":[{"functionCall":{"args":{}}}]}}]}""")]
    public async Task Generar_ConUnaRespuestaSinContenidoUtil_DaRespuestaInvalida(string respuesta)
    {
        // Preparar
        var manejador = new ManejadorFalso(_ => Json(HttpStatusCode.OK, respuesta));

        // Actuar
        var r = await Nuevo(manejador).GenerarAsync(Solicitud());

        // Verificar
        Assert.Equal(ResultadoModelo.RespuestaInvalida, r.Resultado);
    }

    [Fact]
    public async Task Generar_ConUnCuerpoQueNoEsJson_DaNoDisponible()
    {
        // Preparar
        var manejador = new ManejadorFalso(_ => Json(HttpStatusCode.OK, "<html>no es json</html>"));

        // Actuar
        var r = await Nuevo(manejador).GenerarAsync(Solicitud());

        // Verificar
        Assert.Equal(ResultadoModelo.NoDisponible, r.Resultado);
    }

    [Fact]
    public async Task Generar_SiNoHayRed_DaNoDisponible()
    {
        // Preparar
        var manejador = new ManejadorFalso(_ => throw new HttpRequestException("sin red"));

        // Actuar
        var r = await Nuevo(manejador).GenerarAsync(Solicitud());

        // Verificar
        Assert.Equal(ResultadoModelo.NoDisponible, r.Resultado);
    }

    [Fact]
    public async Task Generar_SiElUsuarioCancela_PropagaLaCancelacion()
    {
        // Preparar
        using var cancelacion = new CancellationTokenSource();
        await cancelacion.CancelAsync();
        var manejador = new ManejadorFalso(_ => throw new TaskCanceledException());

        // Actuar y verificar
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Nuevo(manejador).GenerarAsync(Solicitud(), cancelacion.Token));
    }
}
