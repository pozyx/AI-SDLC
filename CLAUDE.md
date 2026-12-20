# CLAUDE.md

Practice repo for an AI-assisted SDLC. The to-do app is deliberately simple; the process is the point.
`docs/SDLC-PRACTICE-PLAN.md` is the source of truth for passes, gates and artefacts.

The process itself is the `sdlc` Claude Code plugin. Its source is in `plugins/sdlc/` (the `ai-sdlc` marketplace is
`.claude-plugin/marketplace.json`; the plugin's README says how to install it and work on it), its always-on
instructions arrive with the session context, and this repo's half of it is the profile `.claude/sdlc.json`.

@docs/claude/tutor-mode.md

- `docs/.answers/` is the course's sealed answer key: never open, quote, link to or hint at it before Pass 6.
- Course notes: `docs/journal/`. The current pass's raw notes are the newest `docs/journal/pass-*-notes.md`.
  Each pass ends with `pass-N.md`: the facts, the user's answers marked as theirs, and the lessons fed back.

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

- `src/TodoApp/Components/Pages/*.razor`: the UI.
- `src/TodoApp/Services/`: `ITodoService` and `TodoService`, with all business rules.
- `src/TodoApp/Data/`: `TodoDbContext`. `src/TodoApp/Migrations/`: generated EF Core migrations.
- `src/TodoApp/Models/`: entities. `src/TodoApp/Program.cs`: DI and startup.
- `tests/TodoApp.Tests/`: xUnit service tests and bUnit page tests.
- `docs/work/<issue#>-<slug>/`: each work item's intent, spec, plan, verify and review.
- `plugins/sdlc/`: the process plugin's source: skills, agents, hooks, rules, templates.
