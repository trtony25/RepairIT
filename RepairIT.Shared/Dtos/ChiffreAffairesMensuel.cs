namespace RepairIT.Shared.Dtos;

/// <summary>
/// Chiffre d'affaires d'un mois (une ligne de l'évolution du chiffre d'affaires).
/// </summary>
/// <param name="Annee">Année de la période.</param>
/// <param name="Mois">Mois de la période (1 à 12).</param>
/// <param name="NombreVentes">Nombre de ventes du mois.</param>
/// <param name="ChiffreAffaires">Total des ventes du mois, en euros.</param>
public record ChiffreAffairesMensuel(int Annee, int Mois, int NombreVentes, decimal ChiffreAffaires);
