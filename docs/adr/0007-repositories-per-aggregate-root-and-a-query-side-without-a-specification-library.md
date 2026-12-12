# Repositories per aggregate root and a separate query side, without a specification library

Ardalis.Specification 10.0.0 is its last MIT release; later versions need a commercial licence,
free only below a revenue threshold. A template must not hand that decision to every generated
project, and the template used only the library's generic repository: it shipped no specification.
So the library goes, and with it the Specification pattern.

Evans's Specification is an optional, in-memory predicate; the library's is a query object that
EF Core turns into SQL. The first has a home already: entity methods and value objects. The second
hides the SQL a Postgres-specific application wants to see and tune. What replaces both:

- **One repository per aggregate root**, `I<Aggregate>Repository : IRepository<TAggregate, TId>` in
  `Domain`, implemented `internal sealed` in `Infrastructure` over `FeatureRepository`. It finds
  whole aggregates (`FindByIdAsync`, `FindByIdsAsync`, plus lookups named for a command's question)
  and stages `Add`/`Remove`. Every root derives `AggregateRoot<TId>`, which carries the id, so the
  base can find by it; `AggregateRoot` stopped being opt-in.
- **Nothing in a repository saves.** The feature's unit of work does, once, at the end of the
  handler, and maps a stale version to a `ConcurrencyException`.
- **Reads go through `I<Feature>Queries`**, declared in `Application`, implemented in
  `Infrastructure`, returning DTOs projected with `Select` or read with `SqlQuery`. Command handlers
  may not depend on it, and query handlers and module APIs may not depend on a repository;
  ArchUnit enforces both.

We rejected a hand-rolled `Specification<T>` in SharedKernel: it would add a concept with no use in
the template. We rejected Dapper for raw SQL: EF Core's `SqlQuery` shares the feature's connection
and transaction and is already referenced.

## Consequences

- **An aggregate is loaded whole** through the repository's `IncludeChildren`, so an entity method
  never sees a child collection that was simply not loaded. When that is too slow, the aggregate is
  split; partial loads are not offered.
- **Performance is guarded in code where it can be.** Feature contexts throw on a query including
  two collections without `AsSplitQuery()`/`AsSingleQuery()`, and `FindByIdsAsync` loads several
  aggregates in one round trip. "No database call in a loop" is a `CLAUDE.md` tripwire only.
- **A missing aggregate is a returned `NotFoundError`**, not an exception.
- Repository and queries code is hand-written, possibly SQL, so it is tested against Postgres. The
  template's own tests do so in `TemplateTests`; generated projects have no Postgres fixture yet.
