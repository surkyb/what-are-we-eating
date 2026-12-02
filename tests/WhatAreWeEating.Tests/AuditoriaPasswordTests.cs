using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Auditoria;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Services;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using static WhatAreWeEating.Tests.AuditoriaPruebas;

namespace WhatAreWeEating.Tests;

/// <summary>Auditoría de los restablecimientos de contraseña, propios y forzados (RF-AUD-05).</summary>
public sealed class AuditoriaPasswordTests : IDisposable
{
    private const string PasswordActual = "Actual12345";
    private const string PasswordNueva = "Nueva123456";

    private readonly BaseSqlite _base = new();
    private readonly Usuario _admin = NuevoUsuario(RolUsuario.Administrador);
    private readonly Usuario _usuario = NuevoUsuario();

    public AuditoriaPasswordTests()
    {
        _usuario.PasswordHash = new PasswordHasher().HashPassword(PasswordActual);
        using var siembra = _base.Contexto();
        siembra.Usuarios.AddRange(_admin, _usuario);
        siembra.SaveChanges();
    }

    public void Dispose() => _base.Dispose();

    [Fact]
    public async Task Forzar_UnRestablecimiento_RegistraAlAdministradorComoIniciador()
    {
        // Preparar
        using var contexto = _base.Contexto();

        // Actuar
        await Administracion(contexto).ForzarRestablecimientoAsync(_admin.Id, _usuario.Id);

        // Verificar
        ComprobarRegistro(await UnicoRegistroAsync(), _admin.Id, AccionesAuditoria.ForzarRestablecimientoPassword,
            EntidadesAuditadas.Usuario, _usuario.Id,
            new { credencial = "no registrada" },
            new { credencial = "invalidada", iniciadoPor = "Administrador" });
    }

    [Fact]
    public async Task Restablecer_ConUnCodigoPedidoPorElUsuario_RegistraLaCuentaComoActorYOrigenPropio()
    {
        // Preparar
        var codigo = await PedirCodigoAsync();
        using var contexto = _base.Contexto();

        // Actuar
        await Autenticacion(contexto).RestablecerPasswordAsync(codigo, PasswordNueva);

        // Verificar
        ComprobarRegistro(await UnicoRegistroAsync(), _usuario.Id, AccionesAuditoria.RestablecerPassword,
            EntidadesAuditadas.Usuario, _usuario.Id,
            new { credencial = "no registrada" },
            new { credencial = "reemplazada", iniciadoPor = "Propio" });
    }

    [Fact]
    public async Task Restablecer_ConUnCodigoForzado_RegistraQueLoInicioElAdministrador()
    {
        // Preparar
        using (var previo = _base.Contexto())
        {
            await Administracion(previo).ForzarRestablecimientoAsync(_admin.Id, _usuario.Id);
        }
        var codigo = await UltimoCodigoAsync();
        using var contexto = _base.Contexto();

        // Actuar
        await Autenticacion(contexto).RestablecerPasswordAsync(codigo, PasswordNueva);

        // Verificar
        var registro = await RegistroDeAsync(AccionesAuditoria.RestablecerPassword);
        ComprobarRegistro(registro, _usuario.Id, AccionesAuditoria.RestablecerPassword,
            EntidadesAuditadas.Usuario, _usuario.Id,
            new { credencial = "no registrada" },
            new { credencial = "reemplazada", iniciadoPor = "Administrador" });
    }

    [Fact]
    public async Task Restablecer_ConUnCodigoSinOrigenGuardado_RegistraOrigenDesconocido()
    {
        // Preparar: un código creado antes de que se guardara el origen
        var codigo = await PedirCodigoAsync();
        using (var anterior = _base.Contexto())
        {
            (await anterior.TokensUnUso.SingleAsync()).Origen = null;
            await anterior.SaveChangesAsync();
        }
        using var contexto = _base.Contexto();

        // Actuar
        await Autenticacion(contexto).RestablecerPasswordAsync(codigo, PasswordNueva);

        // Verificar
        ComprobarRegistro(await UnicoRegistroAsync(), _usuario.Id, AccionesAuditoria.RestablecerPassword,
            EntidadesAuditadas.Usuario, _usuario.Id,
            new { credencial = "no registrada" },
            new { credencial = "reemplazada", iniciadoPor = "Desconocido" });
    }

    [Fact]
    public async Task Restablecimientos_ForzadoYCompletado_NoGuardanContrasenasCodigosNiHashes()
    {
        // Preparar
        var secretos = new List<string> { PasswordActual, PasswordNueva, _usuario.PasswordHash };
        using (var previo = _base.Contexto())
        {
            await Administracion(previo).ForzarRestablecimientoAsync(_admin.Id, _usuario.Id);
        }
        var codigo = await UltimoCodigoAsync();
        secretos.Add(codigo);
        secretos.Add(new TokenService().HashToken(codigo));
        secretos.Add(await HashActualAsync());

        // Actuar
        using (var contexto = _base.Contexto())
        {
            await Autenticacion(contexto).RestablecerPasswordAsync(codigo, PasswordNueva);
        }
        secretos.Add(await HashActualAsync());

        // Verificar: se revisa todo el texto guardado en los dos registros
        using var lectura = _base.Contexto();
        var registros = await lectura.RegistrosAuditoria.ToListAsync();
        Assert.Equal(2, registros.Count);
        var texto = string.Join("\n", registros.Select(r => $"{r.Accion}|{r.Entidad}|{r.ValorAnterior}|{r.ValorNuevo}"));
        Assert.All(secretos, secreto => Assert.DoesNotContain(secreto, texto));
    }

