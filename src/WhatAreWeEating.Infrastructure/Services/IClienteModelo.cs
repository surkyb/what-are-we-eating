using System.Text.Json;

namespace WhatAreWeEating.Infrastructure.Services;

public enum RolTurno
{
    Usuario,
    Modelo,
    Herramienta
}

public sealed record ParametroHerramienta(string Nombre, string Tipo, string Descripcion, bool Obligatorio = true);

public sealed record DeclaracionHerramienta(string Nombre, string Descripcion, IReadOnlyList<ParametroHerramienta> Parametros);

public sealed record LlamadaHerramienta(string Nombre, JsonElement Argumentos);

public sealed record ResultadoHerramienta(string Nombre, JsonElement Resultado);

/// <summary>
/// Un turno de la conversación con el modelo. <see cref="Crudo"/> guarda el turno del modelo tal como llegó, para
/// devolverlo sin cambios en la siguiente llamada (algunos proveedores exigen conservar datos internos).
/// </summary>
public sealed record TurnoModelo(
    RolTurno Rol,
    string? Texto = null,
    IReadOnlyList<LlamadaHerramienta>? Llamadas = null,
    IReadOnlyList<ResultadoHerramienta>? Resultados = null,
    JsonElement? Crudo = null);

public sealed record SolicitudModelo(
    string Instrucciones, IReadOnlyList<TurnoModelo> Turnos, IReadOnlyList<DeclaracionHerramienta> Herramientas);

public enum ResultadoModelo
{
    Ok,
    NoConfigurado,
    LimiteExcedido,
    NoDisponible,
    RespuestaInvalida
}

public sealed record RespuestaModelo(ResultadoModelo Resultado, TurnoModelo? Turno = null)
{
    public bool Exito => Resultado == ResultadoModelo.Ok;
}

/// <summary>Cliente del modelo de lenguaje. Se puede reemplazar en las pruebas sin red y sin clave.</summary>
public interface IClienteModelo
{
    Task<RespuestaModelo> GenerarAsync(SolicitudModelo solicitud, CancellationToken ct = default);
}
