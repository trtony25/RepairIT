using System.ComponentModel.DataAnnotations;

namespace RepairIT.Shared.Dtos;

/// <summary>Données de clôture d'une réparation terminée : le montant définitif facturé au client.</summary>
public class ClotureReparationDto
{
    [Range(0, 100_000, ErrorMessage = "Le montant doit être positif.")]
    public decimal MontantFinal { get; set; }
}
