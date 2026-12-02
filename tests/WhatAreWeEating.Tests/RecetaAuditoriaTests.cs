using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Auditoria;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Infrastructure;
using WhatAreWeEating.Infrastructure.Services;
using WhatAreWeEating.Recetas;
using WhatAreWeEating.Recetas.Entities;
using WhatAreWeEating.Recetas.Enums;
using WhatAreWeEating.Recetas.Interfaces;

namespace WhatAreWeEating.Tests;

/// <summary>
/// Publicar, rechazar y archivar son decisiones del Administrador sobre el contenido de la plataforma: cada una
/// queda en el historial con quién la tomó, cuándo y cómo cambió la receta.
/// </summary>
public class RecetaAuditoriaTests
{
    private static readonly Guid Administrador = Guid.NewGuid();
    private static readonly DateTimeOffset Instante = new(2026, 12, 1, 15, 30, 0, TimeSpan.Zero);

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }

    private static DbContextOptions<AppDbContext> NuevaBase()
        => new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

    private static RecetaService Servicio(AppDbContext contexto)
    {
        var reloj = new RelojFijo(Instante);
        return new RecetaService(
            contexto, new PermisoService(contexto, reloj, new AuditoriaService(contexto, reloj)), reloj,
            new AuditoriaService(contexto, reloj));
    }

    private static Guid Sembrar(DbContextOptions<AppDbContext> opciones, EstadoReceta estado, string? motivo = null)
    {
        using var contexto = new AppDbContext(opciones);
        var autor = new Usuario { Id = Guid.NewGuid(), Nombre = "Ana", Correo = $"{Guid.NewGuid()}@example.com", PasswordHash = "x", Activo = true };
        var categoria = new Categoria { Id = Guid.NewGuid(), Nombre = "Sopas" };
        var receta = new Receta
        {
            Id = Guid.NewGuid(), Nombre = "Sopa", Instrucciones = "Hervir", AutorId = autor.Id,
            CategoriaId = categoria.Id, Estado = estado, MotivoRechazo = motivo
        };
        contexto.AddRange(autor, categoria, receta);
        contexto.SaveChanges();
        return receta.Id;
    }

    private static async Task<List<RegistroAuditoria>> RegistrosAsync(DbContextOptions<AppDbContext> opciones)
    {
        using var contexto = new AppDbContext(opciones);
        return await contexto.RegistrosAuditoria.AsNoTracking().ToListAsync();
    }

    private static Dictionary<string, JsonElement> Valores(string json)
        => JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!;

    [Fact]
    public async Task Publicar_RegistraAlAdministradorLaFechaYElCambioDeEstado()
    {
        // Preparar
        var opciones = NuevaBase();
        var recetaId = Sembrar(opciones, EstadoReceta.EnRevision);

        // Actuar
        using (var contexto = new AppDbContext(opciones))
        {
            await Servicio(contexto).PublicarAsync(Administrador, RolUsuario.Administrador, recetaId);
        }

        // Verificar
        var registro = Assert.Single(await RegistrosAsync(opciones));
        Assert.Equal(AccionesAuditoria.PublicarReceta, registro.Accion);
        Assert.Equal(EntidadesAuditadas.Receta, registro.Entidad);
        Assert.Equal(recetaId, registro.EntidadId);
        Assert.Equal(Administrador, registro.UsuarioActorId);
        Assert.Equal(Instante.UtcDateTime, registro.Fecha);
        Assert.Equal("EnRevision", Valores(registro.ValorAnterior)["Estado"].GetString());
        Assert.Equal("Publicada", Valores(registro.ValorNuevo)["Estado"].GetString());
    }

    [Fact]
    public async Task Rechazar_RegistraElMotivoEnElValorNuevoYNingunoEnElAnterior()
    {
        // Preparar
        var opciones = NuevaBase();
        var recetaId = Sembrar(opciones, EstadoReceta.EnRevision);

        // Actuar
        using (var contexto = new AppDbContext(opciones))
        {
            await Servicio(contexto).RechazarAsync(Administrador, RolUsuario.Administrador, recetaId, "falta sal");
        }

        // Verificar
        var registro = Assert.Single(await RegistrosAsync(opciones));
        Assert.Equal(AccionesAuditoria.RechazarReceta, registro.Accion);
        Assert.Equal(Administrador, registro.UsuarioActorId);
        var anterior = Valores(registro.ValorAnterior);
        var nuevo = Valores(registro.ValorNuevo);
        Assert.Equal("EnRevision", anterior["Estado"].GetString());
        Assert.Equal(JsonValueKind.Null, anterior["MotivoRechazo"].ValueKind);
        Assert.Equal("Rechazada", nuevo["Estado"].GetString());
        Assert.Equal("falta sal", nuevo["MotivoRechazo"].GetString());
    }

    [Fact]
    public async Task Archivar_RegistraElPasoDePublicadaAArchivada()
    {
        // Preparar
        var opciones = NuevaBase();
        var recetaId = Sembrar(opciones, EstadoReceta.Publicada);

        // Actuar
        using (var contexto = new AppDbContext(opciones))
        {
            await Servicio(contexto).ArchivarAsync(Administrador, RolUsuario.Administrador, recetaId);
        }

        // Verificar
        var registro = Assert.Single(await RegistrosAsync(opciones));
        Assert.Equal(AccionesAuditoria.ArchivarReceta, registro.Accion);
        Assert.Equal("Publicada", Valores(registro.ValorAnterior)["Estado"].GetString());
        Assert.Equal("Archivada", Valores(registro.ValorNuevo)["Estado"].GetString());
    }

    [Fact]
    public async Task Rechazar_UnaRecetaQueYaFueRechazadaUnaVez_ConservaElMotivoAnteriorEnElRegistro()
    {
        // Preparar: la receta fue rechazada, el autor la retomó y volvió a revisión
        var opciones = NuevaBase();
        var recetaId = Sembrar(opciones, EstadoReceta.EnRevision, motivo: "falta sal");

        // Actuar
        using (var contexto = new AppDbContext(opciones))
        {
            await Servicio(contexto).RechazarAsync(Administrador, RolUsuario.Administrador, recetaId, "ahora falta agua");
        }

        // Verificar
        var registro = Assert.Single(await RegistrosAsync(opciones));
        Assert.Equal("falta sal", Valores(registro.ValorAnterior)["MotivoRechazo"].GetString());
        Assert.Equal("ahora falta agua", Valores(registro.ValorNuevo)["MotivoRechazo"].GetString());
    }

    [Fact]
    public async Task Enviar_ARevision_NoGeneraRegistroDeAuditoria()
    {
        // Preparar: el envío lo hace el autor, no es una decisión administrativa
        var opciones = NuevaBase();
        Guid recetaId;
        Guid autorId;
        using (var siembra = new AppDbContext(opciones))
        {
            var categoria = new Categoria { Id = Guid.NewGuid(), Nombre = "Sopas" };
            var ingrediente = new Ingrediente { Id = Guid.NewGuid(), Nombre = "Agua", UnidadBase = "ml" };
            var autor = new Usuario { Id = Guid.NewGuid(), Nombre = "Ana", Correo = "ana@example.com", PasswordHash = "x", Activo = true };
            var receta = new Receta
            {
                Id = Guid.NewGuid(), Nombre = "Sopa", Instrucciones = "Hervir", AutorId = autor.Id,
                CategoriaId = categoria.Id, Estado = EstadoReceta.Borrador
            };
            receta.RecetaIngredientes.Add(new RecetaIngrediente { RecetaId = receta.Id, IngredienteId = ingrediente.Id, Cantidad = 1, Unidad = "ml" });
            siembra.AddRange(categoria, ingrediente, autor, receta);
            siembra.SaveChanges();
            recetaId = receta.Id;
            autorId = autor.Id;
        }

        // Actuar
        Resultado<RecetaDto> enviada;
        using (var contexto = new AppDbContext(opciones))
        {
            enviada = await Servicio(contexto).EnviarARevisionAsync(autorId, RolUsuario.Estandar, recetaId);
        }

        // Verificar
        Assert.Equal(ResultadoReceta.Ok, enviada.Codigo);
        Assert.Empty(await RegistrosAsync(opciones));
    }

    [Fact]
    public async Task Publicar_ConUnRolNoPermitido_NoDejaRegistro()
    {
        // Preparar
        var opciones = NuevaBase();
        var recetaId = Sembrar(opciones, EstadoReceta.EnRevision);

        // Actuar
        Resultado<RecetaDto> resultado;
        using (var contexto = new AppDbContext(opciones))
        {
            resultado = await Servicio(contexto).PublicarAsync(Guid.NewGuid(), RolUsuario.Estandar, recetaId);
        }

        // Verificar
        Assert.Equal(ResultadoReceta.RolNoPermitido, resultado.Codigo);
        Assert.Empty(await RegistrosAsync(opciones));
    }

    [Fact]
    public async Task Rechazar_SinMotivo_NoDejaRegistro()
    {
        // Preparar
        var opciones = NuevaBase();
        var recetaId = Sembrar(opciones, EstadoReceta.EnRevision);

        // Actuar
        Resultado<RecetaDto> resultado;
        using (var contexto = new AppDbContext(opciones))
        {
            resultado = await Servicio(contexto).RechazarAsync(Administrador, RolUsuario.Administrador, recetaId, "  ");
        }

        // Verificar
        Assert.Equal(ResultadoReceta.MotivoRequerido, resultado.Codigo);
        Assert.Empty(await RegistrosAsync(opciones));
    }

    [Fact]
    public void LaEntidadReceta_SeAceptaComoFiltroDelHistorial()
    {
        // Preparar y Actuar
        var admitidas = EntidadesAuditadas.Todas;

        // Verificar
        Assert.Contains(EntidadesAuditadas.Receta, admitidas);
    }
}
