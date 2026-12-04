using Microsoft.EntityFrameworkCore;
using RepairIT.RepairService.Data;
using RepairIT.Shared.Dtos;
using RepairIT.Shared.Models;

namespace RepairIT.RepairService.Services;

/// <summary>
/// Implémentation EF Core de la gestion des réparations (Scoped, comme le DbContext).
///
/// Cycle de vie d'une réparation :
///   EnAttente → Diagnostic → EnCours → Termine → (clôture) Livre
///   À tout moment avant la clôture : Annule.
/// Une réparation livrée ou annulée est clôturée et ne peut plus changer.
/// </summary>
public class ReparationService : IReparationService
{
    private readonly ReparationContext _context;
    private readonly ILogger<ReparationService> _logger;

    public ReparationService(ReparationContext context, ILogger<ReparationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<Reparation>> ListerAsync()
    {
        return await AvecDetails()
            .AsNoTracking()
            .OrderByDescending(r => r.DateDepot)
            .ToListAsync();
    }

    public async Task<Reparation?> ObtenirParIdAsync(int id)
    {
        return await AvecDetails().FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<ResultatOperation<Reparation>> EnregistrerAsync(ReparationCreationDto demande)
    {
        if (!await _context.Clients.AnyAsync(c => c.Id == demande.ClientId))
        {
            _logger.LogWarning("Enregistrement refusé : client {ClientId} introuvable", demande.ClientId);
            return ResultatOperation<Reparation>.Echec(CodeResultat.Invalide, $"Le client {demande.ClientId} n'existe pas.");
        }

        var type = await _context.TypesReparation.FindAsync(demande.TypeReparationId);
        if (type is null)
        {
            _logger.LogWarning("Enregistrement refusé : type de réparation {TypeId} introuvable", demande.TypeReparationId);
            return ResultatOperation<Reparation>.Echec(CodeResultat.Invalide, $"Le type de réparation {demande.TypeReparationId} n'existe pas.");
        }

        var reparation = new Reparation
        {
            ClientId = demande.ClientId,
            TypeReparationId = type.Id,
            OrdinateurId = demande.OrdinateurId,
            UtilisateurId = demande.UtilisateurId,
            Description = demande.Description.Trim(),
            // Le montant facturé n'est connu qu'à la clôture
            Montant = 0,
            Statut = StatutReparation.EnAttente,
            DateDepot = DateTime.UtcNow
        };

        _context.Reparations.Add(reparation);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Réparation {Id} enregistrée pour le client {ClientId} ({Type})", reparation.Id, reparation.ClientId, type.Libelle);
        return ResultatOperation<Reparation>.Succes((await ObtenirParIdAsync(reparation.Id))!);
    }

    public async Task<ResultatOperation<Reparation>> ChangerStatutAsync(int id, StatutReparation nouveauStatut)
    {
        var reparation = await ObtenirParIdAsync(id);
        if (reparation is null)
        {
            return ResultatOperation<Reparation>.Echec(CodeResultat.Introuvable, $"La réparation {id} n'existe pas.");
        }

        if (reparation.EstCloturee)
        {
            _logger.LogWarning("Changement de statut refusé : réparation {Id} déjà clôturée ({Statut})", id, reparation.Statut);
            return ResultatOperation<Reparation>.Echec(CodeResultat.Conflit, "Une réparation clôturée ne peut plus changer de statut.");
        }

        // La livraison passe obligatoirement par la clôture, qui fixe le montant définitif
        if (nouveauStatut == StatutReparation.Livre)
        {
            return ResultatOperation<Reparation>.Echec(CodeResultat.Invalide, "Utilisez la clôture pour livrer une réparation.");
        }

        var ancienStatut = reparation.Statut;
        reparation.Statut = nouveauStatut;

        // Une annulation clôture la réparation
        if (nouveauStatut == StatutReparation.Annule)
        {
            reparation.DateCloture = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        _logger.LogInformation("Réparation {Id} : statut {Ancien} → {Nouveau}", id, ancienStatut, nouveauStatut);
        return ResultatOperation<Reparation>.Succes(reparation);
    }

    public async Task<ResultatOperation<Reparation>> CloturerAsync(int id, decimal montantFinal)
    {
        var reparation = await ObtenirParIdAsync(id);
        if (reparation is null)
        {
            return ResultatOperation<Reparation>.Echec(CodeResultat.Introuvable, $"La réparation {id} n'existe pas.");
        }

        if (reparation.Statut != StatutReparation.Termine)
        {
            _logger.LogWarning("Clôture refusée : réparation {Id} au statut {Statut}", id, reparation.Statut);
            return ResultatOperation<Reparation>.Echec(CodeResultat.Conflit, "Seule une réparation terminée peut être clôturée.");
        }

        reparation.Statut = StatutReparation.Livre;
        reparation.Montant = montantFinal;
        reparation.DateCloture = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        _logger.LogInformation("Réparation {Id} clôturée et livrée, montant {Montant} €", id, montantFinal);
        return ResultatOperation<Reparation>.Succes(reparation);
    }

    /// <summary>Réparations avec leur client et leur type chargés (affichage complet en une requête).</summary>
    private IQueryable<Reparation> AvecDetails() =>
        _context.Reparations
            .Include(r => r.Client)
            .Include(r => r.TypeReparation);
}
