namespace ModulithTemplate.SharedKernel.Application.Errors;

/// <summary>A command or query named an item that does not exist; its message is safe to show.</summary>
/// <remarks>Returned by the handler whose repository or query found nothing, never thrown.</remarks>
/// <param name="ItemName">What kind of item was looked for, e.g. <c>nameof(Order)</c>.</param>
/// <param name="Id">The id it was looked for by.</param>
public sealed record NotFoundError(string ItemName, object Id) : Error($"No {ItemName} with id {Id} exists.");
