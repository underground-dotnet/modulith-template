using ModulithTemplate.SharedKernel.Application.Errors;

namespace ModulithTemplate.SharedKernel.Application.Results;

/// <summary>The outcome of a command with no return value: <see cref="Success"/> or an <see cref="Errors.Error"/>.</summary>
/// <remarks>
/// Branch with a <c>switch</c> expression holding a <see cref="Success"/> arm and an <see cref="Errors.Error"/>
/// arm; the compiler warns when either is missing. <c>default(Result)</c> holds neither case.
/// </remarks>
public union Result(Success, Error) : IFailable<Result>
{
    /// <summary>The success case.</summary>
    /// <returns>A successful result.</returns>
    public static Result Ok() => new Success();

    /// <inheritdoc />
    public static Result FromError(Error error) => error;

    /// <inheritdoc />
    Error? IFailable.Error => Value as Error;
}

/// <summary>The outcome of a command or query returning a value: a <typeparamref name="T"/> or an <see cref="Errors.Error"/>.</summary>
/// <typeparam name="T">The success value's type; never an <see cref="Errors.Error"/>, which would make the cases ambiguous.</typeparam>
/// <remarks>
/// Return the value or an error directly; both convert implicitly. Branch with a <c>switch</c>
/// expression holding a <typeparamref name="T"/> arm and an <see cref="Errors.Error"/> arm. The case is stored
/// as an <see cref="object"/>, so a value-type success is boxed, and <c>default(Result&lt;T&gt;)</c>
/// holds neither case.
/// </remarks>
public union Result<T>(T, Error) : IFailable<Result<T>>
{
    /// <inheritdoc />
#pragma warning disable CA1000 // Required by IFailable<TSelf>, so the behaviours can build any result type
    public static Result<T> FromError(Error error) => error;
#pragma warning restore CA1000

    /// <inheritdoc />
    Error? IFailable.Error => Value as Error;
}
