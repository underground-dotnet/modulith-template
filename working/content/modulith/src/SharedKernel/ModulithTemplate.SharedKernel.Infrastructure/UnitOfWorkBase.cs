using System.Data;

using Microsoft.EntityFrameworkCore;

using ModulithTemplate.SharedKernel.Domain;
using ModulithTemplate.SharedKernel.Domain.Exceptions;

namespace ModulithTemplate.SharedKernel.Infrastructure;

/// <summary>
/// EF Core implementation of <see cref="IUnitOfWork"/> for a feature's own context.
/// </summary>
/// <remarks>
/// A feature declares a body-less <c>XxxUnitOfWork : UnitOfWorkBase&lt;XxxContext&gt;, IXxxUnitOfWork</c>
/// purely to bind its marker interface to its own context, the one its repositories stage changes
/// on.
/// </remarks>
/// <typeparam name="TContext">The feature's context type.</typeparam>
/// <param name="dbContext">The feature's context, whose connection the transaction is opened on.</param>
public abstract class UnitOfWorkBase<TContext>(TContext dbContext) : IUnitOfWork
    where TContext : DbContext
{
    /// <inheritdoc />
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException(ex.Message, ex);
        }
    }

    /// <inheritdoc />
    public async Task ExecuteInTransactionAsync(
        Func<Task> action,
        IsolationLevel? isolationLevel = null,
        CancellationToken cancellationToken = default)
    {
        await ExecuteInTransactionAsync<object?>(
            async () =>
            {
                await action();
                return null;
            },
            isolationLevel,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<Task<T>> action,
        IsolationLevel? isolationLevel = null,
        CancellationToken cancellationToken = default)
    {
        // Commit, rollback and retries belong to whoever opened the transaction.
        if (dbContext.Database.CurrentTransaction is not null)
        {
            return await action();
        }

        var strategy = dbContext.Database.CreateExecutionStrategy();
        var replay = false;

        return await strategy.ExecuteAsync(
            async ct =>
            {
                // A failed attempt's saves were accepted by the change tracker though their
                // transaction rolled back: left there, a replay would skip them as already made and
                // re-add whatever the failed save left behind.
                if (replay)
                {
                    dbContext.ChangeTracker.Clear();
                }

                replay = true;

                // Rolled back by disposal, not RollbackAsync: on a broken connection that throws and
                // hides the transient failure from the strategy. Disposal also ignores cancellation.
                await using var transaction = isolationLevel is null
                    ? await dbContext.Database.BeginTransactionAsync(ct)
                    : await dbContext.Database.BeginTransactionAsync(isolationLevel.Value, ct);

                var result = await action();
                await transaction.CommitAsync(ct);
                return result;
            },
            cancellationToken);
    }
}
