using Microsoft.AspNetCore.Mvc;
using RepairIT.SalesService.Services;
using RepairIT.Shared.Dtos;
using RepairIT.Shared.Export;
using RepairIT.Shared.Models;

namespace RepairIT.SalesService.Controllers;

/// <summary>
/// Points d'entrée REST de la gestion des ventes : enregistrement, historique et export.
/// Une vente n'est ni modifiée ni supprimée : elle fait partie du chiffre d'affaires.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class VentesController : ControllerBase
{
    /// <summary>Message renvoyé (400) quand la date de début d'une période est après sa date de fin.</summary>
    public const string MessagePeriodeInvalide = "La date de début de la période doit précéder la date de fin.";

    private readonly IVenteService _venteService;
    private readonly ILogger<VentesController> _logger;

    public VentesController(IVenteService venteService, ILogger<VentesController> logger)
    {
        _venteService = venteService;
        _logger = logger;
    }

    /// <summary>GET api/ventes?du=&amp;au= : historique des ventes, éventuellement limité à une période.</summary>
    [HttpGet]
    public async Task<ActionResult<List<Vente>>> Lister([FromQuery] PeriodeVentes periode)
    {
        _logger.LogInformation("Consultation de l'historique des ventes du {Du} au {Au}", periode.Du, periode.Au);

        if (!periode.EstValide)
        {
            return BadRequest(MessagePeriodeInvalide);
        }

        return Ok(await _venteService.ListerAsync(periode));
    }

    /// <summary>GET api/ventes/{id} : détail d'une vente (404 si elle n'existe pas).</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Vente>> ObtenirParId(int id)
    {
        _logger.LogInformation("Consultation de la vente {Id}", id);
        var vente = await _venteService.ObtenirParIdAsync(id);
        return vente is null ? NotFound() : Ok(vente);
    }

    /// <summary>POST api/ventes : enregistrement d'une vente (201 avec l'URL de la ressource créée).</summary>
    [HttpPost]
    public async Task<ActionResult<Vente>> Enregistrer(VenteCreationDto demande)
    {
        _logger.LogInformation("Demande d'enregistrement d'une vente pour le client {ClientId}", demande.ClientId);
        var vente = await _venteService.EnregistrerAsync(demande);
        return CreatedAtAction(nameof(ObtenirParId), new { id = vente.Id }, vente);
    }

    /// <summary>GET api/ventes/export?du=&amp;au= : téléchargement de l'historique des ventes au format CSV.</summary>
    [HttpGet("export")]
    public async Task<IActionResult> Exporter([FromQuery] PeriodeVentes periode)
    {
        _logger.LogInformation("Export de l'historique des ventes");

        if (!periode.EstValide)
        {
            return BadRequest(MessagePeriodeInvalide);
        }

        var csv = await _venteService.ExporterCsvAsync(periode);
        return File(ExportCsv.EnOctets(csv), ExportCsv.TypeMime, "ventes.csv");
    }
}
