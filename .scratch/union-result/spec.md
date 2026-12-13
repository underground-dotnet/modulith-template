# Replace FluentResults with a union-based Result

Status: ready-for-agent

## Problem Statement

Every project generated from the template depends on FluentResults for its command and query
results. That library came in before C# had union types. It gives the generated code an untyped
error list and an `IsSuccess`/`IsFailed` flag, and nothing forces a caller to deal with the failure
path. A Blazor component that reads `Value` without checking compiles fine and only breaks at
runtime. The template is on .NET 11 and C# 15, which can express "either a value or an error"
directly, with the compiler checking that both are handled, and without a third-party package.

## Solution

The template ships its own small result types in SharedKernel's Application layer, built on C# 15
unions: `Result<T>` (a value or an `Error`) and `Result` (success or an `Error`). Errors form an
open hierarchy: the template ships the five it needs, and a generated project derives its own
whenever a Feature needs one. Callers branch with a `switch` expression, and the compiler warns
when a switch is missing either the success arm or the failure arm. CI already builds
warning-clean, so it fails on that warning. The pipeline behaviours keep doing exactly what they
do today: turning exceptions, Business Rule Violations, Concurrency Conflicts and validation
failures into failed results of the handler's own response type. An architecture test, instead of
a line of prose, now guarantees that every handler returns a result type the behaviours can see.

## User Stories

1. As a developer of a generated project, I want command and query results with no third-party
   result package, so that I have one fewer dependency to track, upgrade and learn.
2. As a developer, I want a handler returning a value to write `return value;`, so that the success
   path reads like ordinary C#.
3. As a developer, I want a handler that finds nothing to write `return new NotFoundError(...)`, so
   that a failure is as short to return as a success.
4. As a developer, I want a command with no return value to keep declaring `ICommand<Result>` and
   returning `Result.Ok()`, so that command signatures read as they do today.
5. As a developer, I want to branch on a result with a `switch` expression, so that the compiler
   tells me when I have forgotten the success or the failure path.
6. As a developer, I want to match the specific error types I care about and finish with a
   catch-all `Error` arm, so that I needn't handle every failure the template might produce.
7. As a developer, I want to declare my own error type by deriving from `Error`, so that a
   Feature-specific failure needs no change to SharedKernel.
8. As a developer, I want a thrown `BusinessException` to keep arriving as a `BusinessError` with its
   code and parameters, so that Business Rule Violations still reach the user localizable, as ADR
   0003 decided.
9. As a developer, I want a thrown `ConcurrencyException` to keep arriving as a `ConcurrencyError`,
   so that a Concurrency Conflict still tells the user to reload.
10. As a developer, I want an unexpected exception to arrive as an `UnexpectedError` that still
    carries the exception, so that I can log or inspect it while the user sees fixed text.
11. As a developer, I want every failed FluentValidation rule to arrive in one `ValidationFailed`
    error listing each field and its message, so that a form can mark all invalid fields at once.
12. As a developer, I want a handler to be able to return `ValidationFailed` itself, so that a check
    needing a lookup can still report a field error without a new error type.
13. As a developer, I want errors to carry typed properties (code, parameters, property name, item
    name, id) rather than a string-keyed metadata bag, so that I read them without casts or magic
    keys.
