# AI-SDLC practice repo

A deliberately boring to-do app, used to practise an **AI-assisted software development lifecycle**
end to end with Claude Code: intent → spec → plan → build → review → close, with the learning
written up as it goes.

The app is only the vehicle. The real content lives in [`docs/`](docs/):

- [`docs/SDLC-PRACTICE-PLAN.md`](docs/SDLC-PRACTICE-PLAN.md): the plan, with the passes and what each one teaches
- `docs/journal/`: notes and lessons from each pass
- `docs/guide/`: a walkthrough you can follow yourself (written at the end)

> Heads-up: v0 contains **deliberate bugs**, reported as GitHub issues. Finding and fixing them is
> part of the exercise. The answer key is in `docs/.answers/`. Don't peek.

## Run it

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/TodoApp
```

Open the URL it prints. Tasks are stored in a local SQLite file (`src/TodoApp/todos.db`).

## Test it

```bash
dotnet test
```

## Layout

| Path | What |
|---|---|
| `src/TodoApp` | Blazor Web App (server interactivity), EF Core + SQLite |
| `tests/TodoApp.Tests` | xUnit tests for `TodoService` against an in-memory SQLite database |
| `docs/` | The plan, journal, work items and guide |

## Start over

The `v0` tag marks the starting point. To redo the passes from scratch:

```bash
git switch -c my-run v0
```
