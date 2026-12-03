using System.Globalization;
using System.Text;

namespace RepairIT.Shared.Export;

/// <summary>
/// Génération de fichiers CSV pour les exports demandés par le sujet (clients, réparations...).
/// Le séparateur ";" et l'encodage UTF-8 avec BOM permettent une ouverture directe dans Excel en français.
/// </summary>
public static class ExportCsv
{
    public const string Separateur = ";";

    public const string TypeMime = "text/csv";

    /// <summary>
    /// Construit le contenu CSV : une ligne d'en-têtes puis une ligne par élément.
    /// </summary>
    /// <param name="elements">Éléments à exporter.</param>
    /// <param name="colonnes">Pour chaque colonne : son en-tête et la façon d'obtenir la valeur.</param>
    public static string Generer<T>(IEnumerable<T> elements, params (string Entete, Func<T, object?> Valeur)[] colonnes)
    {
        var csv = new StringBuilder();
        csv.AppendLine(string.Join(Separateur, colonnes.Select(c => Echapper(c.Entete))));

        foreach (var element in elements)
        {
            csv.AppendLine(string.Join(Separateur, colonnes.Select(c => Echapper(Formater(c.Valeur(element))))));
        }

        return csv.ToString();
    }

    /// <summary>Contenu CSV converti en octets UTF-8 précédés du BOM (reconnu par Excel).</summary>
    public static byte[] EnOctets(string contenu) =>
        [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(contenu)];

    /// <summary>Mise en forme française des nombres et des dates.</summary>
    private static string Formater(object? valeur) => valeur switch
    {
        null => string.Empty,
        DateTime date => date.ToString("dd/MM/yyyy HH:mm", CultureInfo.GetCultureInfo("fr-FR")),
        IFormattable nombre => nombre.ToString(null, CultureInfo.GetCultureInfo("fr-FR")),
        _ => valeur.ToString() ?? string.Empty
    };

    /// <summary>
    /// Une valeur contenant le séparateur, un guillemet ou un retour à la ligne est entourée de guillemets,
    /// et ses guillemets sont doublés (règle du format CSV).
    /// </summary>
    private static string Echapper(string valeur)
    {
        if (valeur.IndexOfAny([';', '"', '\n', '\r']) < 0)
        {
            return valeur;
        }

        return $"\"{valeur.Replace("\"", "\"\"")}\"";
    }
}
