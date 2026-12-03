namespace RepairIT.RepairService.Services;

/// <summary>Issue d'une opération métier, traduite en code HTTP par les contrôleurs.</summary>
public enum CodeResultat
{
    /// <summary>Opération réalisée (200, 201 ou 204).</summary>
    Succes,

    /// <summary>La ressource visée n'existe pas (404).</summary>
    Introuvable,

    /// <summary>Les données fournies sont refusées, par exemple un client inexistant (400).</summary>
    Invalide,

    /// <summary>L'opération est incompatible avec l'état actuel, par exemple clôturer une réparation non terminée (409).</summary>
    Conflit
}

/// <summary>
/// Résultat d'une opération métier : le code, l'élément concerné en cas de succès,
/// ou un message expliquant le refus. Évite d'utiliser des exceptions pour des cas prévus.
/// </summary>
public record ResultatOperation<T>(CodeResultat Code, T? Valeur = default, string? Message = null)
{
    public static ResultatOperation<T> Succes(T valeur) => new(CodeResultat.Succes, valeur);

    public static ResultatOperation<T> Echec(CodeResultat code, string message) => new(code, default, message);
}
