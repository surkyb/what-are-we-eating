using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Recetas.Enums;

namespace WhatAreWeEating.Recetas.Interfaces;

public sealed record IngredienteRecetaDto(Guid IngredienteId, string Nombre, decimal Cantidad, string Unidad);

public sealed record RecetaDto(
    Guid Id, string Nombre, string? Descripcion, string Instrucciones, Guid AutorId, Guid CategoriaId,
    EstadoReceta Estado, string? MotivoRechazo, IReadOnlyList<IngredienteRecetaDto> Ingredientes);

public sealed record IngredienteNuevo(Guid IngredienteId, decimal Cantidad, string? Unidad);

public sealed record RecetaNueva(string? Nombre, string? Descripcion, string? Instrucciones, Guid CategoriaId, IReadOnlyList<IngredienteNuevo?>? Ingredientes);

public sealed record ElementoCatalogoDto(Guid Id, string Nombre, string? UnidadBase = null);

public sealed record DespensaItemDto(Guid IngredienteId, string Nombre, decimal CantidadDisponible, string Unidad);

public sealed record FilaAprobacionCategoria(
    Guid CategoriaId, string Categoria, int Total, int Publicadas, int Rechazadas, int EnRevision, decimal? TasaAprobacion);

public sealed record ReporteAprobacionPorCategoria(
    DateOnly? Desde, DateOnly? Hasta, int Total, IReadOnlyList<FilaAprobacionCategoria> Filas);

/// <summary>Por qué un ingrediente de la receta no se cubre con la despensa.</summary>
public enum MotivoFaltante { Ausente, CantidadInsuficiente, UnidadDistinta }

/// <summary>
/// Un ingrediente que le falta al usuario. <paramref name="Falta"/> es la cantidad que falta en la unidad de la receta;
/// con <see cref="MotivoFaltante.UnidadDistinta"/> no se puede comparar y es la cantidad completa que pide la receta.
/// </summary>
public sealed record IngredienteFaltanteDto(Guid IngredienteId, string Nombre, decimal Falta, string Unidad, MotivoFaltante Motivo);

public sealed record RecetaCasiPreparableDto(RecetaDto Receta, IReadOnlyList<IngredienteFaltanteDto> Faltantes);

public sealed record Resultado<T>(ResultadoReceta Codigo, T? Valor = default, string? Mensaje = null)
{
    public bool Exito => Codigo == ResultadoReceta.Ok;
}

/// <summary>Operaciones del negocio de recetas. Cada una se puede usar y probar por separado (RF-NEG-02).</summary>
public interface IRecetaService
{
    // Catálogos de apoyo
    Task<Resultado<ElementoCatalogoDto>> CrearCategoriaAsync(string? nombre, CancellationToken ct = default);
    Task<Resultado<ElementoCatalogoDto>> CrearIngredienteAsync(string? nombre, string? unidadBase, CancellationToken ct = default);
    Task<IReadOnlyList<ElementoCatalogoDto>> ListarCategoriasAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ElementoCatalogoDto>> ListarIngredientesAsync(CancellationToken ct = default);

    /// <summary>
    /// Borra una categoría sin recetas. Inexistente: NoEncontrada; con recetas (también si una se crea al mismo tiempo): EnUso.
    /// </summary>
    Task<Resultado<ElementoCatalogoDto>> BorrarCategoriaAsync(Guid categoriaId, CancellationToken ct = default);

    /// <summary>
    /// Borra un ingrediente que no está en ninguna receta ni despensa. Inexistente: NoEncontrada; en uso
    /// (también si una receta o despensa lo toma al mismo tiempo): EnUso.
    /// </summary>
    Task<Resultado<ElementoCatalogoDto>> BorrarIngredienteAsync(Guid ingredienteId, CancellationToken ct = default);

    // 1. Crear (nace en Borrador)
    Task<Resultado<RecetaDto>> CrearAsync(Guid autorId, RecetaNueva nueva, CancellationToken ct = default);

    // Editar y borrar un Borrador propio (las reglas viven en Receta.PuedeEditar y Receta.PuedeBorrar)
    Task<Resultado<RecetaDto>> EditarAsync(Guid actorId, Guid recetaId, RecetaNueva cambios, CancellationToken ct = default);
    Task<Resultado<RecetaDto>> BorrarAsync(Guid actorId, Guid recetaId, CancellationToken ct = default);

    // 2 a 5. Transiciones de la máquina de estados
    Task<Resultado<RecetaDto>> EnviarARevisionAsync(Guid actorId, RolUsuario rol, Guid recetaId, CancellationToken ct = default);
    Task<Resultado<RecetaDto>> PublicarAsync(Guid actorId, RolUsuario rol, Guid recetaId, CancellationToken ct = default);
    Task<Resultado<RecetaDto>> RechazarAsync(Guid actorId, RolUsuario rol, Guid recetaId, string? motivo, CancellationToken ct = default);
    Task<Resultado<RecetaDto>> RetomarAsync(Guid actorId, RolUsuario rol, Guid recetaId, CancellationToken ct = default);
    Task<Resultado<RecetaDto>> ArchivarAsync(Guid actorId, RolUsuario rol, Guid recetaId, CancellationToken ct = default);

    // 6. Consultas por estado
    Task<IReadOnlyList<RecetaDto>> ListarPublicadasAsync(CancellationToken ct = default);
    Task<IReadOnlyList<RecetaDto>> ListarEnRevisionAsync(CancellationToken ct = default);
    Task<IReadOnlyList<RecetaDto>> ListarDeAutorAsync(Guid autorId, CancellationToken ct = default);

    // 7. Despensa del usuario
    Task<Resultado<DespensaItemDto>> GuardarEnDespensaAsync(Guid usuarioId, Guid ingredienteId, decimal cantidad, string? unidad, CancellationToken ct = default);
    Task<IReadOnlyList<DespensaItemDto>> ListarDespensaAsync(Guid usuarioId, CancellationToken ct = default);
    Task<Resultado<DespensaItemDto>> QuitarDeDespensaAsync(Guid usuarioId, Guid ingredienteId, CancellationToken ct = default);

    // 8. Requiere el permiso concedido por Gestión de permisos (recetas.consultar-preparables)
    Task<Resultado<IReadOnlyList<RecetaDto>>> ListarPreparablesAsync(Guid usuarioId, CancellationToken ct = default);

    /// <summary>
    /// 8b. Recetas publicadas que no se pueden preparar todavía, de la que menos falta a la que más, con lo que falta de cada una.
    /// Las ya preparables no aparecen. Mismo permiso que <see cref="ListarPreparablesAsync"/>.
    /// </summary>
    Task<Resultado<IReadOnlyList<RecetaCasiPreparableDto>>> ListarCasiPreparablesAsync(Guid usuarioId, CancellationToken ct = default);

    /// <summary>
    /// 9. Reporte del negocio (RF-REP-02): ¿qué categorías producen recetas que el Administrador aprueba y cuáles se rechazan?
    /// Una fila por categoría; el Estándar solo cuenta sus recetas; <paramref name="hasta"/> es inclusiva.
    /// </summary>
    Task<ReporteAprobacionPorCategoria> ReporteAprobacionPorCategoriaAsync(
        Guid usuarioId, RolUsuario rol, DateOnly? desde, DateOnly? hasta, CancellationToken ct = default);
}
