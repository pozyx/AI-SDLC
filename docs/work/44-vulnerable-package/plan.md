# Plan: No vulnerable package in the test project (#44)

Status: approved by Martin on 2026-12-21 (in chat)
Spec: [spec.md](spec.md). Made in plan mode.

## Context
`tests/TodoApp.Tests/TodoApp.Tests.csproj` references `bunit` 2.15.2. That brings in
`Microsoft.AspNetCore.Components.Web` 10.0.13 → `Microsoft.AspNetCore.Components.Forms` 10.0.13 →
`Microsoft.Extensions.Validation` 10.0.13, the version with the advisory. 2.15.2 is the newest bUnit on nuget.org, so
there is no bUnit update that fixes it. `Microsoft.Extensions.Validation` 10.0.16, the first fixed version, is
published. The outcome we want: the test project uses 10.0.16, and the app project is untouched.

## Design choices
- **A direct reference to `Microsoft.Extensions.Validation` 10.0.16 in the test project.** NuGet uses a direct
  reference over the lower version that bUnit brings in. It is one line, in the only project that has the problem.
  Turned down:
  - *Updating bUnit:* no newer version exists.
  - *A direct reference to `Microsoft.AspNetCore.Components.Web` 10.0.16:* also fixes it, but moves more packages
    that have no advisory, which the intent rules out.
  - *Central package management with transitive pinning:* moves the versions of both projects into a new file, too
    much for one package, and it touches the app project.
- **Exactly 10.0.16, no floating version** (`10.0.*`), like every other reference in the repo, so builds stay
  repeatable.
- **A comment above the reference** says why it's there and when it can go: nothing in the tests uses the package, so
  without the comment it looks like a mistake.
- **No new automated test.** The bug is in the build output, not in code. The red check before the fix is the
  vulnerability check itself, and `verify.md` records it before and after.

## Steps
1. **Red check.** On the unchanged project, run the commands of AC1 and AC2 and keep the output for `verify.md`: 2
   warnings, and `Microsoft.Extensions.Validation` 10.0.13 listed. Also save the app's package list (AC5) as the
   baseline.
2. **The fix.** In `tests/TodoApp.Tests/TodoApp.Tests.csproj`, add a `PackageReference` to
   `Microsoft.Extensions.Validation` 10.0.16 to the existing package `ItemGroup`, in alphabetical order (between
   `coverlet.collector` and `Microsoft.NET.Test.Sdk`), with the comment: not used directly, lifts the version bUnit
   brings in above GHSA-rqwp-67g9-2w53, remove it once bUnit brings in 10.0.16 or later (#44).
3. **Green check.** Run the commands of AC1, AC2, AC4 and AC5 again, then commit.

## Files touched
- `tests/TodoApp.Tests/TodoApp.Tests.csproj`: one package reference and its comment.
- `docs/work/44-vulnerable-package/`: `plan.md`, later `verify.md` and `review.md`.
- `docs/features.md` and `docs/user-guide.md`: no change, because the app's behaviour doesn't change.

## Test plan
| AC | Test (where) |
|---|---|
| AC1 | Command: `dotnet restore --force`, then `dotnet build --no-incremental`; no NU1901 to NU1904, 0 warnings |
| AC2 | Command: `dotnet list package --vulnerable --include-transitive`; none for both projects |
| AC3 | Reading `git diff main...HEAD`; none of the settings that AC3 names |
| AC4 | The existing suite: `dotnet test`, 180 passed, 0 failed, 0 skipped; `git diff --stat main...HEAD -- tests/` shows only the project file |
| AC5 | Command: `dotnet list src/TodoApp package --include-transitive` before and after, compared; `git diff main...HEAD -- src/` is empty |
| AC6 | The log of CI's `build-and-test` job on the PR; pending in `verify.md`, confirmed in the review stage |
| — (restore that does nothing) | Covered by `--force` in AC1's command |
| — (new advisory before the merge) | AC1 and AC2 run again at verify, and AC6 on the PR; if another package shows up, ask before widening the change |

## Risks
- **Mixed versions in the test project.** The reference also lifts the packages it depends on, such as
  `Microsoft.Extensions.Options`, to 10.0.16, while the rest of bUnit's packages stay at 10.0.13. These are patch
  versions of the same release, so a break is unlikely; the bUnit page tests would show it.
- **The reference outlives its reason.** If bUnit later needs a higher version, NuGet reports a package downgrade
  (NU1605, an error by default), and the comment says that the line can go.

## Verification
- The commands in the test plan, on this machine.
- The app starts and the page loads in a browser, on throwaway data. Nothing under `src/` changes, so a short check
  that a task can be added is enough.
