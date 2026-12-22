# Verify: No vulnerable package in the test project (#44)

Status: approved by Martin on 2026-12-22 (in chat)
Spec: [spec.md](spec.md), plan: [plan.md](plan.md). Verified on commit `7479912`, 2026-12-21;
re-verified on `a40ad0a`, 2026-12-22 (see [Re-verification](#re-verification)).

## Build and tests
`dotnet build` and `dotnet test` on `7479912`: 0 warnings, 0 errors; 180 passed, 0 failed, 0 skipped.

## Acceptance criteria
No automated test covers the fix itself (a choice in the plan): AC1 to AC5 were checked with commands. "Control" is the
same command on `dd618a6`, the commit on `main` that the branch starts from, in a separate worktree.

| AC | Covered by | Result |
|---|---|---|
| AC1 | `dotnet restore --force`, then `dotnet build --no-incremental` | Pass: both succeed, no NU1901 to NU1904, 0 warnings. **Control fails:** NU1903 in the restore and in the build, 2 build warnings |
| AC2 | `dotnet list package --vulnerable --include-transitive` | Pass: "no vulnerable packages" for `TodoApp` and `TodoApp.Tests`; `Microsoft.Extensions.Validation` resolves to 10.0.16. **Control fails:** 10.0.13, High, in `TodoApp.Tests` |
| AC3 | `git diff main...HEAD` outside `docs/`, read and searched for the settings AC3 names | Pass: the only change is the package reference and its comment. The repo has no props, targets or NuGet configuration files |
| AC4 | `dotnet test`; `git diff --stat main...HEAD` | Pass: 180 passed, 0 failed, 0 skipped, the same count as the control. No test code changed, only `TodoApp.Tests.csproj` |
| AC5 | `dotnet list src/TodoApp package --include-transitive`, compared with the control; `git diff main...HEAD -- src/`; steps 1 to 4 | Pass: identical lists, no difference under `src/` |
| AC6 | The log of CI's `build-and-test` job | Pass on `9d833da` and `5d1116c`: no NU1901 to NU1904 in the log, 0 build warnings. **Pending** for the commits after that until they are pushed; the review stage confirms it |
| — (restore that does nothing) | `--force` in AC1's command | Pass: both projects were restored again |
| — (new advisory before the merge) | AC1 and AC2, run today | Pass: no other advisory today. CI's log on the PR (AC6) shows it again |

## Re-verification
On 2026-12-22 the comment above the package reference in `TodoApp.Tests.csproj` was rewritten, twice: `9717393` because
`sais15` asked for it on the PR, and `a40ad0a` after two suggestions from the code review. Nothing else changed outside
`docs/`. Redone on `a40ad0a`:
- **AC1:** Pass: no NU1901 to NU1904, 0 warnings, 0 errors.
- **AC2:** Pass: no vulnerable packages in either project.
- **AC3:** Pass: the diff adds no setting that silences the warning or the audit.
- **AC4:** Pass: 180 passed, 0 failed, 0 skipped; no test code changed.
- **AC5:** Pass: the app's package list is the same as on `main`, no difference under `src/`.
- **The comment's own instructions:** followed in a scratch copy: without the line, `dotnet restore` shows NU1903, and
  `dotnet nuget why` shows 10.0.13 under bUnit. So today the line has to stay, as the comment says.

The browser steps were not repeated: nothing under `src/` changed.

## Browser smoke test
Driven by Claude in a real browser (Chrome DevTools). App: commit `7479912`, started from the profile's `app` settings
on port 5301, with throwaway data (never the user's own). Setup: an empty database.
**Control:** none for these steps. They only show that the app still works; the bug is in the build output, and its
control is in the table above.

| # | Step | Expected (AC) | Result |
|---|---|---|---|
| 1 | Open the page | The empty list loads (AC5) | Pass: "Nothing to do. Add a task above.", "0 remaining" |
| 2 | Type "Buy milk" in the title box, press Enter | The task is added (AC5) | Pass: the row appears, the box is empty, "1 remaining" |
| 3 | Tick the task, reload the page | It stays done (AC5) | Pass: ticked after the reload, "0 remaining" |
| 4 | Look at the page at 390px wide | Everything fits (AC5) | Pass: nothing cut off, no sideways scrolling seen |

## Findings
None.

## Notes
- The title was typed key by key, not filled in.
- The browser console shows a 404 for `/favicon.ico`. The app has no such file on `main` either, so it isn't from this
  change.
- The verify skill's "not built yet" check looks for commits under the code paths (`src/`). This fix is only in
  `tests/`, so it was checked by reading the commit instead. Logged in `docs/process-log.md`.

Screenshot: [smoke-test.png](smoke-test.png) (step 3: the ticked task after the reload)
