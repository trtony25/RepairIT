using System.Text;
using RepairIT.Shared.Export;

namespace RepairIT.Tests.Export;

/// <summary>
/// Tests de l'utilitaire d'export CSV partagé.
/// </summary>
public class ExportCsvTests
{
    private record Ligne(string Texte, decimal? Montant, DateTime Date);

    [Fact]
    public void Generer_ProduitLEnTeteEtLesLignesAvecLeSeparateurPointVirgule()
    {
        var csv = ExportCsv.Generer([new Ligne("Dell", 12.5m, new DateTime(2026, 12, 1, 14, 30, 0))],
            ("Texte", l => l.Texte), ("Montant", l => l.Montant), ("Date", l => l.Date));

        var lignes = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("Texte;Montant;Date", lignes[0]);
        Assert.Equal("Dell;12,5;01/12/2026 14:30", lignes[1]);
    }

    [Fact]
    public void Generer_EchappeLesValeursContenantLeSeparateurOuDesGuillemets()
    {
        var csv = ExportCsv.Generer([new Ligne("12 rue \"A\"; Paris", null, DateTime.MinValue)],
            ("Texte", l => l.Texte), ("Montant", l => l.Montant));

        var ligne = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)[1];
        Assert.Equal("\"12 rue \"\"A\"\"; Paris\";", ligne);
    }

    [Fact]
    public void EnOctets_CommenceParLeBomUtf8()
    {
        var octets = ExportCsv.EnOctets("é");

        Assert.Equal(Encoding.UTF8.GetPreamble(), octets[..3]);
        Assert.Equal("é", Encoding.UTF8.GetString(octets[3..]));
    }
}
