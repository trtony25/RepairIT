using RepairIT.SalesService.Services;
using RepairIT.Shared.Models;

namespace RepairIT.Tests.Ventes;

/// <summary>
/// Tests du filtre par période : bornes incluses, bornes facultatives et période incohérente.
/// </summary>
public class PeriodeVentesTests
{
    private static readonly IQueryable<Vente> Ventes = new List<Vente>
    {
        new() { Id = 1, DateVente = new DateTime(2026, 11, 30, 23, 59, 0, DateTimeKind.Utc) },
        new() { Id = 2, DateVente = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc) },
        new() { Id = 3, DateVente = new DateTime(2026, 12, 15, 18, 30, 0, DateTimeKind.Utc) },
        new() { Id = 4, DateVente = new DateTime(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc) }
    }.AsQueryable();

    private static IEnumerable<int> Filtrer(PeriodeVentes periode) => periode.Appliquer(Ventes).Select(v => v.Id);

    [Fact]
    public void Appliquer_SansBorneGardeToutesLesVentes()
    {
        Assert.Equal([1, 2, 3, 4], Filtrer(new PeriodeVentes()));
    }

    [Fact]
    public void Appliquer_InclutLesJoursDeDebutEtDeFin()
    {
        var periode = new PeriodeVentes { Du = new DateOnly(2026, 12, 1), Au = new DateOnly(2026, 12, 15) };

        Assert.Equal([2, 3], Filtrer(periode));
    }

    [Fact]
    public void Appliquer_AvecSeulementUnDebut()
    {
        Assert.Equal([3, 4], Filtrer(new PeriodeVentes { Du = new DateOnly(2026, 12, 2) }));
    }

    [Fact]
    public void Appliquer_AvecSeulementUneFin()
    {
        Assert.Equal([1], Filtrer(new PeriodeVentes { Au = new DateOnly(2026, 11, 30) }));
    }

    [Theory]
    [InlineData("2026-12-01", "2026-12-31", true)]
    [InlineData("2026-12-01", "2026-12-01", true)]
    [InlineData("2026-12-31", "2026-12-01", false)]
    [InlineData(null, "2026-12-01", true)]
    [InlineData("2026-12-01", null, true)]
    public void EstValide_RefuseUnDebutApresLaFin(string? du, string? au, bool attendu)
    {
        var periode = new PeriodeVentes
        {
            Du = du is null ? null : DateOnly.Parse(du),
            Au = au is null ? null : DateOnly.Parse(au)
        };

        Assert.Equal(attendu, periode.EstValide);
    }
}
