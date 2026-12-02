using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Recetas;
using WhatAreWeEating.Recetas.Entities;
using WhatAreWeEating.Recetas.Enums;

namespace WhatAreWeEating.Infrastructure.Services;

/// <summary>
/// Carga categorías, ingredientes y recetas publicadas de demostración cuando se pide con Seed__DatosDemo=true.
/// Solo escribe en una base sin catálogo ni recetas: nunca modifica datos existentes.
/// </summary>
public class DatosDemoSeeder
{
    public const string MensajeCargadosPorOtra = "Siembra: otra instancia cargó los datos de demostración.";

    // Id fijo: si dos instancias arrancan a la vez, la clave primaria rechaza la segunda carga completa
    private static readonly Guid AutorId = new("d3e0a7a4-6c1f-4e55-9d0a-0f7e5c2b9a11");

    private readonly AppDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly TimeProvider _reloj;

    public DatosDemoSeeder(AppDbContext context, IPasswordHasher passwordHasher, TimeProvider reloj)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _reloj = reloj;
    }

    public async Task<string> SembrarAsync(bool activado, CancellationToken ct = default)
    {
        if (!activado)
        {
            return "Siembra: sin datos de demostración (Seed__DatosDemo no es true).";
        }

        if (await _context.Categorias.AnyAsync(ct) || await _context.Ingredientes.AnyAsync(ct)
            || await _context.Recetas.AnyAsync(ct) || await ExisteElAutorAsync(ct))
        {
            return "Siembra: la base ya tiene datos; no se agregaron los de demostración.";
        }

        var ahora = _reloj.GetUtcNow().UtcDateTime;

        // El autor no puede iniciar sesión: está inactivo y su contraseña es un valor aleatorio que no se guarda
        _context.Usuarios.Add(new Usuario
        {
            Id = AutorId,
            Nombre = "Cocina de demostración",
            Correo = "cocina.demo@whatareweeating.invalid",
            PasswordHash = _passwordHasher.HashPassword(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))),
            Activo = false,
            Rol = RolUsuario.Estandar,
            FechaCreacion = ahora
        });

        var categorias = DatosDemo.Categorias
            .ToDictionary(nombre => nombre, nombre => new Categoria { Id = Guid.NewGuid(), Nombre = nombre });
        var ingredientes = DatosDemo.Ingredientes
            .ToDictionary(i => i.Nombre, i => new Ingrediente { Id = Guid.NewGuid(), Nombre = i.Nombre, UnidadBase = i.Unidad });
        _context.Categorias.AddRange(categorias.Values);
        _context.Ingredientes.AddRange(ingredientes.Values);

        foreach (var plato in DatosDemo.Platos)
        {
            _context.Recetas.Add(CrearPublicada(plato, categorias, ingredientes, ahora));
        }

        try
        {
            // Un solo guardado: o entra todo o no entra nada
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            _context.ChangeTracker.Clear();
            if (!await ExisteElAutorAsync(ct))
            {
                throw;
            }

            return MensajeCargadosPorOtra;
        }

        return $"Siembra: datos de demostración cargados ({DatosDemo.Platos.Length} recetas publicadas).";
    }

    private Task<bool> ExisteElAutorAsync(CancellationToken ct)
        => _context.Usuarios.AsNoTracking().AnyAsync(u => u.Id == AutorId, ct);

    private static Receta CrearPublicada(
        DatosDemo.Plato plato, Dictionary<string, Categoria> categorias, Dictionary<string, Ingrediente> ingredientes, DateTime ahora)
    {
        var receta = new Receta
        {
            Id = Guid.NewGuid(),
            Nombre = plato.Nombre,
            Descripcion = plato.Descripcion,
            Instrucciones = plato.Instrucciones,
            AutorId = AutorId,
            CategoriaId = categorias[plato.Categoria].Id,
            FechaCreacion = ahora
        };

        foreach (var linea in plato.Ingredientes)
        {
            var ingrediente = ingredientes[linea.Ingrediente];
            receta.RecetaIngredientes.Add(new RecetaIngrediente
            {
                RecetaId = receta.Id, IngredienteId = ingrediente.Id, Cantidad = linea.Cantidad, Unidad = ingrediente.UnidadBase!
            });
        }

        // Pasa por la misma máquina de estados que cualquier receta (RD-04); la publicación no registra quién decide
        Exigir(receta.Transicionar(EstadoReceta.EnRevision, AutorId, RolUsuario.Estandar));
        Exigir(receta.Transicionar(EstadoReceta.Publicada, Guid.Empty, RolUsuario.Administrador));
        return receta;
    }

    private static void Exigir(ResultadoReceta resultado)
    {
        if (resultado != ResultadoReceta.Ok)
        {
            throw new InvalidOperationException($"Una receta de demostración no cumple las reglas: {resultado}.");
        }
    }
}
