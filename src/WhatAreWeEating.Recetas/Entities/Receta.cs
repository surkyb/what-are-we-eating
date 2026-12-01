using WhatAreWeEating.Core.Enums;
using WhatAreWeEating.Recetas.Enums;
using WhatAreWeEating.Recetas.Estados;

namespace WhatAreWeEating.Recetas.Entities;

public class Receta
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string Instrucciones { get; set; } = string.Empty;
    public string? ImagenUrl { get; set; }

    // Apunta a un usuario del Core; sin navegación porque el Core aun no expone una entidad Usuario.
    public Guid AutorId { get; set; }

    public EstadoReceta Estado { get; set; } = EstadoReceta.Borrador;

    /// <summary>Fecha de creación; el reporte del negocio filtra por rango sobre ella (RF-REP-05).</summary>
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    /// <summary>Motivo escrito por el Administrador al pasar a Rechazada.</summary>
    public string? MotivoRechazo { get; set; }

    /// <summary>Largo máximo del motivo de rechazo; la columna se declara con este mismo valor (RD-07).</summary>
    public const int LongitudMaximaMotivo = 500;

    public Guid CategoriaId { get; set; }
    public Categoria Categoria { get; set; } = null!;

    public ICollection<RecetaIngrediente> RecetaIngredientes { get; set; } = new List<RecetaIngrediente>();

    /// <summary>
    /// ÚNICO punto que cambia el estado de una receta (RD-04): consulta la tabla, verifica el rol y aplica
    /// la condición de la transición. Si se rechaza, el estado y los demás datos quedan intactos.
    /// </summary>
    public ResultadoReceta Transicionar(EstadoReceta destino, Guid actorId, RolUsuario rolActor, string? motivo = null)
    {
        if (!TransicionesReceta.EsTransicionPermitida(Estado, destino))
        {
            return ResultadoReceta.TransicionNoPermitida;
        }

        if (TransicionesReceta.RolRequerido(Estado, destino) != rolActor)
        {
            return ResultadoReceta.RolNoPermitido;
        }

        switch (Estado, destino)
        {
            case (EstadoReceta.Borrador, EstadoReceta.EnRevision):
                var envio = ValidarEnvioARevision(actorId);
                if (envio != ResultadoReceta.Ok) return envio;
                break;

            case (EstadoReceta.EnRevision, EstadoReceta.Rechazada):
                if (string.IsNullOrWhiteSpace(motivo)) return ResultadoReceta.MotivoRequerido;
                if (motivo.Trim().Length > LongitudMaximaMotivo) return ResultadoReceta.MotivoDemasiadoLargo;
                MotivoRechazo = motivo.Trim();
                break;

            case (EstadoReceta.Rechazada, EstadoReceta.Borrador):
                if (actorId != AutorId) return ResultadoReceta.NoEsAutor;
                break;
        }

        Estado = destino;
        return ResultadoReceta.Ok;
    }

    /// <summary>
    /// Editar el contenido solo lo hace el autor y solo mientras la receta es un Borrador: en revisión el
    /// Administrador la está leyendo y publicada ya la ven los demás (para corregir una rechazada se retoma).
    /// </summary>
    public ResultadoReceta PuedeEditar(Guid actorId)
    {
        if (actorId != AutorId) return ResultadoReceta.NoEsAutor;
        return Estado == EstadoReceta.Borrador ? ResultadoReceta.Ok : ResultadoReceta.TransicionNoPermitida;
    }

    /// <summary>
    /// Borrar solo lo hace el autor, solo en Borrador y solo si nunca fue rechazada: el reporte de aprobación
    /// cuenta como rechazo toda receta con motivo de rechazo, aunque haya vuelto a Borrador, y borrarla borraría
    /// esa decisión. Las demás se archivan.
    /// </summary>
    public ResultadoReceta PuedeBorrar(Guid actorId)
    {
        if (actorId != AutorId) return ResultadoReceta.NoEsAutor;
        if (Estado != EstadoReceta.Borrador) return ResultadoReceta.TransicionNoPermitida;
        return MotivoRechazo is null ? ResultadoReceta.Ok : ResultadoReceta.ConDecisionRegistrada;
    }

    private ResultadoReceta ValidarEnvioARevision(Guid actorId)
    {
        if (actorId != AutorId) return ResultadoReceta.NoEsAutor;
        if (string.IsNullOrWhiteSpace(Nombre) || string.IsNullOrWhiteSpace(Instrucciones) || RecetaIngredientes.Count == 0)
        {
            return ResultadoReceta.DatosIncompletos;
        }

        return ResultadoReceta.Ok;
    }
}
