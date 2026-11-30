using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using WhatAreWeEating.Core.Auditoria;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using static WhatAreWeEating.Tests.AuditoriaPruebas;

namespace WhatAreWeEating.Tests;

/// <summary>Auditoría de la subida y eliminación de documentos (RF-AUD-03).</summary>
public sealed class AuditoriaDocumentosTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), $"waw-auditoria-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, recursive: true);
    }

    [Fact]
    public async Task Subir_UnDocumento_DejaUnRegistroQueParteDeInexistente()
    {
        // Preparar
        using var contexto = NuevoContexto();
        var duenoId = Guid.NewGuid();

        // Actuar
        var subida = await Servicio(contexto).SubirAsync(duenoId, "nota.txt", "text/plain", Bytes("hola"));

        // Verificar: los valores no incluyen la clave de almacenamiento
        var registro = Assert.Single(await contexto.RegistrosAuditoria.AsNoTracking().ToListAsync());
        ComprobarRegistro(registro, duenoId, AccionesAuditoria.SubirDocumento, EntidadesAuditadas.Documento,
            subida.Valor!.Id,
            new { existe = false },
            Valores(duenoId, eliminado: false));
    }

    [Fact]
    public async Task Eliminar_UnDocumentoAjenoComoAdministrador_RegistraQuienLoElimino()
    {
        // Preparar
        using var contexto = NuevoContexto();
        var duenoId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var id = (await Servicio(contexto).SubirAsync(duenoId, "nota.txt", "text/plain", Bytes("hola"))).Valor!.Id;

        // Actuar
        await Servicio(contexto).EliminarAsync(adminId, RolUsuario.Administrador, id);

        // Verificar
        var registro = Assert.Single(await contexto.RegistrosAuditoria.AsNoTracking()
            .Where(r => r.Accion == AccionesAuditoria.EliminarDocumento).ToListAsync());
        ComprobarRegistro(registro, adminId, AccionesAuditoria.EliminarDocumento, EntidadesAuditadas.Documento,
            id,
            Valores(duenoId, eliminado: false),
            Valores(duenoId, eliminado: true));
    }

    [Fact]
    public async Task Eliminar_SinPermiso_NoDejaRegistroDeEliminacion()
    {
        // Preparar
        using var contexto = NuevoContexto();
        var id = (await Servicio(contexto).SubirAsync(Guid.NewGuid(), "nota.txt", "text/plain", Bytes("hola"))).Valor!.Id;

        // Actuar
        await Servicio(contexto).EliminarAsync(Guid.NewGuid(), RolUsuario.Estandar, id);

        // Verificar
        Assert.False(await contexto.RegistrosAuditoria.AnyAsync(r => r.Accion == AccionesAuditoria.EliminarDocumento));
    }

    [Fact]
    public async Task Eliminar_CuandoOtraEliminacionTerminaAntesDeGuardar_RespondeNoEncontradoYDejaUnSoloRegistro()
    {
        // Preparar: la otra petición se completa entre la lectura y el guardado de esta
        using var baseDatos = new BaseSqlite();
        var dueno = NuevoUsuario();
        var documento = new Documento
        {
            Id = Guid.NewGuid(), Nombre = "nota.txt", Tipo = "text/plain", TamanoBytes = 4,
            FechaSubida = Ahora.UtcDateTime, PropietarioId = dueno.Id, ClaveAlmacenamiento = "clave"
        };
        using (var siembra = baseDatos.Contexto())
        {
            siembra.AddRange(dueno, documento);
            siembra.SaveChanges();
        }
        var carrera = new AntesDeGuardar(async () =>
        {
            using var otra = baseDatos.Contexto();
            await Servicio(otra).EliminarAsync(dueno.Id, RolUsuario.Estandar, documento.Id);
        });
        using var contexto = new AppDbContext(baseDatos.Opciones(carrera));

        // Actuar
        var segunda = await Servicio(contexto).EliminarAsync(dueno.Id, RolUsuario.Estandar, documento.Id);

        // Verificar
        using var lectura = baseDatos.Contexto();
        Assert.Equal(
            (ResultadoDocumento.NoEncontrado, 1),
            (segunda.Codigo, await lectura.RegistrosAuditoria.CountAsync()));
    }

    [Fact]
    public async Task Subir_CuandoElHistorialNoSePuedeEscribir_NoGuardaElDocumentoNiElArchivo()
    {
        // Preparar
        using var baseDatos = new BaseSqlite();
        var dueno = NuevoUsuario();
        using (var siembra = baseDatos.Contexto())
        {
            siembra.Add(dueno);
            siembra.SaveChanges();
        }
        baseDatos.HacerFallarElHistorial();
        using var contexto = baseDatos.Contexto();

        // Actuar
        var subida = await Servicio(contexto).SubirAsync(dueno.Id, "nota.txt", "text/plain", Bytes("hola"));

        // Verificar: rechazo controlado, sin fila en la base ni archivo en la carpeta
        using var lectura = baseDatos.Contexto();
        Assert.Equal(
            (ResultadoDocumento.AlmacenamientoNoDisponible, 0, 0),
            (subida.Codigo, await lectura.Documentos.CountAsync(),
                Directory.GetFiles(_carpeta, "*", SearchOption.AllDirectories).Length));
    }

    [Fact]
    public async Task Eliminar_CuandoElHistorialNoSePuedeEscribir_ElDocumentoSigueSinEliminar()
    {
        // Preparar
        using var baseDatos = new BaseSqlite();
        var dueno = NuevoUsuario();
        var documento = new Documento
        {
            Id = Guid.NewGuid(), Nombre = "nota.txt", Tipo = "text/plain", TamanoBytes = 4,
            FechaSubida = Ahora.UtcDateTime, PropietarioId = dueno.Id, ClaveAlmacenamiento = "clave"
        };
        using (var siembra = baseDatos.Contexto())
        {
            siembra.AddRange(dueno, documento);
            siembra.SaveChanges();
        }
        baseDatos.HacerFallarElHistorial();
        using var contexto = baseDatos.Contexto();

        // Actuar
        var eliminar = () => Servicio(contexto).EliminarAsync(dueno.Id, RolUsuario.Estandar, documento.Id);

        // Verificar
        var error = await Assert.ThrowsAsync<DbUpdateException>(eliminar);
        Assert.Contains("historial no disponible", error.InnerException!.Message);
        using var lectura = baseDatos.Contexto();
        var guardado = await lectura.Documentos.SingleAsync();
        Assert.Equal((false, (DateTime?)null), (guardado.Eliminado, guardado.FechaEliminacion));
    }

    [Fact]
    public async Task Subir_CuandoTampocoSePuedeBorrarElArchivo_DejaUnAvisoSoloConLaClaveYElTipoDeError()
    {
        // Preparar: antes de guardar, una carpeta ocupa el lugar del archivo (no se puede borrar) y el guardado falla
        var ruta = string.Empty;
        var fallo = new AntesDeGuardar(() =>
        {
            ruta = Assert.Single(Directory.GetFiles(_carpeta));
            File.Delete(ruta);
            Directory.CreateDirectory(ruta);
            throw new DbUpdateException("fallo provocado");
        });
        using var contexto = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).AddInterceptors(fallo).Options);
        var avisos = new AvisosCapturados();
        var servicio = new DocumentoService(contexto, new DocumentoOptions(_carpeta, 1024), new RelojFijo(),
            new AuditoriaService(contexto, new RelojFijo()), avisos);

        // Actuar
        await servicio.SubirAsync(Guid.NewGuid(), "nota-privada.txt", "text/plain", Bytes("hola"));

        // Verificar: el texto exacto descarta ruta, nombre original y contenido; no se adjunta la excepción
        var tipoError = Record.Exception(() => File.Delete(ruta))!.GetType().Name;
        Assert.Equal(
            (LogLevel.Warning,
                $"No se pudo borrar el archivo {Path.GetFileName(ruta)} tras una subida no completada ({tipoError}). " +
                "Puede haber quedado huérfano; revise el almacenamiento y la base antes de borrarlo.",
                (Exception?)null),
            Assert.Single(avisos.Entradas));
    }

    private static object Valores(Guid duenoId, bool eliminado) => new
    {
        existe = true, nombre = "nota.txt", tipo = "text/plain", tamanoBytes = 4, propietarioId = duenoId, eliminado
    };

    private static MemoryStream Bytes(string texto) => new(Encoding.UTF8.GetBytes(texto));

    private static AppDbContext NuevoContexto()
        => new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private DocumentoService Servicio(AppDbContext contexto)
        => new(contexto, new DocumentoOptions(_carpeta, 1024), new RelojFijo(), new AuditoriaService(contexto, new RelojFijo()));
}

/// <summary>Guarda en memoria lo que el servicio escribe en el log.</summary>
internal sealed class AvisosCapturados : ILogger<DocumentoService>
{
    public List<(LogLevel Nivel, string Mensaje, Exception? Error)> Entradas { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
        => Entradas.Add((logLevel, formatter(state, exception), exception));
}

/// <summary>Ejecuta una acción una sola vez, justo antes del primer guardado.</summary>
internal sealed class AntesDeGuardar(Func<Task> accion) : SaveChangesInterceptor
{
    private bool _ejecutada;

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (!_ejecutada)
        {
            _ejecutada = true;
            await accion();
        }

        return result;
    }
}
