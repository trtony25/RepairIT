using System.ComponentModel.DataAnnotations;

namespace RepairIT.Shared.Models;

/// <summary>
/// Vente d'un ordinateur du catalogue à un client.
/// Le client (RepairService), l'ordinateur (CatalogService) et l'utilisateur (UserService) appartiennent
/// à d'autres micro-services : seuls leurs identifiants sont conservés, sans clé étrangère entre bases.
/// </summary>
public class Vente
{
    public int Id { get; set; }

    /// <summary>Date de la vente (UTC), fixée par le service à l'enregistrement.</summary>
    public DateTime DateVente { get; set; }

    /// <summary>Montant total de la vente en euros : quantité × prix unitaire, calculé par le service.</summary>
    public decimal Montant { get; set; }

    /// <summary>Nombre d'exemplaires vendus.</summary>
    public int Quantite { get; set; }

    /// <summary>Prix unitaire appliqué au moment de la vente (le prix du catalogue peut changer ensuite).</summary>
    public decimal PrixUnitaire { get; set; }

    /// <summary>
    /// Désignation de l'ordinateur au moment de la vente (ex. « Dell XPS 13 »). Conservée avec la vente
    /// pour que l'historique et le top des produits restent lisibles sans interroger le catalogue.
    /// </summary>
    [StringLength(150)]
    public string Designation { get; set; } = string.Empty;

    /// <summary>Client acheteur (identifiant du RepairService, qui gère les clients).</summary>
    public int ClientId { get; set; }

    /// <summary>Utilisateur (gestionnaire) qui a enregistré la vente (identifiant du UserService).</summary>
    public int UtilisateurId { get; set; }

    /// <summary>Ordinateur vendu (identifiant du CatalogService).</summary>
    public int OrdinateurId { get; set; }
}
