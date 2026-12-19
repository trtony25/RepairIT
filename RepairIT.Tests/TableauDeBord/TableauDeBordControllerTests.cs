using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RepairIT.SalesService.Controllers;
using RepairIT.SalesService.Services;
using RepairIT.Shared.Dtos;
using RepairIT.Shared.Models;

namespace RepairIT.Tests.TableauDeBord;

/// <summary>
/// Tests du contrôleur du tableau de bord : le service de statistiques est simulé avec Moq.
/// </summary>
public class TableauDeBordControllerTests
{
    private readonly Mock<IStatistiqueVenteService> _service = new();
    private readonly TableauDeBordController _controller;

    private static readonly PeriodeVentes Periode = new() { Du = new DateOnly(2026, 12, 1), Au = new DateOnly(2026, 12, 31) };

    /// <summary>Période dont le début est après la fin : refusée par le contrôleur.</summary>
    private static readonly PeriodeVentes PeriodeInvalide = new() { Du = new DateOnly(2026, 12, 31), Au = new DateOnly(2026, 12, 1) };

    private static readonly StatistiquesVentes Stats = new(2, 3, 2500m, 1250m, 2);

    public TableauDeBordControllerTests()
    {
        _controller = new TableauDeBordController(_service.Object, NullLogger<TableauDeBordController>.Instance);
    }

    [Fact]
    public async Task Obtenir_Retourne200AvecLeTableauDeBord()
    {
        var tableau = new RepairIT.Shared.Dtos.TableauDeBord(Stats, [], [], new List<Vente>());
        _service.Setup(s => s.ObtenirTableauDeBordAsync(Periode)).ReturnsAsync(tableau);

        var resultat = await _controller.Obtenir(Periode);

        var ok = Assert.IsType<OkObjectResult>(resultat.Result);
        Assert.Same(tableau, ok.Value);
    }

    [Fact]
    public async Task Statistiques_Retourne200AvecLesIndicateurs()
    {
        _service.Setup(s => s.CalculerStatistiquesAsync(Periode)).ReturnsAsync(Stats);

        var resultat = await _controller.Statistiques(Periode);

        Assert.Equal(Stats, Assert.IsType<OkObjectResult>(resultat.Result).Value);
    }

    [Fact]
    public async Task ChiffreAffaires_Retourne200AvecLesMois()
    {
        _service.Setup(s => s.ChiffreAffairesParMoisAsync(Periode)).ReturnsAsync([new ChiffreAffairesMensuel(2026, 12, 2, 2500m)]);

        var resultat = await _controller.ChiffreAffaires(Periode);

        var ok = Assert.IsType<OkObjectResult>(resultat.Result);
        Assert.Single(Assert.IsType<List<ChiffreAffairesMensuel>>(ok.Value));
    }

    [Fact]
    public async Task TopProduits_TransmetLeNombreDemande()
    {
        _service.Setup(s => s.TopProduitsAsync(3, Periode)).ReturnsAsync([new ProduitVendu(1, "Dell Latitude 5440", 3, 3297m)]);

        var resultat = await _controller.TopProduits(Periode, nombre: 3);

        Assert.IsType<OkObjectResult>(resultat.Result);
        _service.Verify(s => s.TopProduitsAsync(3, Periode), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(TableauDeBordController.NombreMaxTopProduits + 1)]
    public async Task TopProduits_Retourne400SiLeNombreEstHorsLimites(int nombre)
    {
        var resultat = await _controller.TopProduits(Periode, nombre);

        Assert.IsType<BadRequestObjectResult>(resultat.Result);
        _service.Verify(s => s.TopProduitsAsync(It.IsAny<int>(), It.IsAny<PeriodeVentes>()), Times.Never);
    }

    [Fact]
    public async Task ExporterChiffreAffaires_RetourneUnFichierCsv()
    {
        _service.Setup(s => s.ExporterChiffreAffairesCsvAsync(Periode)).ReturnsAsync("Mois;Total\n");

        var resultat = await _controller.ExporterChiffreAffaires(Periode);

        var fichier = Assert.IsType<FileContentResult>(resultat);
        Assert.Equal("chiffre-affaires.csv", fichier.FileDownloadName);
    }

    [Fact]
    public async Task ExporterTopProduits_RetourneUnFichierCsv()
    {
        _service.Setup(s => s.ExporterTopProduitsCsvAsync(5, Periode)).ReturnsAsync("Rang;Ordinateur\n");

        var resultat = await _controller.ExporterTopProduits(Periode);

        var fichier = Assert.IsType<FileContentResult>(resultat);
        Assert.Equal("top-produits.csv", fichier.FileDownloadName);
    }

    [Fact]
    public async Task ExporterTopProduits_Retourne400SiLeNombreEstHorsLimites()
    {
        var resultat = await _controller.ExporterTopProduits(Periode, nombre: 0);

        Assert.IsType<BadRequestObjectResult>(resultat);
    }

    /// <summary>Toutes les routes refusent une période dont le début est après la fin.</summary>
    [Fact]
    public async Task ToutesLesRoutes_Retournent400SiLaPeriodeEstIncoherente()
    {
        Assert.IsType<BadRequestObjectResult>((await _controller.Obtenir(PeriodeInvalide)).Result);
        Assert.IsType<BadRequestObjectResult>((await _controller.Statistiques(PeriodeInvalide)).Result);
        Assert.IsType<BadRequestObjectResult>((await _controller.ChiffreAffaires(PeriodeInvalide)).Result);
        Assert.IsType<BadRequestObjectResult>(await _controller.ExporterChiffreAffaires(PeriodeInvalide));
        Assert.IsType<BadRequestObjectResult>((await _controller.TopProduits(PeriodeInvalide)).Result);
        Assert.IsType<BadRequestObjectResult>(await _controller.ExporterTopProduits(PeriodeInvalide));
        Assert.Empty(_service.Invocations);
    }
}
