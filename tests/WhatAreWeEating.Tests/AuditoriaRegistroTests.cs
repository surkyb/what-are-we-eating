using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;

namespace WhatAreWeEating.Tests;

/// <summary>Registro y protección del historial de auditoría (RF-AUD-01, RF-AUD-06).</summary>
public class AuditoriaRegistroTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 11, 15, 14, 30, 0, TimeSpan.Zero);

    [Fact]
    public async Task Registrar_AlGuardarLaOperacion_PersisteTodosLosDatosDelRegistro()
    {
        // Preparar
        var nombreBase = Guid.NewGuid().ToString();
        var actorId = Guid.NewGuid();
        var entidadId = Guid.NewGuid();
        using var contexto = CrearContexto(nombreBase);
        Registrar(contexto, actorId, entidadId);

        // Actuar
        await contexto.SaveChangesAsync();

        // Verificar
        using var lectura = CrearContexto(nombreBase);
        var registro = Assert.Single(await lectura.RegistrosAuditoria.ToListAsync());
        Assert.Equal(
            (actorId, "AccionDePrueba", "EntidadDePrueba", entidadId, Ahora.UtcDateTime, DateTimeKind.Utc),
            (registro.UsuarioActorId, registro.Accion, registro.Entidad, registro.EntidadId, registro.Fecha, registro.Fecha.Kind));
        Assert.Equal("Estandar", Leer(registro.ValorAnterior, "rol"));
        Assert.Equal("Administrador", Leer(registro.ValorNuevo, "rol"));
    }

    [Fact]
    public async Task Registrar_SinQueLaOperacionGuarde_NoPersisteNingunRegistro()
    {
        // Preparar
        var nombreBase = Guid.NewGuid().ToString();
        using var contexto = CrearContexto(nombreBase);

        // Actuar
        Registrar(contexto, Guid.NewGuid(), Guid.NewGuid());

        // Verificar
        using var lectura = CrearContexto(nombreBase);
        Assert.Empty(await lectura.RegistrosAuditoria.ToListAsync());
    }

    [Fact]
    public async Task Registrar_ConTextoConEnie_LoGuardaSinSecuenciasDeEscape()
    {
        // Preparar
        using var contexto = CrearContexto(Guid.NewGuid().ToString());
        var servicio = new AuditoriaService(contexto, new RelojFijo());

        // Actuar
        servicio.Registrar(Guid.NewGuid(), "AccionDePrueba", "EntidadDePrueba", Guid.NewGuid(),
            Valores("nombre", "Receta de piña"), Valores("nombre", "Receta de piña"));
        await contexto.SaveChangesAsync();

        // Verificar
        Assert.Contains("piña", (await contexto.RegistrosAuditoria.SingleAsync()).ValorNuevo);
    }

    [Fact]
    public void Crear_SinUsuarioQueActuo_RechazaElRegistro()
    {
        // Preparar
        var sinActor = Guid.Empty;

        // Actuar
        var crear = () => RegistroAuditoria.Crear(
            sinActor, "Accion", "Entidad", Guid.NewGuid(), Ahora.UtcDateTime, "{}", "{}");

        // Verificar
        Assert.Throws<ArgumentException>(crear);
    }

    [Fact]
    public void Crear_ConAccionMasLargaQueSuColumna_RechazaElRegistro()
    {
        // Preparar
        var accion = new string('x', RegistroAuditoria.LongitudMaximaAccion + 1);

        // Actuar
        var crear = () => RegistroAuditoria.Crear(
            Guid.NewGuid(), accion, "Entidad", Guid.NewGuid(), Ahora.UtcDateTime, "{}", "{}");

        // Verificar
        Assert.Throws<ArgumentException>(crear);
    }

    [Fact]
    public async Task GuardarCambios_ConUnRegistroModificado_SeRechaza()
    {
        // Preparar
        using var contexto = await CrearContextoConUnRegistroAsync();
        var registro = await contexto.RegistrosAuditoria.SingleAsync();
        contexto.Entry(registro).Property(r => r.Accion).CurrentValue = "Alterada";

        // Actuar
        var guardar = () => contexto.SaveChangesAsync();

        // Verificar
        await Assert.ThrowsAsync<InvalidOperationException>(guardar);
    }

    [Fact]
    public async Task GuardarCambios_ConUnRegistroEliminado_SeRechaza()
    {
        // Preparar
        using var contexto = await CrearContextoConUnRegistroAsync();
        contexto.RegistrosAuditoria.Remove(await contexto.RegistrosAuditoria.SingleAsync());

        // Actuar
        var guardar = () => contexto.SaveChangesAsync();

        // Verificar
        await Assert.ThrowsAsync<InvalidOperationException>(guardar);
    }

    [Fact]
    public async Task GuardarCambiosSincrono_ConUnRegistroEliminado_SeRechaza()
    {
        // Preparar
        using var contexto = await CrearContextoConUnRegistroAsync();
        contexto.RegistrosAuditoria.Remove(await contexto.RegistrosAuditoria.SingleAsync());

        // Actuar
        Action guardar = () => contexto.SaveChanges();

        // Verificar
        Assert.Throws<InvalidOperationException>(guardar);
    }

    private static async Task<AppDbContext> CrearContextoConUnRegistroAsync()
    {
        var contexto = CrearContexto(Guid.NewGuid().ToString());
        Registrar(contexto, Guid.NewGuid(), Guid.NewGuid());
        await contexto.SaveChangesAsync();
        return contexto;
    }

    private static AppDbContext CrearContexto(string nombreBase)
        => new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(nombreBase).Options);

    private static void Registrar(AppDbContext contexto, Guid actorId, Guid entidadId)
        => new AuditoriaService(contexto, new RelojFijo()).Registrar(
            actorId, "AccionDePrueba", "EntidadDePrueba", entidadId,
            Valores("rol", RolUsuario.Estandar), Valores("rol", RolUsuario.Administrador));

    private static Dictionary<string, object?> Valores(string clave, object? valor) => new() { [clave] = valor };

    private static string? Leer(string json, string clave)
    {
        using var documento = JsonDocument.Parse(json);
        return documento.RootElement.GetProperty(clave).GetString();
    }

    private sealed class RelojFijo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Ahora;
    }
}
