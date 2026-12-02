using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Infrastructure;

namespace WhatAreWeEating.MailWorker;

public sealed record ResumenProceso(int Enviados, int Fallidos, int Omitidos);

public sealed class CorreoProcessor
{
    private const int MaxLongitudError = 500;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IEmailSender _sender;
    private readonly string _secreto;
    private readonly TimeProvider _reloj;

    public CorreoProcessor(IServiceScopeFactory scopeFactory, IEmailSender sender, string secreto, TimeProvider reloj)
    {
        _reloj = reloj;
        _scopeFactory = scopeFactory;
        _sender = sender;
        _secreto = secreto;
    }

    public async Task<ResumenProceso> ProcesarAsync(CancellationToken cancellationToken = default)
    {
        List<Guid> ids;
        using (var scope = _scopeFactory.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            ids = await context.CorreosEnCola
                .AsNoTracking()
                .Where(c => c.Estado == EstadoCorreo.Pendiente)
                .OrderBy(c => c.FechaCreacion)
                .Select(c => c.Id)
                .ToListAsync(cancellationToken);
        }

        int enviados = 0, fallidos = 0, omitidos = 0;

        foreach (var id in ids)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Un scope (y DbContext) por correo: la lectura siguiente siempre trae el estado actual (RF-NOT-12)
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var correo = await context.CorreosEnCola.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

            // RF-NOT-12: se reserva ANTES de enviar; sin la reserva guardada no se envía nada
            if (correo is null || !correo.Reservar(_reloj.GetUtcNow().UtcDateTime)
                || !await GuardarSiNadieMasCambioAsync(context, cancellationToken))
            {
                omitidos++;
                Console.WriteLine($"[{id}] Omitido: ya no está pendiente o lo está enviando otro procesador.");
                continue;
            }

            try
            {
                await _sender.EnviarAsync(correo.Destinatario, correo.Asunto, correo.Cuerpo, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                var mensaje = Sanitizar(ex);
                correo.Intentos++;
                correo.UltimoError = mensaje;
                correo.FechaUltimoIntento = _reloj.GetUtcNow().UtcDateTime;

                // RF-NOT-10: al agotar los intentos el correo queda Fallido y deja de reintentarse (sin borrarse)
                var agotado = correo.Intentos >= CorreoEnCola.MaxIntentos;
                if (agotado)
                {
                    correo.Estado = EstadoCorreo.Fallido;
                }

                correo.ReservadoHasta = null;
                await GuardarSiNadieMasCambioAsync(context, cancellationToken);

                fallidos++;
                Console.WriteLine($"[{id}] Falló el envío (intento {correo.Intentos}/{CorreoEnCola.MaxIntentos}){(agotado ? ": queda Fallido" : string.Empty)}: {mensaje}");
                continue;
            }

            correo.Estado = EstadoCorreo.Enviado;
            correo.FechaEnvio = _reloj.GetUtcNow().UtcDateTime;
            correo.FechaUltimoIntento = correo.FechaEnvio;
            correo.UltimoError = null;
            correo.ReservadoHasta = null;

            // Ya salió: se guarda aunque se pida cancelar, para no reenviarlo en la próxima ejecución
            var marcado = await GuardarSiNadieMasCambioAsync(context, CancellationToken.None);

            enviados++;
            Console.WriteLine($"[{id}] Enviado.{(marcado ? string.Empty : " (la reserva venció y otro procesador lo tomó)")}");
        }

        return new ResumenProceso(enviados, fallidos, omitidos);
    }

    // false = otro procesador cambió la reserva entre la lectura y el guardado
    private static async Task<bool> GuardarSiNadieMasCambioAsync(AppDbContext context, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    // Solo tipo y mensaje de la excepción: sin traza y sin la contraseña SMTP (RD-10)
    private string Sanitizar(Exception ex)
    {
        var texto = $"{ex.GetType().Name}: {ex.Message}";
        if (ex.InnerException is not null)
        {
            texto += $" -> {ex.InnerException.GetType().Name}: {ex.InnerException.Message}";
        }

        if (!string.IsNullOrEmpty(_secreto))
        {
            texto = texto.Replace(_secreto, "***", StringComparison.Ordinal);
        }

        texto = texto.ReplaceLineEndings(" ");
        return texto.Length > MaxLongitudError ? texto[..MaxLongitudError] : texto;
    }
}
