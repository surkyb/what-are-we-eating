using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhatAreWeEating.Core.Entities;

namespace WhatAreWeEating.Infrastructure.Configurations;

public class SolicitudPermisoConfiguration : IEntityTypeConfiguration<SolicitudPermiso>
{
    public void Configure(EntityTypeBuilder<SolicitudPermiso> builder)
    {
        builder.ToTable("SolicitudesPermiso");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Permiso).IsRequired().HasMaxLength(100);

        builder.Property(s => s.Estado)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(s => s.FechaCreacion).IsRequired();
        builder.Property(s => s.MotivoRechazo).HasMaxLength(SolicitudPermiso.LongitudMaximaMotivo);
        builder.Property(s => s.RowVersion).IsRowVersion();

        builder.HasIndex(s => s.SolicitanteId);

        // La comprobación previa del servicio no basta con dos peticiones a la vez: la unicidad la garantiza la base
        builder.HasIndex(s => new { s.SolicitanteId, s.Permiso })
            .IsUnique()
            .HasFilter("[Estado] = 'Pendiente'");
        builder.HasIndex(s => s.Estado);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(s => s.SolicitanteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(s => s.ResueltaPorId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
