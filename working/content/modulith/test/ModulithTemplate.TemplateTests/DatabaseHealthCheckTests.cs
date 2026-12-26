using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ModulithTemplate.TemplateTests;

/// <summary>
/// The composed solution checks its one database once, however many contexts share it.
/// </summary>
public class DatabaseHealthCheckTests
{
    [Fact]
    public async Task Reports_healthy_through_a_single_check_when_the_database_answers()
    {
        // Arrange
        await using var solution = SolutionUnderTest.Start();
        using var scope = solution.CreateScope();

        // Act
        var report = await scope.ServiceProvider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(TestContext.Current.CancellationToken);

        // Assert
        var (name, entry) = Assert.Single(report.Entries);
        Assert.Equal("database", name);
        Assert.Equal(HealthStatus.Healthy, entry.Status);
    }
}
