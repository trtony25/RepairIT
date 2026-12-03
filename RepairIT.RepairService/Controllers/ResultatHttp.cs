using Microsoft.AspNetCore.Mvc;
using RepairIT.RepairService.Services;

namespace RepairIT.RepairService.Controllers;

/// <summary>
/// Traduction commune des résultats métier en réponses HTTP (aucune logique métier ici).
/// </summary>
internal static class ResultatHttp
{
    public static ActionResult Erreur<T>(ControllerBase controleur, ResultatOperation<T> resultat) => resultat.Code switch
    {
        CodeResultat.Introuvable => controleur.NotFound(resultat.Message),
        CodeResultat.Conflit => controleur.Conflict(resultat.Message),
        _ => controleur.BadRequest(resultat.Message)
    };
}
