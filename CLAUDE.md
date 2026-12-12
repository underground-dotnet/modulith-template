# CLAUDE.md

## What this repository is

A `dotnet new` template package (`Modulith` on nuget.org), not an application. Almost all real work
happens in `working/content/modulith/`, the solution source that `dotnet new modulith` copies and
renames into a user's project. A second template, `modulith-feature` (`working/content/feature/`),
scaffolds one feature into an already-generated solution; both pack into the one package.

Everything under `working/content/` ships, including its `CLAUDE.md`, `CONTEXT.md` and `.claude/`.
Those files are written for the generated project's owner, not for maintaining this repo. The repo
root has its own `.devcontainer`, `.claude`, `.github` and `.editorconfig`; when changing any of
those, be clear which layer you mean.

## Commands

```bash
# Build the template content warning-clean, as CI does
dotnet build working/content/modulith/ModulithTemplate.slnx -warnaserror -v minimal

# Test it. Run from the content dir: its global.json opts into Microsoft.Testing.Platform.
cd working/content/modulith && dotnet test

# Scaffold a solution, then a feature into it (run the feature line from the solution's root)
dotnet new install working/content/modulith
dotnet new modulith -n MyApp -o /tmp/MyApp
dotnet new install working/content/feature
dotnet new modulith-feature --appName MyApp -n Payments
dotnet new uninstall working/content/modulith && dotnet new uninstall working/content/feature

# Pack (output: working/bin/Release/Modulith.<version>.nupkg), then install the .nupkg to test both templates
dotnet pack working/ModularMonolith.Template.csproj
```

## Template gotchas

- `sourceName` is `ModulithTemplate`, replaced in file contents and paths at scaffold time. A new
  identifier that should be renamed per project needs that prefix, or the template's name leaks.
  After a structural change, scaffold into a temp dir and confirm nothing named `ModulithTemplate` survives.
- In `modulith-feature`, `FeatureName` is the `sourceName` and `ModulithApp` is replaced by the
  required `appName`. Adding a layer project means editing `primaryOutputs` and the post-action's
  `primaryOutputIndexes` together; a mismatch scaffolds a project the `.slnx` never references, and
  only a real scaffold shows it. Verify by scaffolding a solution and a feature, building
  `-warnaserror`, and confirming no `FeatureName` or `ModulithApp` survives.
- `test/ModulithTemplate.TemplateTests/` does not ship: a `modifiers.exclude` in `template.json`
  removes it, gated on the generated constant `includeTemplateTests`, and a `<!--#if -->` comment drops
  its `.slnx` entry. Maintainer-only test code goes there; anywhere else it ships.
- Shipped docs may only cite shipped files. `docs/adr/` and the root `CONTEXT.md` don't ship, so
  inline the reason instead of pointing at an ADR. Nothing enforces this: grep `working/content/` for
  `ADR`, `docs/` and `.scratch` after touching shipped prose.
- `NoDefaultExcludes=true` in the package project is what packs the shipped `.claude/` directory.

## Agent guidance that ships

Follow the current Claude Code guidance: only write down what an agent can't learn by reading the
code, in plain wording without emphasis.

- The generated `CLAUDE.md` loads every turn, so it holds commands, decisions the code doesn't state,
  and tripwires an agent would hit without realising. Keep it well under 200 lines.
- Guidance for one part of the code goes in `working/content/modulith/.claude/rules/` with a `paths:`
  filter (`feature-code.md`, `blazor.md`), so it loads only there.
- Multi-step walkthroughs go in `working/content/modulith/.claude/skills/`. When you move something
  out, leave the one-line constraint behind and point at the skill.
- A rule with no exceptions belongs in an architecture test, not in prose.

## Writing code

Recommendations, not hard rules; when an exception looks justified and you are unsure, ask the user.
The generated `CLAUDE.md` carries the same list.

- Names say what the code does: `FindProjectByName` over `Lookup`. Framework-dictated names and the
  `To*`/`With*` conventions are exceptions.
- A LINQ chain reshapes data once; a second reshape reads better as named locals, a method or a `foreach`.
- Tests follow Arrange / Act / Assert, each step headed by a comment (`// Act & Assert` when one call
  is both; leave out an empty step).
- Comments are short: a `<summary>` is a line or two, and a comment records only what the code can't say.

## Releasing

The package version comes from the release's git tag (`v1.2.3` or `1.2.3`, pre-release suffixes
allowed). Don't edit `<PackageVersion>` in the package project; it is only the `0.0.0-dev` fallback.
Publishing a GitHub Release is all it takes: `.github/workflows/publish.yml` packs and pushes to
nuget.org.

## Agent skills

- Issues and specs are markdown files under `.scratch/`: see `docs/agents/issue-tracker.md`.
- Triage roles go on each ticket's `Status:` line: see `docs/agents/triage-labels.md`.
- `CONTEXT.md` and `docs/adr/` at the repo root describe the generated architecture but don't ship:
  see `docs/agents/domain.md`.
