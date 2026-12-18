namespace RepairIT.Shared.Dtos;

/// <summary>
/// Ordinateur et ses ventes cumulées : une ligne du top des produits vendus.
/// </summary>
/// <param name="OrdinateurId">Identifiant de l'ordinateur dans le CatalogService.</param>
/// <param name="Designation">Désignation de l'ordinateur enregistrée avec les ventes.</param>
/// <param name="QuantiteVendue">Nombre d'exemplaires vendus.</param>
/// <param name="ChiffreAffaires">Total des ventes de cet ordinateur, en euros.</param>
public record ProduitVendu(int OrdinateurId, string Designation, int QuantiteVendue, decimal ChiffreAffaires);
