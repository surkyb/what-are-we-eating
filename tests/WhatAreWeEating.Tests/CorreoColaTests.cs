using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.MailWorker;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Reintentos limitados y estado Fallido de la cola de correos (RF-NOT-10, 11, 12). Solo cubre el camino de fallo:
/// el marcado como Enviado usa ExecuteUpdate, que la base en memoria no soporta (se comprueba contra SQL Server).
/// </summary>
public class CorreoColaTests
{
    private sealed class SenderQueFalla : IEmailSender
    {
        public int Llamadas { get; private set; }

        public Task EnviarAsync(string destinatario, string asunto, string cuerpo, CancellationToken cancellationToken = default)
        {
            Llamadas++;
            throw new InvalidOperationException("servidor de correo apagado clave-secreta");
        }
    }

    private static (CorreoProcessor Procesador, ServiceProvider Proveedor, SenderQueFalla Sender, Guid CorreoId) Armar()
    {
        var nombreBase = Guid.NewGuid().ToString();
        var servicios = new ServiceCollection();
        servicios.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(nombreBase));
        var proveedor = servicios.BuildServiceProvider();

        var id = Guid.NewGuid();
        using (var scope = proveedor.CreateScope())
        {
            var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            contexto.CorreosEnCola.Add(new CorreoEnCola { Id = id, Destinatario = "ana@example.com", Asunto = "a", Cuerpo = "c" });
            contexto.SaveChanges();
        }

        var sender = new SenderQueFalla();
        var procesador = new CorreoProcessor(proveedor.GetRequiredService<IServiceScopeFactory>(), sender, "clave-secreta");
        return (procesador, proveedor, sender, id);
    }

    private static CorreoEnCola Leer(ServiceProvider proveedor, Guid id)
    {
        using var scope = proveedor.CreateScope();
        return scope.ServiceProvider.GetRequiredService<AppDbContext>().CorreosEnCola.AsNoTracking().Single(c => c.Id == id);
    }

    // RF-NOT-10
    [Fact]
    public async Task Procesar_EnvioFalla_SigueEnPendienteConUnIntentoYElUltimoError()
    {
        // Preparar
        var (procesador, proveedor, _, id) = Armar();

        // Actuar
        await procesador.ProcesarAsync();

        // Verificar
        var correo = Leer(proveedor, id);
        Assert.Equal(EstadoCorreo.Pendiente, correo.Estado);
        Assert.Equal(1, correo.Intentos);
        Assert.NotNull(correo.FechaUltimoIntento);
        Assert.Contains("servidor de correo apagado", correo.UltimoError);
    }

    // RF-NOT-10, RF-NOT-13: el error guardado nunca lleva el secreto
    [Fact]
    public async Task Procesar_EnvioFalla_ElUltimoErrorNoContieneElSecreto()
    {
        // Preparar
        var (procesador, proveedor, _, id) = Armar();

        // Actuar
        await procesador.ProcesarAsync();

        // Verificar
        Assert.DoesNotContain("clave-secreta", Leer(proveedor, id).UltimoError);
    }

    // RF-NOT-10
    [Fact]
    public async Task Procesar_AlAgotarLosIntentos_QuedaFallidoYNoSeReintenta()
    {
        // Preparar
        var (procesador, proveedor, sender, id) = Armar();

        // Actuar
        for (var i = 0; i < CorreoEnCola.MaxIntentos + 2; i++)
        {
            await procesador.ProcesarAsync();
        }

        // Verificar
        var correo = Leer(proveedor, id);
        Assert.Equal(EstadoCorreo.Fallido, correo.Estado);
        Assert.Equal(CorreoEnCola.MaxIntentos, correo.Intentos);
        Assert.Equal(CorreoEnCola.MaxIntentos, sender.Llamadas);
        Assert.NotNull(correo.UltimoError);
    }

    // RF-NOT-11
    [Fact]
    public async Task ListarCola_FiltraPorEstadoYMuestraIntentosYError()
    {
        // Preparar
        var (procesador, proveedor, _, _) = Armar();
        for (var i = 0; i < CorreoEnCola.MaxIntentos; i++)
        {
            await procesador.ProcesarAsync();
        }

        using var scope = proveedor.CreateScope();
        var servicio = new CorreoAdminService(scope.ServiceProvider.GetRequiredService<AppDbContext>());

        // Actuar
        var fallidos = await servicio.ListarAsync(EstadoCorreo.Fallido);
        var pendientes = await servicio.ListarAsync(EstadoCorreo.Pendiente);

        // Verificar
        var fila = Assert.Single(fallidos);
        Assert.Equal(CorreoEnCola.MaxIntentos, fila.Intentos);
        Assert.NotNull(fila.UltimoError);
        Assert.Empty(pendientes);
    }
}
