---
name: adding-a-command-or-query
description: Add a CQRS command or query to an existing feature — sizing it to one business operation, then the message, its handler, its validator and the DTO it returns. Use when adding a write operation or a read to a feature, when adding a repository or a method on the feature's queries interface, loading an aggregate with its children, writing raw SQL, when choosing between per-field commands and one update-everything command, wiring a Blazor page or endpoint to the application layer, deciding where a FluentValidation validator belongs, mapping an entity to a DTO with Mapperly, or refusing changes made from a stale copy (optimistic concurrency, row version).
---

# Adding a command or query

Every operation is a message plus its handler, in a folder of its own.

## Sizing the command

Decide the size before creating a folder — once `UpdateXCommand/` exists, the size is settled. A
command is one **business operation**, not a data change. Check three things:

1. **A domain expert would say it.** "Confirm the order", "change the shipping address". A name that
   reduces to `Update<Field>`, `Set<Field>` or `Update<Entity>` describes data, not intent.
2. **It maps to one entity method.** `ConfirmOrder` → `order.Confirm()`, ideally raising
   `OrderConfirmed`. One verb from the command, through the method, to the event.
3. **It changes one aggregate.** Needing a second one means splitting it, reacting to a domain or
   integration event, or a domain service.

Both failure modes follow the data instead of the intent:

- **Too small:** one command per field. The operation the user performed is split across several
  commands, and the rule tying the fields together has nowhere to live.
- **Too big:** one `Update<Entity>Command` carrying the whole DTO. The handler diffs old against new
  to guess what happened, and every rule has to run on every save.

Size follows intent, not field count. One field is fine when the name says why it changes
(`ChangeShippingAddress`). A single `Update<Thing>Details` backed by one `UpdateDetails(...)` method
is fine only where no business rule tells the fields apart — reference data, admin screens, a draft
filled in across wizard steps. Creation is named after the business event too: `PlaceOrder`,
`RegisterCustomer`, not `CreateOrder`.

## Layout

```
Application/
  Commands/PlaceOrder/
    PlaceOrderCommand.cs           public sealed record ... : ICommand<OrderDto>
    PlaceOrderCommandHandler.cs    public sealed class
    PlaceOrderCommandValidator.cs  public sealed class : AbstractValidator<PlaceOrderCommand> (only if needed, below)
  Queries/GetOrderById/
    ...
  Dtos/                            the shapes returned
  Mappers/                         <Entity>Mapper: entity → DTO (below)
```

A feature with many operations can group them by concept beneath these roots
(`Commands/Shipping/ChangeShippingAddress/`, `Dtos/Shipping/`); the conventions still hold below them.

The validator lives **in the message's own folder**, not a `Validators/` directory. Each feature's
`ConfigureXxxApplication` picks it up via `AddValidatorsFromAssembly`.

## The handler

Orchestrates and nothing more. It acts as the ApplicationService in a DDD architecture. A
**command** handler loads aggregates through their repository, calls entity methods or a domain
service, and saves through the feature's unit of work. A **query** handler reads through the
feature's `I<Feature>Queries` and returns what it gets. The loading is the handler's alone: a domain
service is handed the loaded entities, never ids. **No `try`/`catch`** — unhandled exceptions become
an `Error` result centrally, and a `BusinessException` becomes a `BusinessError` the user sees (below).

```csharp
public sealed class ConfirmOrderCommandHandler(IOrderRepository orders, IOrdersUnitOfWork unitOfWork)
    : ICommandHandler<ConfirmOrderCommand, Result>
{
    public async ValueTask<Result> Handle(ConfirmOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await orders.FindByIdAsync(command.OrderId, cancellationToken);
        if (order is null)
        {
            return new NotFoundError(nameof(Order), command.OrderId);
        }

        order.Confirm();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Ok();
    }
}
```

A missing aggregate is a `NotFoundError` (`SharedKernel.Application/Errors/`), returned, not thrown.

