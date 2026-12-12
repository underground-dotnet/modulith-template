using Microsoft.Extensions.DependencyInjection;

using ModulithApp.Features.FeatureName.Application;
using ModulithApp.Features.FeatureName.Application.Queries;

using NSubstitute;

namespace ModulithApp.Features.FeatureName.ApplicationTests;

/// <summary>Smoke tests for the FeatureName application layer.</summary>
public class FeatureNameApplicationSmokeTests
{
    /// <summary>
    /// Guards the layer's DI composition only: a substituted <see cref="IFeatureNameQueries"/> is
    /// accepted by the container and <c>ConfigureFeatureNameApplication</c> composes onto it.
    /// </summary>
    [Fact]
    public void ConfigureFeatureNameApplication_with_substituted_queries_builds_a_resolvable_provider()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IFeatureNameQueries>());

        // Act
        using var provider = services.ConfigureFeatureNameApplication().BuildServiceProvider();

        // Assert
        Assert.NotNull(provider.GetRequiredService<IFeatureNameQueries>());
    }
}
