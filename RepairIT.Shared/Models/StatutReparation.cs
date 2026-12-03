namespace RepairIT.Shared.Models;

/// <summary>
/// Étapes du cycle de vie d'une réparation (liste imposée par le sujet).
/// Une réparation est "clôturée" lorsqu'elle est livrée au client ou annulée.
/// </summary>
public enum StatutReparation
{
    EnAttente,
    Diagnostic,
    EnCours,
    Termine,
    Livre,
    Annule
}
