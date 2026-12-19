using RepairIT.Shared.Models;

namespace RepairIT.Shared.Dtos;

/// <summary>
/// Données complètes du tableau de bord commercial, renvoyées en un seul appel
/// (le front Blazor les affichera en V4).
/// </summary>
/// <param name="Statistiques">Indicateurs principaux de la période.</param>
/// <param name="ChiffreAffairesParMois">Évolution mensuelle du chiffre d'affaires, du plus ancien au plus récent mois.</param>
/// <param name="TopProduits">Ordinateurs les plus vendus.</param>
/// <param name="DernieresVentes">Ventes les plus récentes.</param>
public record TableauDeBord(
    StatistiquesVentes Statistiques,
    List<ChiffreAffairesMensuel> ChiffreAffairesParMois,
    List<ProduitVendu> TopProduits,
    List<Vente> DernieresVentes);
