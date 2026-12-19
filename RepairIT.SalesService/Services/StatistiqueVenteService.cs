using Microsoft.EntityFrameworkCore;
using RepairIT.SalesService.Data;
using RepairIT.Shared.Dtos;
using RepairIT.Shared.Export;

namespace RepairIT.SalesService.Services;

/// <summary>
/// Implémentation EF Core des statistiques de ventes (Scoped, comme le DbContext).
/// Les regroupements et les sommes sont écrits en LINQ et exécutés par PostgreSQL (GROUP BY, SUM, COUNT) :
/// seules les lignes agrégées sont rapatriées, pas toutes les ventes.
/// </summary>
public class StatistiqueVenteService : IStatistiqueVenteService
{
    /// <summary>Nombre de produits et de ventes récentes affichés sur le tableau de bord.</summary>
    public const int TailleListesTableauDeBord = 5;

    private readonly VenteContext _context;
    private readonly ILogger<StatistiqueVenteService> _logger;

    public StatistiqueVenteService(VenteContext context, ILogger<StatistiqueVenteService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<StatistiquesVentes> CalculerStatistiquesAsync(PeriodeVentes periode)
    {
        var ventes = periode.Appliquer(_context.Ventes.AsNoTracking());

        // Requêtes successives : un DbContext ne supporte pas plusieurs requêtes en parallèle
        var nombreVentes = await ventes.CountAsync();
        var quantiteVendue = await ventes.SumAsync(v => v.Quantite);
        var chiffreAffaires = await ventes.SumAsync(v => v.Montant);
        var nombreClients = await ventes.Select(v => v.ClientId).Distinct().CountAsync();

        var panierMoyen = nombreVentes == 0 ? 0 : Math.Round(chiffreAffaires / nombreVentes, 2);

        _logger.LogInformation("Statistiques calculées : {Nombre} ventes, {ChiffreAffaires} €", nombreVentes, chiffreAffaires);
        return new StatistiquesVentes(nombreVentes, quantiteVendue, chiffreAffaires, panierMoyen, nombreClients);
    }

    public async Task<List<ChiffreAffairesMensuel>> ChiffreAffairesParMoisAsync(PeriodeVentes periode)
    {
        var parMois = await periode.Appliquer(_context.Ventes.AsNoTracking())
            .GroupBy(v => new { v.DateVente.Year, v.DateVente.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Nombre = g.Count(), Total = g.Sum(v => v.Montant) })
            .OrderBy(m => m.Year)
            .ThenBy(m => m.Month)
            .ToListAsync();

        return parMois.Select(m => new ChiffreAffairesMensuel(m.Year, m.Month, m.Nombre, m.Total)).ToList();
    }

    public async Task<List<ProduitVendu>> TopProduitsAsync(int nombre, PeriodeVentes periode)
    {
        // Regroupement par ordinateur ; la désignation la plus grande (ordre alphabétique) sert de libellé
        // si elle a changé entre deux ventes.
        var top = await periode.Appliquer(_context.Ventes.AsNoTracking())
            .GroupBy(v => v.OrdinateurId)
            .Select(g => new
            {
                OrdinateurId = g.Key,
                Designation = g.Max(v => v.Designation),
                Quantite = g.Sum(v => v.Quantite),
                Total = g.Sum(v => v.Montant)
            })
            .OrderByDescending(p => p.Quantite)
            .ThenByDescending(p => p.Total)
            .Take(nombre)
            .ToListAsync();

        return top.Select(p => new ProduitVendu(p.OrdinateurId, p.Designation ?? string.Empty, p.Quantite, p.Total)).ToList();
    }

    public async Task<TableauDeBord> ObtenirTableauDeBordAsync(PeriodeVentes periode)
    {
        var dernieresVentes = await periode.Appliquer(_context.Ventes.AsNoTracking())
            .OrderByDescending(v => v.DateVente)
            .Take(TailleListesTableauDeBord)
            .ToListAsync();

        return new TableauDeBord(
            await CalculerStatistiquesAsync(periode),
            await ChiffreAffairesParMoisAsync(periode),
            await TopProduitsAsync(TailleListesTableauDeBord, periode),
            dernieresVentes);
    }

    public async Task<string> ExporterChiffreAffairesCsvAsync(PeriodeVentes periode)
    {
        var mois = await ChiffreAffairesParMoisAsync(periode);
        _logger.LogInformation("Export CSV du chiffre d'affaires sur {Nombre} mois", mois.Count);

        // Dernière ligne : le total de la période
        var lignes = mois
            .Select(m => (Periode: $"{m.Mois:00}/{m.Annee}", m.NombreVentes, m.ChiffreAffaires))
            .Append((Periode: "Total", NombreVentes: mois.Sum(m => m.NombreVentes), ChiffreAffaires: mois.Sum(m => m.ChiffreAffaires)));

        return ExportCsv.Generer(lignes,
            ("Mois", l => l.Periode),
            ("Nombre de ventes", l => l.NombreVentes),
            ("Chiffre d'affaires", l => l.ChiffreAffaires));
    }

    public async Task<string> ExporterTopProduitsCsvAsync(int nombre, PeriodeVentes periode)
    {
        var produits = await TopProduitsAsync(nombre, periode);
        _logger.LogInformation("Export CSV du top {Nombre} des produits vendus", produits.Count);

        return ExportCsv.Generer(produits.Select((p, index) => (Rang: index + 1, Produit: p)),
            ("Rang", l => l.Rang),
            ("Id ordinateur", l => l.Produit.OrdinateurId),
            ("Ordinateur", l => l.Produit.Designation),
            ("Quantité vendue", l => l.Produit.QuantiteVendue),
            ("Chiffre d'affaires", l => l.Produit.ChiffreAffaires));
    }
}
