using Microsoft.Extensions.Logging.Abstractions;
using RepairIT.RepairService.Data;
using RepairIT.RepairService.Services;
using RepairIT.Shared.Models;

namespace RepairIT.Tests.Clients;

/// <summary>
/// Tests du service de gestion des clients, sur une base EF Core en mémoire.
/// </summary>
public class ClientServiceTests
{
    private readonly ReparationContext _context = TestDbContextFactory.CreerReparations();
    private readonly ClientService _service;

    public ClientServiceTests()
    {
        _service = new ClientService(_context, NullLogger<ClientService>.Instance);
    }

    private static Client NouveauClient(string nom = "Durand", string prenom = "Sophie", string? email = null) => new()
    {
        Nom = nom,
        Prenom = prenom,
        Telephone = "0612345678",
        Email = email,
        AdressePostale = "12 rue des Lilas, 75011 Paris"
    };

    [Fact]
    public async Task AjouterAsync_AttribueUnIdentifiantEtUneDateDeCreation()
    {
        var avant = DateTime.UtcNow;

        var cree = await _service.AjouterAsync(NouveauClient());

        Assert.True(cree.Id > 0);
        Assert.InRange(cree.DateCreation, avant, DateTime.UtcNow);
        Assert.Equal(1, _context.Clients.Count());
    }

    [Fact]
    public async Task AjouterAsync_IgnoreLIdentifiantFourniParLAppelant()
    {
        var client = NouveauClient();
        client.Id = 500;

        var cree = await _service.AjouterAsync(client);

        Assert.NotEqual(500, cree.Id);
    }

    [Fact]
    public async Task AjouterAsync_NormaliseLesSaisies()
    {
        var client = NouveauClient(nom: "  Martin ", prenom: " Léa ", email: "  Lea.Martin@Mail.FR ");

        var cree = await _service.AjouterAsync(client);

        Assert.Equal("Martin", cree.Nom);
        Assert.Equal("Léa", cree.Prenom);
        Assert.Equal("lea.martin@mail.fr", cree.Email);
    }

    [Fact]
    public async Task AjouterAsync_RemplaceUnEmailVideParNull()
    {
        var cree = await _service.AjouterAsync(NouveauClient(email: "   "));

        Assert.Null(cree.Email);
    }

    [Fact]
    public async Task ModifierAsync_MetAJourLesInformationsSansToucherALaDateDeCreation()
    {
        var cree = await _service.AjouterAsync(NouveauClient());
        var dateCreation = cree.DateCreation;
        var modification = NouveauClient(nom: "Durand-Leroy");
        modification.Telephone = "0700000000";
        modification.DateCreation = DateTime.UtcNow.AddYears(-5);

        var resultat = await _service.ModifierAsync(cree.Id, modification);

        Assert.True(resultat);
        var enBase = await _service.ObtenirParIdAsync(cree.Id);
        Assert.Equal("Durand-Leroy", enBase!.Nom);
        Assert.Equal("0700000000", enBase.Telephone);
        Assert.Equal(dateCreation, enBase.DateCreation);
    }

    [Fact]
    public async Task ModifierAsync_RetourneFalseSiLeClientNExistePas()
    {
        Assert.False(await _service.ModifierAsync(42, NouveauClient()));
    }

    [Fact]
    public async Task ListerAsync_TrieParNomPuisPrenom()
    {
        await _service.AjouterAsync(NouveauClient("Petit", "Camille"));
        await _service.AjouterAsync(NouveauClient("Bernard", "Lucas"));
        await _service.AjouterAsync(NouveauClient("Bernard", "Alice"));

        var liste = await _service.ListerAsync();

        Assert.Equal(["Alice", "Lucas", "Camille"], liste.Select(c => c.Prenom));
    }

    [Fact]
    public async Task ObtenirParIdAsync_RetourneNullSiInexistant()
    {
        Assert.Null(await _service.ObtenirParIdAsync(99));
    }

    [Fact]
    public async Task ExporterCsvAsync_ContientUneLigneDEnteteEtUneLigneParClient()
    {
        await _service.AjouterAsync(NouveauClient("Bernard", "Alice", "alice@mail.fr"));
        await _service.AjouterAsync(NouveauClient("Petit", "Camille"));

        var csv = await _service.ExporterCsvAsync();
        var lignes = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(3, lignes.Length);
        Assert.StartsWith("Id;Nom;Prénom;Téléphone;E-mail", lignes[0]);
        Assert.Contains("Bernard;Alice;0612345678;alice@mail.fr", lignes[1]);
    }
}
