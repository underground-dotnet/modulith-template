using FluentValidation;

using Mediator;

using ModulithTemplate.SharedKernel.Application.Behaviours;
using ModulithTemplate.SharedKernel.Application.Errors;
using ModulithTemplate.SharedKernel.Application.Results;

namespace ModulithTemplate.SharedKernel.ApplicationTests;

/// <summary>Tests for <see cref="ValidationBehaviour{TMessage, TResponse}"/>.</summary>
public class ValidationBehaviourTests
{
    /// <summary>Stand-in message type with a property for the validators below to check.</summary>
    public sealed record TestCommand(string Name) : ICommand<Result>;

    /// <summary>Stand-in message type for the generic <see cref="Result{T}"/> case.</summary>
    public sealed record TestQuery(int Page) : IQuery<Result<int>>;

    private sealed class NameNotEmptyValidator : AbstractValidator<TestCommand>
    {
        public NameNotEmptyValidator() => RuleFor(command => command.Name).NotEmpty().WithMessage("name is required");
    }

    private sealed class NameMinLengthValidator : AbstractValidator<TestCommand>
    {
        public NameMinLengthValidator() => RuleFor(command => command.Name).MinimumLength(3).WithMessage("name is too short");
    }

    private sealed class PagePositiveValidator : AbstractValidator<TestQuery>
    {
        public PagePositiveValidator() => RuleFor(query => query.Page).GreaterThan(0);
    }

    [Fact]
    public async Task Handle_when_no_validator_is_registered_calls_the_handler()
    {
        // Arrange
        var behaviour = new ValidationBehaviour<TestCommand, Result>([]);
        var handlerCalled = false;

        // Act
        var result = await behaviour.Handle(
            new TestCommand(""),
            (_, _) => { handlerCalled = true; return ValueTask.FromResult(Result.Ok()); },
            TestContext.Current.CancellationToken);

        // Assert
        Assert.True(handlerCalled);
        Assert.True(result is Success);
    }

    [Fact]
    public async Task Handle_when_the_message_is_valid_calls_the_handler()
    {
        // Arrange
        var behaviour = new ValidationBehaviour<TestCommand, Result>([new NameNotEmptyValidator()]);
        var handlerCalled = false;

        // Act
        var result = await behaviour.Handle(
            new TestCommand("ok"),
            (_, _) => { handlerCalled = true; return ValueTask.FromResult(Result.Ok()); },
            TestContext.Current.CancellationToken);

        // Assert
        Assert.True(handlerCalled);
        Assert.True(result is Success);
    }

    [Fact]
    public async Task Handle_when_a_rule_fails_returns_a_failed_result_without_calling_the_handler()
    {
        // Arrange
        var behaviour = new ValidationBehaviour<TestCommand, Result>([new NameNotEmptyValidator()]);
        var handlerCalled = false;

        // Act
        var result = await behaviour.Handle(
            new TestCommand(""),
            (_, _) => { handlerCalled = true; return ValueTask.FromResult(Result.Ok()); },
            TestContext.Current.CancellationToken);

        // Assert
        Assert.False(handlerCalled);
        var field = Assert.Single(Assert.IsType<ValidationFailed>(ErrorOf(result)).Fields);
        Assert.Equal(nameof(TestCommand.Name), field.PropertyName);
        Assert.Equal("name is required", field.Message);
    }

    [Fact]
    public async Task Handle_when_several_validators_fail_reports_every_failure()
    {
        // Arrange
        var behaviour = new ValidationBehaviour<TestCommand, Result>(
            [new NameNotEmptyValidator(), new NameMinLengthValidator()]);

        // Act — an empty name breaks both validators' rules
        var result = await behaviour.Handle(
            new TestCommand(""),
            (_, _) => ValueTask.FromResult(Result.Ok()),
            TestContext.Current.CancellationToken);

        // Assert — every validator runs, and one error lists every failed field
        var failed = Assert.IsType<ValidationFailed>(ErrorOf(result));
        Assert.Equal(
            [new FieldError(nameof(TestCommand.Name), "name is required"), new FieldError(nameof(TestCommand.Name), "name is too short")],
            failed.Fields);
    }

    [Fact]
    public async Task Handle_when_a_rule_fails_on_a_generic_result_response_returns_a_failed_result()
    {
        // Arrange
        var behaviour = new ValidationBehaviour<TestQuery, Result<int>>([new PagePositiveValidator()]);

        // Act
        var result = await behaviour.Handle(
            new TestQuery(0),
            (_, _) => ValueTask.FromResult<Result<int>>(42),
            TestContext.Current.CancellationToken);

        // Assert
        var error = result switch
        {
            int => null,
            Error failure => failure,
        };
        Assert.Equal(nameof(TestQuery.Page), Assert.Single(Assert.IsType<ValidationFailed>(error).Fields).PropertyName);
    }

    private static Error? ErrorOf(Result result) => result switch
    {
        Success => null,
        Error error => error,
    };
}
