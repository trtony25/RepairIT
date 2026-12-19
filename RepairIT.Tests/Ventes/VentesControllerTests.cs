using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RepairIT.SalesService.Controllers;
using RepairIT.SalesService.Services;
using RepairIT.Shared.Dtos;
using RepairIT.Shared.Models;

namespace RepairIT.Tests.Ventes;

/// <summary>
/// Tests du contrôleur des ventes : le service est simulé avec Moq.
/// </summary>
public class VentesControllerTests
{
    private readonly Mock<IVenteService> _service = new();
    private readonly VentesController _controller;

    /// <summary>Période dont le début est après la fin : refusée par le contrôleur.</summary>
    private static readonly PeriodeVentes PeriodeInvalide = new() { Du = new DateOnly(2026, 12, 31), Au = new DateOnly(2026, 12, 1) };

    public VentesControllerTests()
    {
        _controller = new VentesController(_service.Object, NullLogger<VentesController>.Instance);
    }

    private static Vente Vente(int id = 1) => new() { Id = id, Designation = "Dell Latitude 5440", Quantite = 1, PrixUnitaire = 1099m, Montant = 1099m };

    [Fact]
    public async Task Lister_Retourne200AvecLHistorique()
    {
        var periode = new PeriodeVentes { Du = new DateOnly(2026, 12, 1) };
        _service.Setup(s => s.ListerAsync(periode)).ReturnsAsync([Vente(), Vente(2)]);

        var resultat = await _controller.Lister(periode);

        var ok = Assert.IsType<OkObjectResult>(resultat.Result);
        Assert.Equal(2, Assert.IsType<List<Vente>>(ok.Value).Count);
    }

    [Fact]
    public async Task Lister_Retourne400SiLaPeriodeEstIncoherente()
    {
        var resultat = await _controller.Lister(PeriodeInvalide);

        var refus = Assert.IsType<BadRequestObjectResult>(resultat.Result);
        Assert.Equal(VentesController.MessagePeriodeInvalide, refus.Value);
        _service.Verify(s => s.ListerAsync(It.IsAny<PeriodeVentes>()), Times.Never);
    }

    [Fact]
    public async Task ObtenirParId_Retourne200SiTrouvee()
    {
        _service.Setup(s => s.ObtenirParIdAsync(1)).ReturnsAsync(Vente());

        var resultat = await _controller.ObtenirParId(1);

        Assert.IsType<OkObjectResult>(resultat.Result);
    }

    [Fact]
    public async Task ObtenirParId_Retourne404SiInexistante()
    {
        _service.Setup(s => s.ObtenirParIdAsync(It.IsAny<int>())).ReturnsAsync((Vente?)null);

        var resultat = await _controller.ObtenirParId(9);

        Assert.IsType<NotFoundResult>(resultat.Result);
    }

    [Fact]
    public async Task Enregistrer_Retourne201AvecLaRouteDeLaRessource()
    {
        var demande = new VenteCreationDto { ClientId = 1, UtilisateurId = 2, OrdinateurId = 1, Designation = "Dell Latitude 5440", Quantite = 1, PrixUnitaire = 1099m };
        _service.Setup(s => s.EnregistrerAsync(demande)).ReturnsAsync(Vente(5));

        var resultat = await _controller.Enregistrer(demande);

        var cree = Assert.IsType<CreatedAtActionResult>(resultat.Result);
        Assert.Equal(nameof(VentesController.ObtenirParId), cree.ActionName);
        Assert.Equal(5, cree.RouteValues!["id"]);
    }

    [Fact]
    public async Task Exporter_RetourneUnFichierCsv()
    {
        _service.Setup(s => s.ExporterCsvAsync(It.IsAny<PeriodeVentes>())).ReturnsAsync("Id;Date\n1;03/12/2026\n");

        var resultat = await _controller.Exporter(new PeriodeVentes());

        var fichier = Assert.IsType<FileContentResult>(resultat);
        Assert.Equal("ventes.csv", fichier.FileDownloadName);
        Assert.Equal("text/csv", fichier.ContentType);
    }

    [Fact]
    public async Task Exporter_Retourne400SiLaPeriodeEstIncoherente()
    {
        var resultat = await _controller.Exporter(PeriodeInvalide);

        Assert.IsType<BadRequestObjectResult>(resultat);
    }
}
