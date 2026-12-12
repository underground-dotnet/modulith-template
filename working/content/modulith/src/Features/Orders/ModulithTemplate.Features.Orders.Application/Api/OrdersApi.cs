using ModulithTemplate.Features.Orders.Application.Queries;
using ModulithTemplate.Features.Orders.Contracts.Api;

namespace ModulithTemplate.Features.Orders.Application.Api;

/// <summary>
/// Implements <see cref="IOrdersApi"/> for callers in other features.
/// </summary>
/// <remarks>
/// The interface is published in <c>Contracts</c>; the implementation stays here in Application,
/// where it can reach the feature's queries. A consumer therefore compiles against the contract alone and
/// never sees the Orders domain.
/// </remarks>
/// <param name="queries">The Orders feature's reads.</param>
public sealed class OrdersApi(IOrdersQueries queries) : IOrdersApi
{
    /// <inheritdoc />
    public async ValueTask<OrdersSummaryDto> GetSummaryAsync(CancellationToken cancellationToken) =>
        new(await queries.CountSomeEntitiesAsync(cancellationToken));
}
