---
name: verify
description: Verifies a built work item and writes its verify.md - runs the build and all tests, maps every acceptance criterion to the tests or browser steps that cover it, smoke-tests the app in a real browser on a throwaway database - then asks the user to approve it. Use when the user wants to verify, smoke-test or check a work item against its spec after it's built, write or redo its verify.md, or continue a work item whose code is done but has no approved verify.md yet. Not for just running the tests, for items that aren't built yet, for reviewing code, or for opening the PR.
argument-hint: <issue number>
allowed-tools: Bash(gh issue view *)
---

# Verify a work item

Issue: $ARGUMENTS

Verify shows that what was built does what the spec says: every acceptance criterion (AC) is covered by a passing test,
a browser step, or both, and the app works in a real browser. Its approval means "checked, the PR can be opened".

1. **Find the work item.** If no issue number is given above or in the conversation, ask for it. Find the
   item's branch ("Branch" in `.claude/rules/work-items.md`), then look for `docs/work/<n>-*/`. Verify never creates
   a branch: if there's none, nothing has been built.
   - No `plan.md`, or one that isn't approved: say so and stop.
   - No commits with production code on the branch since the plan was approved (`git log`): say that it isn't built yet, and stop.
   - Uncommitted changes in the item's files or code: ask whether to commit them first. Verify checks a commit, not a working tree.
   - `verify.md` already approved: if the code hasn't changed since its commit, say so and stop, unless the user asked to
     redo it. If it has, say which rows the changes touch; redo those, set `Status: draft`, and ask for a new approval.
   - `verify.md` is still a draft: continue from it, keep the rows that still hold for the current commit.
2. **Build and test:** `dotnet build && dotnet test`. If anything fails, report it and stop: fixing code is the build stage, not verify.
3. **Map the ACs.** Read the spec, the plan's test plan and the tests. For every AC, and every edge case no AC covers, find the
   tests that check it, by name, in the test project, not just in the plan. Mark what only the browser can show. An AC
   with no test and no browser step is a finding; don't fill the gap with a weaker check and call it covered.
4. **Smoke-test in the browser**, following "Verify" in `.claude/rules/work-items.md` (second instance, own port, throwaway DB,
   fresh snapshot after each re-render, typing into boxes that react to keys).
   - Steps: what a user would do, one for every AC the user can see, those that only the browser can check first, plus the
     obvious edge cases and one look at a narrow window (390px). Read the result from the page, not from what you expected.
   - A step that checks a fix no test can show needs a **control**: the same step on a copy without the fix, which must fail.
     A Pass that couldn't have failed proves nothing.
   - Browser tools not available: say so and ask what to do. Never write Pass for a step that didn't run.
   - Save a screenshot of the main result as `smoke-test.png` next to `verify.md`. Stop the app instances when done.
5. **Handle what failed.** Don't fix it quietly. List it, say what you suggest (fix, or waive with a reason), and ask.
   A fix goes back to the build stage (a test first, if a test could catch it), then redo the rows it touches on the new commit.
6. **Write `verify.md`** next to the plan, from [template.md](template.md). Keep `Status: draft`, fill in every section and
   remove the template's `<...>` hints. Every row says what was actually seen.
7. **Ask for approval**, with a link to the file: "verify.md is ready, please review it. Approve?" Say plainly if anything
   is waived or not covered. Offer **Approve** and **Change something**, then stop. What counts as approval, and how to
   record it, is in `.claude/rules/work-items.md`.

After approval, say that the review before the PR is next (`code-reviewer`). Don't start it in the same turn.
