using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Auditoria;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Core.Permisos;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using static WhatAreWeEating.Tests.AuditoriaPruebas;

namespace WhatAreWeEating.Tests;

/// <summary>Auditoría de la resolución de solicitudes de permiso (RF-AUD-02).</summary>
public class AuditoriaPermisosTests
{
    private const string Permiso = CatalogoPermisos.ConsultarDirectorio;

    [Fact]
    public async Task Aprobar_UnaSolicitudPendiente_DejaUnRegistroDePendienteAAplicada()
    {
        // Preparar
        using var contexto = NuevoContexto();
        var solicitud = Sembrar(contexto);
        var adminId = Guid.NewGuid();

        // Actuar
        await Servicio(contexto).AprobarAsync(adminId, solicitud.Id);

        // Verificar
        var registro = Assert.Single(await contexto.RegistrosAuditoria.AsNoTracking().ToListAsync());
        ComprobarRegistro(registro, adminId, AccionesAuditoria.AprobarSolicitud, EntidadesAuditadas.SolicitudPermiso,
            solicitud.Id,
            new { estado = "Pendiente", solicitanteId = solicitud.SolicitanteId, permiso = Permiso },
            new { estado = "Aplicada", solicitanteId = solicitud.SolicitanteId, permiso = Permiso });
    }

    [Fact]
    public async Task Rechazar_UnaSolicitudPendiente_DejaUnRegistroConElMotivo()
    {
        // Preparar
        using var contexto = NuevoContexto();
        var solicitud = Sembrar(contexto);
        var adminId = Guid.NewGuid();

        // Actuar
        await Servicio(contexto).RechazarAsync(adminId, solicitud.Id, "No corresponde");

        // Verificar
        var registro = Assert.Single(await contexto.RegistrosAuditoria.AsNoTracking().ToListAsync());
        ComprobarRegistro(registro, adminId, AccionesAuditoria.RechazarSolicitud, EntidadesAuditadas.SolicitudPermiso,
            solicitud.Id,
            new { estado = "Pendiente", solicitanteId = solicitud.SolicitanteId, permiso = Permiso, motivoRechazo = (string?)null },
            new { estado = "Rechazada", solicitanteId = solicitud.SolicitanteId, permiso = Permiso, motivoRechazo = "No corresponde" });
    }

    [Fact]
    public async Task Rechazar_SinMotivo_NoDejaRegistro()
    {
        // Preparar
        using var contexto = NuevoContexto();
        var solicitud = Sembrar(contexto);

        // Actuar
        await Servicio(contexto).RechazarAsync(Guid.NewGuid(), solicitud.Id, " ");

        // Verificar
        Assert.Empty(await contexto.RegistrosAuditoria.ToListAsync());
    }

    [Fact]
    public async Task Aprobar_CuandoElHistorialNoSePuedeEscribir_LaSolicitudSiguePendiente()
    {
        // Preparar
        using var baseDatos = new BaseSqlite();
        var solicitante = NuevoUsuario();
        var admin = NuevoUsuario(RolUsuario.Administrador);
        var solicitud = SolicitudPermiso.Crear(solicitante.Id, Permiso, Ahora.UtcDateTime);
        using (var siembra = baseDatos.Contexto())
        {
            siembra.AddRange(solicitante, admin, solicitud);
            siembra.SaveChanges();
        }
        baseDatos.HacerFallarElHistorial();
        using var contexto = baseDatos.Contexto();

        // Actuar
        var aprobar = () => Servicio(contexto).AprobarAsync(admin.Id, solicitud.Id);

        // Verificar: falla la operación completa; no cambia el estado ni se concede el permiso
        var error = await Assert.ThrowsAsync<DbUpdateException>(aprobar);
        Assert.Contains("historial no disponible", error.InnerException!.Message);
        using var lectura = baseDatos.Contexto();
        Assert.Equal(
            (EstadoSolicitudPermiso.Pendiente, 0),
            ((await lectura.SolicitudesPermiso.SingleAsync()).Estado, await lectura.PermisosConcedidos.CountAsync()));
    }

    [Fact]
    public async Task Rechazar_CuandoElHistorialNoSePuedeEscribir_LaSolicitudSiguePendiente()
    {
        // Preparar
        using var baseDatos = new BaseSqlite();
        var solicitante = NuevoUsuario();
        var admin = NuevoUsuario(RolUsuario.Administrador);
        var solicitud = SolicitudPermiso.Crear(solicitante.Id, Permiso, Ahora.UtcDateTime);
        using (var siembra = baseDatos.Contexto())
        {
            siembra.AddRange(solicitante, admin, solicitud);
            siembra.SaveChanges();
        }
        baseDatos.HacerFallarElHistorial();
        using var contexto = baseDatos.Contexto();

        // Actuar
        var rechazar = () => Servicio(contexto).RechazarAsync(admin.Id, solicitud.Id, "No corresponde");

        // Verificar: falla la operación completa; no queda nada de la resolución
        var error = await Assert.ThrowsAsync<DbUpdateException>(rechazar);
        Assert.Contains("historial no disponible", error.InnerException!.Message);
        using var lectura = baseDatos.Contexto();
        var guardada = await lectura.SolicitudesPermiso.SingleAsync();
        Assert.Equal(
            (EstadoSolicitudPermiso.Pendiente, (string?)null, (Guid?)null, (DateTime?)null),
            (guardada.Estado, guardada.MotivoRechazo, guardada.ResueltaPorId, guardada.FechaResolucion));
    }

    [Fact]
    public async Task Aprobar_CuandoOtraAprobacionTerminaAntesDeGuardar_RespondeTransicionNoPermitidaSinDuplicar()
    {
        // Preparar: en SQL Server la que pierde choca primero con el índice único del permiso concedido
        using var baseDatos = new BaseSqlite();
        var solicitante = NuevoUsuario();
        var admin = NuevoUsuario(RolUsuario.Administrador);
        var solicitud = SolicitudPermiso.Crear(solicitante.Id, Permiso, Ahora.UtcDateTime);
        using (var siembra = baseDatos.Contexto())
        {
            siembra.AddRange(solicitante, admin, solicitud);
            siembra.SaveChanges();
        }
        var carrera = new AntesDeGuardar(async () =>
        {
            using var otra = baseDatos.Contexto();
            await Servicio(otra).AprobarAsync(admin.Id, solicitud.Id);
        });
        using var contexto = new AppDbContext(baseDatos.Opciones(carrera));

        // Actuar
        var segunda = await Servicio(contexto).AprobarAsync(admin.Id, solicitud.Id);

        // Verificar
        using var lectura = baseDatos.Contexto();
        Assert.Equal(
            (ResultadoPermiso.TransicionNoPermitida, 1, 1),
            (segunda.Resultado, await lectura.PermisosConcedidos.CountAsync(), await lectura.RegistrosAuditoria.CountAsync()));
    }

    private static AppDbContext NuevoContexto()
        => new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static PermisoService Servicio(AppDbContext contexto)
        => new(contexto, new RelojFijo(), new AuditoriaService(contexto, new RelojFijo()));

    private static SolicitudPermiso Sembrar(AppDbContext contexto)
    {
        var solicitud = SolicitudPermiso.Crear(Guid.NewGuid(), Permiso, Ahora.UtcDateTime);
        contexto.SolicitudesPermiso.Add(solicitud);
        contexto.SaveChanges();
        return solicitud;
    }
}
