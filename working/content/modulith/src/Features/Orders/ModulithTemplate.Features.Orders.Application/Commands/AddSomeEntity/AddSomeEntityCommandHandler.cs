using Mediator;

using ModulithTemplate.Features.Orders.Domain;
using ModulithTemplate.Features.Orders.Domain.Entities;
using ModulithTemplate.SharedKernel.Application.Results;

namespace ModulithTemplate.Features.Orders.Application.Commands.AddSomeEntity;

/// <summary>Handles <see cref="AddSomeEntityCommand"/>.</summary>
/// <param name="repository">Stages the new entity.</param>
/// <param name="unitOfWork">Saves it.</param>
public sealed class AddSomeEntityCommandHandler(ISomeEntityRepository repository, IOrdersUnitOfWork unitOfWork)
    : ICommandHandler<AddSomeEntityCommand, Result>
{
    /// <inheritdoc />
    public async ValueTask<Result> Handle(AddSomeEntityCommand command, CancellationToken cancellationToken)
    {
        repository.Add(SomeEntity.Create(command.Name, command.Amount));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok();
    }
}
