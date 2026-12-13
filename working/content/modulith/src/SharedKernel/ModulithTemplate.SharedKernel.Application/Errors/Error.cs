namespace ModulithTemplate.SharedKernel.Application.Errors;

/// <summary>Why a command or query failed; the failure case of <c>Result</c> and <c>Result&lt;T&gt;</c>.</summary>
/// <remarks>
/// Open on purpose: a feature derives its own error when none of the shipped ones fits, without
/// touching SharedKernel. Callers match the types they care about and end with an <see cref="Error"/> arm.
/// Only a <see cref="BusinessError"/>'s or <see cref="NotFoundError"/>'s message is meant for the user.
/// </remarks>
/// <param name="Message">What went wrong, in English.</param>
#pragma warning disable CA1716 // The name callers match on; the template targets C# only
public abstract record Error(string Message);
#pragma warning restore CA1716
