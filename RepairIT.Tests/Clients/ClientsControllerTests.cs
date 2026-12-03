using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RepairIT.RepairService.Controllers;
using RepairIT.RepairService.Services;
using RepairIT.Shared.Models;

namespace RepairIT.Tests.Clients;

/// <summary>
/// Tests du contrôleur des clients : le service est simulé avec Moq.
/// </summary>
public class ClientsControllerTests
{
    private readonly Mock<IClientService> _service = new();
    private readonly ClientsController _controller;

    public ClientsControllerTests()
    {
        _controller = new ClientsController(_service.Object, NullLogger<ClientsController>.Instance);
    }

    private static Client Client(int id = 1) => new() { Id = id, Nom = "Durand", Prenom = "Sophie", Telephone = "0612345678", AdressePostale = "Paris" };

    [Fact]
    public async Task Lister_Retourne200AvecLaListe()
    {
        _service.Setup(s => s.ListerAsync()).ReturnsAsync([Client()]);

        var resultat = await _controller.Lister();

        var ok = Assert.IsType<OkObjectResult>(resultat.Result);
        Assert.Single(Assert.IsType<List<Client>>(ok.Value));
    }

    [Fact]
    public async Task ObtenirParId_Retourne200SiTrouve()
    {
        _service.Setup(s => s.ObtenirParIdAsync(1)).ReturnsAsync(Client());

        var resultat = await _controller.ObtenirParId(1);

        Assert.IsType<OkObjectResult>(resultat.Result);
    }

    [Fact]
    public async Task ObtenirParId_Retourne404SiInexistant()
    {
        _service.Setup(s => s.ObtenirParIdAsync(It.IsAny<int>())).ReturnsAsync((Client?)null);

        var resultat = await _controller.ObtenirParId(9);

        Assert.IsType<NotFoundResult>(resultat.Result);
    }

    [Fact]
    public async Task Ajouter_Retourne201AvecLaRouteDeLaRessource()
    {
        var aCreer = Client(0);
        _service.Setup(s => s.AjouterAsync(aCreer)).ReturnsAsync(Client(3));

        var resultat = await _controller.Ajouter(aCreer);

        var cree = Assert.IsType<CreatedAtActionResult>(resultat.Result);
        Assert.Equal(3, cree.RouteValues!["id"]);
    }

    [Fact]
    public async Task Modifier_Retourne204SiModifie()
    {
        _service.Setup(s => s.ModifierAsync(1, It.IsAny<Client>())).ReturnsAsync(true);

        Assert.IsType<NoContentResult>(await _controller.Modifier(1, Client(1)));
    }

    [Fact]
    public async Task Modifier_Retourne404SiInexistant()
    {
        _service.Setup(s => s.ModifierAsync(It.IsAny<int>(), It.IsAny<Client>())).ReturnsAsync(false);

        Assert.IsType<NotFoundResult>(await _controller.Modifier(4, Client(0)));
    }

    [Fact]
    public async Task Modifier_Retourne400SiLesIdentifiantsDifferent()
    {
        Assert.IsType<BadRequestObjectResult>(await _controller.Modifier(1, Client(2)));
        _service.Verify(s => s.ModifierAsync(It.IsAny<int>(), It.IsAny<Client>()), Times.Never);
    }

    [Fact]
    public async Task Exporter_RetourneUnFichierCsv()
    {
        _service.Setup(s => s.ExporterCsvAsync()).ReturnsAsync("Id;Nom\n1;Durand\n");

        var resultat = await _controller.Exporter();

        var fichier = Assert.IsType<FileContentResult>(resultat);
        Assert.Equal("text/csv", fichier.ContentType);
        Assert.Equal("clients.csv", fichier.FileDownloadName);
    }
}
