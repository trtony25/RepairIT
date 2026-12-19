using System.ComponentModel.DataAnnotations;

namespace RepairIT.Shared.Dtos;

/// <summary>
/// Données saisies pour enregistrer une vente.
/// Identifiant, date de la vente et montant total sont calculés par le service.
/// </summary>
public class VenteCreationDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Le client est obligatoire.")]
    public int ClientId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "L'utilisateur qui enregistre la vente est obligatoire.")]
    public int UtilisateurId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "L'ordinateur vendu est obligatoire.")]
    public int OrdinateurId { get; set; }

    /// <summary>Désignation de l'ordinateur vendu, telle qu'affichée dans le catalogue (ex. « Dell Latitude 5440 »).</summary>
    [Required(ErrorMessage = "La désignation de l'ordinateur est obligatoire.")]
    [StringLength(150)]
    public string Designation { get; set; } = string.Empty;

    [Range(1, 1000, ErrorMessage = "La quantité doit être comprise entre 1 et 1000.")]
    public int Quantite { get; set; } = 1;

    /// <summary>Prix unitaire appliqué, en euros.</summary>
    [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "Le prix unitaire doit être positif.")]
    public decimal PrixUnitaire { get; set; }
}
