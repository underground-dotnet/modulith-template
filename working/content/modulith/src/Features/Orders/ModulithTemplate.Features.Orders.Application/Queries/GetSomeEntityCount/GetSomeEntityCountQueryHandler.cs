using Mediator;

using ModulithTemplate.SharedKernel.Application.Results;

namespace ModulithTemplate.Features.Orders.Application.Queries.GetSomeEntityCount;

/// <summary>Handles <see cref="GetSomeEntityCountQuery"/>.</summary>
/// <param name="queries">The Orders feature's reads.</param>
public sealed class GetSomeEntityCountQueryHandler(IOrdersQueries queries)
    : IQueryHandler<GetSomeEntityCountQuery, Result<int>>
{
    /// <inheritdoc />
    public async ValueTask<Result<int>> Handle(GetSomeEntityCountQuery query, CancellationToken cancellationToken)
    {
        var count = await queries.CountSomeEntitiesAsync(cancellationToken);
        return count;
    }
}
