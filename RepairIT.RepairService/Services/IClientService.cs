using RepairIT.Shared.Models;

namespace RepairIT.RepairService.Services;

/// <summary>
/// Gestion des clients : ajout, modification, consultation et export.
/// </summary>
public interface IClientService
{
    /// <summary>Clients triés par nom puis prénom.</summary>
    Task<List<Client>> ListerAsync();

    /// <returns>Le client, ou null s'il n'existe pas.</returns>
    Task<Client?> ObtenirParIdAsync(int id);

    /// <returns>Le client créé, avec son identifiant et sa date de création.</returns>
    Task<Client> AjouterAsync(Client client);

    /// <returns>false si aucun client ne porte cet identifiant.</returns>
    Task<bool> ModifierAsync(int id, Client client);

    /// <returns>Le contenu CSV de la liste complète des clients.</returns>
    Task<string> ExporterCsvAsync();
}
