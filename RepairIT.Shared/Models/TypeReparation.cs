using System.ComponentModel.DataAnnotations;

namespace RepairIT.Shared.Models;

/// <summary>
/// Type de réparation (liste imposée par le sujet : diagnostic, changement d'écran...).
/// C'est une table de référence plutôt qu'une énumération, pour que l'administrateur puisse
/// la gérer dans une version ultérieure.
/// </summary>
public class TypeReparation
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Libelle { get; set; } = string.Empty;
}
