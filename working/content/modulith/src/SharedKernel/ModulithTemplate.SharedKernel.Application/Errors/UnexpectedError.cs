namespace ModulithTemplate.SharedKernel.Application.Errors;

/// <summary>A handler threw something no one expected; its message may leak internals and is never shown.</summary>
/// <remarks>Produced, and already logged, by the exception behaviour.</remarks>
/// <param name="Exception">What the handler threw, for logging or inspection.</param>
public sealed record UnexpectedError(Exception Exception) : Error(Exception.Message);
