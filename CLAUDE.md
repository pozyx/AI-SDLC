# CLAUDE.md

Practice repo for an AI-assisted SDLC. The to-do app is deliberately simple; the process is the point.
`docs/SDLC-PRACTICE-PLAN.md` is the source of truth for passes, gates and artefacts.

@docs/claude/tutor-mode.md

- Subagents: small repo, so explore and plan directly. Use one when its output would be big and not needed
  verbatim later (docs lookups, broad searches); say why. Martin can override per session.
- `docs/.answers/` is a sealed answer key. Never open, quote, link to or hint at it before Pass 6.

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
