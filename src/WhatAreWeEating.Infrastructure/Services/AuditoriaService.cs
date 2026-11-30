using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Core.Interfaces;

namespace WhatAreWeEating.Infrastructure.Services;

public class AuditoriaService : IAuditoriaService
{
    // Enums por nombre (no por número) y letras como la ñ sin secuencias de escape
    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        Converters = { new JsonStringEnumConverter() },
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    private readonly AppDbContext _context;
    private readonly TimeProvider _reloj;

    public AuditoriaService(AppDbContext context, TimeProvider reloj)
    {
        _context = context;
        _reloj = reloj;
    }

    public void Registrar(
        Guid usuarioActorId, string accion, string entidad, Guid entidadId,
        IReadOnlyDictionary<string, object?> valorAnterior,
        IReadOnlyDictionary<string, object?> valorNuevo)
        => _context.RegistrosAuditoria.Add(RegistroAuditoria.Crear(
            usuarioActorId, accion, entidad, entidadId,
            _reloj.GetUtcNow().UtcDateTime,
            JsonSerializer.Serialize(valorAnterior, OpcionesJson),
            JsonSerializer.Serialize(valorNuevo, OpcionesJson)));
}
