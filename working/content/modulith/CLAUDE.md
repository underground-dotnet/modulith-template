# CLAUDE.md

## Commands

```bash
dotnet restore                                       # then pass --no-restore below
dotnet build --no-restore -warnaserror -v minimal    # CI treats warnings as errors
cd src/ModulithTemplate.Web && dotnet run            # needs the devcontainer's Postgres

dotnet test --no-restore                             # includes the architecture tests
dotnet test --no-restore --project <project> --filter-class "*SomeEntityTests*"   # or --filter-method

# Each feature owns its own DbContext, so EF needs --context; these wrappers supply it.
bash add-migration.sh Orders AddSomeColumn  # <FeatureName|Outbox|Inbox> <MigrationName>
bash update-database.sh                     # applies every context's pending migrations
```

A change is done when the build is warning-clean and `dotnet test` passes. The architecture tests
(`test/ModulithTemplate.ArchitectureTests`) enforce the layer, feature-isolation, entity and naming
rules, so a failure there names the rule you broke.

## Decisions the code does not state

- A feature is a transaction boundary, sized like a bounded context, not a folder, screen or CRUD
  table. New work goes in an existing feature unless a new one is justified (skill: `adding-a-feature`).
- Features never reference each other; reach another one through its `Contracts` (skill:
  `reaching-another-feature`).
- Business rules live in `Domain`, as low as they can go: the entity first. A handler loads, the
  domain decides. `.claude/rules/feature-code.md` has the placement table and loads when you work in
  `src/Features/`.
- Before writing or changing a `.razor` file, load the `dotnet-blazor` skills; `.claude/rules/blazor.md`
  says which, and adds this project's Blazor specifics.
- Register services in the owning layer's `Configuration.cs`, not in `Program.cs` or another feature.

## Tripwires

These fail silently or far from the cause:

- Handlers must be `public`: the mediator's generated code in the host references them, and
  `internal` fails with `CS0122`.
- Branch on a `Result` / `Result<T>` with a `switch` expression ending in an `Error` arm, never an
  `if`/`is` chain or `switch` statement: only the expression makes the compiler check that success
  and failure are both handled (skill: `adding-a-command-or-query`).
- Never `@inject IMediator` in a Blazor component for database work: it shares one long-lived
  `DbContext` across the user's circuit. Inject `IScopedMediator`.
- Interactivity is global with prerendering off (`App.razor`). Don't add `@rendermode`, and don't
  read `HttpContext` in a component: in a circuit it is null.
- No database call inside a loop; load several ids with one `FindByIdsAsync`.

## Preferences

Recommendations, not hard rules; when an exception looks justified and you are unsure, ask.

- Names say what the code does: `FindProjectByName` over `Lookup`. Framework-dictated names and the
  `To*`/`With*` conventions are exceptions.
- A LINQ chain reshapes data once; a second reshape reads better as named locals, a method or a `foreach`.
- Tests follow Arrange / Act / Assert, each step headed by a comment (`// Act & Assert` when one call
  is both; leave out an empty step).
- Comments are short: a `<summary>` is a line or two, and a comment records only what the code can't say.
- This solution targets the latest .NET; check current APIs with the `mslearn` MCP server rather than
  writing outdated C#.
