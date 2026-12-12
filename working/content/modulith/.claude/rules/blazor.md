---
paths:
  - "**/*.razor"
  - "**/*.razor.cs"
---

# Blazor components

- Load the `dotnet-blazor` skills before writing a component: `plan-ui-change` for a page with
  several regions, `author-component` for any component, `collect-user-input` beside this project's
  `adding-a-blazor-form` for a form.
- Inject `IScopedMediator`, never `IMediator`: scoped services live for the whole circuit, so
  `IMediator` would share one non-thread-safe `DbContext` across the user's session.
- Render mode is global with prerendering off, so `OnInitializedAsync` runs once. A page that needs
  `HttpContext`, or must render without a circuit, gets `[ExcludeFromInteractiveRouting]`, as `Error`
  and `NotFound` do.
- A query a component consumes returns a DTO, never an entity: the feature's `Domain` doesn't reach `Web`.
