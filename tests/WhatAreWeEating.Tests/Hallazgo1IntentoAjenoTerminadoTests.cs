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
/// Hallazgo H1: un procesador lee un correo y, antes de que guarde su reserva, otro lo reserva, intenta enviarlo y
/// termina. El otro deja ReservadoHasta vacío, como estaba: con solo ese token, el primero reservaba sin conflicto y
/// volvía a enviar (RF-NOT-12). La reserva debe fallar también si cambiaron el estado o los intentos.
/// </summary>
public class Hallazgo1IntentoAjenoTerminadoTests
{
    /// <summary>Cuenta las llamadas al servidor de correo; si se le pide, la primera falla.</summary>
    private sealed class Servidor(bool fallaElPrimero) : IEmailSender
    {
        public int Llamadas { get; private set; }

        public Task EnviarAsync(string destinatario, string asunto, string cuerpo, CancellationToken cancellationToken = default)
        {
            Llamadas++;
            return fallaElPrimero && Llamadas == 1
                ? Task.FromException(new InvalidOperationException("servidor caído"))
                : Task.CompletedTask;
        }
    }

    /// <summary>Entre la lectura del primer procesador y el guardado de su reserva, ejecuta al otro hasta el final.</summary>
    private sealed class AntesDeGuardarLaReserva(Func<Task> ejecutarElOtro) : SaveChangesInterceptor
    {
        private bool _hecho;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!_hecho)
            {
                _hecho = true;
                await ejecutarElOtro();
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

    /// <summary>Un correo pendiente y dos procesadores; el segundo corre entero antes de que reserve el primero.</summary>
    private static CorreoProcessor PrimerProcesadorAdelantadoPorOtro(Servidor servidor)
    {
        var nombreBase = Guid.NewGuid().ToString();
        var raiz = new InMemoryDatabaseRoot();
        var fabricaDelSegundo = Fabrica(nombreBase, raiz);
        using (var scope = fabricaDelSegundo.CreateScope())
        {
            var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            contexto.CorreosEnCola.Add(new CorreoEnCola { Id = Guid.NewGuid(), Destinatario = "ana@example.com", Asunto = "a", Cuerpo = "c" });
            contexto.SaveChanges();
        }

        var segundo = new CorreoProcessor(fabricaDelSegundo, servidor, string.Empty, TimeProvider.System);
        var interceptor = new AntesDeGuardarLaReserva(() => segundo.ProcesarAsync());
        return new CorreoProcessor(Fabrica(nombreBase, raiz, interceptor), servidor, string.Empty, TimeProvider.System);
    }

    // H1
    [Fact]
    public async Task Procesar_OtroEnvioElCorreoAntesDeLaReserva_NoLoVuelveAEnviar()
    {
        // Preparar
        var servidor = new Servidor(fallaElPrimero: false);
        var primero = PrimerProcesadorAdelantadoPorOtro(servidor);

        // Actuar
        await primero.ProcesarAsync();

        // Verificar
        Assert.Equal(1, servidor.Llamadas);
    }

    // H1
    [Fact]
    public async Task Procesar_OtroFalloAlEnviarAntesDeLaReserva_NoLoIntentaConDatosViejos()
    {
        // Preparar
        var servidor = new Servidor(fallaElPrimero: true);
        var primero = PrimerProcesadorAdelantadoPorOtro(servidor);

        // Actuar
        await primero.ProcesarAsync();

        // Verificar
        Assert.Equal(1, servidor.Llamadas);
    }
}
