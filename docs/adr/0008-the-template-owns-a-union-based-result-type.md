# The template owns a union-based Result type, with an open error hierarchy

Handlers returned FluentResults' `Result` / `Result<T>`. That library predates C# unions: a result
is an `IsSuccess` flag beside a `Value` and an untyped error list, and nothing makes a caller look at
the failure path, so a component reading `Value` unchecked compiles and fails at runtime. C# 15 can
say "a value or an error" directly. So SharedKernel's Application layer ships its own:
`union Result(Success, Error)` and `union Result<T>(T, Error)`, both implementing
`IFailable<TSelf>`, which lets the pipeline behaviours build a failure of any handler's response
type. Callers branch with a `switch` expression; without a discard the compiler warns (CS8509)
when the success or the failure arm is missing, and CI's `-warnaserror` turns that into a failure.

`Error` is an open, abstract record. The template ships `BusinessError`, `NotFoundError`,
`ConcurrencyError`, `UnexpectedError` and `ValidationFailed`, with typed properties in place of
FluentResults' metadata dictionary; a feature derives its own without touching SharedKernel.

## Considered options

- **Keep FluentResults.** Rejected: an extra dependency whose shape the compiler cannot check.
- **A closed union of failure kinds** (`union Error(BusinessError, NotFoundError, ...)`). Every
  switch would have to handle each kind, but ADR 0003 already funnels business variety through
  one `BusinessError` keyed by code, so the extra checking buys little, and adding an error type
  would become a SharedKernel change.
- **Per-use-case failure unions** (`Outcome<T, TError>`, each handler naming its own failures).
  They conflict with ADR 0003, where violations are thrown from the domain and converted by the
  pipeline, which cannot know a handler's failure union; and they need casts and nested switches
  wherever pipeline failures meet use-case ones. A generated project may still add them.

## Consequences

- No `IsSuccess`, `Value`, `Map` or `Bind`. `IFailable.Error` is implemented explicitly, for the
  behaviours and the inbox handler only.
- Only a `switch` expression is checked; `if`/`is` chains and `switch` statements are not.
- The case is stored as an `object`, so a value-type success is boxed, and `default(Result<T>)`
  holds neither case. `Result<Error>` does not compile: its two cases would be the same type.
- The behaviours constrain on `IFailable<TResponse>`, so a handler returning anything else silently
  skips them; an architecture test fails on such a handler instead of prose warning about it.
- Exhaustiveness rests on CI's `-warnaserror`; generated projects do not make CS8509 an error in
  their own build.
