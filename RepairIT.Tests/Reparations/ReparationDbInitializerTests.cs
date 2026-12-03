using Microsoft.Extensions.Logging.Abstractions;
using RepairIT.RepairService.Data;

namespace RepairIT.Tests.Reparations;

/// <summary>
/// Tests de l'initialisation de la base des réparations (types de réparation de départ).
/// </summary>
public class ReparationDbInitializerTests
{
    [Fact]
    public void Initialiser_InsereLesNeufTypesDuSujet()
    {
        using var context = TestDbContextFactory.CreerReparations();

        ReparationDbInitializer.Initialiser(context, NullLogger.Instance);

        Assert.Equal(9, context.TypesReparation.Count());
        Assert.Contains(context.TypesReparation, t => t.Libelle == "Récupération de données");
    }

    [Fact]
    public void Initialiser_NeDupliqueRienAuSecondLancement()
    {
        using var context = TestDbContextFactory.CreerReparations();

        ReparationDbInitializer.Initialiser(context, NullLogger.Instance);
        ReparationDbInitializer.Initialiser(context, NullLogger.Instance);

        Assert.Equal(3, context.Clients.Count());
        Assert.Equal(9, context.TypesReparation.Count());
    }
}