A handler that decides whether something is *valid*, rather than reacting to the domain's answer,
has taken work that belongs in the entity. It is `public` and returns `Result` (no value) or
`Result<T>` from `SharedKernel.Application/Results/`; an architecture test fails on anything else.
A `Result<T>` handler returns the value or an error directly (`return dto;`, `return new
NotFoundError(...);`); a `Result` handler returns `Result.Ok()` or an error.

## Branching on a result

A caller branches with a `switch` expression: a success arm (`Success` for `Result`, the value's
type for `Result<T>`) and a final `Error` arm. Without a discard, the compiler warns when either is
missing, and the warning-clean build fails. Match the error types you care about before the `Error`
arm; a result has no success flag or value accessor to read instead.

```csharp
var message = await mediator.Send(new GetOrderQuery(orderId), cancellationToken) switch
{
    OrderDto order => $"Order {order.Number}",
    NotFoundError => "No such order.",
    Error => "The order could not be loaded.",
};
```

Only a `switch` expression is checked: an `if`/`is` chain or a `switch` statement compiles with an
arm missing. A feature-specific failure derives from `Error` (`public sealed record
OrderLockedError(Guid OrderId) : Error("...")`) in the feature's Application layer.

## Mapping to a DTO

Every entity → DTO conversion is a Mapperly mapper: one `internal static partial class
<Entity>Mapper` per entity in `Mappers/`, whose extension methods the handler calls.

```csharp
// Application/Mappers/SomeEntityMapper.cs
[Mapper]
internal static partial class SomeEntityMapper
{
    public static partial SomeEntityDto ToDto(this SomeEntity entity);
}

// In a command handler that returns what it changed
return order.ToDto();
```

- **Mappers read entities; they never build them.** A command reaches its entity through a factory
  or entity method (`SomeEntity.Create(...)`, `order.Confirm()`), where the invariants live. A
  DTO → entity mapper failing to compile against a `private` or `internal` constructor is that rule
  holding — keep the constructor as it is.
- **Every DTO property needs a source.** `Mappers/MapperDefaults.cs` sets
  `RequiredMappingStrategy.Target` and `RMG012` is a build error, so a DTO property with nothing to
  map from fails the build. Entity members the DTO leaves out are fine.
- **Members that don't match by name:**
  - a rename: `[MapProperty(nameof(SomeEntity.Amount), nameof(SomeEntityDto.Total))]` on the method;
  - a type conversion (value object → primitive, enum → string): a `private static` method in the
    mapper, which Mapperly uses wherever its parameter and return types match;
  - name each DTO property for its reader and rename with `[MapProperty]`, rather than naming it to
    trigger Mapperly's flattening (`AmountValue`).
- **Mappers serve commands.** A query reads its DTO straight from `I<Feature>Queries`, projected in
  the database (below), and never loads an entity to map it.
- A published `Contracts.Api` DTO is mapped the same way, by another method on the same mapper.

## The repository: loading an aggregate for a command

One interface per aggregate root, in `Domain`, deriving `IRepository<TAggregate, TId>`; its
implementation is `internal sealed` in `Infrastructure/Data/`, deriving `FeatureRepository`, and
registered in `Configure<Feature>Infrastructure`. The base gives `FindByIdAsync`, `FindByIdsAsync`,
`Add`, `Remove` and `ExpectVersion`. Add a method only for a lookup a command needs beyond the id,
named for the domain question it answers:

```csharp
// Domain/IOrderRepository.cs
public interface IOrderRepository : IRepository<Order, Guid>
{
    Task<bool> IsOrderNumberTakenAsync(string orderNumber, CancellationToken cancellationToken);
}

// Infrastructure/Data/OrderRepository.cs
internal sealed class OrderRepository(OrdersContext dbContext)
    : FeatureRepository<OrdersContext, Order, Guid>(dbContext), IOrderRepository
{
    public Task<bool> IsOrderNumberTakenAsync(string orderNumber, CancellationToken cancellationToken) =>
        Aggregates.AnyAsync(order => order.Number == orderNumber, cancellationToken);

    // Every find loads these, so entity methods never see a child collection that was not loaded.
    protected override IQueryable<Order> IncludeChildren(IQueryable<Order> aggregates) =>
        aggregates.Include(order => order.Lines).Include(order => order.Payments).AsSplitQuery();
}
```

