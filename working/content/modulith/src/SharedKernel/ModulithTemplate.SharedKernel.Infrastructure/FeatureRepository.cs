using Microsoft.EntityFrameworkCore;

using ModulithTemplate.SharedKernel.Domain;
using ModulithTemplate.SharedKernel.Domain.Entities;

namespace ModulithTemplate.SharedKernel.Infrastructure;

/// <summary>EF Core implementation of <see cref="IRepository{TAggregate, TId}"/> on a feature's own context.</summary>
/// <remarks>
/// A feature's <c>internal sealed</c> repository derives from it and adds its interface's own lookups.
/// An aggregate with children overrides <see cref="IncludeChildren"/>, so every find loads it whole.
/// </remarks>
/// <typeparam name="TContext">The feature's context type.</typeparam>
/// <typeparam name="TAggregate">The aggregate root.</typeparam>
/// <typeparam name="TId">Its identity's type.</typeparam>
/// <param name="dbContext">The feature's context.</param>
public abstract class FeatureRepository<TContext, TAggregate, TId>(TContext dbContext) : IRepository<TAggregate, TId>
    where TContext : DbContext
    where TAggregate : AggregateRoot<TId>
    where TId : notnull
{
    /// <summary>The feature's context, shared with its unit of work.</summary>
    protected TContext DbContext { get; } = dbContext;

    /// <summary>The aggregate's table, with no children included.</summary>
    protected DbSet<TAggregate> Aggregates => DbContext.Set<TAggregate>();

    /// <inheritdoc />
    public virtual async Task<TAggregate?> FindByIdAsync(TId id, CancellationToken cancellationToken = default) =>
        (await FindByIdsAsync([id], cancellationToken)).SingleOrDefault();

    /// <inheritdoc />
    public virtual async Task<IReadOnlyList<TAggregate>> FindByIdsAsync(
        IReadOnlyCollection<TId> ids, CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await IncludeChildren(Aggregates)
            .Where(aggregate => ids.Contains(aggregate.Id))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Add(TAggregate aggregate) => Aggregates.Add(aggregate);

    /// <inheritdoc />
    public void Remove(TAggregate aggregate) => Aggregates.Remove(aggregate);

    /// <inheritdoc />
    public void ExpectVersion(IVersioned entity, uint version) =>
        DbContext.Entry(entity).Property(nameof(IVersioned.Version)).OriginalValue = version;

    /// <summary>Adds the aggregate's children to a query, so what it loads is the whole aggregate.</summary>
    /// <remarks>
    /// Override with <c>Include</c> for each child its entity methods read, and choose
    /// <c>AsSplitQuery()</c> or <c>AsSingleQuery()</c> once there are two collections.
    /// </remarks>
    /// <param name="aggregates">A query over the aggregate's table.</param>
    /// <returns>The query, loading every child.</returns>
    protected virtual IQueryable<TAggregate> IncludeChildren(IQueryable<TAggregate> aggregates) => aggregates;
}
