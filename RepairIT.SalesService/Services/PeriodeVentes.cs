using RepairIT.Shared.Models;

namespace RepairIT.SalesService.Services;

/// <summary>
/// Période facultative sur laquelle filtrer les ventes (paramètres d'URL ?du=2026-12-01&amp;au=2026-12-31).
/// Les deux bornes sont incluses ; une borne absente signifie « sans limite ».
/// Les jours sont interprétés en UTC, comme les dates enregistrées en base.
/// </summary>
public class PeriodeVentes
{
    /// <summary>Premier jour inclus (aucune limite si null).</summary>
    public DateOnly? Du { get; init; }

    /// <summary>Dernier jour inclus (aucune limite si null).</summary>
    public DateOnly? Au { get; init; }

    /// <summary>Une période dont le début est après la fin ne contient aucune vente : elle est refusée.</summary>
    public bool EstValide => Du is null || Au is null || Du <= Au;

    /// <summary>Restreint la requête aux ventes de la période (filtre traduit en SQL par EF Core).</summary>
    public IQueryable<Vente> Appliquer(IQueryable<Vente> ventes)
    {
        if (Du is { } du)
        {
            var debut = du.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            ventes = ventes.Where(v => v.DateVente >= debut);
        }

        if (Au is { } au)
        {
            // Borne exclusive au lendemain minuit : toute la journée "au" est incluse
            var finExclue = au.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            ventes = ventes.Where(v => v.DateVente < finExclue);
        }

        return ventes;
    }
}
