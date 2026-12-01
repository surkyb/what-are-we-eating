using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Auditoria;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Core.Services;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using static WhatAreWeEating.Tests.AuditoriaPruebas;

namespace WhatAreWeEating.Tests;

/// <summary>Auditoría del cambio de rol, la desactivación y la reactivación (RF-AUD-04).</summary>
public sealed class AuditoriaUsuariosTests : IDisposable
{
    private readonly BaseSqlite _base = new();
    private readonly Usuario _admin = NuevoUsuario(RolUsuario.Administrador);

    public void Dispose() => _base.Dispose();

    [Fact]
    public async Task CambiarRol_DeUnUsuario_RegistraElRolAnteriorYElNuevo()
    {
        // Preparar
        var usuario = Sembrar(NuevoUsuario());
        using var contexto = _base.Contexto();

        // Actuar
        await Servicio(contexto).CambiarRolAsync(_admin.Id, usuario.Id, RolUsuario.Administrador);

        // Verificar
        ComprobarRegistro(await UnicoRegistroAsync(), _admin.Id, AccionesAuditoria.CambiarRol,
            EntidadesAuditadas.Usuario, usuario.Id, new { rol = "Estandar" }, new { rol = "Administrador" });
    }

    [Fact]
    public async Task Desactivar_UnUsuarioActivo_RegistraDeActivoADesactivado()
    {
        // Preparar
        var usuario = Sembrar(NuevoUsuario());
        using var contexto = _base.Contexto();

        // Actuar
        await Servicio(contexto).DesactivarAsync(_admin.Id, usuario.Id);

        // Verificar
        ComprobarRegistro(await UnicoRegistroAsync(), _admin.Id, AccionesAuditoria.DesactivarUsuario,
            EntidadesAuditadas.Usuario, usuario.Id,
            new { estadoCuenta = "Activo" }, new { estadoCuenta = "Desactivado" });
    }

    [Fact]
    public async Task Desactivar_UnUsuarioNuncaActivado_RegistraDePendienteADesactivado()
    {
        // Preparar: Activo ya es false, pero la desactivación impide activarlo
        var usuario = Sembrar(NuevoUsuario(activo: false));
        using var contexto = _base.Contexto();

        // Actuar
        await Servicio(contexto).DesactivarAsync(_admin.Id, usuario.Id);

        // Verificar
        ComprobarRegistro(await UnicoRegistroAsync(), _admin.Id, AccionesAuditoria.DesactivarUsuario,
            EntidadesAuditadas.Usuario, usuario.Id,
            new { estadoCuenta = "PendienteActivacion" }, new { estadoCuenta = "Desactivado" });
    }

    [Fact]
    public async Task Reactivar_UnUsuarioDesactivado_RegistraDeDesactivadoAActivo()
    {
        // Preparar
        var desactivado = NuevoUsuario(activo: false);
        desactivado.FechaActivacion = Ahora.UtcDateTime.AddDays(-1);
        var usuario = Sembrar(desactivado);
        using var contexto = _base.Contexto();

        // Actuar
        await Servicio(contexto).ReactivarAsync(_admin.Id, usuario.Id);

        // Verificar
        ComprobarRegistro(await UnicoRegistroAsync(), _admin.Id, AccionesAuditoria.ReactivarUsuario,
            EntidadesAuditadas.Usuario, usuario.Id,
            new { estadoCuenta = "Desactivado" }, new { estadoCuenta = "Activo" });
    }

    [Fact]
    public async Task CambiarRol_AlRolQueYaTiene_NoDejaRegistro()
    {
        // Preparar
        var usuario = Sembrar(NuevoUsuario());
        using var contexto = _base.Contexto();

        // Actuar
        var resultado = await Servicio(contexto).CambiarRolAsync(_admin.Id, usuario.Id, RolUsuario.Estandar);

        // Verificar
        Assert.Equal((ResultadoAdmin.Ok, 0), (resultado.Resultado, await ContarRegistrosAsync()));
    }

    [Fact]
    public async Task Reactivar_UnUsuarioActivo_NoDejaRegistro()
    {
        // Preparar
        var usuario = Sembrar(NuevoUsuario());
        using var contexto = _base.Contexto();

        // Actuar
        await Servicio(contexto).ReactivarAsync(_admin.Id, usuario.Id);

        // Verificar
        Assert.Equal(0, await ContarRegistrosAsync());
    }

