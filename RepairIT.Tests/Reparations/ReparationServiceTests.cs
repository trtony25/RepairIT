using Microsoft.Extensions.Logging.Abstractions;
using RepairIT.RepairService.Data;
using RepairIT.RepairService.Services;
using RepairIT.Shared.Dtos;
using RepairIT.Shared.Models;

namespace RepairIT.Tests.Reparations;

/// <summary>
/// Tests du service des réparations : règles d'enregistrement, cycle de vie du statut et clôture.
/// </summary>
public class ReparationServiceTests
{
    private readonly ReparationContext _context = TestDbContextFactory.CreerReparations();
    private readonly ReparationService _service;
    private readonly Client _client;
    private readonly TypeReparation _type;

    public ReparationServiceTests()
    {
        _service = new ReparationService(_context, NullLogger<ReparationService>.Instance);

        // Données de référence communes : un client et un type de réparation
        _client = new Client { Nom = "Durand", Prenom = "Sophie", Telephone = "0612345678", AdressePostale = "Paris" };
        _type = new TypeReparation { Libelle = "Changement SSD" };
        _context.Clients.Add(_client);
        _context.TypesReparation.Add(_type);
        _context.SaveChanges();
    }

    private ReparationCreationDto Demande() => new()
    {
        ClientId = _client.Id,
        TypeReparationId = _type.Id,
        OrdinateurId = 3,
        UtilisateurId = 2,
        Description = "  Le disque ne démarre plus  "
    };

    /// <summary>Enregistre une réparation puis la place directement au statut voulu.</summary>
    private async Task<Reparation> ReparationAuStatut(StatutReparation statut)
    {
        var reparation = (await _service.EnregistrerAsync(Demande())).Valeur!;
        reparation.Statut = statut;
        await _context.SaveChangesAsync();
        return reparation;
    }

    [Fact]
    public async Task EnregistrerAsync_CreeUneReparationEnAttenteAvecLaDateDuJour()
    {
        var avant = DateTime.UtcNow;

        var resultat = await _service.EnregistrerAsync(Demande());

        Assert.Equal(CodeResultat.Succes, resultat.Code);
        var reparation = resultat.Valeur!;
        Assert.True(reparation.Id > 0);
        Assert.Equal(StatutReparation.EnAttente, reparation.Statut);
        Assert.InRange(reparation.DateDepot, avant, DateTime.UtcNow);
        Assert.Null(reparation.DateCloture);
        Assert.Equal(0m, reparation.Montant);
        Assert.Equal("Le disque ne démarre plus", reparation.Description);
    }

    [Fact]
    public async Task EnregistrerAsync_ChargeLeClientEtLeType()
    {
        var reparation = (await _service.EnregistrerAsync(Demande())).Valeur!;

        Assert.Equal("Durand", reparation.Client!.Nom);
        Assert.Equal("Changement SSD", reparation.TypeReparation!.Libelle);
    }

    [Fact]
    public async Task EnregistrerAsync_RefuseUnClientInexistant()
    {
        var demande = Demande();
        demande.ClientId = 999;

        var resultat = await _service.EnregistrerAsync(demande);

        Assert.Equal(CodeResultat.Invalide, resultat.Code);
        Assert.Empty(_context.Reparations);
    }

    [Fact]
    public async Task EnregistrerAsync_RefuseUnTypeInexistant()
    {
        var demande = Demande();
        demande.TypeReparationId = 999;

        var resultat = await _service.EnregistrerAsync(demande);

        Assert.Equal(CodeResultat.Invalide, resultat.Code);
    }

    [Theory]
    [InlineData(StatutReparation.Diagnostic)]
    [InlineData(StatutReparation.EnCours)]
    [InlineData(StatutReparation.Termine)]
    public async Task ChangerStatutAsync_FaitAvancerUneReparationOuverte(StatutReparation nouveauStatut)
    {
        var reparation = await ReparationAuStatut(StatutReparation.EnAttente);

        var resultat = await _service.ChangerStatutAsync(reparation.Id, nouveauStatut);

        Assert.Equal(CodeResultat.Succes, resultat.Code);
        Assert.Equal(nouveauStatut, resultat.Valeur!.Statut);
        Assert.Null(resultat.Valeur.DateCloture);
    }

