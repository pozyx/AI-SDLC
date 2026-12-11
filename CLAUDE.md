# CLAUDE.md

Practice repo for an AI-assisted SDLC. The to-do app is deliberately simple; the process is the point.
`docs/SDLC-PRACTICE-PLAN.md` is the source of truth for passes, gates and artefacts.

@docs/claude/tutor-mode.md

- Subagents: small repo, so a lookup in one or two known files is done directly. Delegate to the project agents
  (`.claude/agents/`) when the step matches, without being asked:
  - `test-writer`: tests from `spec.md` once a work item's plan is approved, before production code.
  - `code-reviewer`: before opening a PR (a hook holds `gh pr create` until a review covers everything outside `docs/`),
    or when asked to review; a fresh instance each time.
  - `codebase-explorer`: "where is / which files / how does it flow" questions spanning several files.
  Other subagents only when their output would be big and not needed verbatim later (docs lookups); say why.
  The user can override per session.
- Process ideas: when something in the process gets in the way, or an idea to improve it comes up during any work,
  add one dated line to `docs/process-log.md` and carry on. `/retro` handles them later. Fix it now only if it blocks
  the work or is unsafe.
- `docs/.answers/` is a sealed answer key. Never open, quote, link to or hint at it before Pass 6. A command that
  names it is denied, even to exclude it: to search `docs/`, name the folders to search instead.

## Commands

```bash
dotnet build && dotnet test                                     # always run both before claiming done
dotnet test --filter "FullyQualifiedName~<TestClass>.<Method>"  # single test
dotnet watch --project src/TodoApp                              # http://localhost:5262, hot reload / auto-restart
dotnet run --project src/TodoApp                                # one-off start; doesn't pick up later changes
```

## Architecture

Single Blazor Web App (`src/TodoApp`, global Server interactivity): UI (`Components/Pages`) →
`ITodoService` (`Services/`, holds all business rules) → `TodoDbContext` (`Data/`, EF Core + SQLite).
Keep logic out of `.razor` files so it stays testable.
