using ModulithTemplate.SharedKernel.Domain.Entities;

namespace ModulithTemplate.SharedKernel.Domain;

/// <summary>
/// What every aggregate's repository offers. A feature declares one interface per aggregate root,
/// deriving this and adding the lookups its commands need.
/// </summary>
/// <remarks>
/// Nothing here saves: <c>Add</c> and <c>Remove</c> stage a change, and the feature's
/// <see cref="IUnitOfWork"/> commits it. A repository serves commands only; reads for display go
/// through the feature's queries interface.
/// </remarks>
/// <typeparam name="TAggregate">The aggregate root.</typeparam>
/// <typeparam name="TId">Its identity's type.</typeparam>
public interface IRepository<TAggregate, TId>
    where TAggregate : AggregateRoot<TId>
    where TId : notnull
{
    /// <summary>Loads the whole aggregate with this id, tracked for a change.</summary>
    /// <param name="id">The aggregate's id.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The aggregate, or <see langword="null"/> if none has the id.</returns>
    Task<TAggregate?> FindByIdAsync(TId id, CancellationToken cancellationToken = default);

    /// <summary>Loads every aggregate with one of these ids in one round trip, tracked for a change.</summary>
    /// <remarks>An id no aggregate has is left out of the result, not reported.</remarks>
    /// <param name="ids">The aggregates' ids.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The aggregates found, in no particular order.</returns>
    Task<IReadOnlyList<TAggregate>> FindByIdsAsync(IReadOnlyCollection<TId> ids, CancellationToken cancellationToken = default);

    /// <summary>Stages a new aggregate, inserted by the next save.</summary>
    /// <param name="aggregate">The new aggregate.</param>
    void Add(TAggregate aggregate);

    /// <summary>Stages a loaded aggregate's removal, deleted by the next save.</summary>
    /// <param name="aggregate">An aggregate this repository loaded.</param>
    void Remove(TAggregate aggregate);

    /// <summary>Has the next save refuse to change or remove <paramref name="entity"/> unless its row is still at <paramref name="version"/>.</summary>
    /// <remarks>The refusal is a <see cref="Exceptions.ConcurrencyException"/> from <see cref="IUnitOfWork.SaveChangesAsync"/>.</remarks>
    /// <param name="entity">A tracked entity of this aggregate, loaded by this repository.</param>
    /// <param name="version">The version the caller last saw of it.</param>
    void ExpectVersion(IVersioned entity, uint version);
}
