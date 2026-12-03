using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RepairIT.RepairService.Controllers;
using RepairIT.RepairService.Services;
using RepairIT.Shared.Dtos;
using RepairIT.Shared.Models;

namespace RepairIT.Tests.Reparations;

/// <summary>
/// Tests du contrôleur des réparations : traduction des résultats métier en codes HTTP (service simulé).
/// </summary>
public class ReparationsControllerTests
{
    private readonly Mock<IReparationService> _service = new();
    private readonly ReparationsController _controller;

    public ReparationsControllerTests()
    {
        _controller = new ReparationsController(_service.Object, NullLogger<ReparationsController>.Instance);
    }

    private static Reparation Reparation(int id = 1) => new() { Id = id, Description = "Écran cassé" };

    private static ResultatOperation<Reparation> Echec(CodeResultat code) => ResultatOperation<Reparation>.Echec(code, "refus");

    [Fact]
    public async Task Lister_Retourne200AvecLaListe()
    {
        _service.Setup(s => s.ListerAsync()).ReturnsAsync([Reparation()]);

        var resultat = await _controller.Lister();

        var ok = Assert.IsType<OkObjectResult>(resultat.Result);
        Assert.Single(Assert.IsType<List<Reparation>>(ok.Value));
    }

    [Fact]
    public async Task ObtenirParId_Retourne200Ou404()
    {
        _service.Setup(s => s.ObtenirParIdAsync(1)).ReturnsAsync(Reparation());

        Assert.IsType<OkObjectResult>((await _controller.ObtenirParId(1)).Result);
        Assert.IsType<NotFoundResult>((await _controller.ObtenirParId(2)).Result);
    }

    [Fact]
    public async Task Enregistrer_Retourne201SiAccepte()
    {
        _service.Setup(s => s.EnregistrerAsync(It.IsAny<ReparationCreationDto>())).ReturnsAsync(ResultatOperation<Reparation>.Succes(Reparation(5)));

        var resultat = await _controller.Enregistrer(new ReparationCreationDto());

        var cree = Assert.IsType<CreatedAtActionResult>(resultat.Result);
        Assert.Equal(5, cree.RouteValues!["id"]);
    }

    [Fact]
    public async Task Enregistrer_Retourne400SiRefuse()
    {
        _service.Setup(s => s.EnregistrerAsync(It.IsAny<ReparationCreationDto>())).ReturnsAsync(Echec(CodeResultat.Invalide));

        var resultat = await _controller.Enregistrer(new ReparationCreationDto());

        Assert.IsType<BadRequestObjectResult>(resultat.Result);
    }

    [Theory]
    [InlineData(CodeResultat.Introuvable, typeof(NotFoundObjectResult))]
    [InlineData(CodeResultat.Conflit, typeof(ConflictObjectResult))]
    [InlineData(CodeResultat.Invalide, typeof(BadRequestObjectResult))]
    public async Task ChangerStatut_TraduitLesRefusEnCodesHttp(CodeResultat code, Type typeAttendu)
    {
        _service.Setup(s => s.ChangerStatutAsync(1, It.IsAny<StatutReparation>())).ReturnsAsync(Echec(code));

        var resultat = await _controller.ChangerStatut(1, new ChangementStatutDto { Statut = StatutReparation.EnCours });

        Assert.IsType(typeAttendu, resultat.Result);
    }

    [Fact]
    public async Task ChangerStatut_Retourne200AvecLaReparation()
    {
        _service.Setup(s => s.ChangerStatutAsync(1, StatutReparation.Diagnostic)).ReturnsAsync(ResultatOperation<Reparation>.Succes(Reparation()));

        var resultat = await _controller.ChangerStatut(1, new ChangementStatutDto { Statut = StatutReparation.Diagnostic });

        Assert.IsType<OkObjectResult>(resultat.Result);
    }

    [Fact]
    public async Task Cloturer_Retourne200SiClos()
    {
        _service.Setup(s => s.CloturerAsync(1, 80m)).ReturnsAsync(ResultatOperation<Reparation>.Succes(Reparation()));

        var resultat = await _controller.Cloturer(1, new ClotureReparationDto { MontantFinal = 80m });

        Assert.IsType<OkObjectResult>(resultat.Result);
    }

    [Fact]
    public async Task Cloturer_Retourne409SiLaReparationNEstPasTerminee()
    {
        _service.Setup(s => s.CloturerAsync(1, It.IsAny<decimal>())).ReturnsAsync(Echec(CodeResultat.Conflit));

        var resultat = await _controller.Cloturer(1, new ClotureReparationDto { MontantFinal = 80m });

        Assert.IsType<ConflictObjectResult>(resultat.Result);
    }
}
