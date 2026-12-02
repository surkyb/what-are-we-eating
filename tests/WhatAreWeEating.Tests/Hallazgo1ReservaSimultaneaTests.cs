using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.MailWorker;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Hallazgo H1: dos procesadores leen el mismo correo antes de que ninguno haya guardado su reserva. Ahí
/// Reservar() les dice que sí a los dos y lo único que impide el doble envío es que ReservadoHasta sea token de
/// concurrencia: solo uno consigue guardar la reserva (RF-NOT-12).
/// </summary>
public class Hallazgo1ReservaSimultaneaTests
{
    /// <summary>Anota las entregas. Si se le pide, deja el envío en curso hasta que la prueba lo suelte.</summary>
    private sealed class Entregas : IEmailSender
    {
        private int _total;

        public int Total => _total;
        public TaskCompletionSource Enviando { get; } = new();
        public TaskCompletionSource Soltar { get; } = new();

        public async Task EnviarAsync(string destinatario, string asunto, string cuerpo, CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _total) == 1)
            {
                Enviando.SetResult();
                await Soltar.Task;
            }
        }
    }

    /// <summary>Entre la lectura del primer procesador y el guardado de su reserva, deja actuar al otro.</summary>
    private sealed class AntesDeGuardarLaReserva(Func<Task> actuarElOtro) : SaveChangesInterceptor
    {
        private bool _hecho;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!_hecho)
            {
                _hecho = true;
                await actuarElOtro();
            }

            return result;
        }
    }

    private static IServiceScopeFactory Fabrica(string nombreBase, InMemoryDatabaseRoot raiz, IInterceptor? interceptor = null)
    {
        var servicios = new ServiceCollection();
        servicios.AddDbContext<AppDbContext>(o =>
        {
            o.UseInMemoryDatabase(nombreBase, raiz);
            if (interceptor is not null)
            {
                o.AddInterceptors(interceptor);
            }
        });
        return servicios.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
    }

    // H1
    [Fact]
    public async Task Procesar_DosProcesadoresLeenElCorreoAntesDeReservarlo_SoloUnoLoEnvia()
    {
        // Preparar: el segundo procesador reserva y queda enviando justo antes de que el primero guarde
        var nombreBase = Guid.NewGuid().ToString();
        var raiz = new InMemoryDatabaseRoot();
        var fabricaDelSegundo = Fabrica(nombreBase, raiz);
        using (var scope = fabricaDelSegundo.CreateScope())
        {
            var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            contexto.CorreosEnCola.Add(new CorreoEnCola { Id = Guid.NewGuid(), Destinatario = "ana@example.com", Asunto = "a", Cuerpo = "c" });
            contexto.SaveChanges();
        }

        var entregas = new Entregas();
        var segundo = new CorreoProcessor(fabricaDelSegundo, entregas, string.Empty, TimeProvider.System);
        Task ejecucionDelSegundo = Task.CompletedTask;
        var interceptor = new AntesDeGuardarLaReserva(async () =>
        {
            ejecucionDelSegundo = segundo.ProcesarAsync();
            await Task.WhenAny(entregas.Enviando.Task, ejecucionDelSegundo);
        });
        var primero = new CorreoProcessor(Fabrica(nombreBase, raiz, interceptor), entregas, string.Empty, TimeProvider.System);

        // Actuar
        await primero.ProcesarAsync();
        entregas.Soltar.SetResult();
        await ejecucionDelSegundo;

        // Verificar
        Assert.Equal(1, entregas.Total);
    }
}
