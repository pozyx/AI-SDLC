# Spec: No vulnerable package in the test project (#44)

Status: approved by Martin on 2026-12-21 (in chat)
Intent: [intent.md](intent.md)

## Behaviour
Building and testing the solution no longer shows the NU1903 warning about `Microsoft.Extensions.Validation`. The test
project uses a version of that package without the advisory (10.0.16 or later). Nothing else changes for a developer:
the same commands, the same tests, the same results. Nothing changes for a user of the app.

Measured on 2026-12-21, before the change:

| | Today |
|---|---|
| `dotnet build` | 2 warnings, both this NU1903 (one from the solution's restore, one from the test project) |
| Vulnerability check | `TodoApp`: none. `TodoApp.Tests`: `Microsoft.Extensions.Validation` 10.0.13, High |
| `dotnet test` | 180 passed, 0 failed, 0 skipped |
| CI, job `build-and-test` | the same NU1903 warning, in the restore and build steps |

## Edge cases
- **Restore that does nothing:** the check is done on a forced restore, so an up-to-date restore can't give a
  misleading result.
- **Silenced warning:** a warning that is switched off looks the same in the build output as one that is fixed. That is
  why AC2 looks at the resolved packages and AC3 at the settings.
- **A new advisory published before the merge:** AC1 and AC2 are about all packages, so a new advisory for another
  package fails them. Then we decide together: fix it here or raise a separate issue.

## Acceptance criteria
1. **AC1:** Given a checkout of the branch, when `dotnet restore --force` and then `dotnet build --no-incremental` are
   run on the solution, then both succeed and neither prints a NuGet vulnerability warning (NU1901 to NU1904), and the
   build reports 0 warnings.
2. **AC2:** Given the restored solution, when `dotnet list package --vulnerable --include-transitive` is run, then it
   reports no vulnerable packages for `TodoApp` and for `TodoApp.Tests`.
3. **AC3:** Given the branch's changes, when they are compared with `main`, then nothing switches the warning or the
   audit off or down: no `NoWarn` or `WarningsNotAsErrors` for NU1901 to NU1904, no `NuGetAuditSuppress`, and no change
   to `NuGetAudit`, `NuGetAuditMode` or `NuGetAuditLevel`, in project files, props files, NuGet configuration, CI or
   command lines.
4. **AC4:** Given the branch, when `dotnet test` is run, then all 180 tests that exist today run and pass, with 0
   failed and 0 skipped, and no existing test file is changed.
5. **AC5:** Given `main` and the branch on the same machine, when
   `dotnet list src/TodoApp package --include-transitive` is run on each, then the two package lists are identical, and
   nothing under `src/` differs between them.
6. **AC6:** Given the pull request, when the CI job `build-and-test` runs, then it passes and its log has no NuGet
   vulnerability warning (NU1901 to NU1904). This can only be checked once the PR is open, so `verify.md` lists it as
   pending and the review stage confirms it.
