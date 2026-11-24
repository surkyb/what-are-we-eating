using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WhatAreWeEating.Core.Entities;

namespace WhatAreWeEating.Infrastructure.Configurations;

public class NotificacionConfiguration : IEntityTypeConfiguration<Notificacion>
{
    public void Configure(EntityTypeBuilder<Notificacion> builder)
    {
        builder.ToTable("Notificaciones");

        builder.HasKey(n => n.Id);

        builder.Property(n => n.Tipo).IsRequired().HasMaxLength(50);
        builder.Property(n => n.Titulo).IsRequired().HasMaxLength(200);
        builder.Property(n => n.Mensaje).IsRequired().HasMaxLength(1000);
        builder.Property(n => n.Leida).IsRequired();
        builder.Property(n => n.FechaCreacion).IsRequired();
        builder.Property(n => n.FechaLectura).IsRequired(false);

        builder.HasIndex(n => new { n.UsuarioId, n.Leida });

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(n => n.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
