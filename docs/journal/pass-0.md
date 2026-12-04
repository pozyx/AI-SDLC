# Pass 0: setup and baseline

**Dates:** 2026-12-03 → 2026-12-04 · **Raw notes:** [pass-0-notes.md](pass-0-notes.md)

## What was done

| Area | Result |
|---|---|
| Tooling | .NET 10 SDK (Ubuntu 26.04 feed, 10.0.115), pinned in `global.json`; `dotnet-ef` as a local tool |
| App (v0) | Blazor Web App (Server), EF Core 10 + SQLite with migrations, `ITodoService` layer, 8 xUnit tests on in-memory SQLite |
| Planted bugs | B1 and B2 built into v0 (B3 comes with F1); answer key sealed in `docs/.answers/` |
| Issues | Bugs [#1](https://github.com/pozyx/AI-SDLC/issues/1), [#2](https://github.com/pozyx/AI-SDLC/issues/2) (symptoms only); features [#3](https://github.com/pozyx/AI-SDLC/issues/3)–[#7](https://github.com/pozyx/AI-SDLC/issues/7) as user stories |
| Memory | `/init` → trimmed to a 22-line `CLAUDE.md` + `@import` (tutor mode) + `tests/CLAUDE.md` + two path-scoped rules |
| Settings | `.claude/settings.json`: auto memory off; allow (build/test/read-only git+gh), ask (push, merge, `gh api`), deny (answer key, `.env`, `*.db`, force push, `rm -rf`) |
| CI | [#8](https://github.com/pozyx/AI-SDLC/pull/8) `build-and-test` on every PR and push to `main` |
| Claude in GitHub | `/install-github-app` → [#9](https://github.com/pozyx/AI-SDLC/pull/9): `@claude` + PR review workflows, Pro OAuth token as a secret; tuned (checkout v7, skip drafts, cancel stale runs) |
| Branch protection | Option A ruleset: PR required, 0 approvals, `build-and-test` + `claude-review` required ([#10](https://github.com/pozyx/AI-SDLC/pull/10)), conversations resolved, no force push or deletion, no bypass |

**Claude Code features used:** `/init`, `/memory`, `/context`, `/usage`, `/install-github-app`, memory files
(project, subdirectory, `@import`, `.claude/rules/` with `paths:`), permission rules and modes, the
`claude-code-guide` subagent (to verify against the docs), and the desktop app vs the CLI.

**Usage:** this session cost $10.35 equivalent (Opus 97%, cache hit 98%; 18.7M cache-read tokens vs 81K output).
Weekly limit 4% → 8% (includes other use). Each Claude review in GitHub costs about $0.06 (Sonnet), counted separately.

## Martin's answers

> **What clicked?** I understood how my Claude subscription could be used on GitHub server, I did not
> know that. Also I was not familiar with GitHub workflows. It was good to see how all fits together.

> **What's unclear?** I am interested to learn whether the github issues will completely replace
> intent.md, spec.md, etc... which were mentioned in SDLC course

> **Do differently?** I think it was fine, it was mostly SDLC scaffolding anyway. So let's see how next stages are.

> **Tell a colleague:** I learned how to set up GitHub repo and integrate it with GitHub actions/workflow
> including Claude integration (PR reviews).

Martin also found B1's symptom himself, by trying the app, while all 8 tests passed.

## Where the docs differed from the plan or from expectations

- EF Core 11 is the latest, but it targets .NET 11 only, so EF stays on 10.0.x.
- `CLAUDE.local.md` is still supported; `~/.claude/rules/` exists; the `#` memory shortcut isn't in the docs any more.
- Memory files don't override each other; they're all added together. On-demand files show up under Messages, not "Memory files".
- In the desktop app, `/memory` only shows auto memory.
- Project `allow` rules wait for workspace trust; `deny`/`ask` apply immediately. `auto`/`bypass` in project settings are ignored.
- The managed Code Review product is Team/Enterprise only, so we used the action and the `code-review` plugin.
- The review workflow skips itself (with a **green** check) when the PR changes the workflow file.

## Lessons fed back

1. **Auto memory off** in project settings: every instruction stays tracked and reviewable (Martin's call). The "auto memory as an inbox" experiment is added to Pass 4 in the plan.
2. **The answer key is sealed by a deny rule**, not only by a request in CLAUDE.md. Hooks in Pass 2 will close the gap that remains through Bash.
3. **New rule `.claude/rules/github.md`**, loaded when touching `.github/**`: a green `claude-review` on a PR that changes workflows means the review was skipped; keep the ruleset copy in sync; check action versions.
4. **For Pass 1:** make the review always post a summary, because silence is ambiguous. Revisit "issues vs intent/spec files" in the Pass 1 journal. Pass 3: switch on "require branch up to date" and compare.
