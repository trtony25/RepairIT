namespace RepairIT.Shared.Dtos;

/// <summary>
/// Indicateurs de ventes sur une période, affichés en tête du tableau de bord.
/// </summary>
/// <param name="NombreVentes">Nombre de ventes enregistrées.</param>
/// <param name="QuantiteVendue">Nombre total d'ordinateurs vendus.</param>
/// <param name="ChiffreAffaires">Somme des montants des ventes, en euros.</param>
/// <param name="PanierMoyen">Montant moyen d'une vente, en euros (0 sans vente).</param>
/// <param name="NombreClients">Nombre de clients différents ayant acheté.</param>
public record StatistiquesVentes(int NombreVentes, int QuantiteVendue, decimal ChiffreAffaires, decimal PanierMoyen, int NombreClients);
