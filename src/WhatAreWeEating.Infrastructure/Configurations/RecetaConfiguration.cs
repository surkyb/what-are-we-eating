using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhatAreWeEating.Recetas.Entities;
using WhatAreWeEating.Recetas.Enums;

namespace WhatAreWeEating.Infrastructure.Configurations;

public class RecetaConfiguration : IEntityTypeConfiguration<Receta>
{
    public void Configure(EntityTypeBuilder<Receta> builder)
    {
        builder.ToTable("Recetas");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Nombre)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(r => r.Instrucciones)
            .IsRequired();

        builder.Property(r => r.ImagenUrl)
            .HasMaxLength(500);

        builder.Property(r => r.MotivoRechazo)
            .HasMaxLength(Receta.LongitudMaximaMotivo);

        builder.Property(r => r.Estado)
            .HasConversion<string>()
            .HasMaxLength(30)
            .HasDefaultValue(EstadoReceta.Borrador)
            .IsRequired()
            // Dos transiciones simultáneas sobre la misma receta: solo guarda la que leyó el estado vigente
            .IsConcurrencyToken();

        builder.Property(r => r.FechaCreacion)
            .IsRequired()
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasIndex(r => r.FechaCreacion);

        builder.HasOne(r => r.Categoria)
            .WithMany(c => c.Recetas)
            .HasForeignKey(r => r.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