    [Fact]
    public async Task ChangerStatutAsync_AnnulerClotureLaReparation()
    {
        var reparation = await ReparationAuStatut(StatutReparation.Diagnostic);

        var resultat = await _service.ChangerStatutAsync(reparation.Id, StatutReparation.Annule);

        Assert.Equal(StatutReparation.Annule, resultat.Valeur!.Statut);
        Assert.NotNull(resultat.Valeur.DateCloture);
        Assert.True(resultat.Valeur.EstCloturee);
    }

    [Fact]
    public async Task ChangerStatutAsync_RefuseLaLivraisonSansCloture()
    {
        var reparation = await ReparationAuStatut(StatutReparation.Termine);

        var resultat = await _service.ChangerStatutAsync(reparation.Id, StatutReparation.Livre);

        Assert.Equal(CodeResultat.Invalide, resultat.Code);
    }

    [Theory]
    [InlineData(StatutReparation.Livre)]
    [InlineData(StatutReparation.Annule)]
    public async Task ChangerStatutAsync_RefuseUneReparationCloturee(StatutReparation statutClos)
    {
        var reparation = await ReparationAuStatut(statutClos);

        var resultat = await _service.ChangerStatutAsync(reparation.Id, StatutReparation.EnCours);

        Assert.Equal(CodeResultat.Conflit, resultat.Code);
    }

    [Fact]
    public async Task ChangerStatutAsync_RetourneIntrouvableSiLaReparationNExistePas()
    {
        var resultat = await _service.ChangerStatutAsync(404, StatutReparation.EnCours);

        Assert.Equal(CodeResultat.Introuvable, resultat.Code);
    }

    [Fact]
    public async Task CloturerAsync_LivreLaReparationTermineeAvecLeMontantFinal()
    {
        var reparation = await ReparationAuStatut(StatutReparation.Termine);

        var resultat = await _service.CloturerAsync(reparation.Id, 95.50m);

        Assert.Equal(CodeResultat.Succes, resultat.Code);
        Assert.Equal(StatutReparation.Livre, resultat.Valeur!.Statut);
        Assert.Equal(95.50m, resultat.Valeur.Montant);
        Assert.NotNull(resultat.Valeur.DateCloture);
    }

    [Theory]
    [InlineData(StatutReparation.EnAttente)]
    [InlineData(StatutReparation.EnCours)]
    [InlineData(StatutReparation.Annule)]
    public async Task CloturerAsync_RefuseUneReparationNonTerminee(StatutReparation statut)
    {
        var reparation = await ReparationAuStatut(statut);

        var resultat = await _service.CloturerAsync(reparation.Id, 50m);

        Assert.Equal(CodeResultat.Conflit, resultat.Code);
    }

    [Fact]
    public async Task CloturerAsync_RetourneIntrouvableSiLaReparationNExistePas()
    {
        Assert.Equal(CodeResultat.Introuvable, (await _service.CloturerAsync(404, 10m)).Code);
    }

    [Fact]
    public async Task ListerAsync_TrieDeLaPlusRecenteALaPlusAncienne()
    {
        var ancienne = await ReparationAuStatut(StatutReparation.EnAttente);
        ancienne.DateDepot = DateTime.UtcNow.AddDays(-5);
        var recente = await ReparationAuStatut(StatutReparation.EnAttente);
        await _context.SaveChangesAsync();

        var liste = await _service.ListerAsync();

        Assert.Equal([recente.Id, ancienne.Id], liste.Select(r => r.Id));
    }

    [Fact]
    public async Task ObtenirParIdAsync_RetourneNullSiInexistant()
    {
        Assert.Null(await _service.ObtenirParIdAsync(12));
    }
}
