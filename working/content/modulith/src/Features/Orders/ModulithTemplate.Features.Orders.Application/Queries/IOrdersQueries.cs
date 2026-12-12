namespace ModulithTemplate.Features.Orders.Application.Queries;

/// <summary>The Orders feature's reads, answered in the shape their reader needs and never as an entity.</summary>
/// <remarks>
/// Query handlers and the module API read through this; commands never do. Implemented in
/// Infrastructure, where a read may project with <c>Select</c> or drop to SQL.
/// </remarks>
public interface IOrdersQueries
{
    /// <summary>Counts every <see cref="Domain.Entities.SomeEntity"/>.</summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>How many there are.</returns>
    Task<int> CountSomeEntitiesAsync(CancellationToken cancellationToken = default);
}
