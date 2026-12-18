using RepairIT.Shared.Dtos;
using RepairIT.Shared.Models;

namespace RepairIT.SalesService.Services;

/// <summary>
/// Gestion des ventes : enregistrement, historique et export.
/// </summary>
public interface IVenteService
{
    /// <summary>Historique des ventes de la période, de la plus récente à la plus ancienne.</summary>
    Task<List<Vente>> ListerAsync(PeriodeVentes periode);

    /// <returns>La vente, ou null si elle n'existe pas.</returns>
    Task<Vente?> ObtenirParIdAsync(int id);

    /// <returns>La vente créée, avec son identifiant, sa date et son montant total.</returns>
    Task<Vente> EnregistrerAsync(VenteCreationDto demande);

    /// <returns>Le contenu CSV de l'historique des ventes de la période.</returns>
    Task<string> ExporterCsvAsync(PeriodeVentes periode);
}
