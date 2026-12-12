using ArchUnitNET.Fluent;
using ArchUnitNET.xUnitV3;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ModulithTemplate.ArchitectureTests;

/// <summary>
/// Keeps the write side and the read side apart: commands change aggregates through repositories,
/// reads go through the feature's queries, and both are implemented only in Infrastructure.
/// </summary>
/// <remarks>Matching nothing passes: a fresh feature has no repository yet.</remarks>
public class RepositoryAndQueriesTests
{
    private const string RepositoryInterfacePattern = "^I.*Repository$";
    private const string QueriesInterfacePattern = "^I.*Queries$";

    [Fact]
    public void Repository_interfaces_are_declared_in_Domain()
    {
        // Arrange
        IArchRule rule = Interfaces().That()
            .ResideInAssemblyMatching(SolutionAssemblies.AnyFeatureLayerPattern)
            .And().HaveNameMatching(RepositoryInterfacePattern)
            .Should().ResideInAssemblyMatching(SolutionAssemblies.BuildFeatureLayerPattern("Domain"))
            .Because("a repository is the domain's collection of one aggregate root, so its contract belongs to the domain.")
            .WithoutRequiringPositiveResults();

        // Act & Assert
        rule.Check(SolutionAssemblies.Architecture);
    }

    [Fact]
    public void Queries_interfaces_are_declared_in_Application()
    {
        // Arrange
        IArchRule rule = Interfaces().That()
            .ResideInAssemblyMatching(SolutionAssemblies.AnyFeatureLayerPattern)
            .And().HaveNameMatching(QueriesInterfacePattern)
            .Should().ResideInAssemblyMatching(SolutionAssemblies.BuildFeatureLayerPattern("Application"))
            .Because("reads answer in DTOs for the application's callers; the domain knows nothing of them.")
            .WithoutRequiringPositiveResults();

        // Act & Assert
        rule.Check(SolutionAssemblies.Architecture);
    }

    [Fact]
    public void Repository_and_queries_implementations_are_internal_sealed_Infrastructure_classes()
    {
        // Arrange
        IArchRule rule = Classes().That()
            .ResideInAssemblyMatching(SolutionAssemblies.AnyFeatureLayerPattern)
            .And().HaveNameMatching(".*(Repository|Queries)$")
            .Should().ResideInAssemblyMatching(SolutionAssemblies.BuildFeatureLayerPattern("Infrastructure"))
            .AndShould().NotBePublic()
            .AndShould().BeSealed()
            .Because("EF Core and SQL stay behind the Domain and Application interfaces; nothing outside "
                + "Infrastructure may reach the implementation instead of the interface.")
            .WithoutRequiringPositiveResults();

        // Act & Assert
        rule.Check(SolutionAssemblies.Architecture);
    }

    [Fact]
    public void Command_handlers_do_not_read_through_queries()
    {
        // Arrange
        IArchRule rule = Classes().That()
            .ResideInAssemblyMatching(SolutionAssemblies.AnyFeatureLayerPattern)
            .And().HaveNameMatching(".*CommandHandler$")
            .Should().NotDependOnAny(Interfaces().That().HaveNameMatching(QueriesInterfacePattern))
            .Because("a command changes an aggregate it loaded whole through its repository; a query's DTO is "
                + "no basis for a change. A check the command needs is a repository method.")
            .WithoutRequiringPositiveResults();

        // Act & Assert
        rule.Check(SolutionAssemblies.Architecture);
    }

    [Fact]
    public void Query_handlers_and_module_APIs_do_not_load_through_repositories()
    {
        // Arrange
        IArchRule rule = Classes().That()
            .ResideInAssemblyMatching(SolutionAssemblies.AnyFeatureLayerPattern)
            .And().HaveNameMatching(".*(QueryHandler|Api)$")
            .Should().NotDependOnAny(Interfaces().That().HaveNameMatching(RepositoryInterfacePattern))
            .Because("a read projects what its caller needs through the feature's queries; loading whole, "
                + "tracked aggregates to show them costs the very round trips the queries avoid.")
            .WithoutRequiringPositiveResults();

        // Act & Assert
        rule.Check(SolutionAssemblies.Architecture);
    }
}
