using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.MailWorker;

namespace WhatAreWeEating.Tests;

/// <summary>Hallazgo H1: dos procesadores de la cola ejecutándose a la vez enviaban el mismo correo (RF-NOT-12).</summary>
public class Hallazgo1ColaSimultaneaTests
{
    /// <summary>Mientras "envía" el primer correo, arranca otro procesador: es el solape de dos ejecuciones.</summary>
    private sealed class SenderConSegundoProcesador : IEmailSender
    {
        private bool _yaSolapado;

        public int Entregas { get; private set; }
        public Func<Task>? DuranteElPrimerEnvio { get; set; }

        public async Task EnviarAsync(string destinatario, string asunto, string cuerpo, CancellationToken cancellationToken = default)
        {
            Entregas++;
            if (!_yaSolapado)
            {
                _yaSolapado = true;
                await DuranteElPrimerEnvio!();
            }
        }
    }

    // H1
    [Fact]
    public async Task Procesar_DosEjecucionesSimultaneas_EnvianElCorreoUnaSolaVez()
    {
        // Preparar
        var nombreBase = Guid.NewGuid().ToString();
        var servicios = new ServiceCollection();
        servicios.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(nombreBase));
        var proveedor = servicios.BuildServiceProvider();
        using (var scope = proveedor.CreateScope())
        {
            var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            contexto.CorreosEnCola.Add(new CorreoEnCola { Id = Guid.NewGuid(), Destinatario = "ana@example.com", Asunto = "a", Cuerpo = "c" });
            contexto.SaveChanges();
        }

        var fabrica = proveedor.GetRequiredService<IServiceScopeFactory>();
        var sender = new SenderConSegundoProcesador();
        var primero = new CorreoProcessor(fabrica, sender, string.Empty, TimeProvider.System);
        var segundo = new CorreoProcessor(fabrica, sender, string.Empty, TimeProvider.System);
        sender.DuranteElPrimerEnvio = () => segundo.ProcesarAsync();

        // Actuar: el código anterior además lanza aquí con la base en memoria; lo que se juzga son las entregas
        await Record.ExceptionAsync(() => primero.ProcesarAsync());

        // Verificar
        Assert.Equal(1, sender.Entregas);
    }
}
