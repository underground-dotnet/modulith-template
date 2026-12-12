using System.ComponentModel.DataAnnotations.Schema;

using ModulithTemplate.SharedKernel.Domain.Events;

namespace ModulithTemplate.SharedKernel.Domain.Entities;

/// <summary>
/// The identity-free half of an aggregate root: the domain events it buffers. Derive
/// <see cref="AggregateRoot{TId}"/>, never this.
/// </summary>
/// <remarks>
/// Events buffered here are collected and published by the host's dispatch interceptor during
/// <c>SaveChangesAsync</c>, then cleared, so they fire exactly once per save. Non-generic so that
/// interceptor can find every root, whatever its id type.
/// </remarks>
public abstract class AggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = [];

    /// <summary>Only <see cref="AggregateRoot{TId}"/> derives from this directly.</summary>
    private protected AggregateRoot()
    {
    }

    /// <summary>
    /// The domain events raised on this aggregate and not yet dispatched.
    /// </summary>
    /// <remarks>
    /// Marked <see cref="NotMappedAttribute"/> so EF Core treats it as behaviour rather than state
    /// and never attempts to map it. Exposed as a read-only view, so the only way to add an event is
    /// <see cref="RaiseDomainEvent"/>.
    /// </remarks>
    [NotMapped]
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// Records that something domain-significant happened to this aggregate.
    /// </summary>
    /// <remarks>
    /// Call this from the mutator method that performed the change, after the invariants have been
    /// checked — an event describes something that <i>did</i> happen, so it must never be raised on
    /// a path that can still fail.
    /// </remarks>
    /// <param name="domainEvent">The event describing what happened.</param>
    protected void RaiseDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    /// <summary>
    /// Discards the buffered events.
    /// </summary>
    /// <remarks>
    /// Called by the dispatcher immediately <i>before</i> publishing, never by feature code. Clearing
    /// first is what stops a handler that triggers another save from re-dispatching events that are
    /// already in flight.
    /// </remarks>
    public void ClearDomainEvents() => _domainEvents.Clear();
}

/// <summary>
/// Base class for an aggregate root — the one entity in an aggregate that outside code holds, the
/// carrier of its identity, and what a repository finds, adds and removes.
/// </summary>
/// <remarks>Every aggregate root derives from it, whether or not it raises events.</remarks>
/// <typeparam name="TId">The identity's type: <see cref="Guid"/>, or a strongly typed id.</typeparam>
public abstract class AggregateRoot<TId> : AggregateRoot
    where TId : notnull
{
    /// <summary>The aggregate's identity, set once by the derived constructor.</summary>
    public TId Id { get; protected init; } = default!;
}
