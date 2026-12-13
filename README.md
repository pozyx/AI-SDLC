# AI-SDLC practice repo

A deliberately boring to-do app, used to practise an **AI-assisted software development lifecycle**
end to end with Claude Code: intent → spec → plan → build → review → close, with the learning
written up as it goes.

The app is only the vehicle. The real content lives in [`docs/`](docs/):

- [`docs/SDLC-PRACTICE-PLAN.md`](docs/SDLC-PRACTICE-PLAN.md): the plan, with the passes and what each one teaches
- `docs/work/`: one folder per issue, with its intent, spec, plan, verify and review
- `docs/journal/`: notes and lessons from each pass
- `docs/guide/`: a walkthrough you can follow yourself (written at the end)

> Heads-up: v0 contains **deliberate bugs**, reported as GitHub issues. Finding and fixing them is
> part of the exercise. The answer key is in `docs/.answers/`. Don't peek.

## The app

- [User guide](docs/user-guide.md): how to use it.
- [Features](docs/features.md): what it does now, rule by rule, with the issues that shaped it.

Both are kept up to date by the process itself: a change that alters behaviour updates them on its own branch.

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
| `tests/TodoApp.Tests` | xUnit tests: the service and tag filter, plus bUnit tests that render the page, all against an in-memory SQLite database |
| `docs/` | The plan, product docs, journal, work items and guide |
| `plugins/sdlc/` | The process: the `sdlc` Claude Code plugin, with skills for each stage, agents, hooks (e.g. the review gate), rules and templates |
| `.claude-plugin/` | The `ai-sdlc` marketplace, which lists the plugin |
| `.claude/` | This repo's half of the process: the profile `sdlc.json` (commands, folders, sealed paths), settings (permissions, the plugin) and the data rule |
| `.github/workflows/` | CI (build and test, the plugin's hook tests), the Claude review of each PR, and `@claude` in issues and PRs |

## The process as a plugin

The process is the `sdlc` plugin for Claude Code, in [`plugins/sdlc/`](plugins/sdlc/). Its
[README](plugins/sdlc/README.md) says what it does and how to set up any project for it. This repo is also its
marketplace, `ai-sdlc`. To use it in another project, in Claude Code:

```
/plugin install sdlc --marketplace pozyx/AI-SDLC
```

then `/sdlc:setup` in that project. In this repo, which holds the plugin's source, add the marketplace from your working
copy once per machine, so the plugin loads straight from it:

```bash
claude plugin marketplace add ./ --scope local
```

then `/plugin install sdlc@ai-sdlc` in Claude Code (the project's settings already enable it).

## Start over

The `v0` tag marks the starting point. To redo the passes from scratch:

```bash
git switch -c my-run v0
```
