using Microsoft.EntityFrameworkCore;

namespace WhatAreWeEating.Infrastructure.Services;

/// <summary>
/// Repite una operación completa cuando otra cambió el mismo registro entre su lectura y su guardado. Cada intento
/// vuelve a leer y a evaluar sus condiciones, así que nunca se guarda nada decidido con datos desactualizados y la
/// operación responde con sus resultados de siempre. El intento debe deshacer su transacción al fallar.
/// </summary>
internal static class ReintentoPorConflicto
{
    public const int MaximoIntentos = 3;

    /// <param name="siSeAgota">Rechazo propio de la operación cuando todos los intentos chocan; no se guarda nada.</param>
    public static async Task<T> EjecutarAsync<T>(AppDbContext context, Func<Task<T>> intento, Func<T> siSeAgota)
    {
        for (var numero = 1; numero <= MaximoIntentos; numero++)
        {
            try
            {
                return await intento();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Se descarta todo lo leído y preparado: el siguiente intento parte de lo que está guardado
                context.ChangeTracker.Clear();
            }
        }

        return siSeAgota();
    }
}
