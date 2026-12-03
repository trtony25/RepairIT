using Microsoft.EntityFrameworkCore;
using RepairIT.Shared.Models;

namespace RepairIT.RepairService.Data;

/// <summary>
/// Contexte EF Core du micro-service Réparations (base PostgreSQL dédiée repairit_reparations).
/// Il regroupe les clients et, ensuite, les réparations qui leur sont rattachées.
/// </summary>
public class ReparationContext : DbContext
{
    public ReparationContext(DbContextOptions<ReparationContext> options) : base(options)
    {
    }

    public DbSet<Client> Clients => Set<Client>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Client>(client =>
        {
            client.ToTable("Clients");

            // Index sur le nom : les clients sont triés par nom puis prénom
            client.HasIndex(c => new { c.Nom, c.Prenom });
        });
    }
}