    [Fact]
    public async Task Desactivar_UnUsuarioYaDesactivado_NoDejaRegistro()
    {
        // Preparar
        var desactivado = NuevoUsuario(activo: false);
        desactivado.FechaActivacion = Ahora.UtcDateTime.AddDays(-1);
        var usuario = Sembrar(desactivado);
        using var contexto = _base.Contexto();

        // Actuar
        await Servicio(contexto).DesactivarAsync(_admin.Id, usuario.Id);

        // Verificar
        Assert.Equal(0, await ContarRegistrosAsync());
    }

    [Fact]
    public async Task CambiarRol_CuandoOtroCambioTerminaAntesDeGuardar_RespondeConflictoYDejaUnSoloRegistro()
    {
        // Preparar: otra petición se completa entre la lectura y el guardado de esta
        var usuario = Sembrar(NuevoUsuario());
        var carrera = new AntesDeGuardar(async () =>
        {
            using var otra = _base.Contexto();
            await Servicio(otra).CambiarRolAsync(_admin.Id, usuario.Id, RolUsuario.Administrador);
        });
        using var contexto = new AppDbContext(_base.Opciones(carrera));

        // Actuar
        var segunda = await Servicio(contexto).CambiarRolAsync(_admin.Id, usuario.Id, RolUsuario.Administrador);

        // Verificar
        Assert.Equal((ResultadoAdmin.OperacionNoPermitida, 1), (segunda.Resultado, await ContarRegistrosAsync()));
    }

    [Fact]
    public async Task CambiarRol_CuandoUnaDesactivacionTerminaAntesDeGuardar_RespondeConflicto()
    {
        // Preparar
        var usuario = Sembrar(NuevoUsuario());
        var carrera = new AntesDeGuardar(async () =>
        {
            using var otra = _base.Contexto();
            await Servicio(otra).DesactivarAsync(_admin.Id, usuario.Id);
        });
        using var contexto = new AppDbContext(_base.Opciones(carrera));

        // Actuar
        var cambio = await Servicio(contexto).CambiarRolAsync(_admin.Id, usuario.Id, RolUsuario.Administrador);

        // Verificar: solo queda el registro de la desactivación
        Assert.Equal((ResultadoAdmin.OperacionNoPermitida, 1), (cambio.Resultado, await ContarRegistrosAsync()));
    }

    [Fact]
    public async Task CambiarRol_CuandoUnaReactivacionTerminaAntesDeGuardar_RespondeConflicto()
    {
        // Preparar
        var desactivado = NuevoUsuario(activo: false);
        desactivado.FechaActivacion = Ahora.UtcDateTime.AddDays(-1);
        var usuario = Sembrar(desactivado);
        var carrera = new AntesDeGuardar(async () =>
        {
            using var otra = _base.Contexto();
            await Servicio(otra).ReactivarAsync(_admin.Id, usuario.Id);
        });
        using var contexto = new AppDbContext(_base.Opciones(carrera));

        // Actuar
        var cambio = await Servicio(contexto).CambiarRolAsync(_admin.Id, usuario.Id, RolUsuario.Administrador);

        // Verificar: solo queda el registro de la reactivación
        Assert.Equal((ResultadoAdmin.OperacionNoPermitida, 1), (cambio.Resultado, await ContarRegistrosAsync()));
    }

    [Fact]
    public async Task CambiarRol_CuandoLaActivacionDeLaCuentaTerminaAntesDeGuardar_RespondeConflicto()
    {
        // Preparar
        const string codigo = "codigo-de-activacion-de-prueba";
        var usuario = Sembrar(NuevoUsuario(activo: false));
        using (var siembra = _base.Contexto())
        {
            siembra.TokensUnUso.Add(new TokenUnUso
            {
                Id = Guid.NewGuid(), UsuarioId = usuario.Id, Tipo = TipoToken.Activacion,
                TokenHash = new TokenService().HashToken(codigo), FechaVencimiento = DateTime.UtcNow.AddHours(1)
            });
            siembra.SaveChanges();
        }
        var carrera = new AntesDeGuardar(async () =>
        {
            using var otra = _base.Contexto();
            await Autenticacion(otra).ActivarCuentaAsync(codigo);
        });
        using var contexto = new AppDbContext(_base.Opciones(carrera));

        // Actuar
        var cambio = await Servicio(contexto).CambiarRolAsync(_admin.Id, usuario.Id, RolUsuario.Administrador);

        // Verificar: la activación no se audita y el cambio rechazado tampoco deja registro
        Assert.Equal((ResultadoAdmin.OperacionNoPermitida, 0), (cambio.Resultado, await ContarRegistrosAsync()));
    }

