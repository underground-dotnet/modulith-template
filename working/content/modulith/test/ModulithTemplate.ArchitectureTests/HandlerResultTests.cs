using Mediator;

using ModulithTemplate.SharedKernel.Application.Results;

namespace ModulithTemplate.ArchitectureTests;

/// <summary>Keeps every command and query handler inside the exception and validation behaviours.</summary>
/// <remarks>
/// Those behaviours are constrained to responses implementing <see cref="IFailable{TSelf}"/>, so the
/// mediator silently leaves any other handler out of them: its exceptions propagate and its validators never run.
/// </remarks>
public class HandlerResultTests
{
    private static readonly Type[] HandlerInterfaces = [typeof(ICommandHandler<,>), typeof(IQueryHandler<,>)];

    [Fact]
    public void Command_and_query_handlers_return_a_result()
    {
        // Arrange
        var handlers = FindHandlerResponses();
        Assert.True(handlers.Length > 0, "No command or query handler was found; the rule would pass vacuously.");

        // Act
        var violations =
            from handler in handlers
            where !handler.Response.GetInterfaces().Any(contract =>
                contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IFailable<>))
            select $"{handler.Type.Name} returns {handler.Response.Name}";

        // Assert
        var found = violations.Distinct(StringComparer.Ordinal).ToArray();
        Assert.True(
            found.Length == 0,
            string.Join(Environment.NewLine, found.Select(violation => "  - " + violation))
                + Environment.NewLine + Environment.NewLine
                + "a handler returning anything but Result or Result<T> is skipped by the exception and validation "
                + "behaviours, so a thrown exception reaches the caller and its validators never run.");
    }

    /// <summary>Each concrete feature handler with the response type of every handler interface it implements.</summary>
    private static (Type Type, Type Response)[] FindHandlerResponses() =>
    [
        .. from type in SolutionAssemblies.FeatureTypes
           where type is { IsClass: true, IsAbstract: false }
           from contract in type.GetInterfaces()
           where contract.IsGenericType && HandlerInterfaces.Contains(contract.GetGenericTypeDefinition())
           select (type, contract.GetGenericArguments()[1]),
    ];
}
