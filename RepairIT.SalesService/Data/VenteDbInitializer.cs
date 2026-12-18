using Microsoft.EntityFrameworkCore;
using RepairIT.Shared.Models;

namespace RepairIT.SalesService.Data;

/// <summary>
/// Initialisation de la base des ventes au démarrage : migrations puis ventes de démonstration
/// si la table est vide, pour que l'historique et le tableau de bord aient des données dès le premier lancement.
/// </summary>
public static class VenteDbInitializer
{
    public static void Initialiser(VenteContext context, ILogger logger)
    {
        // PostgreSQL : Migrate() crée la base si besoin et applique les migrations en attente.
        // Le fournisseur InMemory des tests se contente de créer le modèle.
        if (context.Database.IsRelational())
        {
            context.Database.Migrate();
        }
        else
        {
            context.Database.EnsureCreated();
        }

        if (!context.Ventes.Any())
        {
            context.Ventes.AddRange(VentesInitiales(DateTime.UtcNow));
            context.SaveChanges();
            logger.LogInformation("Ventes de départ insérées");
        }

        logger.LogInformation("Base ventes prête ({Ventes} ventes)", context.Ventes.Count());
    }

    /// <summary>
    /// Ventes de démonstration réparties sur les trois derniers mois. Les identifiants correspondent
    /// aux données de départ des autres services (5 ordinateurs, 3 clients, gestionnaires 2 à 5).
    /// </summary>
    private static IEnumerable<Vente> VentesInitiales(DateTime maintenant) =>
    [
        Vente(maintenant.AddDays(-75), ordinateurId: 1, "Dell Latitude 5440", 1099.00m, quantite: 1, clientId: 1, utilisateurId: 2),
        Vente(maintenant.AddDays(-60), ordinateurId: 3, "Lenovo ThinkCentre M70q", 789.00m, quantite: 4, clientId: 3, utilisateurId: 3),
        Vente(maintenant.AddDays(-41), ordinateurId: 2, "HP EliteBook 840 G10", 1549.00m, quantite: 1, clientId: 2, utilisateurId: 2),
        Vente(maintenant.AddDays(-30), ordinateurId: 3, "Lenovo ThinkCentre M70q", 789.00m, quantite: 2, clientId: 3, utilisateurId: 4),
        Vente(maintenant.AddDays(-12), ordinateurId: 4, "Apple MacBook Air 13 M3", 1499.00m, quantite: 1, clientId: 1, utilisateurId: 5),
        Vente(maintenant.AddDays(-5), ordinateurId: 1, "Dell Latitude 5440", 1099.00m, quantite: 2, clientId: 2, utilisateurId: 3),
        Vente(maintenant.AddDays(-1), ordinateurId: 5, "Asus Zen AiO 24", 999.00m, quantite: 1, clientId: 1, utilisateurId: 2)
    ];

    private static Vente Vente(DateTime date, int ordinateurId, string designation, decimal prixUnitaire, int quantite, int clientId, int utilisateurId) => new()
    {
        // PostgreSQL (timestamp with time zone) n'accepte que des dates UTC
        DateVente = date,
        OrdinateurId = ordinateurId,
        Designation = designation,
        PrixUnitaire = prixUnitaire,
        Quantite = quantite,
        Montant = prixUnitaire * quantite,
        ClientId = clientId,
        UtilisateurId = utilisateurId
    };
}
