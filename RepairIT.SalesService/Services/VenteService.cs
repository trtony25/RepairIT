using Microsoft.EntityFrameworkCore;
using RepairIT.SalesService.Data;
using RepairIT.Shared.Dtos;
using RepairIT.Shared.Export;
using RepairIT.Shared.Models;

namespace RepairIT.SalesService.Services;

/// <summary>
/// Implémentation EF Core de la gestion des ventes (Scoped, comme le DbContext).
/// </summary>
public class VenteService : IVenteService
{
    private readonly VenteContext _context;
    private readonly ILogger<VenteService> _logger;

    public VenteService(VenteContext context, ILogger<VenteService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<Vente>> ListerAsync(PeriodeVentes periode)
    {
        return await periode.Appliquer(_context.Ventes.AsNoTracking())
            .OrderByDescending(v => v.DateVente)
            .ToListAsync();
    }

    public async Task<Vente?> ObtenirParIdAsync(int id)
    {
        return await _context.Ventes.FindAsync(id);
    }

    public async Task<Vente> EnregistrerAsync(VenteCreationDto demande)
    {
        var vente = new Vente
        {
            ClientId = demande.ClientId,
            UtilisateurId = demande.UtilisateurId,
            OrdinateurId = demande.OrdinateurId,
            Designation = demande.Designation.Trim(),
            Quantite = demande.Quantite,
            PrixUnitaire = demande.PrixUnitaire,
            // Le montant est toujours calculé ici, jamais fourni par l'appelant
            Montant = demande.PrixUnitaire * demande.Quantite,
            DateVente = DateTime.UtcNow
        };

        _context.Ventes.Add(vente);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Vente {Id} enregistrée : {Quantite} × {Designation} pour le client {ClientId}, {Montant} €",
            vente.Id, vente.Quantite, vente.Designation, vente.ClientId, vente.Montant);
        return vente;
    }

    public async Task<string> ExporterCsvAsync(PeriodeVentes periode)
    {
        var ventes = await ListerAsync(periode);
        _logger.LogInformation("Export CSV de l'historique : {Nombre} ventes", ventes.Count);

        return ExportCsv.Generer(ventes,
            ("Id", v => v.Id),
            ("Date", v => v.DateVente),
            ("Ordinateur", v => v.Designation),
            ("Id ordinateur", v => v.OrdinateurId),
            ("Quantité", v => v.Quantite),
            ("Prix unitaire", v => v.PrixUnitaire),
            ("Montant", v => v.Montant),
            ("Id client", v => v.ClientId),
            ("Id vendeur", v => v.UtilisateurId));
    }
}
