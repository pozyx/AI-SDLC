# Review: Changing a task that was deleted in another tab breaks the page (#31)

PR: [#36](https://github.com/pozyx/AI-SDLC/pull/36)
Approved for merge by Martin on 2026-12-10 (in chat)

## Findings
Martin agreed to the decisions on findings 1–5 in chat on 2026-12-10, before the PR was opened.

| # | Source | Finding | Decision | Why / commit |
|---|---|---|---|---|
| 1 | `code-reviewer` agent | Narrow timing gap: a tick on another task while the page re-reads the list can briefly show that row's old state (the database is right; a reload fixes it) | Waived | Very unlikely, nothing is lost, and the add-tag reload had the same pattern before; not made worse |
| 2 | `code-reviewer` agent | Half-typed tag text of *other* tasks deleted elsewhere stays in memory until the tab closes | Waived | Invisible and harmless: keyed by task id, and ids aren't reused |
| 3 | `code-reviewer` agent | The AC16 test checked only the message, not that the row stays (spec Behaviour) | Fixed | One assert added, seen failing once when broken; verify AC16 row redone and re-approved; `fe49627` |
| 4 | `code-reviewer` agent | "Nothing saved" is asserted only for AC3 | Waived | A task that's gone can't be saved to; AC3 checks it once |
| 5 | `code-reviewer` agent | Title with `Č` and quotes checked only on the message helper, not the page | Waived | Seen on the page in verify step 2 |
| — | CI `build-and-test` | Pass on `8c183d4` (28 s) | — | |
| — | `claude-review` | Pass on `8c183d4` (1 min 23 s), PR comment: "No issues found. Checked for bugs and CLAUDE.md compliance." | — | No workflow file changed, and the comment is there, so it really ran |

## Notes
- **First run of the whole skill chain** (/intent, /spec, /plan-work, /verify), on a bug. It worked without hand-holding;
  the gates caught one scope question early (live sync, split off at the intent).
- **A bug found by reading code was confirmed before fixing it.** The red tests showed the exception, the browser showed the
  real effect (the connection ends), and the verify control showed it for all four actions. Without the control, "the page keeps
  working" would rest on bUnit, which doesn't run a real circuit.
- **Open question for the retro (Martin):** which stages run again after a late fix. Here a test changed after the review, and
  no rule says whether the review re-runs. Not re-run: test-only, and suggested by the reviewer. See `docs/journal/pass-4-notes.md`.
- Live sync between tabs was split off at the intent; its issue isn't created yet.