- **Load the whole aggregate**, every child its entity methods read. Never add a method that loads
  part of one: an unloaded collection looks empty, and an invariant checked over it passes wrongly.
- **Two or more collections need `AsSplitQuery()` or `AsSingleQuery()`**: without one the feature's
  context throws, because one query multiplying both collections' rows is rarely what you want.
  Split is the usual choice; single keeps one consistent snapshot without a transaction.
- **When loading whole is too slow, the aggregate is too big.** A collection that grows without
  bound (an order's history, a customer's orders) is a separate aggregate referencing this one by id.
  `AutoInclude()` in the entity configuration is fine for small, fixed children such as an address.
- **No database call inside a loop.** Several aggregates of one kind load with one `FindByIdsAsync`.
- **`Add` and `Remove` only stage.** The handler saves once, at the end, through the feature's
  `I<Feature>UnitOfWork.SaveChangesAsync`, which writes every change and its events atomically.

## The queries interface: reading for display

Reads go through the feature's one `I<Feature>Queries` in `Application/Queries/`, implemented
`internal sealed` in `Infrastructure/Queries/`. Each method returns a DTO, a list of them or a
primitive — never an entity — and is named for what it answers (`FindOrderSummaryAsync`,
`ListOpenOrdersAsync`). Query handlers and the module API use it; command handlers never do.

```csharp
public Task<List<OrderSummaryDto>> ListOpenOrdersAsync(CancellationToken cancellationToken) =>
    dbContext.Set<Order>().AsNoTracking()
        .Where(order => order.Status == OrderStatus.Open)
        .Select(order => new OrderSummaryDto(order.Id, order.Number, order.Lines.Sum(line => line.Total)))
        .ToListAsync(cancellationToken);
```

- **Project with `Select`, never `Include`**, so only the columns shown are read.
- **Raw SQL is fine here** for what LINQ cannot say (window functions, `jsonb` operators, full-text
  search): `dbContext.Database.SqlQuery<OrderRankDto>($"SELECT ... WHERE id = {id}")`. The
  interpolation becomes parameters; never build SQL by concatenating strings.
- Split the interface by topic (`IOrderReportsQueries`) only once it grows unwieldy.

## The validator

Validation is opt-in: a message with no validator passes straight through. The pipeline runs it
before the handler.

**Add one only when the message has a caller without a form** — a minimal API endpoint, an
integration-event consumer, a background job. For those, the validator is the boundary: without it
malformed input reaches the entity, throws, and is logged as an error and returned as an
`UnexpectedError` with no field name.

**A command sent only from a Blazor form gets none**: the form model checks the input on the server
and the entity enforces the same rules, so a validator would write them a third time (skill:
`adding-a-blazor-form`).

**Validators check the shape of incoming values, not business rules** — required, length, range,
format, "these two fields must both be set". That is the whole remit: a malformed DTO is rejected
before a handler touches an entity.

Anything depending on domain state (may this order still be changed? is this quantity legal?) is an
invariant and belongs in the entity or a domain service, where it holds for every caller. **Never
inject a repository into a validator.**

Failures come back as one `ValidationFailed` error
(`ModulithTemplate.SharedKernel.Application/Errors/ValidationFailed.cs`) whose `Fields` list every
broken rule's `PropertyName` and `Message`. A handler may return a `ValidationFailed` itself for a
check that needs a lookup but still reads as a field error.

## Refusing an operation: `BusinessException`

When a business rule says no to something the user was entitled to try — the name is taken, the
order is already shipped — throw a `BusinessException`. Throw it from the entity or domain service
that owns the rule; the handler throws one only for a check that needs a lookup.

