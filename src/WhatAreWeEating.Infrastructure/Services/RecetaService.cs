using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Core.Auditoria;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Core.Interfaces;
using WhatAreWeEating.Core.Permisos;
using WhatAreWeEating.Recetas;
using WhatAreWeEating.Recetas.Entities;
using WhatAreWeEating.Recetas.Enums;
using WhatAreWeEating.Recetas.Interfaces;

namespace WhatAreWeEating.Infrastructure.Services;

public class RecetaService : IRecetaService
{
    private readonly AppDbContext _context;
    private readonly IPermisoService _permisos;
    private readonly TimeProvider _reloj;
    private readonly IAuditoriaService _auditoria;
    private readonly INotificacionService? _notificaciones;

    public RecetaService(
        AppDbContext context, IPermisoService permisos, TimeProvider reloj, IAuditoriaService auditoria,
        INotificacionService? notificaciones = null)
    {
        _reloj = reloj;
        _auditoria = auditoria;
        _context = context;
        _permisos = permisos;
        _notificaciones = notificaciones;
    }

    // ---- Catálogos de apoyo ----

    public async Task<Resultado<ElementoCatalogoDto>> CrearCategoriaAsync(string? nombre, CancellationToken ct = default)
    {
        var limpio = nombre?.Trim();
        if (string.IsNullOrEmpty(limpio) || limpio.Length > 100)
        {
            return Invalido<ElementoCatalogoDto>("El nombre de la categoría es obligatorio (máximo 100 caracteres).");
        }

        var categoria = new Categoria { Id = Guid.NewGuid(), Nombre = limpio };
        _context.Categorias.Add(categoria);
        await _context.SaveChangesAsync(ct);
        return new(ResultadoReceta.Ok, new ElementoCatalogoDto(categoria.Id, categoria.Nombre));
    }

    public async Task<Resultado<ElementoCatalogoDto>> CrearIngredienteAsync(string? nombre, string? unidadBase, CancellationToken ct = default)
    {
        var limpio = nombre?.Trim();
        var unidad = string.IsNullOrWhiteSpace(unidadBase) ? null : unidadBase.Trim();
        if (string.IsNullOrEmpty(limpio) || limpio.Length > 150 || unidad?.Length > 50)
        {
            return Invalido<ElementoCatalogoDto>("El nombre del ingrediente es obligatorio (máximo 150 caracteres).");
        }

        var ingrediente = new Ingrediente { Id = Guid.NewGuid(), Nombre = limpio, UnidadBase = unidad };
        _context.Ingredientes.Add(ingrediente);
        await _context.SaveChangesAsync(ct);
        return new(ResultadoReceta.Ok, new ElementoCatalogoDto(ingrediente.Id, ingrediente.Nombre, ingrediente.UnidadBase));
    }

    public async Task<IReadOnlyList<ElementoCatalogoDto>> ListarCategoriasAsync(CancellationToken ct = default)
        => await _context.Categorias.AsNoTracking().OrderBy(c => c.Nombre)
            .Select(c => new ElementoCatalogoDto(c.Id, c.Nombre, null)).ToListAsync(ct);

    public async Task<IReadOnlyList<ElementoCatalogoDto>> ListarIngredientesAsync(CancellationToken ct = default)
        => await _context.Ingredientes.AsNoTracking().OrderBy(i => i.Nombre)
            .Select(i => new ElementoCatalogoDto(i.Id, i.Nombre, i.UnidadBase)).ToListAsync(ct);

    // ---- Borrar de los catálogos ----

    public async Task<Resultado<ElementoCatalogoDto>> BorrarCategoriaAsync(Guid categoriaId, CancellationToken ct = default)
    {
        var categoria = await _context.Categorias.FirstOrDefaultAsync(c => c.Id == categoriaId, ct);
        if (categoria is null)
        {
            return new(ResultadoReceta.NoEncontrada, Mensaje: "La categoría no existe.");
        }

        const string enUso = "No se puede borrar la categoría porque tiene recetas asociadas.";
        if (await CategoriaEnUsoAsync(categoriaId, ct))
        {
            return new(ResultadoReceta.EnUso, Mensaje: enUso);
        }

        var dto = new ElementoCatalogoDto(categoria.Id, categoria.Nombre);
        _context.Categorias.Remove(categoria);

        return await GuardarBorradoAsync(dto, async () => await CategoriaEnUsoAsync(categoriaId, ct), enUso,
            async () => await _context.Categorias.AsNoTracking().AnyAsync(c => c.Id == categoriaId, ct),
            "La categoría no existe.", ct);
    }

