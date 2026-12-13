namespace ModulithTemplate.SharedKernel.Application.Errors;

/// <summary>One failed field of a <see cref="ValidationFailed"/>.</summary>
/// <param name="PropertyName">The command or query property the rule was declared on.</param>
/// <param name="Message">The rule's human-readable failure message.</param>
public sealed record FieldError(string PropertyName, string Message);
