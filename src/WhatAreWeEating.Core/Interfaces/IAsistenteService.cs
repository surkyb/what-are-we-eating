using WhatAreWeEating.Core.Enums;

namespace WhatAreWeEating.Core.Interfaces;

public enum ResultadoAsistente
{
    Ok,
    MensajeInvalido,
    RolNoPermitido,
    LimiteExcedido,
    NoDisponible
}

/// <summary>
/// Cambio que el asistente sugiere y que solo ocurre si el usuario lo confirma llamando a la ruta indicada.
/// La ruta y el cuerpo los arma el servidor con valores ya validados; nunca los copia del texto del modelo.
/// </summary>
public sealed record AccionPropuesta(
    string Tipo, string Descripcion, string Metodo, string Ruta, IReadOnlyDictionary<string, object?>? Cuerpo = null);

public sealed record RespuestaAsistente(
    ResultadoAsistente Resultado,
    string? Texto = null,
    IReadOnlyList<AccionPropuesta>? Acciones = null,
    string? Mensaje = null)
{
    public bool Exito => Resultado == ResultadoAsistente.Ok;
}

public static class LimitesAsistente
{
    public const int LongitudMaximaMensaje = 500;
}

/// <summary>
/// Asistente de cocina. Cada consulta es independiente (no guarda historial). Lee la despensa y las recetas del
/// propio usuario y puede proponer cambios, pero nunca los ejecuta: los confirma el usuario con las rutas normales.
/// </summary>
public interface IAsistenteService
{
    Task<RespuestaAsistente> ConsultarAsync(Guid usuarioId, RolUsuario rol, string? mensaje, CancellationToken ct = default);
}
