using RepairIT.Shared.Models;

namespace RepairIT.Shared.Dtos;

/// <summary>Nouveau statut d'une réparation en cours de traitement.</summary>
public class ChangementStatutDto
{
    public StatutReparation Statut { get; set; }
}
