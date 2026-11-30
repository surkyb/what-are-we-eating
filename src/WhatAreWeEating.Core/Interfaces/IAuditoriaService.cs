namespace WhatAreWeEating.Core.Interfaces;

/// <summary>Registro de eventos auditados. Solo permite agregar: no hay operaciones de edición ni de borrado (RF-AUD-06).</summary>
public interface IAuditoriaService
{
    /// <summary>
    /// Agrega el registro al contexto. NO guarda: lo persiste el SaveChanges de la operación que origina el evento,
    /// así que el cambio y su registro ocurren los dos o ninguno.
    /// Cada operación elige las claves de <paramref name="valorAnterior"/> y <paramref name="valorNuevo"/>;
    /// nunca se pasa una entidad completa ni secretos (contraseñas, hashes, códigos o claves de almacenamiento).
    /// Los valores anteriores deben capturarse antes de modificar la entidad.
    /// </summary>
    void Registrar(
        Guid usuarioActorId, string accion, string entidad, Guid entidadId,
        IReadOnlyDictionary<string, object?> valorAnterior,
        IReadOnlyDictionary<string, object?> valorNuevo);
}
