using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

using ModulithTemplate.SharedKernel.Outbox;

namespace ModulithTemplate.SharedKernel.OutboxTests;

/// <summary>
/// Covers the <c>database</c> health check <c>AddOutboxDbContext</c> registers for the solution.
/// </summary>
public class DatabaseHealthCheckTests
{
    [Fact]
    public async Task Reports_unhealthy_when_the_database_is_unreachable()
    {
        // Arrange
        var settings = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            // Port 1 has no listener, so the connection is refused at once.
            ["ConnectionStrings:PostgresConnection"] = "Host=127.0.0.1;Port=1;Database=d;Search Path=shared",
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection().AddLogging().AddOutboxDbContext(configuration);
        await using var provider = services.BuildServiceProvider();

        // Act
        var report = await provider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(TestContext.Current.CancellationToken);

        // Assert
        var (name, entry) = Assert.Single(report.Entries);
        Assert.Equal("database", name);
        Assert.Equal(HealthStatus.Unhealthy, entry.Status);
        // MapDefaultEndpoints' /alive runs the checks tagged "live"; an outage must not fail it.
        Assert.DoesNotContain("live", entry.Tags, StringComparer.Ordinal);
    }
}
