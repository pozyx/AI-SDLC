---
name: setup
description: Sets a project up for the sdlc process - the project profile (.claude/sdlc.json), the process permissions and plan folder in .claude/settings.json, .gitignore lines, a CLAUDE.md skeleton, the process docs, the phase in the user's status line, and on GitHub a CI workflow, the Claude review workflow and a ruleset for the default branch. With "check" it only reports what is missing or has drifted. Started by the user, once per project and again after a plugin update.
argument-hint: "[check]"
disable-model-invocation: true
allowed-tools: Bash(gh auth status), Bash(gh repo view *), Bash(gh secret list), Bash(gh secret list *), Bash(claude plugin list *), Bash(claude plugin marketplace list)
---

# Set a project up for the sdlc process

Arguments: $ARGUMENTS

The plugin brings the process: skills, agents, hooks and the always-on instructions. Each project brings its half: the
**project profile** `.claude/sdlc.json` (commands, folders, sealed paths, how to start the app, GitHub check names;
every key is explained in `${CLAUDE_PLUGIN_ROOT}/README.md`), permissions, a few files, and the GitHub side. This skill
sets that half up. It only adds what is missing, so running it again is safe; that is also how a project picks up what
a newer plugin version needs.

- `check` in the arguments: **check mode**, step 10 only. Read, report, change nothing.
- Otherwise **setup mode**. Ask before each write, one question per message ("Questions" in the sdlc instructions),
  and show what will be written: the whole file, or the diff for a file that exists. Merge into existing files; never
  overwrite, reorder or drop what is there (one exception: going back to solo removes the profile's two team keys).
  Once the remaining questions are routine, offer **accept the rest as proposed**.
- **Explain before asking.** The user may not know the process's terms. Each question first says in plain words what
  the setting is and what it does in this project ("What the settings mean", below), then the proposal and why, then
  the question. A file shown for approval gets a line per key or rule group under it, not just the JSON.
- Never open, list or name what is inside a sealed path. Never handle a secret: a token goes from the user to GitHub.
- `<default>` is the repo's default branch (the session context names it).

## What the settings mean

Say it this way, in the user's terms, before asking about one:
- **Project profile** (`.claude/sdlc.json`): the facts the plugin needs about this project; the hooks, skills and
  agents read it. Committed, so the team shares it.
- **Build and test commands:** the checks Claude runs. After every turn that changed code, the Stop hook runs the
  tests and won't let the turn end on red, so they should be quick.
- **Formatter:** runs on each file right after Claude edits it, so the code keeps the project's style.
- **Code and test folders** (`paths.code`, `paths.tests`): which changes count as code, so the tests run and a review
  is needed for them. **Generated** files: reviews and searches skip them. **Review-free** paths (default `docs/`):
  changes there need no new code review before a PR.
- **Failure lines:** a pattern that picks out the lines saying what broke, so a red run shows those instead of the
  last 40 lines of output.
- **Sealed paths:** files or folders Claude must never see. Every tool that would read, search or list them is
  blocked, and Claude is told never to name them. For real customer data, secrets kept in files, an answer key.
- **Protected paths:** files Claude may change, but only after asking you each time. For generated or vendored code,
  infrastructure.
- **The app** (`app`): how `/sdlc:verify` starts a second copy of the app on its own port, with its data in a scratch
  folder, to try a change in a real browser without touching your own copy or data.
- **Plan folder** (`plansDirectory`): where plan mode keeps its drafts, so they stay in the repo.
- **Permissions:** *allow* runs without asking (read-only git and gh, the project's own commands), *ask* always
  asks (push, merge, GitHub API), *deny* is never allowed (force push, `rm -rf`, reading secrets).
- **The plugin for the team** (`enabledPlugins`): turns the plugin on for everyone who opens the project.
- **Status line:** the line under the prompt in a terminal; the plugin can add the work item's phase to it.
- **CI, review workflow, ruleset:** GitHub builds and tests every PR, Claude reviews it, and the default branch only
  takes PRs that passed both.
- **Required approvals** (`github.requiredApprovals`): how many people other than a PR's author must approve it on
  GitHub before it can merge. **0** (solo): you approve each merge in chat, and Claude records it in the work item's
  `review.md`. **1 or more** (team): a teammate's Approve on GitHub is the merge gate, and the ruleset also requires
  the last push to be approved by someone other than its pusher, so nothing slips in after a review. GitHub never
  counts the author's own approval and only counts people with write access, so with 1 or more, a repo where you're
  alone can't merge anything.
- **Reviewers** (`github.reviewers`, team only): who `/sdlc:review-work` asks to review every PR, leaving out its
  author. A small team lists everyone's GitHub login (the first approvals settle it); a few default reviewers work too,
  since anyone with write access may still approve; in an organization, a team slug (`org/team`) lets GitHub's team
  auto-assignment pick members (round robin or load balance, set on the team's page on GitHub). Empty: review-work asks
  each time. Any PR can still get other reviewers on request.

## 1. Look (read only)

- **Repo:** its root, uncommitted changes, `<default>`. **GitHub:** `gh auth status`, then
  `gh repo view --json nameWithOwner,defaultBranchRef,viewerPermission,visibility`. Without GitHub or `gh`, step 9 is
  skipped; say so.
- **What exists:** `.claude/sdlc.json`, `.claude/settings.json`, `.gitignore`, `CLAUDE.md` and its sections, the three
  process docs (step 7), the status line (step 8), `.github/workflows/`, `.github/rulesets/`; on GitHub the rulesets
  (`gh api repos/<owner>/<repo>/rulesets`) and the secret names (`gh secret list`).
- **Commands:** what the project already uses wins: its CI workflows, README, CLAUDE.md, `package.json` scripts,
  Makefile targets. Fallbacks by stack:
  - .NET (`*.slnx`, `*.sln`, `*.csproj`): `dotnet build`, `dotnet test`; format `\.cs$` →
    `dotnet format whitespace --folder --include {file}`.
  - Node (`package.json`): its `build` and `test` scripts, with the package manager its lockfile names; format, if
    Prettier is set up, `\.(jsx?|tsx?|css|json|md)$` → `npx prettier --write {file}`.
  - Python (`pyproject.toml`, `requirements*.txt`): `pytest`, through `uv run` or `poetry run` if the project uses
    them; format, if Ruff or Black is set up, `\.py$` → `ruff format {file}` or `black -q {file}`.
  - Go (`go.mod`): `go build ./...`, `go test ./...`; format `\.go$` → `gofmt -w {file}`.
  - Rust (`Cargo.toml`): `cargo build`, `cargo test`. JVM (`pom.xml`, `build.gradle*`): `mvn -q compile` and
    `mvn -q test`, or `./gradlew assemble` and `./gradlew test`. Anything else: ask.

  Check each command exists (`command -v`), and run the build and the tests once: they must pass, and their time
  matters, because the Stop hook runs the tests at the end of every turn that changed code. A formatter must be fast
  and take one file.
- **Folders:** code (`src/`, `lib/`, `app/`, …) and tests (`tests/`, `test/`, `__tests__/`, or `**/*_test.go` next to
  the code). Add to the code paths the build files that change what the tests run against: solution or project files,
  the toolchain pin, the lockfile. Generated files that reviews and searches skip: migration snapshots, generated
  clients.
- **Failure lines** (optional; without them the Stop hook shows the last 40 lines of a red run): a regex for the lines
  that say what broke. Starting points: .NET `error [A-Z]+\d+|^\s*Failed |Assert\.|Expected|Actual`; pytest
  `^(FAILED|ERROR) |^E `; Go `^--- FAIL|^FAIL|panic:`; Jest or Vitest `✕|×|FAIL |Expected|Received`.
- **The app:** does it have a UI or an API for `/sdlc:verify` to smoke-test? Then find how to start a second instance
  on a port of its own (`{port}`) with its data in a scratch folder (`{dataDir}`), through a flag or an environment
  variable, so a check never touches the user's own instance or data.

Then show one message: a table of what exists and what this run would add or change, and how many questions follow.

## 2. Branch

The setup's files are a change like any other. On `<default>` with a clean tree: `git switch -c sdlc-setup`.
Otherwise say which branch you're on and ask whether the changes go there.

## 3. The profile `.claude/sdlc.json`

Propose the whole file from step 1. Leave out a key you couldn't settle rather than guess. Ask only what the code
can't tell, one question per message:
- `sealedPaths`: is there anything Claude must never open, list or name (an answer key, a folder of customer data)?
  Default: none. The hooks then deny every tool on it, every session is told, and step 4 adds deny rules.
- `protectedPaths`: anything whose edits should ask first (generated or vendored code, infrastructure)? Default: none.
- `app`, if step 1 didn't settle it.
- `github.requiredApprovals` (with GitHub only): how many approvals besides the author's? Default: the profile's
  current value (0, solo, when it has none); going back to solo is the user's answer 0. If the repo has other people
  with write access (`gh api repos/<owner>/<repo>/collaborators --jq '.[].login'`, an ask-listed read), say who; with
  1 or more and nobody else, warn that nothing could merge. Team mode wants the ruleset (step 9): without one GitHub
  enforces no approvals, and only review-work's own count holds the merge. Write the key only when it's 1 or more.
- `github.reviewers`, only when it's 1 or more: who is requested on every PR (the options in "What the settings
  mean"). Default: the profile's current list; without one, the other collaborators, if there are at most four;
  otherwise ask.
- Back to solo (0): remove both keys, the one removal setup makes in an existing profile; show it in the diff. The
  live ruleset still requires approvals until 9.4 loosens it, before the PR is opened.

Write pretty-printed JSON, two-space indent, backslashes in regexes doubled. The guard asks again before this write,
because the profile controls the guards. From the next prompt on, the session context says if the hooks can't read it.

## 4. `.claude/settings.json` (committed, shared with the team)

Merge into it:
- `"plansDirectory": "docs/work/.plans"`: plan mode's drafts stay inside the repo, and `/sdlc:plan-work` copies the
  approved plan into the work item.
- `permissions.allow`: read-only git and gh: `Bash(git status *)`, `Bash(git diff *)`, `Bash(git log *)`,
  `Bash(git branch --show-current)`, `Bash(git branch --list *)`, `Bash(git branch -a)`,
  `Bash(git branch -a --no-merged *)` (the branch search in `work-items.md`; not `Bash(git branch *)` or
  `Bash(git branch -a *)`, which would also allow `-D`; git refuses `-D` together with `--no-merged`, exit 129, so
  this one only lists), `Bash(gh issue view *)`, `Bash(gh issue list *)`,
  `Bash(gh pr view *)`, `Bash(gh pr list *)`, `Bash(gh pr checks *)`. The plugin's scripts: `Bash(sdlc-pr-status *)`,
  `Bash(sdlc-retro-gather)`, `Bash(sdlc-retro-gather *)`. Each profile command as `Bash(<command>)` and
  `Bash(<command> *)`; a format command up to its first `{`, e.g. `Bash(dotnet format *)`.
- `permissions.ask`: `Bash(git push *)`, `Bash(gh pr merge *)`, `Bash(gh repo *)`, `Bash(gh api *)`.
- `permissions.deny`: `Bash(git push --force *)`, `Bash(git push -f *)`, `Bash(git reset --hard *)`, `Bash(rm -rf *)`,
  `Read(./**/.env)`, `Read(./<path>/**)` for each sealed path, and files with real data the user names (e.g.
  `Read(./**/*.db)`). The hooks enforce more than these; the rules make the intent visible in `/permissions`.
- The plugin for the team: `"enabledPlugins": {"sdlc@<marketplace>": true}`, the marketplace from
  `claude plugin list --json`. If `claude plugin marketplace list` shows that marketplace's source on GitHub or another
  git host, add it under `extraKnownMarketplaces` too, so teammates are offered it when they trust the folder. A
  marketplace in a local folder is never committed, since its path is the user's own: each person adds it once with
  `claude plugin marketplace add <path> --scope local`.

## 5. `.gitignore`

Add what is missing, under a `# sdlc plugin` comment: `docs/work/.plans/` (plan drafts), `.claude/worktrees/` (Claude
Code's worktrees, not ignored on their own), `.claude/settings.local.json` (personal settings).

## 6. `CLAUDE.md`

The plugin's instructions bring the process. CLAUDE.md holds the project's own facts. If it's missing, offer a draft
from the code with two sections:
- `## Commands`: build, test, one test, run the app.
- `## Architecture`: the layers, where the business rules live, then a repo map with one line per main folder.
  `sdlc:codebase-explorer` reads this map instead of the whole tree.

If it exists, offer only a missing section. Lines that repeat the plugin's instructions (one question per message,
which subagent to use) cost always-on context twice: point them out, and remove them only if the user agrees.

## 7. Process docs

Copy the missing ones from `${CLAUDE_PLUGIN_ROOT}/templates/docs/`: `docs/process-log.md`, `docs/features.md`,
`docs/user-guide.md`. For an app that already does things, offer to draft `docs/features.md` from the code instead of
the bare template (one section per area: the rules, limits and messages a user meets; `Status: draft`), and the user
guide from the UI. The user reviews the drafts like any other. `docs/work/` and `docs/retros/` appear with the first
work item and the first retro.

## 8. Status line (personal, optional)

The plugin can show the work item's phase, e.g. `[build] #37 due-date-filter`, in the status line under the prompt
(a terminal shows it; the desktop app shows the phase in the session title instead, with no setup). A plugin can't set
a status line, and a status line doesn't get the plugin's `bin/` on its PATH, so the setting points at a stub the
plugin keeps up to date at a fixed path: `${CLAUDE_PLUGIN_DATA}/sdlc-statusline`. If that file doesn't exist yet, the
session started before the plugin was installed or updated: say so, and offer this step again in a new session.
If the path's folder ends in `-inline`, the plugin was loaded with `--plugin-dir` for this session only: a normal
session keeps a stub in a different folder, so this one would go stale. Say so, and offer this step in a session that
loads the installed plugin instead.

This is the user's own setting, never the team's: it goes to `.claude/settings.local.json` (this project only, not
committed). Look for an existing `statusLine` in `~/.claude/settings.json`, `.claude/settings.json` and
`.claude/settings.local.json` (the last one set wins), then:
- **None:** ask whether to add the phase. If yes, offer to write
  `"statusLine": {"type": "command", "command": "'${CLAUDE_PLUGIN_DATA}/sdlc-statusline'"}`, or show it for the user to
  add.
- **One exists:** show it, and ask first whether to touch it at all. A setting in `.claude/settings.local.json` would
  *replace* it in this project, not add to it, so the only way that keeps it is a merge:
  - **Chain** (works with any command): the stub prints the phase on a line of its own, then runs their command with
    the same input below it:
    `"command": "'${CLAUDE_PLUGIN_DATA}/sdlc-statusline' --then '<their command>'"`, single quotes inside their
    command written as `'\''`, and their other keys (`padding`, `refreshInterval`) kept. Show the result and offer to
    write it, or show it for the user to add.
  - **A tool with segments of its own**, where you recognise it (e.g. ccstatusline: a `custom-command` widget, in
    `~/.config/ccstatusline/settings.json`, with `commandPath` set to the stub): offer it as the alternative, as steps
    for the user in that tool's own editor, since its config isn't this project's. Say what isn't certain (whether
    the tool passes Claude's status-line input on to the widget's command; without it the phase is empty).
- After a write, the status line picks it up at its next refresh. If the phase doesn't appear on a work-item branch,
  run the stub by hand with `echo '{"cwd": "'$PWD'"}' | '<stub>'` to see what it prints.

## 9. GitHub (skipped without GitHub or `gh`)

1. **CI.** If no workflow runs the build and tests on pull requests, offer
   `${CLAUDE_PLUGIN_ROOT}/templates/github/ci.yml` filled in: the job name `github.ciCheck` (default `build-and-test`,
   also written to the profile), `<default>`, the build and test commands, and the stack's toolchain setup steps, each
   action at its latest major version (`gh api repos/<owner>/<action>/releases/latest`). If a CI exists, put its test
   job's check name in the profile instead.
2. **Claude review.** `${CLAUDE_PLUGIN_ROOT}/templates/github/claude-code-review.yml` →
   `.github/workflows/claude-code-review.yml`; if a different one exists, show the diff and ask. It reviews every PR
   with the `code-review` plugin and fails when no review was posted. Its check is `claude-review`
   (`github.reviewCheck`, also written to the profile). It needs the Claude GitHub app and the secret
   `CLAUDE_CODE_OAUTH_TOKEN`. If `gh secret list` doesn't show the secret, the user runs `/install-github-app` in the
   `claude` CLI (it also offers the `@claude` workflow), or `claude setup-token` and then
   `gh secret set CLAUDE_CODE_OAUTH_TOKEN` in their own terminal.
3. **Commit and PR.** Commit the setup's files on the branch (ask first). Offer the PR: `sdlc:code-reviewer` reviews the
   branch first (the review gate holds `gh pr create` until a review covers it), then push and `gh pr create`. Pushing
   workflow files needs the `workflow` scope on the `gh` token. Wait for the checks with `sdlc-pr-status <n>`. The merge
   is the user's call. When a ruleset already covers `<default>`, fill and compare its file (9.4, which also finds a
   missing id) before this commit: a changed file goes in this PR, and 9.4 says whether the live update comes before the
   merge (loosening) or after it (tightening).
4. **Ruleset**, once the CI and review checks have run on `<default>`: in a new project, after the setup PR is merged;
   on a re-run where they have already run, at once. If the checks haven't run yet, say so and stop: running
   `/sdlc:setup` again later picks it up. The ruleset protects `<default>`: no deletion or force push, changes only
   through PRs with review threads resolved, both checks required, and in team mode the profile's number of approvals,
   the last push approved by someone else. It needs admin rights (`viewerPermission`), and GitHub's free plan has no
   rulesets for private repos: then say so and skip. Fill `${CLAUDE_PLUGIN_ROOT}/templates/github/ruleset.json`
   (`{{ciCheck}}`, `{{reviewCheck}}`; leave out a check that doesn't run), `{{requiredApprovals}}` (the profile's
   `github.requiredApprovals`, 0 when missing) and `{{lastPushApproval}}` (`true` when that is 1 or more, else `false`),
   and keep it as `.github/rulesets/<default>.json`. If a ruleset already covers `<default>`, compare and offer to
   update it instead of adding a second; a changed `github.requiredApprovals` is such an update. If the profile has no
   `github.rulesetId` for it, find it as check mode does (list the rulesets) and record it: in the setup PR for an
   existing ruleset, in its own PR for a new one. Ask before each `gh api` write, and before a `PUT` show what it
   changes against the live ruleset (fetched with `gh api repos/<owner>/<repo>/rulesets/<id>`): a setting only the live
   ruleset has would be lost. The order keeps the PR that records a change from waiting for an approval the change
   itself adds or removes (at 0 approvals, a solo author merges every step alone):
   - **New ruleset:** `gh api -X POST repos/<owner>/<repo>/rulesets --input <file>`, the body a copy in the session's
     scratchpad with 0 approvals and last-push approval off even when the profile asks for more, and the required checks
     as in the file; the committed file keeps the profile's numbers. Put the id GitHub returns in the profile
     (`github.rulesetId`), and commit it with `.github/rulesets/<default>.json` (the profile's real numbers) on a new
     branch; its PR merges solo. From now on `<default>` only takes PRs. With 1 or more approvals, `PUT` the file once
     that PR is merged: if it isn't merged yet, say so and stop; running `/sdlc:setup` again later picks it up. Until
     then check mode shows the expected drift (below). If that PR is abandoned, the live ruleset has no recorded id: a
     later run finds it by listing, as check mode does.
   - **Tightening** (more approvals than live, last-push approval turned on, a required check added): the file and the
     profile go in the setup PR (9.3) first; once it's merged,
     `gh api -X PUT repos/<owner>/<repo>/rulesets/<id> --input <file>`. A check whose workflow is new is in the file
     from the start, but its `PUT` waits until the check has run on `<default>`. If the PR isn't merged yet, say so and
     stop (the PR's state: `gh pr list --state all --head <setup branch>`, or `gh pr view <n> --json state` when its
     number is known); running `/sdlc:setup` again later picks it up.
   - **Loosening** (fewer approvals, last-push approval off, a required check removed): after filling the file and
     before the commit, so before the setup PR is opened, `PUT` the live ruleset with only the loosened fields changed
     (fetch it with `gh api repos/<owner>/<repo>/rulesets/<id>` and send back only `name`, `target`, `enforcement`,
     `bypass_actors`, `conditions` and `rules`; GitHub's own read-only fields stay out), so no other live difference is
     overwritten; then the file and the profile go in that PR, which then needs only the looser rule's approvals (none
     at 0). If the PR is abandoned, `PUT` the file as it is on `<default>` (shown against the live ruleset like any
     `PUT`), not the working copy: read from GitHub as check mode does (`.github/rulesets/<default>.json`, so a stale
     checkout can't restore an older rule), its output written to a file in the session's scratchpad with the Write tool
     (no shell redirect) for `--input`. With no file on `<default>`, fill the template from `<default>`'s profile
     instead, as at the start of 9.4 (0 approvals when it has none). The profile edit is dropped with the abandoned
     branch. An abandoned tightening PR needs no undo: nothing went live.
   - **Both** (one requirement added, another removed): `PUT` the loosened part first, as for a loosening, before the PR
     is opened; then the PR; then the whole file once it's merged, or later as for a tightening. If the PR is abandoned,
     undo it as for a loosening.
   - A different `name` alone is cosmetic (check mode doesn't count it as drift): no update for it.

   Between the live update and the merge, in whichever order the case above gives, check mode shows the ruleset as
   drift; say so, and name the step still to do.

Finish with a short list: what was written, what was skipped and why, and what the user still has to do (the secret,
`/install-github-app`, adding a local marketplace on each machine, the status line in a new session, the merge).

## 10. Check mode

Read only: no writes, and no questions until the report is done (the `gh api` reads may still ask for permission:
`gh api` is on the ask list). Report a table with one row per item: **ok**, **missing**, **drift** (differs from what
setup would write) or **off** (a guard that doesn't run, and why), and what to do about it.
- **Tools:** `python3`, `git`, `gh` and `gh auth status`; each profile command on the PATH.
- **Profile:** valid JSON, only known keys (a misspelt key is ignored without a word), a test command (without one the
  Stop hook is off), the `paths` exist (sealed paths: not checked, since naming one is denied; say so), `app` set
  when the app has a UI or API (without it `/sdlc:verify` can't smoke-test), the GitHub names and id set (a new
  ruleset's id is missing on `<default>` until its PR is merged: say so, not missing).
- **Status line:** whether the setting in force runs the stub (directly or with `--then`), and whether the stub exists.
  Not set up is **off**, not missing: it's optional.
- **Settings:** `plansDirectory`; the allow, ask and deny rules from step 4, including one per sealed path and per
  profile command; `enabledPlugins`.
- **Files:** the `.gitignore` lines; CLAUDE.md's two sections, and lines in it that repeat the plugin's instructions;
  the process docs.
- **GitHub:** the CI runs the profile's commands under the profile's check name; the review workflow against the
  template (diff, leaving out the template's leading `#` comment block, which only describes the template); the secret
  by name; the live ruleset (`gh api repos/<owner>/<repo>/rulesets/<id>`; without an id on `<default>` yet, list
  `gh api repos/<owner>/<repo>/rulesets` and take the one that targets `<default>`; several: list them and ask)
  against `.github/rulesets/` and against the template. Compare a ruleset by what it enforces, not field by field: the
  rule types, and in each rule only the fields the file sets (GitHub adds defaults of its own, such as
  `required_reviewers` or `do_not_enforce_on_create`); a different `name` is cosmetic, not drift. Both checks
  required, and each seen recently where it runs: the CI check on `<default>`'s latest commit, the review check (it
  runs only on pull requests) on the latest PR into `<default>`.
  The ruleset's `required_approving_review_count` and `require_last_push_approval` match the profile's
  `github.requiredApprovals` (0 and `false` when it's missing). A live ruleset looser than `<default>`'s file, or
  `<default>`'s profile when there is no file (both read from GitHub, e.g.
  `gh api -H "Accept: application/vnd.github.raw" "repos/<owner>/<repo>/contents/<file>?ref=<default>"`, `<file>` being
  `.github/rulesets/<default>.json` or `.claude/sdlc.json`, so a stale checkout can't mislead), on any field, even when
  it's stricter on another, is one of 9.4's in-between states, which check mode can't always tell apart: a loosening
  whose PR is still to open or merge, a loosening whose PR was abandoned, or a tightening whose `PUT` is still to do.
  Report it as drift naming the readings and what each needs (merge the PR; 9.4's undo; or run `/sdlc:setup` for the
  `PUT`); an open PR that changes `.github/rulesets/` (`gh pr list --search`) points to the first. Never report it as a
  mistake to undo. A live ruleset only stricter than the file is plain drift, to fix with `/sdlc:setup`.
- **The plugin:** its version (`${CLAUDE_PLUGIN_ROOT}/.claude-plugin/plugin.json`) and where it loads from.

End with the number of items to fix, and that `/sdlc:setup` proposes exactly those.