    [Fact]
    public async Task CambiarRol_CuandoElHistorialNoSePuedeEscribir_ConservaElRol()
    {
        // Preparar
        var usuario = Sembrar(NuevoUsuario());
        _base.HacerFallarElHistorial();
        using var contexto = _base.Contexto();

        // Actuar
        var cambiar = () => Servicio(contexto).CambiarRolAsync(_admin.Id, usuario.Id, RolUsuario.Administrador);

        // Verificar
        var error = await Assert.ThrowsAsync<DbUpdateException>(cambiar);
        Assert.Contains("historial no disponible", error.InnerException!.Message);
        Assert.Equal(RolUsuario.Estandar, (await GuardadoAsync(usuario.Id)).Rol);
    }

    [Fact]
    public async Task Desactivar_CuandoElHistorialNoSePuedeEscribir_LaCuentaYSuSesionSiguenActivas()
    {
        // Preparar
        var usuario = Sembrar(NuevoUsuario());
        using (var siembra = _base.Contexto())
        {
            siembra.Sesiones.Add(new Sesion
            {
                Id = Guid.NewGuid(), UsuarioId = usuario.Id, FechaEmision = Ahora.UtcDateTime,
                FechaExpiracion = Ahora.UtcDateTime.AddHours(1), Revocada = false
            });
            siembra.SaveChanges();
        }
        _base.HacerFallarElHistorial();
        using var contexto = _base.Contexto();

        // Actuar
        var desactivar = () => Servicio(contexto).DesactivarAsync(_admin.Id, usuario.Id);

        // Verificar
        var error = await Assert.ThrowsAsync<DbUpdateException>(desactivar);
        Assert.Contains("historial no disponible", error.InnerException!.Message);
        using var lectura = _base.Contexto();
        Assert.Equal(
            (true, false),
            ((await GuardadoAsync(usuario.Id)).Activo, (await lectura.Sesiones.SingleAsync()).Revocada));
    }

    [Fact]
    public async Task Reactivar_CuandoElHistorialNoSePuedeEscribir_LaCuentaSigueDesactivada()
    {
        // Preparar
        var desactivado = NuevoUsuario(activo: false);
        desactivado.FechaActivacion = Ahora.UtcDateTime.AddDays(-1);
        var usuario = Sembrar(desactivado);
        _base.HacerFallarElHistorial();
        using var contexto = _base.Contexto();

        // Actuar
        var reactivar = () => Servicio(contexto).ReactivarAsync(_admin.Id, usuario.Id);

        // Verificar
        var error = await Assert.ThrowsAsync<DbUpdateException>(reactivar);
        Assert.Contains("historial no disponible", error.InnerException!.Message);
        Assert.False((await GuardadoAsync(usuario.Id)).Activo);
    }

    private static AuthService Autenticacion(AppDbContext contexto)
        => new(contexto, new PasswordHasher(), new PasswordValidator(), new EmailValidator(), new TokenService(),
            new SesionService(contexto, new PasswordHasher(), null!, new RelojFijo()), new AuditoriaService(contexto, new RelojFijo()), new RelojFijo());

    private async Task<Usuario> GuardadoAsync(Guid usuarioId)
    {
        using var lectura = _base.Contexto();
        return await lectura.Usuarios.AsNoTracking().SingleAsync(u => u.Id == usuarioId);
    }

    private Usuario Sembrar(Usuario usuario)
    {
        using var contexto = _base.Contexto();
        contexto.Usuarios.AddRange(_admin, usuario);
        contexto.SaveChanges();
        return usuario;
    }

    private static UsuarioAdminService Servicio(AppDbContext contexto)
        // La revocación de sesiones no usa las opciones JWT
        => new(contexto, new SesionService(contexto, new PasswordHasher(), null!, new RelojFijo()), new TokenService(),
            new AuditoriaService(contexto, new RelojFijo()), new RelojFijo());

    private async Task<RegistroAuditoria> UnicoRegistroAsync()
    {
        using var lectura = _base.Contexto();
        return Assert.Single(await lectura.RegistrosAuditoria.ToListAsync());
    }

    private async Task<int> ContarRegistrosAsync()
    {
        using var lectura = _base.Contexto();
        return await lectura.RegistrosAuditoria.CountAsync();
    }
}
