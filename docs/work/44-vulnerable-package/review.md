# Review: No vulnerable package in the test project (#44)

PR: [#50](https://github.com/pozyx/AI-SDLC/pull/50)
Merge approval: on GitHub, 1 required, requested from sais15 on 2026-12-22 (first requested on 2026-12-21, answered
with finding 1)

## Findings
Martin decided on findings 1 to 4 in chat on 2026-12-22. All four are about the comment above the package reference in
`TodoApp.Tests.csproj`; no review found a problem with the fix itself.

| # | Source | Finding | Decision | Why / commit |
|---|---|---|---|---|
| 1 | sais15 (changes requested on `5d1116c`) | The comment should have the full advisory link and say how to check which version bUnit brings in, so that whoever updates bUnit knows when the line can go | Fixed | `9717393`, completed by `a40ad0a`; `verify.md` redone and approved again |
| 2 | `sdlc:code-reviewer` agent, on `248cb7b` | The new comment said how to test whether the line can go, but not how to see bUnit's version | Fixed | `a40ad0a`: it names `dotnet nuget why`, tried in a scratch copy |
| 3 | `sdlc:code-reviewer` agent, on `248cb7b` | "No NU1903 warning" covers only high severity | Fixed | `a40ad0a`: "no NU190x warning" |
| 4 | `sdlc:code-reviewer` agent, on `a7c54f9` | The comment doesn't cover a future bUnit that no longer brings in the package at all | Waived | Unlikely and harmless: at worst an unneeded line stays |
| — | `sdlc:code-reviewer` agent, on `9d833da` | No findings | — | First review, before the PR |
| — | CI `build-and-test` | Pass on `9d833da` (32 s), `5d1116c` (35 s) and `a7c54f9` (29 s) | — | **AC6 passes** on all three: the log has no NU1901 to NU1904, 0 build warnings, 180 tests passed |
| — | CI `hook-tests` | Pass on `9d833da` (19 s), `5d1116c` (24 s) and `a7c54f9` (21 s) | — | |
| — | `claude-review` | Pass on `9d833da` (45 s), PR comment: "No issues found. Checked for bugs and CLAUDE.md compliance." | — | It really ran: the comment is there. The later passes, on `5d1116c` and `a7c54f9`, left no comment, so they don't count as reviews of the new commits |

The commit with this version of the file comes after `a7c54f9` and changes only `docs/`.

## Notes
- **AC6 was pending in `verify.md`**, because it needs CI's log on the PR. With the row above, every AC passes.
- **The package reference is temporary.** Its comment says how to check whether it can go after a bUnit update. Nothing
  reminds us to do that.
- **The advisory reaches further than the issue said:** it also covers the ASP.NET Core runtime before 10.0.16. That was
  found while writing the intent, and is fixed by updating .NET on the machine, not by this change.
- **While the direct reference is there, `dotnet nuget why` shows its version under bUnit too.** So the comment's check
  only works with the line removed, which is why it starts with that.
- Process ideas from this item, in `docs/process-log.md`: `/sdlc:verify`'s "not built yet" check ignores work that is
  only in `tests/`, and what a comment-only change after the review costs.
