using Microsoft.Extensions.Logging.Abstractions;
using RepairIT.RepairService.Data;

namespace RepairIT.Tests.Clients;

/// <summary>
/// Tests de l'initialisation de la base des réparations (partie clients).
/// </summary>
public class ReparationDbInitializerClientsTests
{
    [Fact]
    public void Initialiser_InsereLesClientsDeDepart()
    {
        using var context = TestDbContextFactory.CreerReparations();

        ReparationDbInitializer.Initialiser(context, NullLogger.Instance);

        Assert.Equal(3, context.Clients.Count());
        Assert.All(context.Clients, c => Assert.Equal(DateTimeKind.Utc, c.DateCreation.Kind));
    }

    [Fact]
    public void Initialiser_NeDupliquePasLesClientsAuSecondLancement()
    {
        using var context = TestDbContextFactory.CreerReparations();

        ReparationDbInitializer.Initialiser(context, NullLogger.Instance);
        ReparationDbInitializer.Initialiser(context, NullLogger.Instance);

        Assert.Equal(3, context.Clients.Count());
    }
}
