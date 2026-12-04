using Microsoft.EntityFrameworkCore;
using RepairIT.Shared.Models;

namespace RepairIT.RepairService.Data;

/// <summary>
/// Contexte EF Core du micro-service Réparations (base PostgreSQL dédiée repairit_reparations).
/// Il regroupe les clients, les types de réparation et les réparations.
/// </summary>
public class ReparationContext : DbContext
{
    public ReparationContext(DbContextOptions<ReparationContext> options) : base(options)
    {
    }

    public DbSet<Client> Clients => Set<Client>();

    public DbSet<TypeReparation> TypesReparation => Set<TypeReparation>();

    public DbSet<Reparation> Reparations => Set<Reparation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Client>(client =>
        {
            client.ToTable("Clients");

            // Index sur le nom : les clients sont triés par nom puis prénom
            client.HasIndex(c => new { c.Nom, c.Prenom });
        });

        modelBuilder.Entity<TypeReparation>(type =>
        {
            type.ToTable("TypesReparation");

            // Deux types ne peuvent pas porter le même libellé
            type.HasIndex(t => t.Libelle).IsUnique();
        });

        modelBuilder.Entity<Reparation>(reparation =>
        {
            reparation.ToTable("Reparations");

            reparation.Property(r => r.Statut).HasConversion<string>().HasMaxLength(20);
            reparation.Property(r => r.Montant).HasPrecision(10, 2);
            reparation.Property(r => r.Description).HasMaxLength(1000);

            // Propriété calculée à partir du statut : pas de colonne en base
            reparation.Ignore(r => r.EstCloturee);

            // Restrict : impossible de supprimer un client ou un type qui a un historique de réparations
            reparation.HasOne(r => r.Client).WithMany().HasForeignKey(r => r.ClientId).OnDelete(DeleteBehavior.Restrict);
            reparation.HasOne(r => r.TypeReparation).WithMany().HasForeignKey(r => r.TypeReparationId).OnDelete(DeleteBehavior.Restrict);

            // Les listes sont filtrées par statut et triées par date de dépôt
            reparation.HasIndex(r => r.Statut);
            reparation.HasIndex(r => r.DateDepot);
        });
    }
}
