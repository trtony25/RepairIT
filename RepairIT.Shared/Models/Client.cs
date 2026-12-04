using System.ComponentModel.DataAnnotations;

namespace RepairIT.Shared.Models;

/// <summary>
/// Client de RepairIT : particulier ou professionnel qui dépose un ordinateur en réparation
/// (et, à partir de la V3, qui achète du matériel).
/// </summary>
public class Client
{
    /// <summary>Identifiant technique généré par la base de données.</summary>
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100)]
    public string Prenom { get; set; } = string.Empty;

    /// <summary>Numéro de téléphone, utilisé pour prévenir le client de la fin d'une réparation.</summary>
    [Required(ErrorMessage = "Le téléphone est obligatoire.")]
    [Phone(ErrorMessage = "Le numéro de téléphone n'est pas valide.")]
    [StringLength(20)]
    public string Telephone { get; set; } = string.Empty;

    /// <summary>Adresse e-mail facultative.</summary>
    [EmailAddress(ErrorMessage = "L'e-mail n'est pas valide.")]
    [StringLength(150)]
    public string? Email { get; set; }

    [Required(ErrorMessage = "L'adresse postale est obligatoire.")]
    [StringLength(250)]
    public string AdressePostale { get; set; } = string.Empty;

    /// <summary>Date d'enregistrement du client (UTC), fixée par le service à la création.</summary>
    public DateTime DateCreation { get; set; }
}
