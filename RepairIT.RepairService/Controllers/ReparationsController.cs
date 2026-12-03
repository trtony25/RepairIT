using Microsoft.AspNetCore.Mvc;
using RepairIT.RepairService.Services;
using RepairIT.Shared.Dtos;
using RepairIT.Shared.Models;

namespace RepairIT.RepairService.Controllers;

/// <summary>
/// Points d'entrée REST de la gestion des réparations : enregistrement, suivi du statut et clôture.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ReparationsController : ControllerBase
{
    private readonly IReparationService _reparationService;
    private readonly ILogger<ReparationsController> _logger;

    public ReparationsController(IReparationService reparationService, ILogger<ReparationsController> logger)
    {
        _reparationService = reparationService;
        _logger = logger;
    }

    /// <summary>GET api/reparations : liste des réparations.</summary>
    [HttpGet]
    public async Task<ActionResult<List<Reparation>>> Lister()
    {
        _logger.LogInformation("Consultation des réparations");
        return Ok(await _reparationService.ListerAsync());
    }

    /// <summary>GET api/reparations/{id} : détail d'une réparation (404 si elle n'existe pas).</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Reparation>> ObtenirParId(int id)
    {
        _logger.LogInformation("Consultation de la réparation {Id}", id);
        var reparation = await _reparationService.ObtenirParIdAsync(id);
        return reparation is null ? NotFound() : Ok(reparation);
    }

    /// <summary>POST api/reparations : enregistrement d'une réparation au dépôt de l'ordinateur.</summary>
    [HttpPost]
    public async Task<ActionResult<Reparation>> Enregistrer(ReparationCreationDto demande)
    {
        _logger.LogInformation("Demande d'enregistrement d'une réparation pour le client {ClientId}", demande.ClientId);
        var resultat = await _reparationService.EnregistrerAsync(demande);

        return resultat.Code == CodeResultat.Succes
            ? CreatedAtAction(nameof(ObtenirParId), new { id = resultat.Valeur!.Id }, resultat.Valeur)
            : ResultatHttp.Erreur(this, resultat);
    }

    /// <summary>PUT api/reparations/{id}/statut : passage à l'étape suivante ou annulation.</summary>
    [HttpPut("{id:int}/statut")]
    public async Task<ActionResult<Reparation>> ChangerStatut(int id, ChangementStatutDto demande)
    {
        _logger.LogInformation("Demande de passage de la réparation {Id} au statut {Statut}", id, demande.Statut);
        var resultat = await _reparationService.ChangerStatutAsync(id, demande.Statut);

        return resultat.Code == CodeResultat.Succes ? Ok(resultat.Valeur) : ResultatHttp.Erreur(this, resultat);
    }

    /// <summary>POST api/reparations/{id}/cloture : clôture d'une réparation terminée (livraison au client).</summary>
    [HttpPost("{id:int}/cloture")]
    public async Task<ActionResult<Reparation>> Cloturer(int id, ClotureReparationDto demande)
    {
        _logger.LogInformation("Demande de clôture de la réparation {Id}", id);
        var resultat = await _reparationService.CloturerAsync(id, demande.MontantFinal);

        return resultat.Code == CodeResultat.Succes ? Ok(resultat.Valeur) : ResultatHttp.Erreur(this, resultat);
    }
}
