using Microsoft.Extensions.Logging.Abstractions;
using RepairIT.SalesService.Data;

namespace RepairIT.Tests.Ventes;

/// <summary>
/// Tests de l'initialisation de la base des ventes.
/// </summary>
public class VenteDbInitializerTests
{
    [Fact]
    public void Initialiser_InsereLesVentesDeDemonstration()
    {
        using var context = TestDbContextFactory.CreerVentes();

        VenteDbInitializer.Initialiser(context, NullLogger.Instance);

        Assert.Equal(7, context.Ventes.Count());
        Assert.All(context.Ventes, v =>
        {
            Assert.Equal(DateTimeKind.Utc, v.DateVente.Kind);
            Assert.Equal(v.PrixUnitaire * v.Quantite, v.Montant);
        });
    }

    [Fact]
    public void Initialiser_NeDupliquePasLesVentesAuSecondLancement()
    {
        using var context = TestDbContextFactory.CreerVentes();

        VenteDbInitializer.Initialiser(context, NullLogger.Instance);
        VenteDbInitializer.Initialiser(context, NullLogger.Instance);

        Assert.Equal(7, context.Ventes.Count());
    }
}
