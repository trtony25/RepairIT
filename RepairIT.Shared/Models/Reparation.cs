namespace RepairIT.Shared.Models;

/// <summary>
/// Réparation d'un ordinateur déposé par un client.
/// Le client et le type de réparation sont dans la même base (RepairService) : de vraies clés étrangères.
/// L'ordinateur (CatalogService) et l'utilisateur (UserService) appartiennent à d'autres micro-services :
/// seul leur identifiant est conservé, sans clé étrangère entre bases.
/// </summary>
public class Reparation
{
    public int Id { get; set; }

    /// <summary>Date de dépôt de l'ordinateur (UTC), fixée à l'enregistrement.</summary>
    public DateTime DateDepot { get; set; }

    /// <summary>Date de clôture (livraison ou annulation), null tant que la réparation est ouverte.</summary>
    public DateTime? DateCloture { get; set; }

    public StatutReparation Statut { get; set; } = StatutReparation.EnAttente;

    /// <summary>Montant facturé en euros, fixé à la clôture (0 tant que la réparation est ouverte).</summary>
    public decimal Montant { get; set; }

    /// <summary>Panne décrite par le client lors du dépôt.</summary>
    public string Description { get; set; } = string.Empty;

    public int ClientId { get; set; }

    public Client? Client { get; set; }

    public int TypeReparationId { get; set; }

    public TypeReparation? TypeReparation { get; set; }

    /// <summary>Ordinateur concerné (identifiant du CatalogService).</summary>
    public int OrdinateurId { get; set; }

    /// <summary>Utilisateur (gestionnaire) qui a enregistré la réparation (identifiant du UserService).</summary>
    public int UtilisateurId { get; set; }

    /// <summary>Une réparation livrée ou annulée ne peut plus être modifiée.</summary>
    public bool EstCloturee => Statut is StatutReparation.Livre or StatutReparation.Annule;
}
