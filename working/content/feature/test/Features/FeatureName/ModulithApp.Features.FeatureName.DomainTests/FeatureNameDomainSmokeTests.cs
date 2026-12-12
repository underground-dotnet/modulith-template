using ModulithApp.SharedKernel.Domain;
using ModulithApp.Features.FeatureName.Domain;

namespace ModulithApp.Features.FeatureName.DomainTests;

/// <summary>Smoke tests for the FeatureName domain layer.</summary>
public class FeatureNameDomainSmokeTests
{
    /// <summary>
    /// The feature-owned unit of work must extend the shared <see cref="IUnitOfWork"/>. That
    /// relationship is what lets its DI registration bind to this feature's own <c>DbContext</c>
    /// instead of whichever feature registered last.
    /// </summary>
    [Fact]
    public void IFeatureNameUnitOfWork_extends_the_shared_IUnitOfWork()
    {
        // Arrange
        var featureUnitOfWork = typeof(IFeatureNameUnitOfWork);

        // Act
        var extendsSharedUnitOfWork = typeof(IUnitOfWork).IsAssignableFrom(featureUnitOfWork);

        // Assert
        Assert.True(extendsSharedUnitOfWork);
    }
}
