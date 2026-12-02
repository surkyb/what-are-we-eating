using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Core.Services;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using static WhatAreWeEating.Tests.AuditoriaPruebas;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Bloqueo por intentos fallidos (RF-CA-19) cuando hay contraseñas incorrectas simultáneas. El otro intento se
/// completa mientras este verifica la contraseña, es decir, después de leer al usuario y antes de guardar.
/// Se ejecuta sobre SQLite y no sustituye la comprobación contra SQL Server.
/// </summary>
public sealed class BloqueoSimultaneoTests : IDisposable
{
    private readonly BaseSqlite _base = new();

    public void Dispose() => _base.Dispose();

    [Fact]
    public async Task Login_ConDosPasswordsIncorrectasCruzadas_CuentaLosDosIntentos()
    {
        // Preparar
        var usuario = Sembrar();
        using var contexto = _base.Contexto();
        var servicio = Sesiones(contexto, alVerificar: () => FallarAsync(usuario));

        // Actuar
        await servicio.LoginAsync(usuario.Correo, "Incorrecta123");

        // Verificar
        Assert.Equal(2, Guardado(usuario.Id).IntentosFallidos);
    }

    [Fact]
    public async Task Login_ConElCuartoYQuintoIntentoCruzados_BloqueaLaCuenta()
    {
        // Preparar
        var usuario = Sembrar(u => u.IntentosFallidos = 3);
        using var contexto = _base.Contexto();
        var servicio = Sesiones(contexto, alVerificar: () => FallarAsync(usuario));

        // Actuar
        await servicio.LoginAsync(usuario.Correo, "Incorrecta123");

        // Verificar
        var guardado = Guardado(usuario.Id);
        Assert.True(guardado.BloqueadoHasta > DateTime.UtcNow);
        Assert.Equal(0, guardado.IntentosFallidos);
    }

    [Fact]
    public async Task Login_ConPasswordIncorrectaCruzadoConElIntentoQueBloquea_NoSumaNiExtiendeElBloqueo()
    {
        // Preparar: esta petición lee la cuenta sin bloqueo y la otra la bloquea antes de que guarde
        var usuario = Sembrar(u => u.IntentosFallidos = 4);
        DateTime? bloqueoDeLaOtra = null;
        using var contexto = _base.Contexto();
        var servicio = Sesiones(contexto, alVerificar: async () =>
        {
            await FallarAsync(usuario);
            bloqueoDeLaOtra = Guardado(usuario.Id).BloqueadoHasta;
        });

        // Actuar
        await servicio.LoginAsync(usuario.Correo, "Incorrecta123");

        // Verificar
        Assert.NotNull(bloqueoDeLaOtra);
        var guardado = Guardado(usuario.Id);
        Assert.Equal((0, bloqueoDeLaOtra), (guardado.IntentosFallidos, guardado.BloqueadoHasta));
    }

    [Fact]
    public async Task Login_ConPasswordIncorrectaTrasVencerElBloqueo_VuelveAContar()
    {
        // Preparar
        var usuario = Sembrar(u => u.BloqueadoHasta = DateTime.UtcNow.AddMinutes(-1));
        using var contexto = _base.Contexto();

        // Actuar
        await Sesiones(contexto).LoginAsync(usuario.Correo, "Incorrecta123");

        // Verificar
        Assert.Equal(1, Guardado(usuario.Id).IntentosFallidos);
    }

    private Usuario Sembrar(Action<Usuario>? ajustar = null)
    {
        var usuario = NuevoUsuario();
        usuario.PasswordHash = new PasswordHasher().HashPassword("Actual12345");
        ajustar?.Invoke(usuario);
        using var contexto = _base.Contexto();
        contexto.Add(usuario);
        contexto.SaveChanges();
        return usuario;
    }

    private Usuario Guardado(Guid usuarioId)
    {
        using var contexto = _base.Contexto();
        return contexto.Usuarios.Single(u => u.Id == usuarioId);
    }

    /// <summary>Otra petición completa con contraseña incorrecta.</summary>
    private async Task FallarAsync(Usuario usuario)
    {
        using var contexto = _base.Contexto();
        await Sesiones(contexto).LoginAsync(usuario.Correo, "OtraIncorrecta123");
    }

    // La firma de las sesiones no interviene: ningún caso llega a emitir un token
    private static SesionService Sesiones(AppDbContext contexto, Func<Task>? alVerificar = null)
        => new(contexto, new HasherConCruce(alVerificar), null!, TimeProvider.System);

    private sealed class HasherConCruce(Func<Task>? accion) : IPasswordHasher
    {
        private readonly PasswordHasher _real = new();

        public string HashPassword(string password) => _real.HashPassword(password);

        public bool VerifyPassword(string password, string storedHash)
        {
            accion?.Invoke().GetAwaiter().GetResult();
            return _real.VerifyPassword(password, storedHash);
        }
    }
}
