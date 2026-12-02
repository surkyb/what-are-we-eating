using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;

namespace WhatAreWeEating.Infrastructure.Services;

/// <summary>
/// Cliente de la API de Gemini (generateContent). La clave llega solo por Llm__ApiKey (RD-10) y viaja en una
/// cabecera, no en la URL; nunca se escribe en el código, en los logs ni en los mensajes devueltos. Cualquier fallo
/// (sin clave, clave rechazada, límite de uso, sin red, tiempo agotado, respuesta ilegible) es un resultado controlado.
/// </summary>
public partial class GeminiClienteModelo : IClienteModelo
{
    public const string UrlBase = "https://generativelanguage.googleapis.com/";
    public const string ModeloPorDefecto = "gemini-3.5-flash-lite";

    private readonly HttpClient _http;
    private readonly string? _apiKey;
    private readonly string _modelo;

    public GeminiClienteModelo(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _apiKey = configuration["Llm:ApiKey"];
        var modelo = configuration["Llm:Model"];
        _modelo = string.IsNullOrWhiteSpace(modelo) ? ModeloPorDefecto : modelo.Trim();
    }

    public async Task<RespuestaModelo> GenerarAsync(SolicitudModelo solicitud, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_apiKey) || !NombreDeModelo().IsMatch(_modelo))
        {
            return new(ResultadoModelo.NoConfigurado);
        }

        try
        {
            using var peticion = new HttpRequestMessage(HttpMethod.Post, $"v1beta/models/{_modelo}:generateContent")
            {
                Content = new StringContent(Construir(solicitud).ToJsonString(), System.Text.Encoding.UTF8, "application/json")
            };
            peticion.Headers.Add("x-goog-api-key", _apiKey);

            using var respuesta = await _http.SendAsync(peticion, ct);

            if (respuesta.StatusCode == HttpStatusCode.TooManyRequests) return new(ResultadoModelo.LimiteExcedido);
            if (!respuesta.IsSuccessStatusCode) return new(ResultadoModelo.NoDisponible);

            await using var cuerpo = await respuesta.Content.ReadAsStreamAsync(ct);
            using var json = await JsonDocument.ParseAsync(cuerpo, cancellationToken: ct);
            return Interpretar(json.RootElement);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException
                                       or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            // Si el cliente cancela la solicitud se propaga; todo lo demás es la API caída, lenta o ilegible
            if (ct.IsCancellationRequested) throw;
            return new(ResultadoModelo.NoDisponible);
        }
    }

    private static JsonObject Construir(SolicitudModelo solicitud)
    {
        var contenidos = new JsonArray();
        foreach (var turno in solicitud.Turnos)
        {
            contenidos.Add(ContenidoDe(turno));
        }

        var raiz = new JsonObject
        {
            ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = solicitud.Instrucciones }) },
            ["contents"] = contenidos,
            ["generationConfig"] = new JsonObject { ["temperature"] = 0.4, ["maxOutputTokens"] = 2048 }
        };

        if (solicitud.Herramientas.Count > 0)
        {
            var declaraciones = new JsonArray();
            foreach (var h in solicitud.Herramientas)
            {
                var declaracion = new JsonObject { ["name"] = h.Nombre, ["description"] = h.Descripcion };
                if (h.Parametros.Count > 0)
                {
                    var propiedades = new JsonObject();
                    var obligatorios = new JsonArray();
                    foreach (var p in h.Parametros)
                    {
                        propiedades[p.Nombre] = new JsonObject { ["type"] = p.Tipo.ToUpperInvariant(), ["description"] = p.Descripcion };
                        if (p.Obligatorio) obligatorios.Add(p.Nombre);
                    }

                    var parametros = new JsonObject { ["type"] = "OBJECT", ["properties"] = propiedades };
                    if (obligatorios.Count > 0) parametros["required"] = obligatorios;
                    declaracion["parameters"] = parametros;
                }

                declaraciones.Add(declaracion);
            }

            raiz["tools"] = new JsonArray(new JsonObject { ["functionDeclarations"] = declaraciones });
        }

        return raiz;
    }

    private static JsonNode ContenidoDe(TurnoModelo turno)
    {
        if (turno.Rol == RolTurno.Modelo && turno.Crudo is { } crudo)
        {
            return JsonNode.Parse(crudo.GetRawText())!;
        }

        var partes = new JsonArray();
        if (!string.IsNullOrEmpty(turno.Texto)) partes.Add(new JsonObject { ["text"] = turno.Texto });

        foreach (var llamada in turno.Llamadas ?? [])
        {
            partes.Add(new JsonObject
            {
                ["functionCall"] = new JsonObject { ["name"] = llamada.Nombre, ["args"] = JsonNode.Parse(llamada.Argumentos.GetRawText()) }
            });
        }

        foreach (var resultado in turno.Resultados ?? [])
        {
            partes.Add(new JsonObject
            {
                ["functionResponse"] = new JsonObject
                {
                    ["name"] = resultado.Nombre, ["response"] = JsonNode.Parse(resultado.Resultado.GetRawText())
                }
            });
        }

        return new JsonObject { ["role"] = turno.Rol == RolTurno.Modelo ? "model" : "user", ["parts"] = partes };
    }

    private static RespuestaModelo Interpretar(JsonElement raiz)
    {
        if (!raiz.TryGetProperty("candidates", out var candidatos) || candidatos.ValueKind != JsonValueKind.Array
            || candidatos.GetArrayLength() == 0
            || !candidatos[0].TryGetProperty("content", out var contenido) || contenido.ValueKind != JsonValueKind.Object)
        {
            return new(ResultadoModelo.RespuestaInvalida);
        }

        var texto = new List<string>();
        var llamadas = new List<LlamadaHerramienta>();
        if (contenido.TryGetProperty("parts", out var partes) && partes.ValueKind == JsonValueKind.Array)
        {
            foreach (var parte in partes.EnumerateArray())
            {
                if (parte.TryGetProperty("functionCall", out var llamada))
                {
                    var nombre = llamada.TryGetProperty("name", out var n) ? n.GetString() : null;
                    if (string.IsNullOrEmpty(nombre)) return new(ResultadoModelo.RespuestaInvalida);
                    var argumentos = llamada.TryGetProperty("args", out var a) ? a.Clone() : EmptyObject();
                    llamadas.Add(new LlamadaHerramienta(nombre, argumentos));
                }
                else if (parte.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String
                         && !(parte.TryGetProperty("thought", out var pensamiento) && pensamiento.ValueKind == JsonValueKind.True))
                {
                    texto.Add(t.GetString()!);
                }
            }
        }

        return new(ResultadoModelo.Ok, new TurnoModelo(RolTurno.Modelo, string.Concat(texto), llamadas, null, contenido.Clone()));
    }

    private static JsonElement EmptyObject()
    {
        using var vacio = JsonDocument.Parse("{}");
        return vacio.RootElement.Clone();
    }

    [GeneratedRegex("^[A-Za-z0-9._-]{1,80}$")]
    private static partial Regex NombreDeModelo();
}
