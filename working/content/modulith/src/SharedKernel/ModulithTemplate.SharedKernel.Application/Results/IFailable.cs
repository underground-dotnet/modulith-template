using ModulithTemplate.SharedKernel.Application.Errors;

#pragma warning disable CA1716 // Named after the Error type it returns; the template targets C# only

namespace ModulithTemplate.SharedKernel.Application.Results;

/// <summary>A response that may hold an <see cref="Errors.Error"/>, read by code that cannot name its type.</summary>
/// <remarks>
/// Implemented explicitly by <see cref="Result"/> and <see cref="Result{T}"/>: callers <c>switch</c> over
/// a result, and only the pipeline behaviours and the inbox handler go through this interface.
/// </remarks>
public interface IFailable
{
    /// <summary>The error, or <see langword="null"/> on success.</summary>
    Error? Error { get; }
}

/// <summary>A response type the pipeline behaviours can build a failure of.</summary>
/// <typeparam name="TSelf">The response type itself.</typeparam>
/// <remarks>Every command and query handler returns one; an architecture test checks it.</remarks>
public interface IFailable<TSelf> : IFailable
    where TSelf : IFailable<TSelf>
{
    /// <summary>Creates the failure case.</summary>
    /// <param name="error">Why it failed.</param>
    /// <returns>A failed response.</returns>
    static abstract TSelf FromError(Error error);
}
#pragma warning restore CA1716
