using Microsoft.Extensions.Logging.Abstractions;
using RepairIT.SalesService.Data;
using RepairIT.SalesService.Services;
using RepairIT.Shared.Models;

namespace RepairIT.Tests.TableauDeBord;

/// <summary>
/// Tests des statistiques de ventes : indicateurs, chiffre d'affaires mensuel, top des produits et exports.
/// Jeu de données : 4 ventes sur novembre et décembre 2026, 3 ordinateurs, 2 clients.
/// </summary>
public class StatistiqueVenteServiceTests
{
    private readonly VenteContext _context = TestDbContextFactory.CreerVentes();
    private readonly StatistiqueVenteService _service;

    private static readonly PeriodeVentes ToutesLesVentes = new();

    public StatistiqueVenteServiceTests()
    {
        _service = new StatistiqueVenteService(_context, NullLogger<StatistiqueVenteService>.Instance);
    }

    private void AjouterVentesDeReference()
    {
        _context.Ventes.AddRange(
            Vente(new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc), ordinateurId: 1, "Dell Latitude 5440", 1099m, quantite: 1, clientId: 1),
            Vente(new DateTime(2026, 11, 25, 9, 0, 0, DateTimeKind.Utc), ordinateurId: 3, "Lenovo ThinkCentre M70q", 789m, quantite: 4, clientId: 2),
            Vente(new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc), ordinateurId: 1, "Dell Latitude 5440", 1099m, quantite: 2, clientId: 2),
            Vente(new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc), ordinateurId: 4, "Apple MacBook Air 13 M3", 1499m, quantite: 1, clientId: 1));
        _context.SaveChanges();
    }

    private static Vente Vente(DateTime date, int ordinateurId, string designation, decimal prix, int quantite, int clientId) => new()
    {
        DateVente = date,
        OrdinateurId = ordinateurId,
        Designation = designation,
        PrixUnitaire = prix,
        Quantite = quantite,
        Montant = prix * quantite,
        ClientId = clientId,
        UtilisateurId = 2
    };

    [Fact]
    public async Task CalculerStatistiquesAsync_CalculeLesIndicateurs()
    {
        AjouterVentesDeReference();

        var stats = await _service.CalculerStatistiquesAsync(ToutesLesVentes);

        Assert.Equal(4, stats.NombreVentes);
        Assert.Equal(8, stats.QuantiteVendue);
        Assert.Equal(7952m, stats.ChiffreAffaires);
        Assert.Equal(1988m, stats.PanierMoyen);
        Assert.Equal(2, stats.NombreClients);
    }

    [Fact]
    public async Task CalculerStatistiquesAsync_RetourneDesZerosSansVente()
    {
        var stats = await _service.CalculerStatistiquesAsync(ToutesLesVentes);

        Assert.Equal(0, stats.NombreVentes);
        Assert.Equal(0m, stats.ChiffreAffaires);
        Assert.Equal(0m, stats.PanierMoyen);
    }

    [Fact]
    public async Task CalculerStatistiquesAsync_RespecteLaPeriode()
    {
        AjouterVentesDeReference();

        var stats = await _service.CalculerStatistiquesAsync(new PeriodeVentes { Du = new DateOnly(2026, 12, 1) });

        Assert.Equal(2, stats.NombreVentes);
        Assert.Equal(3697m, stats.ChiffreAffaires);
    }

    [Fact]
    public async Task ChiffreAffairesParMoisAsync_RegroupeParMoisDansLOrdreChronologique()
    {
        AjouterVentesDeReference();

        var mois = await _service.ChiffreAffairesParMoisAsync(ToutesLesVentes);

        Assert.Equal(2, mois.Count);
        Assert.Equal((2026, 11, 2, 4255m), (mois[0].Annee, mois[0].Mois, mois[0].NombreVentes, mois[0].ChiffreAffaires));
        Assert.Equal((2026, 12, 2, 3697m), (mois[1].Annee, mois[1].Mois, mois[1].NombreVentes, mois[1].ChiffreAffaires));
    }

    [Fact]
    public async Task TopProduitsAsync_ClasseParQuantiteVendue()
    {
        AjouterVentesDeReference();

        var top = await _service.TopProduitsAsync(2, ToutesLesVentes);

        Assert.Equal([3, 1], top.Select(p => p.OrdinateurId));
        Assert.Equal("Lenovo ThinkCentre M70q", top[0].Designation);
        Assert.Equal((4, 3156m), (top[0].QuantiteVendue, top[0].ChiffreAffaires));
        Assert.Equal((3, 3297m), (top[1].QuantiteVendue, top[1].ChiffreAffaires));
    }

    [Fact]
    public async Task TopProduitsAsync_DepartageLesExAequoParLeChiffreDAffaires()
    {
        _context.Ventes.AddRange(
            Vente(DateTime.UtcNow, ordinateurId: 5, "Asus Zen AiO 24", 999m, quantite: 1, clientId: 1),
            Vente(DateTime.UtcNow, ordinateurId: 4, "Apple MacBook Air 13 M3", 1499m, quantite: 1, clientId: 1));
        _context.SaveChanges();

        var top = await _service.TopProduitsAsync(5, ToutesLesVentes);

        Assert.Equal([4, 5], top.Select(p => p.OrdinateurId));
    }

    [Fact]
    public async Task ObtenirTableauDeBordAsync_RassembleToutesLesDonnees()
    {
        AjouterVentesDeReference();

        var tableau = await _service.ObtenirTableauDeBordAsync(ToutesLesVentes);

        Assert.Equal(4, tableau.Statistiques.NombreVentes);
        Assert.Equal(2, tableau.ChiffreAffairesParMois.Count);
        Assert.Equal(3, tableau.TopProduits.Count);
        Assert.Equal(new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc), tableau.DernieresVentes[0].DateVente);
    }

    [Fact]
    public async Task ObtenirTableauDeBordAsync_LimiteLesDernieresVentes()
    {
        for (var jour = 1; jour <= 8; jour++)
        {
            _context.Ventes.Add(Vente(new DateTime(2026, 12, jour, 9, 0, 0, DateTimeKind.Utc), ordinateurId: jour, $"PC {jour}", 100m, quantite: 1, clientId: 1));
        }
        _context.SaveChanges();

        var tableau = await _service.ObtenirTableauDeBordAsync(ToutesLesVentes);

        Assert.Equal(StatistiqueVenteService.TailleListesTableauDeBord, tableau.DernieresVentes.Count);
        Assert.Equal(StatistiqueVenteService.TailleListesTableauDeBord, tableau.TopProduits.Count);
        Assert.Equal(8, tableau.DernieresVentes[0].OrdinateurId);
    }

    [Fact]
    public async Task ExporterChiffreAffairesCsvAsync_AjouteUneLigneDeTotal()
    {
        AjouterVentesDeReference();

        var csv = await _service.ExporterChiffreAffairesCsvAsync(ToutesLesVentes);

        var lignes = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(["Mois;Nombre de ventes;Chiffre d'affaires", "11/2026;2;4255", "12/2026;2;3697", "Total;4;7952"], lignes);
    }

    [Fact]
    public async Task ExporterTopProduitsCsvAsync_NumeroteLesProduits()
    {
        AjouterVentesDeReference();

        var csv = await _service.ExporterTopProduitsCsvAsync(2, ToutesLesVentes);

        var lignes = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(3, lignes.Length);
        Assert.Equal("1;3;Lenovo ThinkCentre M70q;4;3156", lignes[1]);
        Assert.Equal("2;1;Dell Latitude 5440;3;3297", lignes[2]);
    }
}
