using Microsoft.EntityFrameworkCore;
using RepairIT.Shared.Models;

namespace RepairIT.SalesService.Data;

/// <summary>
/// Contexte EF Core du micro-service Ventes (base PostgreSQL dédiée repairit_ventes).
/// </summary>
public class VenteContext : DbContext
{
    public VenteContext(DbContextOptions<VenteContext> options) : base(options)
    {
    }

    public DbSet<Vente> Ventes => Set<Vente>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Vente>(vente =>
        {
            vente.ToTable("Ventes");

            vente.Property(v => v.Montant).HasPrecision(10, 2);
            vente.Property(v => v.PrixUnitaire).HasPrecision(10, 2);

            // L'historique et le chiffre d'affaires sont filtrés par date,
            // le top des produits est regroupé par ordinateur
            vente.HasIndex(v => v.DateVente);
            vente.HasIndex(v => v.OrdinateurId);
        });
    }
}
