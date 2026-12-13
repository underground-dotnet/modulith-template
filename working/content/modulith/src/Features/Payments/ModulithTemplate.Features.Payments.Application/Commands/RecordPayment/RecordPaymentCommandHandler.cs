using Mediator;

using ModulithTemplate.Features.Payments.Domain;
using ModulithTemplate.Features.Payments.Domain.Entities;
using ModulithTemplate.SharedKernel.Application.Results;

namespace ModulithTemplate.Features.Payments.Application.Commands.RecordPayment;

/// <summary>Handles <see cref="RecordPaymentCommand"/>.</summary>
/// <remarks>
/// No "already recorded?" check: the inbox applies each event to this feature exactly once, and its
/// transaction commits this write together with the row's completion.
/// </remarks>
/// <param name="repository">Stages the new payment.</param>
/// <param name="unitOfWork">Saves it.</param>
public sealed class RecordPaymentCommandHandler(IPaymentRepository repository, IPaymentsUnitOfWork unitOfWork)
    : ICommandHandler<RecordPaymentCommand, Result>
{
    /// <inheritdoc />
    public async ValueTask<Result> Handle(RecordPaymentCommand command, CancellationToken cancellationToken)
    {
        repository.Add(Payment.Record(command.OrderId, command.Amount));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok();
    }
}