    [Fact]
    public async Task PedirCodigo_SinCompletarElRestablecimiento_NoDejaRegistro()
    {
        // Preparar
        using var contexto = _base.Contexto();

        // Actuar
        await Autenticacion(contexto).SolicitarRecuperacionAsync(_usuario.Correo);

        // Verificar
        Assert.Equal(0, await contexto.RegistrosAuditoria.CountAsync());
    }

    [Fact]
    public async Task CambiarPassword_ConSesion_NoDejaRegistroDeRestablecimiento()
    {
        // Preparar
        using var contexto = _base.Contexto();

        // Actuar
        var (exito, _) = await Autenticacion(contexto).CambiarPasswordAsync(_usuario.Id, PasswordActual, PasswordNueva);

        // Verificar
        Assert.Equal((true, 0), (exito, await contexto.RegistrosAuditoria.CountAsync()));
    }

    [Fact]
    public async Task Forzar_CuandoElHistorialNoSePuedeEscribir_NoCambiaLaContrasenaNiEncolaCodigo()
    {
        // Preparar
        _base.HacerFallarElHistorial();
        using var contexto = _base.Contexto();

        // Actuar
        var forzar = () => Administracion(contexto).ForzarRestablecimientoAsync(_admin.Id, _usuario.Id);

        // Verificar
        var error = await Assert.ThrowsAsync<DbUpdateException>(forzar);
        Assert.Contains("historial no disponible", error.InnerException!.Message);
        using var lectura = _base.Contexto();
        Assert.Equal(
            (_usuario.PasswordHash, 0, 0),
            (await HashActualAsync(), await lectura.TokensUnUso.CountAsync(), await lectura.CorreosEnCola.CountAsync()));
    }

    [Fact]
    public async Task Restablecer_CuandoElHistorialNoSePuedeEscribir_ConservaLaContrasenaYElCodigoSinUsar()
    {
        // Preparar: el código se consume antes del guardado, dentro de la misma transacción
        var codigo = await PedirCodigoAsync();
        _base.HacerFallarElHistorial();
        using var contexto = _base.Contexto();

        // Actuar
        var restablecer = () => Autenticacion(contexto).RestablecerPasswordAsync(codigo, PasswordNueva);

        // Verificar
        var error = await Assert.ThrowsAsync<DbUpdateException>(restablecer);
        Assert.Contains("historial no disponible", error.InnerException!.Message);
        using var lectura = _base.Contexto();
        Assert.Equal(
            (_usuario.PasswordHash, false),
            (await HashActualAsync(), (await lectura.TokensUnUso.SingleAsync()).Usado));
    }

    private static SesionService Sesiones(AppDbContext contexto)
        // La revocación de sesiones no usa las opciones JWT
        => new(contexto, new PasswordHasher(), null!, new RelojFijo());

    private static UsuarioAdminService Administracion(AppDbContext contexto)
        => new(contexto, Sesiones(contexto), new TokenService(), new AuditoriaService(contexto, new RelojFijo()), new RelojFijo());

    private static AuthService Autenticacion(AppDbContext contexto)
        => new(contexto, new PasswordHasher(), new PasswordValidator(), new EmailValidator(), new TokenService(),
            Sesiones(contexto), new AuditoriaService(contexto, new RelojFijo()), new RelojFijo());

    private async Task<string> PedirCodigoAsync()
    {
        using var contexto = _base.Contexto();
        await Autenticacion(contexto).SolicitarRecuperacionAsync(_usuario.Correo);
        return await UltimoCodigoAsync();
    }

    // El código en claro solo viaja en el correo encolado
    private async Task<string> UltimoCodigoAsync()
    {
        using var contexto = _base.Contexto();
        var lineas = (await contexto.CorreosEnCola.SingleAsync()).Cuerpo.Split('\n');
        return lineas[Array.FindIndex(lineas, l => l.StartsWith("Tu código de recuperación es:")) + 1].Trim();
    }

    private async Task<string> HashActualAsync()
    {
        using var contexto = _base.Contexto();
        return (await contexto.Usuarios.SingleAsync(u => u.Id == _usuario.Id)).PasswordHash;
    }

    private async Task<RegistroAuditoria> UnicoRegistroAsync()
    {
        using var contexto = _base.Contexto();
        return Assert.Single(await contexto.RegistrosAuditoria.ToListAsync());
    }

    private async Task<RegistroAuditoria> RegistroDeAsync(string accion)
    {
        using var contexto = _base.Contexto();
        return Assert.Single(await contexto.RegistrosAuditoria.Where(r => r.Accion == accion).ToListAsync());
    }
}
