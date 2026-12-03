using RepairIT.Shared.Dtos;
using RepairIT.Shared.Models;

namespace RepairIT.RepairService.Services;

/// <summary>
/// Gestion des réparations : enregistrement au dépôt, suivi du statut et clôture.
/// (L'archivage a été retiré du périmètre du projet.)
/// </summary>
public interface IReparationService
{
    /// <summary>Réparations, de la plus récente à la plus ancienne.</summary>
    Task<List<Reparation>> ListerAsync();

    /// <returns>La réparation avec son client et son type, ou null si elle n'existe pas.</returns>
    Task<Reparation?> ObtenirParIdAsync(int id);

    /// <summary>Enregistre une réparation "En attente" ; refusée si le client ou le type n'existe pas.</summary>
    Task<ResultatOperation<Reparation>> EnregistrerAsync(ReparationCreationDto demande);

    /// <summary>Fait avancer une réparation ouverte (diagnostic, en cours, terminé) ou l'annule.</summary>
    Task<ResultatOperation<Reparation>> ChangerStatutAsync(int id, StatutReparation nouveauStatut);

    /// <summary>Clôture une réparation terminée : livraison au client et montant définitif.</summary>
    Task<ResultatOperation<Reparation>> CloturerAsync(int id, decimal montantFinal);
}
