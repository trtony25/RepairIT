using Microsoft.Extensions.Logging.Abstractions;
using RepairIT.SalesService.Data;
using RepairIT.SalesService.Services;
using RepairIT.Shared.Dtos;
using RepairIT.Shared.Models;

namespace RepairIT.Tests.Ventes;

/// <summary>
/// Tests du service des ventes : enregistrement (montant et date calculés), historique et export.
/// </summary>
public class VenteServiceTests
{
    private readonly VenteContext _context = TestDbContextFactory.CreerVentes();
    private readonly VenteService _service;

    public VenteServiceTests()
    {
        _service = new VenteService(_context, NullLogger<VenteService>.Instance);
    }

    private static VenteCreationDto Demande(int quantite = 2, decimal prixUnitaire = 789.00m) => new()
    {
        ClientId = 1,
        UtilisateurId = 2,
        OrdinateurId = 3,
        Designation = "  Lenovo ThinkCentre M70q  ",
        Quantite = quantite,
        PrixUnitaire = prixUnitaire
    };

    /// <summary>Ajoute directement en base une vente datée, pour tester l'historique.</summary>
    private Vente AjouterVente(DateTime date, decimal montant = 100m)
    {
        var vente = new Vente { DateVente = date, Designation = "Dell Latitude 5440", Quantite = 1, PrixUnitaire = montant, Montant = montant, ClientId = 1, UtilisateurId = 2, OrdinateurId = 1 };
        _context.Ventes.Add(vente);
        _context.SaveChanges();
        return vente;
    }

    [Fact]
    public async Task EnregistrerAsync_CalculeLeMontantEtFixeLaDateDuJour()
    {
        var avant = DateTime.UtcNow;

        var vente = await _service.EnregistrerAsync(Demande(quantite: 3, prixUnitaire: 499.90m));

        Assert.True(vente.Id > 0);
        Assert.Equal(1499.70m, vente.Montant);
        Assert.InRange(vente.DateVente, avant, DateTime.UtcNow);
        Assert.Equal(DateTimeKind.Utc, vente.DateVente.Kind);
    }

    [Fact]
    public async Task EnregistrerAsync_ConserveLesIdentifiantsEtNettoieLaDesignation()
    {
        var vente = await _service.EnregistrerAsync(Demande());

        Assert.Equal("Lenovo ThinkCentre M70q", vente.Designation);
        Assert.Equal((1, 2, 3), (vente.ClientId, vente.UtilisateurId, vente.OrdinateurId));
        Assert.Single(_context.Ventes);
    }

    [Fact]
    public async Task ListerAsync_TrieDeLaPlusRecenteALaPlusAncienne()
    {
        var ancienne = AjouterVente(DateTime.UtcNow.AddDays(-10));
        var recente = AjouterVente(DateTime.UtcNow);

        var liste = await _service.ListerAsync(new PeriodeVentes());

        Assert.Equal([recente.Id, ancienne.Id], liste.Select(v => v.Id));
    }

    [Fact]
    public async Task ListerAsync_FiltreSurLaPeriode()
    {
        AjouterVente(new DateTime(2026, 11, 15, 10, 0, 0, DateTimeKind.Utc));
        var decembre = AjouterVente(new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc));

        var liste = await _service.ListerAsync(new PeriodeVentes { Du = new DateOnly(2026, 12, 1) });

        Assert.Equal(decembre.Id, Assert.Single(liste).Id);
    }

    [Fact]
    public async Task ObtenirParIdAsync_RetourneLaVenteOuNull()
    {
        var vente = AjouterVente(DateTime.UtcNow);

        Assert.Equal(vente.Id, (await _service.ObtenirParIdAsync(vente.Id))!.Id);
        Assert.Null(await _service.ObtenirParIdAsync(999));
    }

    [Fact]
    public async Task ExporterCsvAsync_ContientLEnteteEtUneLigneParVente()
    {
        AjouterVente(new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc), 1099.5m);

        var csv = await _service.ExporterCsvAsync(new PeriodeVentes());

        var lignes = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lignes.Length);
        Assert.StartsWith("Id;Date;Ordinateur;", lignes[0]);
        Assert.Contains("03/12/2026 10:00;Dell Latitude 5440;1;1;1099,5;1099,5;1;2", lignes[1]);
    }
}
