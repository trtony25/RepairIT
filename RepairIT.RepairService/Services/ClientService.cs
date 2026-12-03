using Microsoft.EntityFrameworkCore;
using RepairIT.RepairService.Data;
using RepairIT.Shared.Export;
using RepairIT.Shared.Models;

namespace RepairIT.RepairService.Services;

/// <summary>
/// Implémentation EF Core de la gestion des clients (Scoped, comme le DbContext).
/// </summary>
public class ClientService : IClientService
{
    private readonly ReparationContext _context;
    private readonly ILogger<ClientService> _logger;

    public ClientService(ReparationContext context, ILogger<ClientService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<Client>> ListerAsync()
    {
        return await _context.Clients
            .AsNoTracking()
            .OrderBy(c => c.Nom)
            .ThenBy(c => c.Prenom)
            .ToListAsync();
    }

    public async Task<Client?> ObtenirParIdAsync(int id)
    {
        return await _context.Clients.FindAsync(id);
    }

    public async Task<Client> AjouterAsync(Client client)
    {
        // Identifiant et date de création sont toujours fixés ici, jamais par l'appelant
        client.Id = 0;
        client.DateCreation = DateTime.UtcNow;
        Normaliser(client);

        _context.Clients.Add(client);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Client {Id} ajouté : {Nom} {Prenom}", client.Id, client.Nom, client.Prenom);
        return client;
    }

    public async Task<bool> ModifierAsync(int id, Client client)
    {
        var existant = await _context.Clients.FindAsync(id);
        if (existant is null)
        {
            _logger.LogWarning("Modification impossible : client {Id} introuvable", id);
            return false;
        }

        Normaliser(client);

        // La date de création n'est jamais modifiée
        existant.Nom = client.Nom;
        existant.Prenom = client.Prenom;
        existant.Telephone = client.Telephone;
        existant.Email = client.Email;
        existant.AdressePostale = client.AdressePostale;

        await _context.SaveChangesAsync();
        _logger.LogInformation("Client {Id} modifié", id);
        return true;
    }

    public async Task<string> ExporterCsvAsync()
    {
        var clients = await ListerAsync();
        _logger.LogInformation("Export CSV de {Nombre} clients", clients.Count);

        return ExportCsv.Generer(clients,
            ("Id", c => c.Id),
            ("Nom", c => c.Nom),
            ("Prénom", c => c.Prenom),
            ("Téléphone", c => c.Telephone),
            ("E-mail", c => c.Email),
            ("Adresse postale", c => c.AdressePostale),
            ("Client depuis", c => c.DateCreation));
    }

    /// <summary>Supprime les espaces superflus et met l'e-mail en minuscules.</summary>
    private static void Normaliser(Client client)
    {
        client.Nom = client.Nom.Trim();
        client.Prenom = client.Prenom.Trim();
        client.Telephone = client.Telephone.Trim();
        client.AdressePostale = client.AdressePostale.Trim();
        client.Email = string.IsNullOrWhiteSpace(client.Email) ? null : client.Email.Trim().ToLowerInvariant();
    }
}
