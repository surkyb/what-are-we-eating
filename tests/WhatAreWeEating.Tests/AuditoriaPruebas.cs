using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Infrastructure;

namespace WhatAreWeEating.Tests;

/// <summary>Apoyo común de las pruebas de auditoría.</summary>
internal static class AuditoriaPruebas
{
    public static readonly DateTimeOffset Ahora = new(2026, 11, 15, 14, 30, 0, TimeSpan.Zero);

    /// <summary>Comprueba los siete datos de RF-AUD-01; los valores se interpretan como JSON, con sus claves exactas.</summary>
    public static void ComprobarRegistro(
        RegistroAuditoria registro, Guid actorId, string accion, string entidad, Guid entidadId,
        object valorAnterior, object valorNuevo)
    {
        Assert.Equal(
            (actorId, accion, entidad, entidadId, Ahora.UtcDateTime),
            (registro.UsuarioActorId, registro.Accion, registro.Entidad, registro.EntidadId, registro.Fecha));
        ComprobarJson(valorAnterior, registro.ValorAnterior);
        ComprobarJson(valorNuevo, registro.ValorNuevo);
    }

    private static void ComprobarJson(object esperado, string obtenido)
        => Assert.True(
            JsonNode.DeepEquals(JsonSerializer.SerializeToNode(esperado), JsonNode.Parse(obtenido)),
            $"Esperado: {JsonSerializer.Serialize(esperado)}\nObtenido: {obtenido}");

    public static Usuario NuevoUsuario(RolUsuario rol = RolUsuario.Estandar, bool activo = true) => new()
    {
        Id = Guid.NewGuid(),
        Nombre = "Prueba",
        Correo = $"{Guid.NewGuid():N}@example.com",
        PasswordHash = "hash-de-prueba",
        Rol = rol,
        Activo = activo,
        FechaActivacion = activo ? Ahora.UtcDateTime.AddDays(-1) : null
    };

    internal sealed class RelojFijo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Ahora;
    }
}

/// <summary>
/// SQLite en memoria para lo que la base InMemory no soporta: transacciones reales, guardados atómicos y
/// ExecuteUpdate. No sustituye la comprobación contra SQL Server.
/// </summary>
internal sealed class BaseSqlite : IDisposable
{
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    public BaseSqlite()
    {
        _conexion.Open();
        using var contexto = Contexto();
        contexto.Database.EnsureCreated();
    }

    public DbContextOptions<AppDbContext> Opciones(params Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor[] interceptores)
        => new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conexion)
            .ReplaceService<IModelCustomizer, ModeloParaSqlite>()
            .AddInterceptors(interceptores).Options;

    public AppDbContext Contexto() => new(Opciones());

    /// <summary>Hace que la base rechace toda inserción en el historial, como un fallo real de escritura.</summary>
    public void HacerFallarElHistorial()
    {
        using var contexto = Contexto();
        contexto.Database.ExecuteSqlRaw(
            "CREATE TRIGGER FallaHistorial BEFORE INSERT ON RegistrosAuditoria BEGIN SELECT RAISE(ABORT, 'historial no disponible'); END;");
    }

    public void Dispose() => _conexion.Dispose();

    // SQLite no genera rowversion como SQL Server: se le da un valor inicial. No se actualiza al modificar la fila,
    // así que la concurrencia de las solicitudes no se prueba aquí.
    private sealed class ModeloParaSqlite(ModelCustomizerDependencies dependencias) : RelationalModelCustomizer(dependencias)
    {
        public override void Customize(ModelBuilder modelBuilder, DbContext context)
        {
            base.Customize(modelBuilder, context);
            modelBuilder.Entity<SolicitudPermiso>().Property(s => s.RowVersion).HasDefaultValueSql("randomblob(8)");
        }
    }
}
