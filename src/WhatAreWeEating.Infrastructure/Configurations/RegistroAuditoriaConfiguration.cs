using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhatAreWeEating.Core.Entities;

namespace WhatAreWeEating.Infrastructure.Configurations;

/// <summary>
/// Sin relaciones con otras tablas a propósito: ningún borrado en cascada puede eliminar historial (RF-AUD-06).
/// Los valores no tienen largo máximo porque su contenido son campos que cada entidad ya limita.
/// </summary>
public class RegistroAuditoriaConfiguration : IEntityTypeConfiguration<RegistroAuditoria>
{
    public void Configure(EntityTypeBuilder<RegistroAuditoria> builder)
    {
        builder.ToTable("RegistrosAuditoria");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.UsuarioActorId).IsRequired();
        builder.Property(r => r.Accion).IsRequired().HasMaxLength(RegistroAuditoria.LongitudMaximaAccion);
        builder.Property(r => r.Entidad).IsRequired().HasMaxLength(RegistroAuditoria.LongitudMaximaEntidad);
        builder.Property(r => r.EntidadId).IsRequired();
        builder.Property(r => r.Fecha).IsRequired();
        builder.Property(r => r.ValorAnterior).IsRequired();
        builder.Property(r => r.ValorNuevo).IsRequired();

        // Los filtros de la consulta (RF-AUD-07)
        builder.HasIndex(r => r.Fecha);
        builder.HasIndex(r => new { r.UsuarioActorId, r.Fecha });
        builder.HasIndex(r => new { r.Entidad, r.EntidadId });
    }
}
