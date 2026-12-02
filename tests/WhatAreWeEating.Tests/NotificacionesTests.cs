using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Core.Permisos;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas;
using WhatAreWeEating.Recetas.Interfaces;

namespace WhatAreWeEating.Tests;

/// <summary>Notificaciones (RF-NOT-01 a 07) con los servicios reales sobre una base en memoria.</summary>
public class NotificacionesTests
{
    private sealed class Escenario
    {
        public required AppDbContext Contexto { get; init; }
        public required PermisoService Permisos { get; init; }
        public required RecetaService Recetas { get; init; }
        public required NotificacionService Notificaciones { get; init; }
        public required Usuario Admin1 { get; init; }
        public required Usuario Admin2 { get; init; }
        public required Usuario Ana { get; init; }
        public required Usuario Beto { get; init; }
    }

    private static Usuario Nuevo(string nombre, RolUsuario rol, bool activo = true) => new()
    {
        Id = Guid.NewGuid(), Nombre = nombre, Correo = $"{nombre.ToLower()}@example.com",
        PasswordHash = "x", Rol = rol, Activo = activo
    };

    private static Escenario NuevoEscenario()
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var contexto = new AppDbContext(opciones);
        var e = new Escenario
        {
            Contexto = contexto,
            Admin1 = Nuevo("Admin1", RolUsuario.Administrador),
            Admin2 = Nuevo("Admin2", RolUsuario.Administrador),
            Ana = Nuevo("Ana", RolUsuario.Estandar),
            Beto = Nuevo("Beto", RolUsuario.Estandar),
            Notificaciones = new NotificacionService(contexto, TimeProvider.System),
            Permisos = null!,
            Recetas = null!
        };
        contexto.Usuarios.AddRange(e.Admin1, e.Admin2, e.Ana, e.Beto, Nuevo("AdminInactivo", RolUsuario.Administrador, activo: false));
        contexto.SaveChanges();

