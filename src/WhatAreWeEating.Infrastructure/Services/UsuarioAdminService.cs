using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Auditoria;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;

namespace WhatAreWeEating.Infrastructure.Services;

public class UsuarioAdminService : IUsuarioAdminService
{
    private readonly AppDbContext _context;
    private readonly ISesionService _sesionService;
    private readonly ITokenService _tokenService;

    private readonly IAuditoriaService _auditoria;
    private readonly TimeProvider _reloj;

    public UsuarioAdminService(AppDbContext context, ISesionService sesionService, ITokenService tokenService,
        IAuditoriaService auditoria, TimeProvider reloj)
    {
        _reloj = reloj;
        _auditoria = auditoria;
        _context = context;
        _sesionService = sesionService;
        _tokenService = tokenService;
    }

    public async Task<AdminResultado> ForzarRestablecimientoAsync(Guid actorId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId, cancellationToken);
        if (usuario is null)
        {
            return new AdminResultado(ResultadoAdmin.NoEncontrado, "El usuario no existe.");
        }

        // Forzarse a sí mismo dejaría al administrador sin contraseña ni sesión, dependiendo del correo
        if (usuario.Id == actorId)
        {
            return new AdminResultado(ResultadoAdmin.OperacionNoPermitida,
                "Un administrador no puede forzar su propio restablecimiento; use el cambio de contraseña.");
        }

        if (!usuario.Activo)
        {
            return new AdminResultado(ResultadoAdmin.OperacionNoPermitida,
                "El usuario está desactivado; reactívelo antes de forzar su restablecimiento.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            usuario.PasswordHash = CodigoRecuperacion.GenerarHashInutilizable();
            usuario.IntentosFallidos = 0;
            usuario.BloqueadoHasta = null;
            // Lo que otra petición haya leído antes de este cambio ya no se puede guardar
            usuario.VersionAdministracion = Guid.NewGuid();

            await CodigoRecuperacion.EncolarAsync(
                _context, _tokenService, usuario,
                "Restablecimiento de contraseña requerido - WhatAreWeEating",
                "Un administrador ha invalidado tu contraseña actual. Debes establecer una nueva.",
                OrigenRestablecimiento.Administrador,
                actorId,
                _reloj.GetUtcNow().UtcDateTime,
                cancellationToken);

            // RF-AUD-05: nunca se guardan la contraseña, el código ni hashes
            _auditoria.Registrar(actorId, AccionesAuditoria.ForzarRestablecimientoPassword, EntidadesAuditadas.Usuario,
                usuario.Id,
                new Dictionary<string, object?> { ["credencial"] = "no registrada" },
                new Dictionary<string, object?>
                {
                    ["credencial"] = "invalidada",
                    ["iniciadoPor"] = nameof(OrigenRestablecimiento.Administrador)
                });

            await _context.SaveChangesAsync(cancellationToken);
            await _sesionService.RevocarSesionesDeUsuarioAsync(usuario.Id, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Conflicto();
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        return new AdminResultado(ResultadoAdmin.Ok);
    }

    public async Task<IReadOnlyList<UsuarioAdminDto>> ListarAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Usuarios
            .AsNoTracking()
            .OrderBy(u => u.FechaCreacion)
            .Select(u => new UsuarioAdminDto(u.Id, u.Nombre, u.Correo, u.Rol, u.Activo))
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminResultado> CambiarRolAsync(Guid actorId, Guid usuarioId, RolUsuario nuevoRol, CancellationToken cancellationToken = default)
    {
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId, cancellationToken);
        if (usuario is null)
        {
            return new AdminResultado(ResultadoAdmin.NoEncontrado, "El usuario no existe.");
        }

        // Evita que el sistema se quede sin administradores por un cambio propio
        if (usuario.Id == actorId)
        {
            return new AdminResultado(ResultadoAdmin.OperacionNoPermitida, "Un administrador no puede cambiar su propio rol.");
        }

        // Sin cambio real no hay registro; la respuesta es la misma de siempre
        if (usuario.Rol == nuevoRol)
        {
            return new AdminResultado(ResultadoAdmin.Ok);
        }

        var rolAnterior = usuario.Rol;
        usuario.Rol = nuevoRol;
        usuario.VersionAdministracion = Guid.NewGuid();
        // RF-AUD-04
        _auditoria.Registrar(actorId, AccionesAuditoria.CambiarRol, EntidadesAuditadas.Usuario, usuario.Id,
            new Dictionary<string, object?> { ["rol"] = rolAnterior },
            new Dictionary<string, object?> { ["rol"] = nuevoRol });

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflicto();
        }

        return new AdminResultado(ResultadoAdmin.Ok);
    }

    public async Task<AdminResultado> DesactivarAsync(Guid actorId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId, cancellationToken);
        if (usuario is null)
        {
            return new AdminResultado(ResultadoAdmin.NoEncontrado, "El usuario no existe.");
        }

        // RF-CA-20
        if (usuario.Id == actorId)
        {
            return new AdminResultado(ResultadoAdmin.OperacionNoPermitida, "Un administrador no puede desactivarse a sí mismo.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var estadoAnterior = EstadoCuenta(usuario);
        usuario.Activo = false;
        // Si nunca se activó, se marca igualmente: ningún flujo público puede reactivar a un desactivado
        usuario.FechaActivacion ??= _reloj.GetUtcNow().UtcDateTime;
        RegistrarCambioDeEstado(actorId, AccionesAuditoria.DesactivarUsuario, usuario, estadoAnterior);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Conflicto();
        }
        await _sesionService.RevocarSesionesDeUsuarioAsync(usuario.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new AdminResultado(ResultadoAdmin.Ok);
    }

    public async Task<AdminResultado> ReactivarAsync(Guid actorId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId, cancellationToken);
        if (usuario is null)
        {
            return new AdminResultado(ResultadoAdmin.NoEncontrado, "El usuario no existe.");
        }

        var estadoAnterior = EstadoCuenta(usuario);
        usuario.Activo = true;
        usuario.FechaActivacion ??= _reloj.GetUtcNow().UtcDateTime;
        RegistrarCambioDeEstado(actorId, AccionesAuditoria.ReactivarUsuario, usuario, estadoAnterior);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflicto();
        }

        return new AdminResultado(ResultadoAdmin.Ok);
    }

    // Activo = false cubre dos casos distintos: nunca activado y desactivado por un Administrador
    private static string EstadoCuenta(Usuario usuario)
        => usuario.Activo ? "Activo" : usuario.FechaActivacion is null ? "PendienteActivacion" : "Desactivado";

    // RF-AUD-04: solo los cambios reales cambian la versión y dejan registro
    private void RegistrarCambioDeEstado(Guid actorId, string accion, Usuario usuario, string estadoAnterior)
    {
        var estadoNuevo = EstadoCuenta(usuario);
        if (estadoNuevo == estadoAnterior)
        {
            return;
        }

        usuario.VersionAdministracion = Guid.NewGuid();
        _auditoria.Registrar(actorId, accion, EntidadesAuditadas.Usuario, usuario.Id,
            new Dictionary<string, object?> { ["estadoCuenta"] = estadoAnterior },
            new Dictionary<string, object?> { ["estadoCuenta"] = estadoNuevo });
    }

    private static AdminResultado Conflicto() => new(ResultadoAdmin.OperacionNoPermitida,
        "El usuario fue modificado por otra operación. Intente de nuevo.");
}
