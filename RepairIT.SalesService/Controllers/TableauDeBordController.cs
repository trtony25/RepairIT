using Microsoft.AspNetCore.Mvc;
using RepairIT.SalesService.Services;
using RepairIT.Shared.Dtos;
using RepairIT.Shared.Export;

namespace RepairIT.SalesService.Controllers;

/// <summary>
/// Points d'entrée REST du tableau de bord commercial : chiffre d'affaires, top des produits vendus,
/// statistiques de ventes et leurs exports CSV. Toutes les routes acceptent une période facultative (?du=&amp;au=).
/// </summary>
[ApiController]
[Route("api/tableau-de-bord")]
public class TableauDeBordController : ControllerBase
{
    /// <summary>Taille maximale du top des produits, pour éviter des réponses démesurées.</summary>
    public const int NombreMaxTopProduits = 50;

    private readonly IStatistiqueVenteService _statistiqueService;
    private readonly ILogger<TableauDeBordController> _logger;

    public TableauDeBordController(IStatistiqueVenteService statistiqueService, ILogger<TableauDeBordController> logger)
    {
        _statistiqueService = statistiqueService;
        _logger = logger;
    }

    /// <summary>GET api/tableau-de-bord : indicateurs, chiffre d'affaires mensuel, top 5 et dernières ventes.</summary>
    [HttpGet]
    public async Task<ActionResult<TableauDeBord>> Obtenir([FromQuery] PeriodeVentes periode)
    {
        _logger.LogInformation("Consultation du tableau de bord du {Du} au {Au}", periode.Du, periode.Au);

        if (!periode.EstValide)
        {
            return BadRequest(VentesController.MessagePeriodeInvalide);
        }

        return Ok(await _statistiqueService.ObtenirTableauDeBordAsync(periode));
    }

    /// <summary>GET api/tableau-de-bord/statistiques : nombre de ventes, chiffre d'affaires, panier moyen...</summary>
    [HttpGet("statistiques")]
    public async Task<ActionResult<StatistiquesVentes>> Statistiques([FromQuery] PeriodeVentes periode)
    {
        _logger.LogInformation("Consultation des statistiques de ventes");

        if (!periode.EstValide)
        {
            return BadRequest(VentesController.MessagePeriodeInvalide);
        }

        return Ok(await _statistiqueService.CalculerStatistiquesAsync(periode));
    }

    /// <summary>GET api/tableau-de-bord/chiffre-affaires : chiffre d'affaires mois par mois.</summary>
    [HttpGet("chiffre-affaires")]
    public async Task<ActionResult<List<ChiffreAffairesMensuel>>> ChiffreAffaires([FromQuery] PeriodeVentes periode)
    {
        _logger.LogInformation("Consultation du chiffre d'affaires");

        if (!periode.EstValide)
        {
            return BadRequest(VentesController.MessagePeriodeInvalide);
        }

        return Ok(await _statistiqueService.ChiffreAffairesParMoisAsync(periode));
    }

    /// <summary>GET api/tableau-de-bord/chiffre-affaires/export : chiffre d'affaires mensuel au format CSV.</summary>
    [HttpGet("chiffre-affaires/export")]
    public async Task<IActionResult> ExporterChiffreAffaires([FromQuery] PeriodeVentes periode)
    {
        _logger.LogInformation("Export du chiffre d'affaires");

        if (!periode.EstValide)
        {
            return BadRequest(VentesController.MessagePeriodeInvalide);
        }

        var csv = await _statistiqueService.ExporterChiffreAffairesCsvAsync(periode);
        return File(ExportCsv.EnOctets(csv), ExportCsv.TypeMime, "chiffre-affaires.csv");
    }

    /// <summary>GET api/tableau-de-bord/top-produits?nombre=5 : ordinateurs les plus vendus.</summary>
    [HttpGet("top-produits")]
    public async Task<ActionResult<List<ProduitVendu>>> TopProduits([FromQuery] PeriodeVentes periode, [FromQuery] int nombre = 5)
    {
        _logger.LogInformation("Consultation du top {Nombre} des produits vendus", nombre);

        var erreur = VerifierParametres(periode, nombre);
        if (erreur is not null)
        {
            return BadRequest(erreur);
        }

        return Ok(await _statistiqueService.TopProduitsAsync(nombre, periode));
    }

    /// <summary>GET api/tableau-de-bord/top-produits/export?nombre=5 : top des produits au format CSV.</summary>
    [HttpGet("top-produits/export")]
    public async Task<IActionResult> ExporterTopProduits([FromQuery] PeriodeVentes periode, [FromQuery] int nombre = 5)
    {
        _logger.LogInformation("Export du top {Nombre} des produits vendus", nombre);

        var erreur = VerifierParametres(periode, nombre);
        if (erreur is not null)
        {
            return BadRequest(erreur);
        }

        var csv = await _statistiqueService.ExporterTopProduitsCsvAsync(nombre, periode);
        return File(ExportCsv.EnOctets(csv), ExportCsv.TypeMime, "top-produits.csv");
    }

    /// <returns>Le message d'erreur à renvoyer (400), ou null si la période et la taille du top sont valides.</returns>
    private static string? VerifierParametres(PeriodeVentes periode, int nombre)
    {
        if (!periode.EstValide)
        {
            return VentesController.MessagePeriodeInvalide;
        }

        return nombre is < 1 or > NombreMaxTopProduits
            ? $"Le nombre de produits doit être compris entre 1 et {NombreMaxTopProduits}."
            : null;
    }
}