14. As a developer, I want the rule on what a user may see to stay as it is (show a `BusinessError`'s
    message, never an `UnexpectedError`'s), so that internals don't leak into the UI.
15. As a developer, I want a failed result logged as a warning with the error's code or message,
    just as today, so that switching result types changes neither my logs nor my traces.
16. As a developer, I want a Command sent by an Integration Event Consumer that fails to keep making
    the inbox retry with backoff, so that a refusal never drops an event.
17. As a developer, I want the exception behind an `UnexpectedError` in a Consumer's Command to
    become the inner exception of the retry, so that the inbox's logs show the real cause.
18. As a developer, I want an architecture test to fail when a command or query handler returns
    something the pipeline behaviours can't wrap, so that I learn at test time, not in production,
    that validation and exception handling skipped my handler.
19. As a developer, I want the generated `CLAUDE.md`, the command-and-query skill and the Blazor
    sample to show the union `switch` style, so that agents and people copy the current pattern.
20. As a developer, I want `Result`'s documentation to say that a value-type success is boxed and
    that `default(Result<T>)` holds neither case, so that neither surprises me.
21. As a template maintainer, I want an ADR recording why the template owns its result type, why
    errors are open rather than a closed union, and why per-use-case failure unions were rejected,
    so that the next person doesn't reopen the question without the context.
22. As a template maintainer, I want ADR 0003's wording updated to the new types, so that the ADR
    stays accurate.
23. As a template maintainer, I want a scaffolded solution and feature to build warning-clean with no
    FluentResults reference left anywhere, so that the swap is complete.

## Implementation Decisions

- **Result types live in SharedKernel's Application layer**, beside the errors, and replace
  FluentResults outright. The package is removed from central package management and from every
  project that references it. SharedKernel's Domain layer stays free of result types (ADR 0003).
- **Shapes.** Prototyped against the template's SDK, which compiles them at the default language
  version (trimmed):

  ```csharp
  public abstract record Error(string Message);
  public readonly record struct Success;

  public union Result(Success, Error) : IFailable<Result> { /* Ok(), FromError, Error */ }
  public union Result<T>(T, Error) : IFailable<Result<T>> { /* FromError, Error */ }

  public interface IFailable<TSelf> where TSelf : IFailable<TSelf>
  {
      static abstract TSelf FromError(Error error);
      Error? Error { get; }
  }
  ```

  A derived error converts implicitly to either union, so `return new NotFoundError(...)` compiles.
  A `switch` with a success arm and an `Error` arm is exhaustive with no discard.
- **Open error hierarchy, not a closed union of failure kinds.** A closed union would make
  every switch handle each kind, but ADR 0003 already funnels business variety through one
  `BusinessError` keyed by code, so the extra checking buys little and would make adding an error
  type a SharedKernel change.
- **The shipped errors**, all deriving from `Error`:
  - `BusinessError`: code, parameters, message. Built from a `BusinessException`; its message is
    safe to show.
  - `NotFoundError`: item name and id. Returned by a handler, never thrown.
  - `ConcurrencyError`: fixed message. Built from a `ConcurrencyException`.
  - `UnexpectedError`: carries the exception. Replaces FluentResults' `ExceptionalError`; its
    message may leak internals and is never shown.
  - `ValidationFailed`: a read-only list of `FieldError(PropertyName, Message)` and a fixed message.
    Replaces the per-rule `ValidationError`; it is the only error carrying several failures.
- **No metadata dictionary.** Typed properties replace FluentResults' `Metadata`.
- **No `IsSuccess`, `IsFailed`, `Value` accessors, `Map` or `Bind` on the public surface.** Callers
  branch with `switch`. `IFailable<TSelf>.Error` is implemented explicitly, so it reaches only code
  that goes through the interface (the behaviours and the inbox handler).
- **`Result.Ok()`** stays as a static helper on the non-generic result, returning the `Success` case.
- **Pipeline behaviours.** The exception and validation behaviours change their response constraint
  from FluentResults' self-referencing base to `IFailable<TResponse>`, and build failures through
  `FromError`. Their behaviour is unchanged: cancellation still propagates, a `BusinessException` and
  a `ConcurrencyException` are expected outcomes (no error log), anything else is logged and wrapped.
  The logging behaviour stays unconstrained and reads the error at runtime through the interface,
  formatting a `BusinessError` as code plus message and listing each field of a `ValidationFailed`.
- **Integration Event inbox handler.** Its `ToCommand` returns a Command of the non-generic
  `Result`. A failed result still throws so the inbox rolls back to its savepoint and retries; the
  exception message joins the error's message (and a `ValidationFailed`'s fields), and the inner
  exception is the `UnexpectedError`'s exception when there is one.
- **Blazor sample.** The Orders summary component switches over both results: a count on success,
  the failed state otherwise; on a failed add, a `BusinessError`'s message, otherwise fixed text.
- **Exhaustiveness is enforced by CI's `-warnaserror`, not by the shipped build.** Generated
  projects don't add CS8509 to `WarningsAsErrors`; the maintainer chose to rely on the pipeline.
