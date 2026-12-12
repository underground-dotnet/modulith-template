using Microsoft.EntityFrameworkCore;

using ModulithTemplate.Features.Orders.Application.Queries;
using ModulithTemplate.Features.Orders.Domain.Entities;
using ModulithTemplate.Features.Orders.Infrastructure.Data;

namespace ModulithTemplate.Features.Orders.Infrastructure.Queries;

/// <inheritdoc cref="IOrdersQueries" />
/// <remarks>
/// Untracked, and projected with <c>Select</c> rather than loaded with <c>Include</c>. A read LINQ
/// cannot express uses <c>Database.SqlQuery&lt;T&gt;($"...")</c>, whose interpolation is parameterised.
/// </remarks>
internal sealed class OrdersQueries(OrdersContext dbContext) : IOrdersQueries
{
    /// <inheritdoc />
    public Task<int> CountSomeEntitiesAsync(CancellationToken cancellationToken = default) =>
        dbContext.Set<SomeEntity>().AsNoTracking().CountAsync(cancellationToken);
}
