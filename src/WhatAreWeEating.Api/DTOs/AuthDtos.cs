namespace WhatAreWeEating.Api.DTOs;

public record RegistroRequest(string Nombre, string Correo, string Password);

public record ReenviarActivacionRequest(string Correo);

public record LoginRequest(string Correo, string Password);

public record LoginResponse(string Token, string TipoToken, DateTime Expira);

public record MeResponse(string Nombre, string Correo, string Rol);

public record UsuarioAdminResponse(Guid Id, string Nombre, string Correo, string Rol, bool Activo);

public record CambiarRolRequest(string Rol);

public record RecuperarRequest(string Correo);

public record RestablecerRequest(string Codigo, string PasswordNueva);

public record CambiarPasswordRequest(string PasswordActual, string PasswordNueva);

public record MensajeResponse(string Mensaje);

public record CrearSolicitudPermisoRequest(string? Permiso);

public record RechazarSolicitudPermisoRequest(string? Motivo);

public record SolicitudPermisoResponse(
    Guid Id,
    Guid SolicitanteId,
    string Permiso,
    string Estado,
    DateTime FechaCreacion,
    Guid? ResueltaPorId,
    DateTime? FechaResolucion,
    string? MotivoRechazo,
    DateTime? FechaAplicacion);

public record DirectorioEntradaResponse(string Nombre, string Rol);

public record PreferenciasNotificacionRequest(bool? CorreoActivo);

public record PreferenciasNotificacionResponse(bool CorreoActivo);

public record NotificacionResponse(
    Guid Id, string Tipo, string Titulo, string Mensaje, bool Leida, DateTime FechaCreacion, DateTime? FechaLectura);

public record CorreoColaResponse(
    Guid Id, string Destinatario, string Asunto, string Estado, int Intentos,
    DateTime FechaCreacion, DateTime? FechaUltimoIntento, DateTime? FechaEnvio, string? UltimoError);

// Documentos
public record DocumentoResponse(Guid Id, string Nombre, string Tipo, long TamanoBytes, DateTime FechaSubida, Guid PropietarioId);

// Módulo de recetas
public record CategoriaRequest(string? Nombre);

public record IngredienteRequest(string? Nombre, string? UnidadBase);

public record IngredienteRecetaRequest(Guid IngredienteId, decimal Cantidad, string? Unidad);

public record CrearRecetaRequest(string? Nombre, string? Descripcion, string? Instrucciones, Guid CategoriaId, List<IngredienteRecetaRequest>? Ingredientes);

public record RechazarRecetaRequest(string? Motivo);

public record GuardarDespensaRequest(decimal Cantidad, string? Unidad);

public record SugerenciaRecetasResponse(WhatAreWeEating.Core.Interfaces.ClimaDto Clima, string Criterio, IEnumerable<RecetaResponse> Recetas);

public record IngredienteFaltanteResponse(Guid IngredienteId, string Nombre, decimal Falta, string Unidad, string Motivo);

public record RecetaCasiPreparableResponse(RecetaResponse Receta, IEnumerable<IngredienteFaltanteResponse> Faltantes);

public record RecetaResponse(
    Guid Id, string Nombre, string? Descripcion, string Instrucciones, Guid AutorId, Guid CategoriaId,
    string Estado, string? MotivoRechazo, IEnumerable<WhatAreWeEating.Recetas.Interfaces.IngredienteRecetaDto> Ingredientes);
