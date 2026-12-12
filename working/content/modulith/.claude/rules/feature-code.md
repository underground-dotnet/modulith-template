---
paths:
  - "src/Features/**"
---

# Feature code

## Where business logic goes

Push behaviour down until it has no lower place to go.

| The rule concerns… | Put it in… |
| --- | --- |
| One entity's own state and invariants | the entity: constructor and mutator methods |
| A concept defined only by its values (`Money`, `Address`) | a value object, a `record` in `Domain/ValueObjects/` |
| Consistency between entities inside one aggregate | the aggregate root's methods |
| A rule spanning several aggregates | a `*DomainService` in `Domain/Services/`, given the entities its handler loaded |
| Finding, adding and removing an aggregate for a command | its `I*Repository` in `Domain`, implemented in `Infrastructure/Data/` |
| A read for display: a list, a count, a projection, raw SQL | the feature's `I<Feature>Queries` in `Application/Queries/`, implemented in `Infrastructure/Queries/` |
| Sequencing: load, call the domain, persist, map | the handler in `Application` |
| The shape of input typed into a Blazor form | a `*FormModel` (DataAnnotations) beside its form in `Web` |
| The shape of a message from a caller with no form: an endpoint, a consumer, a job | a `*CommandValidator` (FluentValidation) beside its command |

A rule sits in the wrong place when a handler decides whether something is valid rather than reacting
to the domain's answer, or when the same rule is written on both the create and the update path.

These folders are roots, not flat buckets: once one fills up, group by concept beneath it
(`Domain/ValueObjects/Shipping/`).

## Domain

- Invariants are enforced in the constructor and in every mutator, so no call path produces an
  invalid entity.
- A rule the user can break and should be told about throws `BusinessException` with a
  `"Feature:Name"` code, not `ArgumentException`.

## Application

- A repository only stages; nothing is written until the command handler calls its feature's
  `I<Feature>UnitOfWork.SaveChangesAsync`.
- An aggregate is loaded whole: a repository whose aggregate has children overrides
  `IncludeChildren`. If that is too slow, split the aggregate rather than loading part of it.
- `Web` reaches `Application` only by sending a message, never by calling a handler.
- Validators check shape, never business rules, and never inject a repository. A command sent only
  from a Blazor form gets no validator.

New commands and queries: skill `adding-a-command-or-query`.
