# Intent: No vulnerable package in the test project (#44)

Status: approved by Martin on 2026-12-21 (in chat)
Issue: [#44](https://github.com/pozyx/AI-SDLC/issues/44)

## Problem
Every build and test run warns (NU1903) that the test project uses `Microsoft.Extensions.Validation` 10.0.13, which
has a known high severity vulnerability, a denial of service
([GHSA-rqwp-67g9-2w53](https://github.com/advisories/GHSA-rqwp-67g9-2w53), fixed in 10.0.16). We don't reference the
package ourselves; the page-testing library bUnit brings it in. A warning that is always there also trains us to
ignore warnings, so a new one that matters would be missed.

The app itself doesn't use this package version: the vulnerability check reports nothing for it.

## Who it's for
The developers of the to-do app, and whoever reads the build output here and in CI. Users of the app see no change.

## Success criteria
- A fresh restore, build and test run shows no NU1903 warning, on a developer's machine and in CI.
- The vulnerability check (`dotnet list package --vulnerable --include-transitive`) reports no vulnerable packages for
  any project in the solution.
- The warning is gone because the vulnerable version is no longer used, not because the warning is silenced.
- All existing tests still run and pass; none is removed or weakened.
- The app behaves as it does now, and its own packages stay the same.

## Out of scope
- Updating other packages that have no advisory.
- Failing the build or CI when a vulnerable package turns up, or automatic dependency updates (such as Dependabot).
- The .NET SDK and runtime versions. The same advisory covers the ASP.NET Core runtime before 10.0.16, but that is
  fixed by updating .NET on the machine, not by this change. The development machine already has 10.0.16.
