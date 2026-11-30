using Microsoft.EntityFrameworkCore;
using WhatAreWeEating.Infrastructure.Conversores;
using WhatAreWeEating.Core.Entities;
using WhatAreWeEating.Recetas.Entities;

namespace WhatAreWeEating.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Core
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<TokenUnUso> TokensUnUso => Set<TokenUnUso>();
    public DbSet<CorreoEnCola> CorreosEnCola => Set<CorreoEnCola>();
    public DbSet<Sesion> Sesiones => Set<Sesion>();
    public DbSet<SolicitudPermiso> SolicitudesPermiso => Set<SolicitudPermiso>();
    public DbSet<PermisoConcedido> PermisosConcedidos => Set<PermisoConcedido>();

    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<Documento> Documentos => Set<Documento>();
    public DbSet<RegistroAuditoria> RegistrosAuditoria => Set<RegistroAuditoria>();

    // Recetas
    public DbSet<Receta> Recetas => Set<Receta>();
    public DbSet<Ingrediente> Ingredientes => Set<Ingrediente>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Despensa> Despensas => Set<Despensa>();
    public DbSet<RecetaIngrediente> RecetaIngredientes => Set<RecetaIngrediente>();
    public DbSet<DespensaIngrediente> DespensaIngredientes => Set<DespensaIngrediente>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        => configurationBuilder.Properties<DateTime>().HaveConversion<FechaUtcConverter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    // Las sobrecargas sin acceptAllChangesOnSuccess pasan por estas dos
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ProtegerHistorialDeAuditoria();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ProtegerHistorialDeAuditoria();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// RF-AUD-06: el historial solo admite altas. No cubre ExecuteUpdate, ExecuteDelete, SQL directo
    /// ni cambios hechos por fuera de la aplicación.
    /// </summary>
    private void ProtegerHistorialDeAuditoria()
    {
        if (ChangeTracker.Entries<RegistroAuditoria>()
            .Any(e => e.State is EntityState.Modified or EntityState.Deleted))
        {
            throw new InvalidOperationException("El historial de auditoría no se puede modificar ni eliminar.");
        }
    }
}