    public async Task<Resultado<ElementoCatalogoDto>> BorrarIngredienteAsync(Guid ingredienteId, CancellationToken ct = default)
    {
        var ingrediente = await _context.Ingredientes.FirstOrDefaultAsync(i => i.Id == ingredienteId, ct);
        if (ingrediente is null)
        {
            return new(ResultadoReceta.NoEncontrada, Mensaje: "El ingrediente no existe.");
        }

        const string enUso = "No se puede borrar el ingrediente porque está en recetas o en la despensa de algún usuario.";
        if (await IngredienteEnUsoAsync(ingredienteId, ct))
        {
            return new(ResultadoReceta.EnUso, Mensaje: enUso);
        }

        var dto = new ElementoCatalogoDto(ingrediente.Id, ingrediente.Nombre, ingrediente.UnidadBase);
        _context.Ingredientes.Remove(ingrediente);

        return await GuardarBorradoAsync(dto, async () => await IngredienteEnUsoAsync(ingredienteId, ct), enUso,
            async () => await _context.Ingredientes.AsNoTracking().AnyAsync(i => i.Id == ingredienteId, ct),
            "El ingrediente no existe.", ct);
    }

    private Task<bool> CategoriaEnUsoAsync(Guid categoriaId, CancellationToken ct)
        => _context.Recetas.AsNoTracking().AnyAsync(r => r.CategoriaId == categoriaId, ct);

    private async Task<bool> IngredienteEnUsoAsync(Guid ingredienteId, CancellationToken ct)
        => await _context.RecetaIngredientes.AsNoTracking().AnyAsync(ri => ri.IngredienteId == ingredienteId, ct)
           || await _context.DespensaIngredientes.AsNoTracking().AnyAsync(di => di.IngredienteId == ingredienteId, ct);

    /// <summary>
    /// Guarda el borrado ya preparado. Si otra petición tomó el elemento entre la comprobación y el guardado, la base lo
    /// rechaza por la clave foránea (Restrict): se traduce a "en uso". Si otra lo borró primero, a "no existe".
    /// Cualquier otro fallo se propaga.
    /// </summary>
    private async Task<Resultado<ElementoCatalogoDto>> GuardarBorradoAsync(
        ElementoCatalogoDto dto, Func<Task<bool>> sigueEnUso, string mensajeEnUso,
        Func<Task<bool>> sigueExistiendo, string mensajeNoExiste, CancellationToken ct)
    {
        try
        {
            await _context.SaveChangesAsync(ct);
            return new(ResultadoReceta.Ok, dto);
        }
        catch (DbUpdateException) // incluye DbUpdateConcurrencyException (la fila ya no estaba)
        {
            // Se descartan los cambios pendientes (el borrado) antes de consultar de nuevo
            _context.ChangeTracker.Clear();
            if (!await sigueExistiendo())
            {
                return new(ResultadoReceta.NoEncontrada, Mensaje: mensajeNoExiste);
            }

            if (await sigueEnUso())
            {
                return new(ResultadoReceta.EnUso, Mensaje: mensajeEnUso);
            }

            throw;
        }
    }

    /// <summary>
    /// Tras un fallo al guardar una receta o una despensa: ¿la categoría o algún ingrediente que referencia se borró
    /// justo antes de guardar? Entonces no es un error del servidor, sino un dato que ya no existe.
    /// </summary>
    private async Task<bool> CatalogoBorradoAsync(Guid? categoriaId, IEnumerable<Guid> ingredienteIds, CancellationToken ct)
    {
        _context.ChangeTracker.Clear();
        if (categoriaId is { } c && !await _context.Categorias.AsNoTracking().AnyAsync(x => x.Id == c, ct))
        {
            return true;
        }

        foreach (var id in ingredienteIds)
        {
            if (!await _context.Ingredientes.AsNoTracking().AnyAsync(x => x.Id == id, ct))
            {
                return true;
            }
        }

        return false;
    }

    // ---- 1. Crear ----

    public async Task<Resultado<RecetaDto>> CrearAsync(Guid autorId, RecetaNueva nueva, CancellationToken ct = default)
    {
        var (contenido, error) = await ValidarContenidoAsync(nueva, ct);
        if (contenido is null)
        {
            return Invalido<RecetaDto>(error!);
        }

        var receta = new Receta
        {
            Id = Guid.NewGuid(),
            Nombre = contenido.Nombre,
            Descripcion = contenido.Descripcion,
            Instrucciones = contenido.Instrucciones,
            AutorId = autorId,
            CategoriaId = nueva.CategoriaId,
            Estado = EstadoReceta.Borrador,
            FechaCreacion = _reloj.GetUtcNow().UtcDateTime
        };

        foreach (var linea in contenido.Lineas)
        {
            receta.RecetaIngredientes.Add(new RecetaIngrediente
            {
                RecetaId = receta.Id, IngredienteId = linea.IngredienteId, Cantidad = linea.Cantidad, Unidad = linea.Unidad
            });
        }

        _context.Recetas.Add(receta);
        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Un Administrador pudo borrar la categoría o un ingrediente entre la validación y el guardado
            if (!await CatalogoBorradoAsync(nueva.CategoriaId, contenido.Lineas.Select(l => l.IngredienteId), ct))
            {
                throw;
            }

            return Invalido<RecetaDto>("La categoría o un ingrediente indicado ya no existe.");
        }

