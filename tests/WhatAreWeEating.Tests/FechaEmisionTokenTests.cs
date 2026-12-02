using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Services;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using static WhatAreWeEating.Tests.AuditoriaPruebas;

namespace WhatAreWeEating.Tests;

/// <summary>Todo código o enlace de un solo uso guarda cuándo se emitió (RF-CA-10).</summary>
public sealed class FechaEmisionTokenTests : IDisposable
{
    private readonly BaseSqlite _base = new();

    public void Dispose() => _base.Dispose();

    [Fact]
    public async Task SolicitarRecuperacion_GuardaLaEmisionConLaHoraDelReloj()
    {
        // Preparar
        var usuario = NuevoUsuario();
        using (var siembra = _base.Contexto())
        {
            siembra.Usuarios.Add(usuario);
            siembra.SaveChanges();
        }

        // Actuar
        using (var contexto = _base.Contexto())
        {
            await Autenticacion(contexto).SolicitarRecuperacionAsync(usuario.Correo);
        }

        // Verificar
        var token = await UnicoTokenAsync(TipoToken.RecuperacionPassword);
        Assert.Equal(Ahora.UtcDateTime, token.FechaEmision);
        Assert.Equal(Ahora.UtcDateTime.AddMinutes(30), token.FechaVencimiento);
    }

    [Fact]
    public async Task Registrar_GuardaLaEmisionDelEnlaceDeActivacionConLaHoraDelReloj()
    {
        // Preparar
        using var contexto = _base.Contexto();

        // Actuar
        await Autenticacion(contexto).RegistrarUsuarioAsync("Ana", "ana@example.com", "Clave12345", "http://localhost");

        // Verificar
        var token = await UnicoTokenAsync(TipoToken.Activacion);
        Assert.Equal(Ahora.UtcDateTime, token.FechaEmision);
        Assert.Equal(Ahora.UtcDateTime.AddHours(24), token.FechaVencimiento);
    }

    private async Task<TokenUnUso> UnicoTokenAsync(TipoToken tipo)
    {
        using var lectura = _base.Contexto();
        return Assert.Single(await lectura.TokensUnUso.AsNoTracking().Where(t => t.Tipo == tipo).ToListAsync());
    }

    private static AuthService Autenticacion(AppDbContext contexto)
        => new(contexto, new PasswordHasher(), new PasswordValidator(), new EmailValidator(), new TokenService(),
            new SesionService(contexto, new PasswordHasher(), null!, new RelojFijo()),
            new AuditoriaService(contexto, new RelojFijo()), new RelojFijo());
}
