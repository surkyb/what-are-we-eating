using System.Data.Common;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using WhatAreWeEating.Api.Endpoints;
using WhatAreWeEating.Core.Auditoria;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Core.Services;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using static WhatAreWeEating.Tests.AuditoriaPruebas;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Cruces entre una petición y otra operación que cambia la versión del usuario. Se ejecuta el manejador real de cada
/// ruta sobre SQLite, sin levantar la aplicación (no intervienen autenticación ni middleware). Las rutas que antes no
/// conocían estos conflictos conservan sus códigos y su formato; las administrativas responden 409. No sustituye la
/// comprobación contra SQL Server.
/// </summary>
public sealed class ConflictoDeConcurrenciaTests : IDisposable
{
    private const string PasswordActual = "Actual12345";
    private const string PasswordNueva = "Nueva123456";
    private const string CodigoActivacion = "codigo-de-activacion-de-prueba";
    private const string Conflicto = "El usuario fue modificado por otra operación. Intente de nuevo.";

    private readonly BaseSqlite _base = new();
    private readonly Usuario _admin = NuevoUsuario(RolUsuario.Administrador);

    public void Dispose() => _base.Dispose();

    // ---- POST /auth/login ----

    [Fact]
    public async Task Login_ConPasswordIncorrectaCruzadoConUnCambioDeRol_Responde401YCuentaElIntento()
    {
        // Preparar
        var usuario = Sembrar();
        // El intento fallido se cuenta con una instrucción directa, sin SaveChanges: el cruce va justo antes de ella
        var cruce = new AntesDeActualizarAlUsuario(CambiarRol(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "POST", "/auth/login",
            new { correo = usuario.Correo, password = "Incorrecta123" });

        // Verificar: el rol confirma que el cruce ocurrió y no se perdió
        var guardado = await GuardadoAsync(usuario.Id);
        Assert.Equal(
            (401, Mensaje("Correo o contraseña incorrectos."), 1, RolUsuario.Administrador),
            (respuesta.Codigo, respuesta.Cuerpo, guardado.IntentosFallidos, guardado.Rol));
    }

    [Fact]
    public async Task Login_CorrectoCruzadoConUnCambioDeRol_Responde200ConUnaSolaSesion()
    {
        // Preparar: con intentos por limpiar, el inicio de sesión modifica la fila del usuario
        var usuario = Sembrar(u => u.IntentosFallidos = 2);
        var cruce = AntesDeLaTransaccion(CambiarRol(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "POST", "/auth/login",
            new { correo = usuario.Correo, password = PasswordActual });

        // Verificar
        Assert.Equal(
            (200, true, 1, 0),
            (respuesta.Codigo, respuesta.Cuerpo.Contains("\"token\""), await ContarAsync(c => c.Sesiones),
                (await GuardadoAsync(usuario.Id)).IntentosFallidos));
    }

    [Fact]
    public async Task Login_CorrectoCruzadoConUnaDesactivacion_Responde403SinAbrirSesion()
    {
        // Preparar
        var usuario = Sembrar(u => u.IntentosFallidos = 2);
        var cruce = AntesDeLaTransaccion(Desactivar(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "POST", "/auth/login",
            new { correo = usuario.Correo, password = PasswordActual });

        // Verificar
        Assert.Equal((403, 0), (respuesta.Codigo, await ContarAsync(c => c.Sesiones)));
    }

    [Fact]
    public async Task Login_SinNadaQueLimpiarCruzadoConUnaDesactivacion_Responde403SinAbrirSesion()
    {
        // Preparar
        var usuario = Sembrar();
        var cruce = AntesDeLaTransaccion(Desactivar(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "POST", "/auth/login",
            new { correo = usuario.Correo, password = PasswordActual });

        // Verificar
        Assert.Equal((403, 0), (respuesta.Codigo, await ContarAsync(c => c.Sesiones)));
    }

    [Fact]
    public async Task Login_ConLaPasswordAnteriorCruzadoConUnRestablecimientoForzado_Responde401SinAbrirSesion()
    {
        // Preparar: el restablecimiento termina después de que el inicio de sesión comprobó la contraseña
        var usuario = Sembrar();
        var cruce = AntesDeLaTransaccion(Forzar(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "POST", "/auth/login",
            new { correo = usuario.Correo, password = PasswordActual });

        // Verificar
        Assert.Equal(
            (401, Mensaje("Correo o contraseña incorrectos."), 0),
            (respuesta.Codigo, respuesta.Cuerpo, await ContarAsync(c => c.Sesiones)));
    }

    [Fact]
    public async Task Login_Correcto_EscribeAlUsuarioAntesDeCrearLaSesion()
    {
        // Preparar: el mismo orden que usa quien revoca sesiones, para no bloquearse mutuamente
        var usuario = Sembrar();
        var escrituras = new TablasEscritas();

        // Actuar
        await EnviarAsync(escrituras, "POST", "/auth/login",
            new { correo = usuario.Correo, password = PasswordActual });

        // Verificar
        Assert.Equal(["Usuarios", "Sesiones"], escrituras.Orden);
    }

    [Fact]
    public async Task Login_CuandoLaSesionNoSeGuarda_TampocoConfirmaLaEscrituraDelUsuario()
    {
        // Preparar: si el usuario se confirmara aparte, su fila no quedaría retenida hasta crear la sesión
        var usuario = Sembrar(u => u.IntentosFallidos = 2);
        using (var contexto = _base.Contexto())
        {
            contexto.Database.ExecuteSqlRaw(
                "CREATE TRIGGER sin_sesiones BEFORE INSERT ON \"Sesiones\" BEGIN SELECT RAISE(ABORT, 'fallo'); END");
        }

        // Actuar
        await Assert.ThrowsAsync<DbUpdateException>(() => EnviarAsync(Array.Empty<IInterceptor>(), "POST",
            "/auth/login", new { correo = usuario.Correo, password = PasswordActual }));

        // Verificar
        Assert.Equal(2, (await GuardadoAsync(usuario.Id)).IntentosFallidos);
    }

    // ---- POST /auth/restablecer ----

    [Fact]
    public async Task Restablecer_CruzadoConUnCambioDeRol_Responde200YDejaUnSoloRegistro()
    {
        // Preparar
        var usuario = Sembrar();
        var codigo = await PedirCodigoAsync(usuario);
        var cruce = CambioDentroDeLaTransaccion(usuario.Id, desactivar: false);

        // Actuar
        var respuesta = await EnviarAsync(cruce, "POST", "/auth/restablecer",
            new { codigo, passwordNueva = PasswordNueva });

        // Verificar
        Assert.Equal(
            (200, true, 1),
            (respuesta.Codigo, await TienePasswordAsync(usuario.Id, PasswordNueva),
                await ContarRegistrosAsync(AccionesAuditoria.RestablecerPassword)));
    }

    [Fact]
    public async Task Restablecer_CruzadoConUnaDesactivacion_Responde400SinCambiarNiGastarElCodigo()
    {
        // Preparar
        var usuario = Sembrar();
        var codigo = await PedirCodigoAsync(usuario);
        var cruce = CambioDentroDeLaTransaccion(usuario.Id, desactivar: true);

        // Actuar
        var respuesta = await EnviarAsync(cruce, "POST", "/auth/restablecer",
            new { codigo, passwordNueva = PasswordNueva });

        // Verificar
        Assert.Equal(
            (400, Mensaje("El código de recuperación es inválido o ha expirado."), true, false, 0),
            (respuesta.Codigo, respuesta.Cuerpo, await TienePasswordAsync(usuario.Id, PasswordActual),
                await HayCodigosUsadosAsync(), await ContarRegistrosAsync(AccionesAuditoria.RestablecerPassword)));
    }

    // ---- POST /auth/cambiar-password ----

    [Fact]
    public async Task CambiarPassword_CruzadoConUnCambioDeRol_Responde200YCambiaLaContrasena()
    {
        // Preparar
        var usuario = Sembrar();
        var cruce = AntesDeLaTransaccion(CambiarRol(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "POST", "/auth/cambiar-password",
            new { passwordActual = PasswordActual, passwordNueva = PasswordNueva }, actorId: usuario.Id);

        // Verificar
        Assert.Equal(
            (200, true, RolUsuario.Administrador),
            (respuesta.Codigo, await TienePasswordAsync(usuario.Id, PasswordNueva),
                (await GuardadoAsync(usuario.Id)).Rol));
    }

    [Fact]
    public async Task CambiarPassword_CruzadoConUnaDesactivacion_Responde400YConservaLaContrasena()
    {
        // Preparar
        var usuario = Sembrar();
        var cruce = AntesDeLaTransaccion(Desactivar(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "POST", "/auth/cambiar-password",
            new { passwordActual = PasswordActual, passwordNueva = PasswordNueva }, actorId: usuario.Id);

        // Verificar
        Assert.Equal(
            (400, Mensaje("No fue posible cambiar la contraseña."), true),
            (respuesta.Codigo, respuesta.Cuerpo, await TienePasswordAsync(usuario.Id, PasswordActual)));
    }

    [Fact]
    public async Task CambiarPassword_CruzadoConUnRestablecimientoForzado_Responde400YConservaLaInvalidacion()
    {
        // Preparar
        var usuario = Sembrar();
        var cruce = AntesDeLaTransaccion(Forzar(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "POST", "/auth/cambiar-password",
            new { passwordActual = PasswordActual, passwordNueva = PasswordNueva }, actorId: usuario.Id);

        // Verificar: no sirve ni la contraseña anterior ni la que se intentó poner
        Assert.Equal(
            (400, Mensaje("La contraseña actual es incorrecta."), false, false),
            (respuesta.Codigo, respuesta.Cuerpo, await TienePasswordAsync(usuario.Id, PasswordActual),
                await TienePasswordAsync(usuario.Id, PasswordNueva)));
    }

    // ---- GET /auth/activar ----

    [Fact]
    public async Task Activar_CruzadoConUnaDesactivacion_Responde400YLaCuentaSigueDesactivada()
    {
        // Preparar: la cuenta se desactiva después de que la activación la leyó
        var usuario = Sembrar(SinActivar);
        SembrarCodigoDeActivacion(usuario.Id);
        var cruce = AntesDeLaTransaccion(Desactivar(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "GET", "/auth/activar", consulta: ("token", CodigoActivacion));

        // Verificar
        Assert.Equal(
            (400, Mensaje("El enlace de activación es inválido o ha expirado."), false, false),
            (respuesta.Codigo, respuesta.Cuerpo, (await GuardadoAsync(usuario.Id)).Activo, await HayCodigosUsadosAsync()));
    }

    [Fact]
    public async Task Activar_CruzadoConUnCambioDeRol_Responde200YActivaLaCuenta()
    {
        // Preparar
        var usuario = Sembrar(SinActivar);
        SembrarCodigoDeActivacion(usuario.Id);
        var cruce = AntesDeLaTransaccion(CambiarRol(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "GET", "/auth/activar", consulta: ("token", CodigoActivacion));

        // Verificar
        var guardado = await GuardadoAsync(usuario.Id);
        Assert.Equal((200, true, RolUsuario.Administrador), (respuesta.Codigo, guardado.Activo, guardado.Rol));
    }

    // ---- PUT /notificaciones/preferencias ----

    [Fact]
    public async Task Preferencias_CruzadasConUnCambioDeRol_Responden200YConservanLosDosCambios()
    {
        // Preparar
        var usuario = Sembrar();
        var cruce = AntesDeGuardarla(CambiarRol(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "PUT", "/notificaciones/preferencias",
            new { correoActivo = false }, actorId: usuario.Id);

        // Verificar
        var guardado = await GuardadoAsync(usuario.Id);
        Assert.Equal(
            (200, false, RolUsuario.Administrador),
            (respuesta.Codigo, guardado.CorreoNotificacionesActivo, guardado.Rol));
    }

    // ---- Conflicto en todos los intentos ----

    [Theory]
    [InlineData("login", 401, "Correo o contraseña incorrectos.")]
    [InlineData("restablecer", 400, "No fue posible restablecer la contraseña.")]
    [InlineData("cambiar-password", 400, "No fue posible cambiar la contraseña.")]
    [InlineData("activar", 400, "No fue posible activar la cuenta. Intente de nuevo.")]
    [InlineData("preferencias", 400, "No fue posible guardar la preferencia. Intente de nuevo.")]
    public async Task Ruta_ConConflictoEnTodosLosIntentos_RechazaTrasTresSinGuardarNada(
        string ruta, int codigo, string mensaje)
    {
        // Preparar
        var usuario = Sembrar(u =>
        {
            u.IntentosFallidos = 2;
            if (ruta == "activar") SinActivar(u);
        });
        var recuperacion = ruta == "restablecer" ? await PedirCodigoAsync(usuario) : null;
        if (ruta == "activar") SembrarCodigoDeActivacion(usuario.Id);
        var antes = await FotoAsync(usuario.Id);
        var conflictos = new SiempreEnConflicto();

        // Actuar
        var respuesta = ruta switch
        {
            "login" => await EnviarAsync(conflictos, "POST", "/auth/login",
                new { correo = usuario.Correo, password = PasswordActual }),
            "restablecer" => await EnviarAsync(conflictos, "POST", "/auth/restablecer",
                new { codigo = recuperacion, passwordNueva = PasswordNueva }),
            "cambiar-password" => await EnviarAsync(conflictos, "POST", "/auth/cambiar-password",
                new { passwordActual = PasswordActual, passwordNueva = PasswordNueva }, actorId: usuario.Id),
            "activar" => await EnviarAsync(conflictos, "GET", "/auth/activar", consulta: ("token", CodigoActivacion)),
            _ => await EnviarAsync(conflictos, "PUT", "/notificaciones/preferencias",
                new { correoActivo = false }, actorId: usuario.Id)
        };

        // Verificar
        Assert.Equal(
            (codigo, Mensaje(mensaje), ReintentosEsperados, antes),
            (respuesta.Codigo, respuesta.Cuerpo, conflictos.Intentos, await FotoAsync(usuario.Id)));
    }

    private const int ReintentosEsperados = 3;

    // ---- Operaciones administrativas que pierden el cruce ----

    [Fact]
    public async Task CambiarRolPorRuta_QueLlegaTarde_Responde409ConElMensaje()
    {
        // Preparar
        var usuario = Sembrar();
        var cruce = AntesDeGuardarla(Desactivar(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "PUT", "/admin/usuarios/{id:guid}/rol",
            new { rol = "Administrador" }, actorId: _admin.Id, id: usuario.Id);

        // Verificar
        Assert.Equal(
            (409, Mensaje(Conflicto), RolUsuario.Estandar),
            (respuesta.Codigo, respuesta.Cuerpo, (await GuardadoAsync(usuario.Id)).Rol));
    }

    [Fact]
    public async Task Desactivar_QueLlegaTarde_Responde409SinDesactivarNiRegistrar()
    {
        // Preparar
        var usuario = Sembrar();
        var cruce = AntesDeLaTransaccion(CambiarRol(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "POST", "/admin/usuarios/{id:guid}/desactivar",
            actorId: _admin.Id, id: usuario.Id);

        // Verificar
        Assert.Equal(
            (409, Mensaje(Conflicto), true, 0),
            (respuesta.Codigo, respuesta.Cuerpo, (await GuardadoAsync(usuario.Id)).Activo,
                await ContarRegistrosAsync(AccionesAuditoria.DesactivarUsuario)));
    }

    [Fact]
    public async Task Reactivar_QueLlegaTarde_Responde409SinReactivarNiRegistrar()
    {
        // Preparar
        var usuario = Sembrar(u => u.Activo = false);
        var cruce = AntesDeGuardarla(CambiarRol(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "POST", "/admin/usuarios/{id:guid}/reactivar",
            actorId: _admin.Id, id: usuario.Id);

        // Verificar
        Assert.Equal(
            (409, Mensaje(Conflicto), false, 0),
            (respuesta.Codigo, respuesta.Cuerpo, (await GuardadoAsync(usuario.Id)).Activo,
                await ContarRegistrosAsync(AccionesAuditoria.ReactivarUsuario)));
    }

    [Fact]
    public async Task ForzarRestablecimiento_CruzadoConUnaDesactivacion_Responde409SinInvalidarNiEncolar()
    {
        // Preparar
        var usuario = Sembrar();
        var cruce = AntesDeLaTransaccion(Desactivar(usuario.Id));

        // Actuar
        var respuesta = await EnviarAsync(cruce, "POST", "/admin/usuarios/{id:guid}/forzar-restablecimiento",
            actorId: _admin.Id, id: usuario.Id);

        // Verificar
        Assert.Equal(
            (409, Mensaje(Conflicto), true, 0, 0, 0),
            (respuesta.Codigo, respuesta.Cuerpo, await TienePasswordAsync(usuario.Id, PasswordActual),
                await ContarAsync(c => c.TokensUnUso), await ContarAsync(c => c.CorreosEnCola),
                await ContarRegistrosAsync(AccionesAuditoria.ForzarRestablecimientoPassword)));
    }

    // ---- Apoyo: datos ----

    private static void SinActivar(Usuario usuario)
    {
        usuario.Activo = false;
        usuario.FechaActivacion = null;
    }

    private Usuario Sembrar(Action<Usuario>? ajustar = null)
    {
        var usuario = NuevoUsuario();
        usuario.PasswordHash = new PasswordHasher().HashPassword(PasswordActual);
        ajustar?.Invoke(usuario);
        using var contexto = _base.Contexto();
        contexto.Usuarios.AddRange(_admin, usuario);
        contexto.SaveChanges();
        return usuario;
    }

    private void SembrarCodigoDeActivacion(Guid usuarioId)
    {
        using var contexto = _base.Contexto();
        contexto.TokensUnUso.Add(new TokenUnUso
        {
            Id = Guid.NewGuid(), UsuarioId = usuarioId, Tipo = TipoToken.Activacion,
            TokenHash = new TokenService().HashToken(CodigoActivacion), FechaVencimiento = DateTime.UtcNow.AddHours(1)
        });
        contexto.SaveChanges();
    }

    // El código en claro solo viaja en el correo encolado
    private async Task<string> PedirCodigoAsync(Usuario usuario)
    {
        using var contexto = _base.Contexto();
        await Autenticacion(contexto).SolicitarRecuperacionAsync(usuario.Correo);
        var lineas = (await contexto.CorreosEnCola.SingleAsync()).Cuerpo.Split('\n');
        return lineas[Array.FindIndex(lineas, l => l.StartsWith("Tu código de recuperación es:")) + 1].Trim();
    }

    private async Task<Usuario> GuardadoAsync(Guid usuarioId)
    {
        using var contexto = _base.Contexto();
        return await contexto.Usuarios.AsNoTracking().SingleAsync(u => u.Id == usuarioId);
    }

    private async Task<bool> TienePasswordAsync(Guid usuarioId, string password)
        => new PasswordHasher().VerifyPassword(password, (await GuardadoAsync(usuarioId)).PasswordHash);

    private async Task<int> ContarAsync<T>(Func<AppDbContext, IQueryable<T>> tabla)
    {
        using var contexto = _base.Contexto();
        return await tabla(contexto).CountAsync();
    }

    private async Task<bool> HayCodigosUsadosAsync()
    {
        using var contexto = _base.Contexto();
        return await contexto.TokensUnUso.AnyAsync(t => t.Usado);
    }

    private Task<int> ContarRegistrosAsync(string accion)
        => ContarAsync(c => c.RegistrosAuditoria.Where(r => r.Accion == accion));

    /// <summary>Todo lo que las cinco rutas podrían escribir.</summary>
    private async Task<string> FotoAsync(Guid usuarioId)
    {
        var u = await GuardadoAsync(usuarioId);
        using var contexto = _base.Contexto();
        return string.Join("|", u.PasswordHash, u.Activo, u.FechaActivacion, u.IntentosFallidos, u.BloqueadoHasta,
            u.CorreoNotificacionesActivo, u.VersionAdministracion,
            await contexto.Sesiones.CountAsync(), await contexto.TokensUnUso.CountAsync(t => t.Usado),
            await contexto.RegistrosAuditoria.CountAsync());
    }

    // ---- Apoyo: la otra operación ----

    private Func<Task> CambiarRol(Guid usuarioId) => async () =>
    {
        using var contexto = _base.Contexto();
        var resultado = await Administracion(contexto).CambiarRolAsync(_admin.Id, usuarioId, RolUsuario.Administrador);
        Assert.Equal(ResultadoAdmin.Ok, resultado.Resultado);
    };

    private Func<Task> Desactivar(Guid usuarioId) => async () =>
    {
        using var contexto = _base.Contexto();
        var resultado = await Administracion(contexto).DesactivarAsync(_admin.Id, usuarioId);
        Assert.Equal(ResultadoAdmin.Ok, resultado.Resultado);
    };

    private Func<Task> Forzar(Guid usuarioId) => async () =>
    {
        using var contexto = _base.Contexto();
        var resultado = await Administracion(contexto).ForzarRestablecimientoAsync(_admin.Id, usuarioId);
        Assert.Equal(ResultadoAdmin.Ok, resultado.Resultado);
    };

    private static IInterceptor[] AntesDeGuardarla(Func<Task> otra) => [new AntesDeGuardar(otra)];

    /// <summary>Para las operaciones que leen al usuario antes de abrir su transacción.</summary>
    private static IInterceptor[] AntesDeLaTransaccion(Func<Task> otra) => [new AlAbrirTransaccion(otra)];

    /// <summary>
    /// El restablecimiento lee al usuario dentro de su transacción y SQLite en memoria no admite otra a la vez. Se
    /// simula la otra operación: el cambio se hace antes del guardado, para que el conflicto lo detecte la base, y se
    /// repite después de deshacer la transacción, como si lo hubiera confirmado otra petición.
    /// </summary>
    private IInterceptor[] CambioDentroDeLaTransaccion(Guid usuarioId, bool desactivar)
    {
        var version = Guid.NewGuid();
        async Task Cambiar(DbContext contexto)
        {
            var filas = contexto.Set<Usuario>().Where(u => u.Id == usuarioId);
            await filas.ExecuteUpdateAsync(s => s.SetProperty(u => u.VersionAdministracion, version));
            if (desactivar) await filas.ExecuteUpdateAsync(s => s.SetProperty(u => u.Activo, false));
        }

        var cambiado = false;
        return
        [
            new AntesDeGuardarEn(async contexto => { await Cambiar(contexto); cambiado = true; }),
            new TrasDeshacer(async () =>
            {
                if (!cambiado) return;
                cambiado = false;
                using var otro = _base.Contexto();
                await Cambiar(otro);
            })
        ];
    }

    // ---- Apoyo: ejecutar la ruta ----

    private static string Mensaje(string texto)
        => JsonSerializer.Serialize(new { mensaje = texto }, new JsonSerializerOptions(JsonSerializerDefaults.Web));

    private static JwtOptions OpcionesJwtDePrueba()
        // Clave aleatoria en cada ejecución: no hay secretos en el código
        => new() { Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)) };

    private static AuditoriaService Auditoria(AppDbContext contexto) => new(contexto, new RelojFijo());

    private static SesionService Sesiones(AppDbContext contexto) => new(contexto, new PasswordHasher(), null!, new RelojFijo());

    private static UsuarioAdminService Administracion(AppDbContext contexto)
        => new(contexto, Sesiones(contexto), new TokenService(), Auditoria(contexto), new RelojFijo());

    private static AuthService Autenticacion(AppDbContext contexto)
        => new(contexto, new PasswordHasher(), new PasswordValidator(), new EmailValidator(), new TokenService(),
            Sesiones(contexto), Auditoria(contexto), new RelojFijo());

    private Task<(int Codigo, string Cuerpo)> EnviarAsync(
        IInterceptor interceptor, string metodo, string ruta, object? cuerpo = null, Guid? actorId = null,
        Guid? id = null, (string Nombre, string Valor)? consulta = null)
        => EnviarAsync([interceptor], metodo, ruta, cuerpo, actorId, id, consulta);

    private async Task<(int Codigo, string Cuerpo)> EnviarAsync(
        IInterceptor[] interceptores, string metodo, string ruta, object? cuerpo = null, Guid? actorId = null,
        Guid? id = null, (string Nombre, string Valor)? consulta = null)
    {
        var opciones = _base.Opciones(interceptores);
        var builder = WebApplication.CreateBuilder();
        var servicios = builder.Services;
        servicios.AddScoped(_ => new AppDbContext(opciones));
        servicios.AddSingleton<TimeProvider>(new RelojFijo());
        servicios.AddSingleton(OpcionesJwtDePrueba());
        servicios.AddSingleton<IPasswordHasher, PasswordHasher>();
        servicios.AddSingleton<IPasswordValidator, PasswordValidator>();
        servicios.AddSingleton<IEmailValidator, EmailValidator>();
        servicios.AddSingleton<ITokenService, TokenService>();
        servicios.AddScoped<IAuditoriaService, AuditoriaService>();
        servicios.AddScoped<ISesionService, SesionService>();
        servicios.AddScoped<IAuthService, AuthService>();
        servicios.AddScoped<IUsuarioAdminService, UsuarioAdminService>();
        servicios.AddScoped<INotificacionService, NotificacionService>();
        servicios.AddScoped<ICorreoAdminService, CorreoAdminService>();
        await using var app = builder.Build();
        app.MapAuthEndpoints();
        app.MapAdminEndpoints();
        app.MapNotificacionesEndpoints();

        var endpoint = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(fuente => fuente.Endpoints)
            .OfType<RouteEndpoint>()
            .Single(e => e.RoutePattern.RawText == ruta
                && e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Contains(metodo));

        using var alcance = app.Services.CreateScope();
        var peticion = new DefaultHttpContext { RequestServices = alcance.ServiceProvider };
        peticion.Request.Method = metodo;
        peticion.Response.Body = new MemoryStream();
        if (consulta is { } c) peticion.Request.QueryString = QueryString.Create(c.Nombre, c.Valor);
        if (id is { } valor) peticion.Request.RouteValues["id"] = valor.ToString();
        if (actorId is { } actor)
        {
            peticion.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", actor.ToString())], "prueba"));
        }
        if (cuerpo is not null)
        {
            var datos = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(cuerpo));
            peticion.Request.ContentType = "application/json";
            peticion.Request.ContentLength = datos.Length;
            peticion.Request.Body = new MemoryStream(datos);
            peticion.Features.Set<IHttpRequestBodyDetectionFeature>(new ConCuerpo());
        }

        await endpoint.RequestDelegate!(peticion);

        peticion.Response.Body.Position = 0;
        var texto = await new StreamReader(peticion.Response.Body).ReadToEndAsync();
        // Se vuelve a serializar para comparar el JSON sin depender de cómo escapa los acentos
        var normalizado = texto.Length == 0 ? texto
            : JsonNode.Parse(texto)!.ToJsonString(new JsonSerializerOptions(JsonSerializerDefaults.Web));
        return (peticion.Response.StatusCode, normalizado);
    }

    private sealed class ConCuerpo : IHttpRequestBodyDetectionFeature
    {
        public bool CanHaveBody => true;
    }

    private sealed class SiempreEnConflicto : SaveChangesInterceptor
    {
        public int Intentos { get; private set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Intentos++;
            throw new DbUpdateConcurrencyException("conflicto provocado");
        }
    }

    private sealed class TablasEscritas : DbCommandInterceptor
    {
        public List<string> Orden { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Anotar(command.CommandText);
            return new(result);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            Anotar(command.CommandText);
            return new(result);
        }

        private void Anotar(string sql)
        {
            foreach (Match escritura in Regex.Matches(sql, @"(?:UPDATE|INSERT INTO) ""(\w+)"""))
            {
                Orden.Add(escritura.Groups[1].Value);
            }
        }
    }

    private sealed class AntesDeActualizarAlUsuario(Func<Task> accion) : DbCommandInterceptor
    {
        private bool _ejecutada;

        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (!_ejecutada && command.CommandText.Contains("UPDATE \"Usuarios\""))
            {
                _ejecutada = true;
                await accion();
            }

            return result;
        }
    }

    private sealed class AlAbrirTransaccion(Func<Task> accion) : DbTransactionInterceptor
    {
        private bool _ejecutada;

        public override async ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(
            DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result,
            CancellationToken cancellationToken = default)
        {
            if (!_ejecutada)
            {
                _ejecutada = true;
                await accion();
            }

            return result;
        }
    }

    private sealed class AntesDeGuardarEn(Func<DbContext, Task> accion) : SaveChangesInterceptor
    {
        private bool _ejecutada;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!_ejecutada)
            {
                _ejecutada = true;
                await accion(eventData.Context!);
            }

            return result;
        }
    }

    private sealed class TrasDeshacer(Func<Task> accion) : DbTransactionInterceptor
    {
        public override Task TransactionRolledBackAsync(
            DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
            => accion();
    }
}
