namespace ModulithApp.Features.FeatureName.Application.Queries;

/// <summary>The FeatureName feature's reads, answered in the shape their reader needs and never as an entity.</summary>
/// <remarks>
/// Query handlers and the module API read through this; commands never do. Implemented in
/// Infrastructure, where a read may project with <c>Select</c> or drop to SQL.
/// </remarks>
public interface IFeatureNameQueries;
