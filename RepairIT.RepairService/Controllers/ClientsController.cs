using Microsoft.AspNetCore.Mvc;
using RepairIT.RepairService.Services;
using RepairIT.Shared.Export;
using RepairIT.Shared.Models;

namespace RepairIT.RepairService.Controllers;

/// <summary>
/// Points d'entrée REST de la gestion des clients : ajout, modification, consultation et export.
/// Pas de suppression : un client reste lié à l'historique de ses réparations.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ClientsController : ControllerBase
{
    private readonly IClientService _clientService;
    private readonly ILogger<ClientsController> _logger;

    public ClientsController(IClientService clientService, ILogger<ClientsController> logger)
    {
        _clientService = clientService;
        _logger = logger;
    }

    /// <summary>GET api/clients : liste des clients.</summary>
    [HttpGet]
    public async Task<ActionResult<List<Client>>> Lister()
    {
        _logger.LogInformation("Consultation de la liste des clients");
        return Ok(await _clientService.ListerAsync());
    }

    /// <summary>GET api/clients/{id} : détail d'un client (404 s'il n'existe pas).</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Client>> ObtenirParId(int id)
    {
        _logger.LogInformation("Consultation du client {Id}", id);
        var client = await _clientService.ObtenirParIdAsync(id);
        return client is null ? NotFound() : Ok(client);
    }

    /// <summary>POST api/clients : ajout d'un client (201 avec l'URL de la ressource créée).</summary>
    [HttpPost]
    public async Task<ActionResult<Client>> Ajouter(Client client)
    {
        _logger.LogInformation("Demande d'ajout du client {Nom} {Prenom}", client.Nom, client.Prenom);
        var cree = await _clientService.AjouterAsync(client);
        return CreatedAtAction(nameof(ObtenirParId), new { id = cree.Id }, cree);
    }

    /// <summary>PUT api/clients/{id} : modification des informations d'un client.</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Modifier(int id, Client client)
    {
        _logger.LogInformation("Demande de modification du client {Id}", id);

        if (client.Id != 0 && client.Id != id)
        {
            return BadRequest("L'identifiant du corps ne correspond pas à celui de l'URL.");
        }

        return await _clientService.ModifierAsync(id, client) ? NoContent() : NotFound();
    }

    /// <summary>GET api/clients/export : téléchargement de la liste des clients au format CSV.</summary>
    [HttpGet("export")]
    public async Task<IActionResult> Exporter()
    {
        _logger.LogInformation("Export de la liste des clients");
        var csv = await _clientService.ExporterCsvAsync();
        return File(ExportCsv.EnOctets(csv), ExportCsv.TypeMime, "clients.csv");
    }
}
