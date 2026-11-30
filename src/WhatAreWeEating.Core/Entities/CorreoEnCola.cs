using WhatAreWeEating.Core.Enums;

namespace WhatAreWeEating.Core.Entities;

public class CorreoEnCola
{
    /// <summary>RF-NOT-10: tras este número de envíos fallidos el correo queda Fallido y no se reintenta más.</summary>
    public const int MaxIntentos = 3;

    public Guid Id { get; set; }
    public string Destinatario { get; set; } = string.Empty;
    public string Asunto { get; set; } = string.Empty;
    public string Cuerpo { get; set; } = string.Empty;
    public EstadoCorreo Estado { get; set; } = EstadoCorreo.Pendiente;
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime? FechaEnvio { get; set; }
    public DateTime? FechaUltimoIntento { get; set; }
    public int Intentos { get; set; } = 0;
    public string? UltimoError { get; set; }

    /// <summary>Cuánto dura la reserva de un procesador; si se cae a mitad del envío, otro lo retoma al vencer.</summary>
    public static readonly TimeSpan DuracionReserva = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Hasta cuándo un procesador tiene reservado el correo. Es token de concurrencia: de dos procesadores que
    /// intenten reservarlo a la vez solo uno consigue guardar, y solo ese lo envía (RF-NOT-12). Estado e Intentos
    /// también lo son: quien termina un intento deja este campo vacío, como lo encontró, y sin esos dos tokens otro
    /// que lo hubiera leído antes reservaría con datos viejos.
    /// </summary>
    public DateTime? ReservadoHasta { get; set; }

    /// <summary>Reserva el correo para enviarlo. Devuelve false si no está pendiente o lo tiene otro procesador.</summary>
    public bool Reservar(DateTime ahora)
    {
        if (Estado != EstadoCorreo.Pendiente || ReservadoHasta > ahora)
        {
            return false;
        }

        ReservadoHasta = ahora.Add(DuracionReserva);
        return true;
    }
}
