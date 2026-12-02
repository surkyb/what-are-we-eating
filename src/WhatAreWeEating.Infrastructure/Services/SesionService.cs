using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Interfaces;

namespace WhatAreWeEating.Infrastructure.Services;

public class SesionService : ISesionService
{
    private const int MaxIntentosFallidos = 5;
    private static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan DuracionSesion = TimeSpan.FromHours(8);

    private const string MensajeCredencialesInvalidas = "Correo o contraseña incorrectos.";
    private const string MensajeCuentaInactiva = "La cuenta no está activa. Active su cuenta con el enlace enviado a su correo.";
    private const string MensajeCuentaBloqueada = "La cuenta está bloqueada temporalmente por demasiados intentos fallidos. Intente más tarde.";

    // Hash válido (mismo formato e iteraciones que PasswordHasher) que nunca coincide con una contraseña real.
    // Se verifica cuando el correo no existe para que el tiempo de respuesta sea equivalente (RF-CA-03).
    private const string HashFicticio =
        "100000.AAAAAAAAAAAAAAAAAAAAAA==.AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";

    private readonly AppDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly JwtOptions _jwt;
    private readonly TimeProvider _reloj;

    public SesionService(AppDbContext context, IPasswordHasher passwordHasher, JwtOptions jwt, TimeProvider reloj)
    {
        _reloj = reloj;
        _context = context;
        _passwordHasher = passwordHasher;
        _jwt = jwt;
    }

    public Task<LoginResultado> LoginAsync(string correo, string password, CancellationToken cancellationToken = default)
        // Si todos los intentos chocan, no se abre sesión y se responde como cualquier credencial no aceptada
        => ReintentoPorConflicto.EjecutarAsync(_context,
            () => IntentarLoginAsync(correo, password, cancellationToken),
            () => new LoginResultado(ResultadoLogin.CredencialesInvalidas, MensajeCredencialesInvalidas));

    private async Task<LoginResultado> IntentarLoginAsync(string correo, string password, CancellationToken cancellationToken)
    {
        var correoNormalizado = (correo ?? string.Empty).Trim().ToLowerInvariant();

        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.Correo == correoNormalizado, cancellationToken);

        var passwordCorrecta = _passwordHasher.VerifyPassword(password ?? string.Empty, usuario?.PasswordHash ?? HashFicticio);
        var ahora = _reloj.GetUtcNow().UtcDateTime;
        var bloqueado = usuario?.BloqueadoHasta is { } hasta && hasta > ahora;

        if (usuario is null || !passwordCorrecta)
        {
            // Bloqueado: no se suman intentos (RF-CA-19). Se responde igual que cualquier credencial inválida.
            if (usuario is not null && !bloqueado)
            {
                await ContarIntentoFallidoAsync(usuario.Id, ahora, cancellationToken);
            }

            return new LoginResultado(ResultadoLogin.CredencialesInvalidas, MensajeCredencialesInvalidas);
        }

        // Desde aquí la contraseña es correcta: ya se puede informar el estado de la cuenta.
        if (bloqueado)
        {
            return new LoginResultado(ResultadoLogin.CuentaBloqueada, MensajeCuentaBloqueada);
        }

        if (!usuario.Activo)
        {
            return new LoginResultado(ResultadoLogin.CuentaInactiva, MensajeCuentaInactiva);
        }

        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;

        var sesion = new Sesion
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuario.Id,
            FechaEmision = ahora,
            FechaExpiracion = ahora.Add(DuracionSesion),
            Revocada = false
        };

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        // Antes de crear la sesión se escribe la fila del usuario, aunque no haya nada que limpiar: así se comprueba que
        // su versión (contraseña forzada y estado de la cuenta) sigue siendo la leída y queda retenida hasta confirmar.
        // Va primero para tomar usuario y sesiones en el mismo orden que quien revoca.
        _context.Entry(usuario).Property(u => u.VersionAdministracion).IsModified = true;
        await _context.SaveChangesAsync(cancellationToken);

        _context.Sesiones.Add(sesion);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var token = GenerarJwt(sesion);
        return new LoginResultado(ResultadoLogin.Exito, "Inicio de sesión exitoso.", token, sesion.FechaExpiracion);
    }

    /// <summary>
    /// Suma el intento y bloquea al llegar al máximo en una sola instrucción, calculada por la base sobre el valor
    /// guardado: así no se pierden intentos simultáneos. Si otro ya bloqueó la cuenta, no se suma ni se extiende.
    /// </summary>
    private Task<int> ContarIntentoFallidoAsync(Guid usuarioId, DateTime ahora, CancellationToken cancellationToken)
    {
        DateTime? finDelBloqueo = ahora.Add(DuracionBloqueo);

        return _context.Usuarios
            .Where(u => u.Id == usuarioId && (u.BloqueadoHasta == null || u.BloqueadoHasta <= ahora))
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.BloqueadoHasta,
                    u => u.IntentosFallidos + 1 >= MaxIntentosFallidos ? finDelBloqueo : u.BloqueadoHasta)
                .SetProperty(u => u.IntentosFallidos,
                    u => u.IntentosFallidos + 1 >= MaxIntentosFallidos ? 0 : u.IntentosFallidos + 1),
                cancellationToken);
    }

    public async Task<bool> ValidarSesionAsync(Guid sesionId, CancellationToken cancellationToken = default)
        => await ValidarYObtenerUsuarioAsync(sesionId, cancellationToken) is not null;

    public async Task<UsuarioAutenticado?> ValidarYObtenerUsuarioAsync(Guid sesionId, CancellationToken cancellationToken = default)
    {
        var ahora = _reloj.GetUtcNow().UtcDateTime;

        return await _context.Sesiones
            .AsNoTracking()
            .Where(s => s.Id == sesionId && !s.Revocada && s.FechaExpiracion > ahora)
            .Join(_context.Usuarios.Where(u => u.Activo), s => s.UsuarioId, u => u.Id,
                (s, u) => new UsuarioAutenticado(u.Id, u.Nombre, u.Correo, u.Rol))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task CerrarSesionAsync(Guid sesionId, CancellationToken cancellationToken = default)
    {
        await _context.Sesiones
            .Where(s => s.Id == sesionId && !s.Revocada)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Revocada, true), cancellationToken);
    }

    public async Task RevocarSesionesDeUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        await _context.Sesiones
            .Where(s => s.UsuarioId == usuarioId && !s.Revocada)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Revocada, true), cancellationToken);
    }

    public async Task<UsuarioAutenticado?> ObtenerUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        return await _context.Usuarios
            .AsNoTracking()
            .Where(u => u.Id == usuarioId)
            .Select(u => new UsuarioAutenticado(u.Id, u.Nombre, u.Correo, u.Rol))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private string GenerarJwt(Sesion sesion)
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, sesion.UsuarioId.ToString()),
                new Claim(JwtRegisteredClaimNames.Sid, sesion.Id.ToString())
            ]),
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            IssuedAt = sesion.FechaEmision,
            NotBefore = sesion.FechaEmision,
            Expires = sesion.FechaExpiracion,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)),
                SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
