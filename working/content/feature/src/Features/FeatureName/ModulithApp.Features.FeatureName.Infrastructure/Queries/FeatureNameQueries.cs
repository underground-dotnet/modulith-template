using ModulithApp.Features.FeatureName.Application.Queries;

namespace ModulithApp.Features.FeatureName.Infrastructure.Queries;

/// <inheritdoc cref="IFeatureNameQueries" />
/// <remarks>
/// Take the feature's context through the constructor once there is a read. Reads are untracked and
/// projected with <c>Select</c>; one LINQ cannot express uses <c>Database.SqlQuery&lt;T&gt;($"...")</c>.
/// </remarks>
internal sealed class FeatureNameQueries : IFeatureNameQueries;
