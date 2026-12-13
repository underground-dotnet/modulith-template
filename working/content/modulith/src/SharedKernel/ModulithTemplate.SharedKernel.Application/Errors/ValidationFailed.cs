namespace ModulithTemplate.SharedKernel.Application.Errors;

/// <summary>One or more input fields failed validation; the only error carrying several failures.</summary>
/// <remarks>
/// Produced by the validation behaviour from every failed FluentValidation rule at once, so a form
/// can mark all invalid fields together. A handler may return one too, for a check needing a lookup
/// that still reads as a field error.
/// </remarks>
/// <param name="Fields">Each failed field and why.</param>
public sealed record ValidationFailed(IReadOnlyList<FieldError> Fields) : Error("One or more fields are invalid.")
{
    /// <summary>Every failed field and its message, for a log or an exception.</summary>
    /// <returns>The fields as <c>Name: message</c>, separated by semicolons.</returns>
    public string DescribeFields() =>
        string.Join("; ", Fields.Select(field => $"{field.PropertyName}: {field.Message}"));
}