        var permisos = new PermisoService(contexto, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System), e.Notificaciones);
        return new Escenario
        {
            Contexto = contexto, Admin1 = e.Admin1, Admin2 = e.Admin2, Ana = e.Ana, Beto = e.Beto,
            Notificaciones = e.Notificaciones, Permisos = permisos,
            Recetas = new RecetaService(contexto, permisos, TimeProvider.System, new AuditoriaService(contexto, TimeProvider.System), e.Notificaciones)
        };
    }

    private static async Task<IReadOnlyList<NotificacionDto>> De(Escenario e, Usuario u)
        => await e.Notificaciones.ListarAsync(u.Id, soloNoLeidas: false);

    // RF-NOT-01
    [Fact]
    public async Task CrearSolicitud_NotificaACadaAdministradorActivoYANadieMas()
    {
        // Preparar
        var e = NuevoEscenario();

        // Actuar
        await e.Permisos.CrearAsync(e.Ana.Id, CatalogoPermisos.ConsultarDirectorio);

        // Verificar
        Assert.Single(await De(e, e.Admin1), n => n.Tipo == TiposNotificacion.SolicitudPermisoCreada && !n.Leida);
        Assert.Single(await De(e, e.Admin2), n => n.Tipo == TiposNotificacion.SolicitudPermisoCreada);
        Assert.Empty(await De(e, e.Ana));
        Assert.Empty(await De(e, e.Beto));
        Assert.Equal(2, await e.Contexto.Notificaciones.CountAsync());
    }

    // RF-NOT-02
    [Fact]
    public async Task RechazarSolicitud_NotificaAlSolicitanteConElMotivo()
    {
        // Preparar
        var e = NuevoEscenario();
        var solicitud = (await e.Permisos.CrearAsync(e.Ana.Id, CatalogoPermisos.ConsultarDirectorio)).Solicitud!;

        // Actuar
        await e.Permisos.RechazarAsync(e.Admin1.Id, solicitud.Id, "no procede");

        // Verificar
        var notificacion = Assert.Single(await De(e, e.Ana));
        Assert.Equal(TiposNotificacion.SolicitudPermisoRechazada, notificacion.Tipo);
        Assert.Contains("no procede", notificacion.Mensaje);
        Assert.Empty(await De(e, e.Beto));
    }

    // RF-NOT-02
    [Fact]
    public async Task AprobarSolicitud_NotificaAlSolicitanteQueFueAprobada()
    {
        // Preparar
        var e = NuevoEscenario();
        var solicitud = (await e.Permisos.CrearAsync(e.Ana.Id, CatalogoPermisos.ConsultarDirectorio)).Solicitud!;

        // Actuar
        await e.Permisos.AprobarAsync(e.Admin1.Id, solicitud.Id);

        // Verificar
        var notificacion = Assert.Single(await De(e, e.Ana));
        Assert.Equal(TiposNotificacion.SolicitudPermisoAprobada, notificacion.Tipo);
    }

    // RF-NOT-02: una resolución rechazada no deja notificaciones
    [Fact]
    public async Task AprobarSolicitudYaResuelta_NoCreaNotificacionesNuevas()
    {
        // Preparar
        var e = NuevoEscenario();
        var solicitud = (await e.Permisos.CrearAsync(e.Ana.Id, CatalogoPermisos.ConsultarDirectorio)).Solicitud!;
        await e.Permisos.AprobarAsync(e.Admin1.Id, solicitud.Id);
        var antes = await e.Contexto.Notificaciones.CountAsync();

        // Actuar
        var segunda = await e.Permisos.AprobarAsync(e.Admin1.Id, solicitud.Id);

        // Verificar
        Assert.False(segunda.Exito);
        Assert.Equal(antes, await e.Contexto.Notificaciones.CountAsync());
    }

    // RF-NOT-03
    [Fact]
    public async Task EnviarRecetaARevision_NotificaALosAdministradores()
    {
        // Preparar
        var e = NuevoEscenario();
        var receta = await RecetaListaAsync(e);

        // Actuar
        await e.Recetas.EnviarARevisionAsync(e.Ana.Id, RolUsuario.Estandar, receta.Id);

        // Verificar
        Assert.Single(await De(e, e.Admin1), n => n.Tipo == TiposNotificacionReceta.EnRevision);
        Assert.Single(await De(e, e.Admin2), n => n.Tipo == TiposNotificacionReceta.EnRevision);
        Assert.Empty(await De(e, e.Ana));
    }

    // RF-NOT-03
    [Fact]
    public async Task RechazarReceta_NotificaAlAutorConElMotivo()
    {
        // Preparar
        var e = NuevoEscenario();
        var receta = await RecetaListaAsync(e);
        await e.Recetas.EnviarARevisionAsync(e.Ana.Id, RolUsuario.Estandar, receta.Id);

        // Actuar
        await e.Recetas.RechazarAsync(e.Admin1.Id, RolUsuario.Administrador, receta.Id, "falta detalle");

        // Verificar
        var notificacion = Assert.Single(await De(e, e.Ana));
        Assert.Equal(TiposNotificacionReceta.Rechazada, notificacion.Tipo);
        Assert.Contains("falta detalle", notificacion.Mensaje);
    }

    // RF-NOT-03: la transición prohibida no notifica
    [Fact]
    public async Task PublicarRecetaEnBorrador_SeRechazaYNoNotifica()
    {
        // Preparar
        var e = NuevoEscenario();
        var receta = await RecetaListaAsync(e);

        // Actuar
        var resultado = await e.Recetas.PublicarAsync(e.Admin1.Id, RolUsuario.Administrador, receta.Id);

        // Verificar
        Assert.False(resultado.Exito);
        Assert.Equal(0, await e.Contexto.Notificaciones.CountAsync());
    }

    // RF-NOT-04
    [Fact]
    public async Task Listar_SoloDevuelveLasPropiasYDistingueLeidas()
    {
        // Preparar
        var e = NuevoEscenario();
        await e.Permisos.CrearAsync(e.Ana.Id, CatalogoPermisos.ConsultarDirectorio);
        await e.Permisos.CrearAsync(e.Beto.Id, CatalogoPermisos.ConsultarRecetasPreparables);
        var propias = await De(e, e.Admin1);
        await e.Notificaciones.MarcarLeidaAsync(e.Admin1.Id, propias[0].Id);

        // Actuar
        var todas = await e.Notificaciones.ListarAsync(e.Admin1.Id, soloNoLeidas: false);
        var noLeidas = await e.Notificaciones.ListarAsync(e.Admin1.Id, soloNoLeidas: true);

        // Verificar
        Assert.Equal(2, todas.Count);
        Assert.Single(noLeidas);
        Assert.Equal(1, todas.Count(n => n.Leida));
        Assert.Empty(await De(e, e.Ana));
    }

    // RF-NOT-05
    [Fact]
    public async Task MarcarLeida_NotificacionDeOtroUsuario_SeRechazaYSigueSinLeer()
    {
        // Preparar
        var e = NuevoEscenario();
        await e.Permisos.CrearAsync(e.Ana.Id, CatalogoPermisos.ConsultarDirectorio);
        var ajena = (await De(e, e.Admin1)).Single();

        // Actuar
        var resultado = await e.Notificaciones.MarcarLeidaAsync(e.Admin2.Id, ajena.Id);

        // Verificar
        Assert.Equal(ResultadoNotificacion.NoEsDelUsuario, resultado.Resultado);
        Assert.False((await De(e, e.Admin1)).Single().Leida);
    }

    // RF-NOT-05
    [Fact]
    public async Task MarcarLeida_NotificacionPropia_QuedaLeidaConFecha()
    {
        // Preparar
        var e = NuevoEscenario();
        await e.Permisos.CrearAsync(e.Ana.Id, CatalogoPermisos.ConsultarDirectorio);
        var propia = (await De(e, e.Admin1)).Single();

        // Actuar
        var resultado = await e.Notificaciones.MarcarLeidaAsync(e.Admin1.Id, propia.Id);

        // Verificar
        Assert.True(resultado.Exito);
        Assert.True(resultado.Notificacion!.Leida);
        Assert.NotNull(resultado.Notificacion.FechaLectura);
    }

    // RF-NOT-05
    [Fact]
    public async Task MarcarLeida_NotificacionInexistente_NoSeEncuentra()
    {
        // Preparar
        var e = NuevoEscenario();

        // Actuar
        var resultado = await e.Notificaciones.MarcarLeidaAsync(e.Ana.Id, Guid.NewGuid());

        // Verificar
        Assert.Equal(ResultadoNotificacion.NoEncontrada, resultado.Resultado);
    }

    // RF-NOT-06
    [Fact]
    public async Task Notificar_ConCorreoActivo_EncolaUnCorreoPendienteAlCorreoDelDestinatario()
    {
        // Preparar
        var e = NuevoEscenario();

        // Actuar
        await e.Permisos.CrearAsync(e.Ana.Id, CatalogoPermisos.ConsultarDirectorio);

        // Verificar
        var correos = await e.Contexto.CorreosEnCola.ToListAsync();
        Assert.Equal(2, correos.Count);
        Assert.All(correos, c => Assert.Equal(EstadoCorreo.Pendiente, c.Estado));
        Assert.Contains(correos, c => c.Destinatario == e.Admin1.Correo);
        Assert.Contains(correos, c => c.Destinatario == e.Admin2.Correo);
    }

    // RF-NOT-07
    [Fact]
    public async Task Notificar_ConCorreoDesactivado_QuedaLaInternaYNoSeEncolaCorreo()
    {
        // Preparar
        var e = NuevoEscenario();
        await e.Notificaciones.ActualizarCorreoActivoAsync(e.Ana.Id, false);
        var solicitud = (await e.Permisos.CrearAsync(e.Ana.Id, CatalogoPermisos.ConsultarDirectorio)).Solicitud!;
        var correosAntes = await e.Contexto.CorreosEnCola.CountAsync(c => c.Destinatario == e.Ana.Correo);

        // Actuar
        await e.Permisos.AprobarAsync(e.Admin1.Id, solicitud.Id);

        // Verificar
        Assert.Single(await De(e, e.Ana));
        Assert.Equal(correosAntes, await e.Contexto.CorreosEnCola.CountAsync(c => c.Destinatario == e.Ana.Correo));
        Assert.Equal(0, await e.Contexto.CorreosEnCola.CountAsync(c => c.Destinatario == e.Ana.Correo));
        Assert.False(await e.Notificaciones.ObtenerCorreoActivoAsync(e.Ana.Id));
    }

    private static async Task<RecetaDto> RecetaListaAsync(Escenario e)
    {
        var categoria = (await e.Recetas.CrearCategoriaAsync("Sopas")).Valor!;
        var ingrediente = (await e.Recetas.CrearIngredienteAsync("Pollo", "g")).Valor!;
        var nueva = new RecetaNueva("Sopa de pollo", null, "Hervir", categoria.Id,
            [new IngredienteNuevo(ingrediente.Id, 200, "g")]);
        return (await e.Recetas.CrearAsync(e.Ana.Id, nueva)).Valor!;
    }
}
