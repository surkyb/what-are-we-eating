using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using WhatAreWeEating.Api.Middlewares;

namespace WhatAreWeEating.Tests;

/// <summary>
/// El manejador global de excepciones (RD-08): lo que se escapa de las reglas de validación no llega al cliente
/// con detalles internos, y el detalle real queda solo en el registro del servidor.
/// </summary>
public class ErrorHandlingMiddlewareTests
{
    private const string MensajeInterno =
        "Cannot open database \"WhatAreWeEating\" requested by the login. Server=db;User Id=sa;Password=SecretoInterno1!";

    private sealed class RegistroDePrueba : ILogger<ErrorHandlingMiddleware>
    {
        public List<(LogLevel Nivel, Exception? Excepcion)> Entradas { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Entradas.Add((logLevel, exception));
    }

    private static async Task<(int Codigo, string TipoContenido, string Cuerpo)> EjecutarAsync(
        RequestDelegate siguiente, ILogger<ErrorHandlingMiddleware>? registro = null)
    {
        var middleware = new ErrorHandlingMiddleware(siguiente, registro ?? NullLogger<ErrorHandlingMiddleware>.Instance);
        var http = new DefaultHttpContext();
        http.Request.Path = "/recetas";
        http.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(http);

        http.Response.Body.Position = 0;
        return (http.Response.StatusCode, http.Response.ContentType ?? string.Empty,
            await new StreamReader(http.Response.Body).ReadToEndAsync());
    }

    [Fact]
    public async Task Una_excepcion_inesperada_responde_500_en_json_sin_detalles_internos()
    {
        // Preparar
        RequestDelegate falla = _ => throw new InvalidOperationException(MensajeInterno);

        // Actuar
        var (codigo, tipo, cuerpo) = await EjecutarAsync(falla);

        // Verificar
        Assert.Equal(StatusCodes.Status500InternalServerError, codigo);
        Assert.StartsWith("application/json", tipo);
        using var json = JsonDocument.Parse(cuerpo);
        Assert.Equal(500, json.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("message").GetString()));
        Assert.DoesNotContain("Password", cuerpo);
        Assert.DoesNotContain("Cannot open database", cuerpo);
        Assert.DoesNotContain("InvalidOperationException", cuerpo);
        Assert.DoesNotContain("   at ", cuerpo);
    }

    [Fact]
    public async Task Una_excepcion_inesperada_queda_en_el_registro_del_servidor()
    {
        // Preparar
        var registro = new RegistroDePrueba();
        RequestDelegate falla = _ => throw new InvalidOperationException(MensajeInterno);

        // Actuar
        await EjecutarAsync(falla, registro);

        // Verificar
        var entrada = Assert.Single(registro.Entradas);
        Assert.Equal(LogLevel.Error, entrada.Nivel);
        Assert.IsType<InvalidOperationException>(entrada.Excepcion);
    }

    [Fact]
    public async Task Un_cuerpo_invalido_responde_400_y_no_500()
    {
        // Preparar
        RequestDelegate invalido = _ => throw new BadHttpRequestException("Failed to read parameter \"Dto dto\" from the request body as JSON.");

        // Actuar
        var (codigo, _, cuerpo) = await EjecutarAsync(invalido);

        // Verificar
        Assert.Equal(StatusCodes.Status400BadRequest, codigo);
        Assert.DoesNotContain("Dto dto", cuerpo);
    }

    [Fact]
    public async Task Sin_errores_la_respuesta_pasa_sin_cambios()
    {
        // Preparar
        RequestDelegate bien = c =>
        {
            c.Response.StatusCode = StatusCodes.Status204NoContent;
            return Task.CompletedTask;
        };

        // Actuar
        var (codigo, _, cuerpo) = await EjecutarAsync(bien);

        // Verificar
        Assert.Equal(StatusCodes.Status204NoContent, codigo);
        Assert.Empty(cuerpo);
    }
}