- **The handler-return tripwire becomes an architecture test.** The prose about handlers having to
  return `Result`/`Result<T>` leaves the generated `CLAUDE.md`; the line about handlers having to be
  public stays.
- **Documentation:**
  - A new ADR 0008 records the decision and its rejected alternatives: keeping FluentResults, a
    closed union of failure kinds, and per-use-case `Outcome<T, TError>` failure unions, which
    conflict with ADR 0003 and need casts and nested switches.
  - ADR 0003's FluentResults wording is updated to the new types.
  - The command-and-query skill shows the `switch` style.
  - The architecture tests' comment that names FluentResults is updated.
  - The glossary (`CONTEXT.md`) is unchanged: results and errors are implementation, and the domain
    terms Business Rule Violation and Concurrency Conflict keep their meaning.
- **Versioning.** The template is pre-1.0; the maintainer handles the release and its notes.

## Testing Decisions

- A good test drives a public entry point and asserts on what a caller observes: the returned
  result, matched with a `switch` or a type pattern, and the log entries. It never inspects how a
  union stores its case.
- **Pipeline behaviours, called directly** (the shipped SharedKernel Application test project).
  Rewrite the existing exception, validation and logging behaviour tests on the new types:
  - an `UnexpectedError` carrying the thrown exception
  - a `BusinessError` with its code and parameters
  - a `ConcurrencyError`
  - one `ValidationFailed` listing every failed field
  - pass-through when there is no validator
  - cancellation still propagating
  - a failed result logged at warning, with the business code in the text

  Each case covers both `Result` and `Result<T>` where both apply. Prior art: the current tests in
  that project, which construct each behaviour with a stand-in query and command.
- **Architecture tests** (ArchUnitNET). One new rule: every command and query handler's response
  type implements `IFailable<>`. Prior art: the naming-convention and repository rules in the same
  project.
- **End-to-end through the real mediator** (the maintainer-only template tests, which don't ship).
  Move the test-only auditing Consumer to the new types. The existing delivery tests (a failing
  Consumer leaves the others committed, a transient failure replays once) must pass unchanged.
- **Compile-time.** The CI build with `-warnaserror` checks every `switch` over a result for the
  success and failure arms, including the Blazor sample. No bUnit test is added for it: none exists
  today.
- The result types get no dedicated unit tests; the behaviour tests exercise `Ok`, `FromError` and
  the implicit conversions.
- **Verification beyond tests.**
  - Scaffold a solution and a feature, build both `-warnaserror`, and confirm no `ModulithTemplate`,
    `FeatureName` or `ModulithApp` survives.
  - Grep the shipped content for `FluentResults`, `ExceptionalError`, `IsSuccess`, `IsFailed`,
    `ADR` and `docs/`.

## Out of Scope

- Per-use-case failure unions (`Outcome<T, TError>`). A generated project can still add them; the
  template neither ships nor documents them.
- Functional combinators (`Map`, `Bind`, `Match`, `Tap`) and async extension methods on results.
- Making CS8509 an error in generated projects' own builds.
- HTTP endpoint mapping or ProblemDetails conversion of results; the template has no API endpoints
  returning results.
- Localization of error codes (unchanged from ADR 0003: the template ships codes, not translations).
- A bUnit test for the Orders summary component.
- Release notes and version numbering.

## Further Notes

- Source: [C# union types vs the Result pattern](https://milanjovanovic.tech/blog/csharp-union-types-vs-result-pattern)
  by Milan Jovanović, used for its generic `Result<T>` union and its findings on compiler checking.
  The compiler warns about a missing case only in `switch` expressions without a discard arm, not
  in `if`/`is` chains or `switch` statements. A union whose two cases are the same type is
  ambiguous and won't compile, so `Result<Error>` is not allowed. A union's case is stored in an
  `object`, so a value-type success is boxed.
- `IResult` was rejected as the interface name because it collides with ASP.NET Core's `IResult`
  in the Web projects.
- Consumers have no `Value` accessor and use `switch`. Hand-written code that reads a union's
  underlying storage gets `null` for `default(Result<T>)`.
