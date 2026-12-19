using RepairIT.Shared.Dtos;

namespace RepairIT.SalesService.Services;

/// <summary>
/// Statistiques commerciales calculées à partir des ventes : chiffre d'affaires, top des produits,
/// indicateurs du tableau de bord et leurs exports.
/// </summary>
public interface IStatistiqueVenteService
{
    /// <summary>Nombre de ventes, quantité vendue, chiffre d'affaires, panier moyen et nombre de clients.</summary>
    Task<StatistiquesVentes> CalculerStatistiquesAsync(PeriodeVentes periode);

    /// <summary>Chiffre d'affaires mois par mois, du plus ancien au plus récent.</summary>
    Task<List<ChiffreAffairesMensuel>> ChiffreAffairesParMoisAsync(PeriodeVentes periode);

    /// <summary>Les <paramref name="nombre"/> ordinateurs les plus vendus (en quantité, puis en chiffre d'affaires).</summary>
    Task<List<ProduitVendu>> TopProduitsAsync(int nombre, PeriodeVentes periode);

    /// <summary>Indicateurs, chiffre d'affaires mensuel, top 5 des produits et 5 dernières ventes.</summary>
    Task<TableauDeBord> ObtenirTableauDeBordAsync(PeriodeVentes periode);

    /// <returns>Le contenu CSV du chiffre d'affaires mensuel, avec une ligne de total.</returns>
    Task<string> ExporterChiffreAffairesCsvAsync(PeriodeVentes periode);

    /// <returns>Le contenu CSV du top des produits vendus.</returns>
    Task<string> ExporterTopProduitsCsvAsync(int nombre, PeriodeVentes periode);
}
