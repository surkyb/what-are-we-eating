using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace WhatAreWeEating.Infrastructure.Conversores;

/// <summary>
/// RD-11: todas las fechas se guardan en UTC. La columna datetime2 no conserva la zona, así que al leer se vuelve a
/// marcar como UTC y la API la devuelve siempre con "Z".
/// </summary>
public sealed class FechaUtcConverter : ValueConverter<DateTime, DateTime>
{
    public FechaUtcConverter()
        : base(
            fecha => fecha.Kind == DateTimeKind.Local ? fecha.ToUniversalTime() : fecha,
            fecha => DateTime.SpecifyKind(fecha, DateTimeKind.Utc))
    {
    }
}
