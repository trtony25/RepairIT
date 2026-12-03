using Microsoft.EntityFrameworkCore;
using RepairIT.Shared.Models;

namespace RepairIT.RepairService.Data;

/// <summary>
/// Initialisation de la base des réparations au démarrage : migrations puis données de départ
/// si les tables sont vides (chaque jeu de données est vérifié séparément).
/// </summary>
public static class ReparationDbInitializer
{
    public static void Initialiser(ReparationContext context, ILogger logger)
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

        if (!context.Clients.Any())
        {
            context.Clients.AddRange(ClientsInitiaux());
            context.SaveChanges();
            logger.LogInformation("Clients de départ insérés");
        }

        if (!context.TypesReparation.Any())
        {
            context.TypesReparation.AddRange(TypesInitiaux());
            context.SaveChanges();
            logger.LogInformation("Types de réparation de départ insérés");
        }

        logger.LogInformation("Base réparations prête ({Clients} clients, {Types} types de réparation)",
            context.Clients.Count(), context.TypesReparation.Count());
    }

    /// <summary>Clients de démonstration insérés lors du premier lancement.</summary>
    private static IEnumerable<Client> ClientsInitiaux()
    {
        // PostgreSQL (timestamp with time zone) n'accepte que des dates UTC
        var maintenant = DateTime.UtcNow;
        return
        [
            new() { Nom = "Durand", Prenom = "Sophie", Telephone = "0612345678", Email = "sophie.durand@mail.fr", AdressePostale = "12 rue des Lilas, 75011 Paris", DateCreation = maintenant },
            new() { Nom = "Bernard", Prenom = "Lucas", Telephone = "0698765432", AdressePostale = "4 avenue Jean Jaurès, 94200 Ivry-sur-Seine", DateCreation = maintenant },
            new() { Nom = "Petit", Prenom = "Camille", Telephone = "0177889900", Email = "c.petit@entreprise.fr", AdressePostale = "30 boulevard Voltaire, 92130 Issy-les-Moulineaux", DateCreation = maintenant }
        ];
    }

    /// <summary>Types de réparation listés par le sujet.</summary>
    private static IEnumerable<TypeReparation> TypesInitiaux() =>
    [
        new() { Libelle = "Diagnostic" },
        new() { Libelle = "Réinstallation Windows" },
        new() { Libelle = "Nettoyage complet" },
        new() { Libelle = "Changement écran" },
        new() { Libelle = "Changement SSD" },
        new() { Libelle = "Changement RAM" },
        new() { Libelle = "Changement batterie" },
        new() { Libelle = "Suppression virus" },
        new() { Libelle = "Récupération de données" }
    ];
}