```csharp
// Domain/OrdersErrorCodes.cs — one per feature, "Feature:Name", never renamed once shipped
public static class OrdersErrorCodes
{
    public const string NameAlreadyTaken = "Orders:NameAlreadyTaken";
}

// In the handler, before creating the entity: a repository method, as it answers a command's question
if (await repository.IsNameTakenAsync(command.Name, cancellationToken))
{
    throw new BusinessException(OrdersErrorCodes.NameAlreadyTaken, $"The name '{command.Name}' is already taken.")
        .WithParameter("Name", command.Name);
}
```

- **The code** is the key a translation is looked up by; the English message is what shows until
  one exists. Parameters fill the translation's placeholders (`{Name}`).
- **The pipeline** turns it into a `BusinessError` result (`Code`, `Parameters`,
  `Message`), logged as a warning with no stack trace. A component shows that message (skill:
  `adding-a-blazor-form`); every other error stays generic.
- **Not for malformed input.** A blank name or out-of-range amount is an `ArgumentException` guard in
  the entity: the form model stops it first, so reaching the guard means a bug.
- **A check-then-insert races.** Two requests can both pass the lookup above; a unique index is the
  real guarantee, and the check only turns the common case into a friendly message.
- Derive a subclass (`NameAlreadyTakenException : BusinessException`) only when a caller must `catch`
  that one case.

## Optional: refusing changes made from a stale copy

**Most entities need no version.** Without one, the last save wins, which is right for insert-only
data, rows only their owner edits, logs and reference data. Version an entity only when two users
or tabs may change the same row and silently losing one of the changes is wrong. When you do, this
is the way:

- **The entity implements `IVersioned`** with `public uint Version { get; }`. No column, no
  `[Timestamp]`, no configuration: `ApplySharedModel()` maps it to Postgres's `xmin`, which every row
  already has, so it needs no migration.
- **Changing or removing an existing item carries its `Version`** as the caller last saw it. The
  handler hands it to the repository, and the save refuses it if the row has moved on:

  ```csharp
  var order = await repository.FindByIdAsync(command.OrderId, cancellationToken);
  if (order is null)
  {
      return new NotFoundError(nameof(Order), command.OrderId);
  }

  repository.ExpectVersion(order, command.Version);
  order.ChangeShippingAddress(command.Address);
  await unitOfWork.SaveChangesAsync(cancellationToken);
  ```

  Call `ExpectVersion` any time before the save; removing works the same way, with
  `repository.Remove(order)` in place of the change.
- **Adding carries no version** — an insert overwrites nothing.
- **The DTO carries `Version`**, and a change returns the item with its new one, for the caller's
  next change to it.
- **No version check in the entity.** The database is the one check. A stale save becomes a failed
  `ConcurrencyError` result — not a `BusinessError`, because there is no rule to show,
  only a copy to reload. What the UI does about it (say so, reload, offer to reapply) is the app's
  decision; detect it with a `ConcurrencyError` arm in the caller's `switch`.

**The check is per row.** A child entity implementing `IVersioned` has its own version, and changing
it does not move the root's, so two people editing different children never conflict. If a rule
spans the whole aggregate, version the root instead and have every change write to the root's row.
If you cannot tell which the operation needs, ask the user before choosing.

## Calling it from Blazor

Send it with `IScopedMediator`, and return a DTO, never an entity (see `.claude/rules/blazor.md`). A message typed `IQuery<Result<SomeEntity>>` will not compile where a component consumes it: the
feature's `Domain` is referenced with `PrivateAssets="all"` and never reaches the `Web` layer.

## Tests

A command or query that enforces a domain rule gets its test on the **entity**, in
`<Name>.DomainTests` — not only through a handler test. Handler tests cover orchestration:
that the right entity method was called and the right `Result` came back.

A repository method or a queries method gets its test in `<Name>.InfrastructureTests`, against
the devcontainer's Postgres: that is the only place a wrong include or a raw SQL typo shows. Handler
tests substitute the repository, the unit of work or the queries interface with NSubstitute.

Mappers get no tests of their own: the handler test asserting the returned DTO covers them, and a
DTO property with no source already fails the build.