        return await CargarDtoAsync(receta.Id, ct);
    }

    private sealed record LineaValidada(Guid IngredienteId, decimal Cantidad, string Unidad);

    private sealed record ContenidoValidado(string Nombre, string? Descripcion, string Instrucciones, List<LineaValidada> Lineas);

    /// <summary>Las mismas reglas de contenido para crear y para editar una receta.</summary>
    private async Task<(ContenidoValidado? Contenido, string? Error)> ValidarContenidoAsync(RecetaNueva nueva, CancellationToken ct)
    {
        var nombre = nueva.Nombre?.Trim();
        var instrucciones = nueva.Instrucciones?.Trim();
        if (string.IsNullOrEmpty(nombre) || nombre.Length > 200 || string.IsNullOrEmpty(instrucciones))
        {
            return (null, "El nombre (máximo 200 caracteres) y las instrucciones son obligatorios.");
        }

        if (!await _context.Categorias.AnyAsync(c => c.Id == nueva.CategoriaId, ct))
        {
            return (null, "La categoría indicada no existe.");
        }

        var lineas = new List<LineaValidada>();
        foreach (var linea in nueva.Ingredientes ?? [])
        {
            if (linea is null)
            {
                return (null, "La lista de ingredientes no admite elementos vacíos.");
            }

            if (!ReglasCantidad.SePuedeGuardar(linea.Cantidad))
            {
                return (null, ReglasCantidad.MensajeFueraDeRango);
            }

            var ingrediente = await _context.Ingredientes.AsNoTracking().FirstOrDefaultAsync(i => i.Id == linea.IngredienteId, ct);
            var unidad = string.IsNullOrWhiteSpace(linea.Unidad) ? ingrediente?.UnidadBase : linea.Unidad.Trim();
            if (ingrediente is null || linea.Cantidad <= 0 || string.IsNullOrEmpty(unidad) || unidad.Length > 50
                || lineas.Any(l => l.IngredienteId == ingrediente.Id))
            {
                return (null, "Cada ingrediente debe existir una sola vez, con cantidad mayor que cero y unidad.");
            }

            lineas.Add(new LineaValidada(ingrediente.Id, linea.Cantidad, unidad));
        }

        var descripcion = string.IsNullOrWhiteSpace(nueva.Descripcion) ? null : nueva.Descripcion.Trim();
        return (new ContenidoValidado(nombre, descripcion, instrucciones, lineas), null);
    }

    // ---- Editar y borrar un Borrador propio ----

    public async Task<Resultado<RecetaDto>> EditarAsync(Guid actorId, Guid recetaId, RecetaNueva cambios, CancellationToken ct = default)
    {
        var receta = await _context.Recetas
            .Include(r => r.RecetaIngredientes).ThenInclude(ri => ri.Ingrediente)
            .FirstOrDefaultAsync(r => r.Id == recetaId, ct);
        if (receta is null)
        {
            return new(ResultadoReceta.NoEncontrada, Mensaje: "La receta no existe.");
        }

        var permiso = receta.PuedeEditar(actorId);
        if (permiso != ResultadoReceta.Ok)
        {
            return new(permiso, Mensaje: MensajeDe(permiso, "editar"));
        }

        var (contenido, error) = await ValidarContenidoAsync(cambios, ct);
        if (contenido is null)
        {
            return Invalido<RecetaDto>(error!);
        }

        receta.Nombre = contenido.Nombre;
        receta.Descripcion = contenido.Descripcion;
        receta.Instrucciones = contenido.Instrucciones;
        receta.CategoriaId = cambios.CategoriaId;

        // Las líneas existentes se actualizan en su sitio: quitar y volver a agregar la misma clave en un solo guardado falla
        foreach (var vieja in receta.RecetaIngredientes.Where(ri => contenido.Lineas.All(l => l.IngredienteId != ri.IngredienteId)).ToList())
        {
            receta.RecetaIngredientes.Remove(vieja);
            _context.Remove(vieja);
        }

        foreach (var linea in contenido.Lineas)
        {
            var existente = receta.RecetaIngredientes.FirstOrDefault(ri => ri.IngredienteId == linea.IngredienteId);
            if (existente is null)
            {
                receta.RecetaIngredientes.Add(new RecetaIngrediente
                {
                    RecetaId = receta.Id, IngredienteId = linea.IngredienteId, Cantidad = linea.Cantidad, Unidad = linea.Unidad
                });
            }
            else
            {
                existente.Cantidad = linea.Cantidad;
                existente.Unidad = linea.Unidad;
            }
        }

        // Si solo cambiaron las líneas, la fila de la receta no se actualizaría y no se comprobaría el estado leído:
        // se fuerza el UPDATE para que una transición simultánea (por ejemplo, enviarla a revisión) gane o pierda limpiamente
        _context.Entry(receta).Property(r => r.Estado).IsModified = true;

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return await PerdioLaCarreraAsync(recetaId, "editar", ct);
        }
        catch (DbUpdateException)
        {
            if (!await CatalogoBorradoAsync(cambios.CategoriaId, contenido.Lineas.Select(l => l.IngredienteId), ct))
            {
                throw;
            }

            return Invalido<RecetaDto>("La categoría o un ingrediente indicado ya no existe.");
        }

        return await CargarDtoAsync(receta.Id, ct);
    }

    public async Task<Resultado<RecetaDto>> BorrarAsync(Guid actorId, Guid recetaId, CancellationToken ct = default)
    {
        var receta = await _context.Recetas
            .Include(r => r.RecetaIngredientes).ThenInclude(ri => ri.Ingrediente)
            .FirstOrDefaultAsync(r => r.Id == recetaId, ct);
        if (receta is null)
        {
            return new(ResultadoReceta.NoEncontrada, Mensaje: "La receta no existe.");
        }

        var permiso = receta.PuedeBorrar(actorId);
        if (permiso != ResultadoReceta.Ok)
        {
            return new(permiso, Mensaje: MensajeDe(permiso, "borrar"));
        }

        var dto = ADto(receta);
        _context.Recetas.Remove(receta);

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // La fila ya no está con el estado y el motivo que leímos: la borró otra petición o cambió de estado
            return await PerdioLaCarreraAsync(recetaId, "borrar", ct);
        }

        return new(ResultadoReceta.Ok, dto);
    }

    private async Task<Resultado<RecetaDto>> PerdioLaCarreraAsync(Guid recetaId, string accion, CancellationToken ct)
        => await _context.Recetas.AsNoTracking().AnyAsync(r => r.Id == recetaId, ct)
            ? new(ResultadoReceta.GuardadoSimultaneo, Mensaje: $"La receta cambió por otra operación y ya no se puede {accion}. Consúltela de nuevo.")
            : new(ResultadoReceta.NoEncontrada, Mensaje: "La receta no existe.");

    // ---- 2 a 5. Transiciones ----

    public Task<Resultado<RecetaDto>> EnviarARevisionAsync(Guid actorId, RolUsuario rol, Guid recetaId, CancellationToken ct = default)
        => CambiarEstadoAsync(recetaId, EstadoReceta.EnRevision, actorId, rol, null, ct);

    public Task<Resultado<RecetaDto>> PublicarAsync(Guid actorId, RolUsuario rol, Guid recetaId, CancellationToken ct = default)
        => CambiarEstadoAsync(recetaId, EstadoReceta.Publicada, actorId, rol, null, ct);

    public Task<Resultado<RecetaDto>> RechazarAsync(Guid actorId, RolUsuario rol, Guid recetaId, string? motivo, CancellationToken ct = default)
        => CambiarEstadoAsync(recetaId, EstadoReceta.Rechazada, actorId, rol, motivo, ct);

    public Task<Resultado<RecetaDto>> RetomarAsync(Guid actorId, RolUsuario rol, Guid recetaId, CancellationToken ct = default)
        => CambiarEstadoAsync(recetaId, EstadoReceta.Borrador, actorId, rol, null, ct);

    public Task<Resultado<RecetaDto>> ArchivarAsync(Guid actorId, RolUsuario rol, Guid recetaId, CancellationToken ct = default)
        => CambiarEstadoAsync(recetaId, EstadoReceta.Archivada, actorId, rol, null, ct);

    private async Task<Resultado<RecetaDto>> CambiarEstadoAsync(
        Guid recetaId, EstadoReceta destino, Guid actorId, RolUsuario rol, string? motivo, CancellationToken ct)
    {
        var receta = await _context.Recetas
            .Include(r => r.RecetaIngredientes).ThenInclude(ri => ri.Ingrediente)
            .FirstOrDefaultAsync(r => r.Id == recetaId, ct);
        if (receta is null)
        {
            return new(ResultadoReceta.NoEncontrada, Mensaje: "La receta no existe.");
        }

        // Los valores anteriores se capturan antes de que la entidad cambie
        var anterior = ValoresDeDecision(receta);

        // Toda la regla vive en Receta.Transicionar (RD-04); aquí solo se persiste si fue Ok
        var resultado = receta.Transicionar(destino, actorId, rol, motivo);
        if (resultado != ResultadoReceta.Ok)
        {
            return new(resultado, Mensaje: MensajeDe(resultado));
        }

        // La decisión administrativa queda en el historial; se guarda junto con el cambio de estado
        RegistrarDecision(receta, destino, actorId, anterior);

        // RF-NOT-03: la transición válida dispara la notificación; se guarda junto con el cambio de estado
        await NotificarTransicionAsync(receta, destino, actorId, ct);

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra transición ganó la carrera: no se guarda ni el estado ni sus notificaciones
            return new(ResultadoReceta.TransicionNoPermitida,
                Mensaje: "La receta cambió de estado por otra operación. Consúltela de nuevo.");
        }

        return new(ResultadoReceta.Ok, ADto(receta));
    }

    // ---- 6. Consultas ----

    public Task<IReadOnlyList<RecetaDto>> ListarPublicadasAsync(CancellationToken ct = default)
        => ListarAsync(r => r.Estado == EstadoReceta.Publicada, ct);

    public Task<IReadOnlyList<RecetaDto>> ListarEnRevisionAsync(CancellationToken ct = default)
        => ListarAsync(r => r.Estado == EstadoReceta.EnRevision, ct);

    public Task<IReadOnlyList<RecetaDto>> ListarDeAutorAsync(Guid autorId, CancellationToken ct = default)
        => ListarAsync(r => r.AutorId == autorId, ct);

    // ---- 7. Despensa ----

    public async Task<Resultado<DespensaItemDto>> GuardarEnDespensaAsync(
        Guid usuarioId, Guid ingredienteId, decimal cantidad, string? unidad, CancellationToken ct = default)
    {
        var ingrediente = await _context.Ingredientes.FirstOrDefaultAsync(i => i.Id == ingredienteId, ct);
        var unidadFinal = string.IsNullOrWhiteSpace(unidad) ? ingrediente?.UnidadBase : unidad.Trim();
        if (ingrediente is null || cantidad < 0 || string.IsNullOrEmpty(unidadFinal) || unidadFinal.Length > 50)
        {
            return Invalido<DespensaItemDto>("El ingrediente debe existir, la cantidad no puede ser negativa y la unidad es obligatoria.");
        }

        if (!ReglasCantidad.SePuedeGuardar(cantidad))
        {
            return Invalido<DespensaItemDto>(ReglasCantidad.MensajeFueraDeRango);
        }

        var despensa = await _context.Despensas.FirstOrDefaultAsync(d => d.UsuarioId == usuarioId, ct);
        var despensaNueva = despensa is null;
        if (despensa is null)
        {
            despensa = new Despensa { Id = Guid.NewGuid(), UsuarioId = usuarioId };
            _context.Despensas.Add(despensa);
        }

        var item = await _context.DespensaIngredientes
            .FirstOrDefaultAsync(di => di.DespensaId == despensa.Id && di.IngredienteId == ingredienteId, ct);
        var itemNuevo = item is null;
        if (item is null)
        {
            _context.DespensaIngredientes.Add(new DespensaIngrediente
            {
                DespensaId = despensa.Id, IngredienteId = ingredienteId, CantidadDisponible = cantidad, Unidad = unidadFinal
            });
        }
        else
        {
            item.CantidadDisponible = cantidad;
            item.Unidad = unidadFinal;
        }

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra petición quitó este ingrediente entre nuestra lectura y el guardado: la fila que íbamos a actualizar ya no está
            return new(ResultadoReceta.GuardadoSimultaneo,
                Mensaje: "Otra operación modificó la despensa al mismo tiempo. Intente de nuevo.");
        }
        catch (DbUpdateException)
        {
            // El índice único de la despensa y la clave de sus ingredientes rechazan la segunda de dos altas
            // simultáneas. Solo es ese caso si la fila que íbamos a crear ya existe; cualquier otro fallo se propaga.
            // Si un Administrador borró el ingrediente justo antes de guardar, es un dato que ya no existe, no un 500
            var ingredienteBorrado = await CatalogoBorradoAsync(null, [ingredienteId], ct);
            if (ingredienteBorrado)
            {
                return Invalido<DespensaItemDto>("El ingrediente ya no existe.");
            }

            var ganoOtra =
                (despensaNueva && await _context.Despensas.AsNoTracking()
                    .AnyAsync(d => d.UsuarioId == usuarioId, ct))
                || (itemNuevo && await _context.DespensaIngredientes.AsNoTracking()
                    .AnyAsync(di => di.DespensaId == despensa.Id && di.IngredienteId == ingredienteId, ct));
            if (!ganoOtra)
            {
                throw;
            }

            return new(ResultadoReceta.GuardadoSimultaneo,
                Mensaje: "Otra operación modificó la despensa al mismo tiempo. Intente de nuevo.");
        }

        return new(ResultadoReceta.Ok, new DespensaItemDto(ingredienteId, ingrediente.Nombre, cantidad, unidadFinal));
    }

    public async Task<IReadOnlyList<DespensaItemDto>> ListarDespensaAsync(Guid usuarioId, CancellationToken ct = default)
        => await _context.DespensaIngredientes.AsNoTracking()
            .Where(di => di.Despensa.UsuarioId == usuarioId)
            .OrderBy(di => di.Ingrediente.Nombre)
            .Select(di => new DespensaItemDto(di.IngredienteId, di.Ingrediente.Nombre, di.CantidadDisponible, di.Unidad))
            .ToListAsync(ct);

    public async Task<Resultado<DespensaItemDto>> QuitarDeDespensaAsync(Guid usuarioId, Guid ingredienteId, CancellationToken ct = default)
    {
        // El usuario sale siempre de la sesión: solo se busca en SU despensa, así que el id de otro no encuentra nada (RD-06)
        var item = await _context.DespensaIngredientes
            .Include(di => di.Ingrediente)
            .FirstOrDefaultAsync(di => di.Despensa.UsuarioId == usuarioId && di.IngredienteId == ingredienteId, ct);
        if (item is null)
        {
            return new(ResultadoReceta.NoEncontrada, Mensaje: "Ese ingrediente no está en su despensa.");
        }

        var dto = new DespensaItemDto(item.IngredienteId, item.Ingrediente.Nombre, item.CantidadDisponible, item.Unidad);
        _context.DespensaIngredientes.Remove(item);

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra petición ya quitó la misma fila: el efecto ocurrió una sola vez y para esta ya no existe
            return new(ResultadoReceta.NoEncontrada, Mensaje: "Ese ingrediente no está en su despensa.");
        }

        return new(ResultadoReceta.Ok, dto);
    }

    // ---- 8. Preparables (requiere permiso concedido) ----

    public async Task<Resultado<IReadOnlyList<RecetaDto>>> ListarPreparablesAsync(Guid usuarioId, CancellationToken ct = default)
    {
        if (!await _permisos.TienePermisoAsync(usuarioId, CatalogoPermisos.ConsultarRecetasPreparables, ct))
        {
            return new(ResultadoReceta.PermisoRequerido,
                Mensaje: $"Requiere el permiso '{CatalogoPermisos.ConsultarRecetasPreparables}'. Solicítelo en POST /permisos/solicitudes.");
        }

        var despensa = await _context.DespensaIngredientes.AsNoTracking()
            .Where(di => di.Despensa.UsuarioId == usuarioId)
            .ToDictionaryAsync(di => di.IngredienteId, ct);

        var publicadas = await _context.Recetas.AsNoTracking()
            .Include(r => r.RecetaIngredientes).ThenInclude(ri => ri.Ingrediente)
            .Where(r => r.Estado == EstadoReceta.Publicada)
            .OrderBy(r => r.Nombre)
            .ToListAsync(ct);

        var preparables = publicadas
            .Where(r => r.RecetaIngredientes.Count > 0 && r.RecetaIngredientes.All(ri =>
                despensa.TryGetValue(ri.IngredienteId, out var d)
                && string.Equals(d.Unidad, ri.Unidad, StringComparison.OrdinalIgnoreCase)
                && d.CantidadDisponible >= ri.Cantidad))
            .Select(ADto)
            .ToList();

        return new(ResultadoReceta.Ok, preparables);
    }

    public async Task<Resultado<IReadOnlyList<RecetaCasiPreparableDto>>> ListarCasiPreparablesAsync(Guid usuarioId, CancellationToken ct = default)
    {
        if (!await _permisos.TienePermisoAsync(usuarioId, CatalogoPermisos.ConsultarRecetasPreparables, ct))
        {
            return new(ResultadoReceta.PermisoRequerido,
                Mensaje: $"Requiere el permiso '{CatalogoPermisos.ConsultarRecetasPreparables}'. Solicítelo en POST /permisos/solicitudes.");
        }

        var despensa = await _context.DespensaIngredientes.AsNoTracking()
            .Where(di => di.Despensa.UsuarioId == usuarioId)
            .ToDictionaryAsync(di => di.IngredienteId, ct);

        var publicadas = await _context.Recetas.AsNoTracking()
            .Include(r => r.RecetaIngredientes).ThenInclude(ri => ri.Ingrediente)
            .Where(r => r.Estado == EstadoReceta.Publicada)
            .ToListAsync(ct);

        var casi = new List<RecetaCasiPreparableDto>();
        foreach (var receta in publicadas.Where(r => r.RecetaIngredientes.Count > 0))
        {
            var faltantes = new List<IngredienteFaltanteDto>();
            foreach (var ri in receta.RecetaIngredientes.OrderBy(i => i.Ingrediente.Nombre))
            {
                if (!despensa.TryGetValue(ri.IngredienteId, out var d))
                {
                    faltantes.Add(new(ri.IngredienteId, ri.Ingrediente.Nombre, ri.Cantidad, ri.Unidad, MotivoFaltante.Ausente));
                }
                else if (!string.Equals(d.Unidad, ri.Unidad, StringComparison.OrdinalIgnoreCase))
                {
                    faltantes.Add(new(ri.IngredienteId, ri.Ingrediente.Nombre, ri.Cantidad, ri.Unidad, MotivoFaltante.UnidadDistinta));
                }
                else if (d.CantidadDisponible < ri.Cantidad)
                {
                    faltantes.Add(new(ri.IngredienteId, ri.Ingrediente.Nombre, ri.Cantidad - d.CantidadDisponible, ri.Unidad, MotivoFaltante.CantidadInsuficiente));
                }
            }

            if (faltantes.Count > 0)
            {
                casi.Add(new(ADto(receta), faltantes));
            }
        }

        // Menos faltantes primero; a igualdad, la que cubre mayor proporción de sus ingredientes y luego por nombre
        IReadOnlyList<RecetaCasiPreparableDto> ordenadas = casi
            .OrderBy(c => c.Faltantes.Count)
            .ThenBy(c => c.Receta.Nombre, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new(ResultadoReceta.Ok, ordenadas);
    }

    // ---- 9. Reporte: tasa de aprobación por categoría (RF-REP-02) ----

    public async Task<ReporteAprobacionPorCategoria> ReporteAprobacionPorCategoriaAsync(
        Guid usuarioId, RolUsuario rol, DateOnly? desde, DateOnly? hasta, CancellationToken ct = default)
    {
        var consulta = _context.Recetas.AsNoTracking().AsQueryable();

        // RF-REP-04: un Estándar solo agrega las recetas de las que es autor
        if (rol != RolUsuario.Administrador)
        {
            consulta = consulta.Where(r => r.AutorId == usuarioId);
        }

        // RF-REP-05: rango inclusivo sobre la fecha de creación
        if (desde is not null)
        {
            var inicio = desde.Value.ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(r => r.FechaCreacion >= inicio);
        }

        if (hasta is not null && hasta < DateOnly.MaxValue)  // el último día posible no tiene "día siguiente": no hay nada que recortar
        {
            var finExclusivo = hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(r => r.FechaCreacion < finExclusivo);
        }

        // RF-REP-02/03: una fila por categoría, agregada en el motor de datos
        var filas = await consulta
            .GroupBy(r => new { r.CategoriaId, r.Categoria.Nombre })
            .Select(g => new
            {
                g.Key.CategoriaId,
                g.Key.Nombre,
                Total = g.Count(),
                // A Archivada solo se llega desde Publicada: esa receta fue aprobada y sigue contando como tal
                Publicadas = g.Count(r => r.Estado == EstadoReceta.Publicada || r.Estado == EstadoReceta.Archivada),
                // El motivo solo se escribe al rechazar y no se borra al retomar: es la huella del rechazo, aunque
                // la receta haya vuelto a Borrador o se haya publicado después
                Rechazadas = g.Count(r => r.Estado == EstadoReceta.Rechazada || r.MotivoRechazo != null),
                EnRevision = g.Count(r => r.Estado == EstadoReceta.EnRevision)
            })
            .ToListAsync(ct);

        var resultado = filas
            .OrderBy(f => f.Nombre)
            .Select(f =>
            {
                var decididas = f.Publicadas + f.Rechazadas;
                decimal? tasa = decididas == 0 ? null : Math.Round((decimal)f.Publicadas / decididas, 4);
                return new FilaAprobacionCategoria(f.CategoriaId, f.Nombre, f.Total, f.Publicadas, f.Rechazadas, f.EnRevision, tasa);
            })
            .ToList();

        return new ReporteAprobacionPorCategoria(desde, hasta, resultado.Sum(f => f.Total), resultado);
    }

    // ---- Apoyo ----

    private static Dictionary<string, object?> ValoresDeDecision(Receta receta)
        => new() { ["Estado"] = receta.Estado, ["MotivoRechazo"] = receta.MotivoRechazo };

    // Publicar, rechazar y archivar son decisiones sobre el contenido de la plataforma (RF-AUD)
    private void RegistrarDecision(Receta receta, EstadoReceta destino, Guid actorId, Dictionary<string, object?> anterior)
    {
        var accion = destino switch
        {
            EstadoReceta.Publicada => AccionesAuditoria.PublicarReceta,
            EstadoReceta.Rechazada => AccionesAuditoria.RechazarReceta,
            EstadoReceta.Archivada => AccionesAuditoria.ArchivarReceta,
            _ => null
        };
        if (accion is null)
        {
            return;
        }

        _auditoria.Registrar(actorId, accion, EntidadesAuditadas.Receta, receta.Id, anterior, ValoresDeDecision(receta));
    }

    private async Task NotificarTransicionAsync(Receta receta, EstadoReceta destino, Guid actorId, CancellationToken ct)
    {
        if (_notificaciones is null)
        {
            return;
        }

        switch (destino)
        {
            case EstadoReceta.EnRevision:
                await _notificaciones.NotificarAAdministradoresAsync(
                    TiposNotificacionReceta.EnRevision,
                    "Receta pendiente de revisión",
                    $"La receta '{receta.Nombre}' fue enviada a revisión.",
                    excluirUsuarioId: actorId, cancellationToken: ct);
                break;

            case EstadoReceta.Publicada:
                await _notificaciones.NotificarAsync(
                    receta.AutorId, TiposNotificacionReceta.Publicada,
                    "Receta publicada", $"Tu receta '{receta.Nombre}' fue publicada.", ct);
                break;

            case EstadoReceta.Rechazada:
                await _notificaciones.NotificarAsync(
                    receta.AutorId, TiposNotificacionReceta.Rechazada,
                    "Receta rechazada", $"Tu receta '{receta.Nombre}' fue rechazada. Motivo: {receta.MotivoRechazo}", ct);
                break;
        }
    }

    private async Task<IReadOnlyList<RecetaDto>> ListarAsync(System.Linq.Expressions.Expression<Func<Receta, bool>> filtro, CancellationToken ct)
    {
        var recetas = await _context.Recetas.AsNoTracking()
            .Include(r => r.RecetaIngredientes).ThenInclude(ri => ri.Ingrediente)
            .Where(filtro).OrderBy(r => r.Nombre).ToListAsync(ct);
        return recetas.Select(ADto).ToList();
    }

    private async Task<Resultado<RecetaDto>> CargarDtoAsync(Guid id, CancellationToken ct)
    {
        var receta = await _context.Recetas.AsNoTracking()
            .Include(r => r.RecetaIngredientes).ThenInclude(ri => ri.Ingrediente)
            .FirstAsync(r => r.Id == id, ct);
        return new(ResultadoReceta.Ok, ADto(receta));
    }

    private static Resultado<T> Invalido<T>(string mensaje) => new(ResultadoReceta.DatosInvalidos, default, mensaje);

    private static string MensajeDe(ResultadoReceta resultado) => resultado switch
    {
        ResultadoReceta.TransicionNoPermitida => "La transición no está permitida desde el estado actual de la receta.",
        ResultadoReceta.RolNoPermitido => "Su rol no puede ejecutar esta transición.",
        ResultadoReceta.NoEsAutor => "Solo el autor de la receta puede hacerlo.",
        ResultadoReceta.DatosIncompletos => "La receta necesita nombre, instrucciones y al menos un ingrediente.",
        ResultadoReceta.MotivoRequerido => "El rechazo requiere un motivo escrito.",
        ResultadoReceta.MotivoDemasiadoLargo => $"El motivo del rechazo admite como máximo {Receta.LongitudMaximaMotivo} caracteres.",
        _ => "Operación no permitida."
    };

    private static string MensajeDe(ResultadoReceta resultado, string accion) => resultado switch
    {
        ResultadoReceta.NoEsAutor => $"Solo el autor de la receta puede {accion}la.",
        ResultadoReceta.TransicionNoPermitida => $"Solo se puede {accion} una receta en Borrador. Si fue rechazada, retómela primero.",
        ResultadoReceta.ConDecisionRegistrada =>
            "La receta ya fue rechazada una vez y esa decisión cuenta en los reportes: no se puede borrar. Puede editarla y volver a enviarla a revisión.",
        _ => "Operación no permitida."
    };

    private static RecetaDto ADto(Receta r) => new(
        r.Id, r.Nombre, r.Descripcion, r.Instrucciones, r.AutorId, r.CategoriaId, r.Estado, r.MotivoRechazo,
        r.RecetaIngredientes
            .Select(ri => new IngredienteRecetaDto(ri.IngredienteId, ri.Ingrediente?.Nombre ?? string.Empty, ri.Cantidad, ri.Unidad))
            .ToList());
}
