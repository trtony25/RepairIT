using System.ComponentModel.DataAnnotations;

namespace RepairIT.Shared.Dtos;

/// <summary>
/// Données saisies pour enregistrer une réparation lors du dépôt d'un ordinateur.
/// Date de dépôt, statut initial et identifiant sont fixés par le service ; le montant l'est à la clôture.
/// </summary>
public class ReparationCreationDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Le client est obligatoire.")]
    public int ClientId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "L'ordinateur est obligatoire.")]
    public int OrdinateurId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "L'utilisateur qui enregistre la réparation est obligatoire.")]
    public int UtilisateurId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Le type de réparation est obligatoire.")]
    public int TypeReparationId { get; set; }

    [Required(ErrorMessage = "La description de la panne est obligatoire.")]
    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;
}
