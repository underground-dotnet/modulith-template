using FluentResults;

namespace ModulithTemplate.SharedKernel.Application.Errors;

/// <summary>A command or query named an item that does not exist; its message is safe to show.</summary>
/// <remarks>Returned by the handler whose repository or query found nothing, never thrown.</remarks>
public sealed class NotFoundError : Error
{
    /// <summary>Creates an error for one missing item.</summary>
    /// <param name="itemName">What kind of item was looked for, e.g. <c>nameof(Order)</c>.</param>
    /// <param name="id">The id it was looked for by.</param>
    public NotFoundError(string itemName, object id)
        : base($"No {itemName} with id {id} exists.")
    {
        ItemName = itemName;
        Id = id;
        Metadata[nameof(ItemName)] = itemName;
        Metadata[nameof(Id)] = id;
    }

    /// <summary>What kind of item was looked for.</summary>
    public string ItemName { get; }

    /// <summary>The id it was looked for by.</summary>
    public object Id { get; }
}
