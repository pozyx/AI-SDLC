---
name: review-work
description: Reviews a verified work item and takes it through the PR - runs a fresh code-reviewer, triages its findings with the user, opens the PR linked to the issue, waits for the automated checks, writes review.md, then asks for the merge approval and merges. Use when the user wants to review a work item, open or finish its PR, or continue a work item whose verify.md is approved but has no merged PR yet. Not for reviewing code outside a work item (use the sdlc:code-reviewer agent directly), for questions about a review or PR, for items that aren't verified yet, or for fixing review findings (that's the build stage).
argument-hint: <issue number>
allowed-tools: Bash(sdlc-pr-status *)
---

# Review a work item and take it through the PR

Issue: $ARGUMENTS

The review gate: someone other than the author looks at the change before it reaches the default branch, and the user
approves the merge. Here the reviewers are the `sdlc:code-reviewer` agent (before the PR) and the PR's automated review,
if the project has one (its check is the profile's `github.reviewCheck`, default `claude-review`); the user plays the
approver. A hook enforces part of it: `gh pr create` is denied until a `sdlc:code-reviewer` review covers everything
outside the review-free paths (profile `paths.reviewFree`, default `docs/`).

`<default>` is the repo's default branch (the session context names it); the code and test paths are the profile's
`paths.code` and `paths.tests`. Without a profile, ask the user for them and for the build and test commands.

1. **Find the work item.** If no issue number is given above or in the conversation, ask for it. Find the item's branch
   ("Branch" in `${CLAUDE_PLUGIN_ROOT}/rules/work-items.md`), then look for `docs/work/<n>-*/`. Review never creates a branch.
   - No `verify.md`, or one that isn't approved: say so and stop. Verify comes first.
   - `verify.md` approved for an older commit: compare (`git diff --stat <sha> HEAD -- <code and test paths>`). Code or
     tests changed since: say which rows that touches and stop; `/sdlc:verify <n>` redoes them first.
   - Uncommitted changes in the item's files or code: ask whether to commit them first. A review covers commits.
   - PR already open: go on from step 5. Merged: say so and stop.
2. **Run a fresh `sdlc:code-reviewer`** on the branch: issue number, folder, what the change is for. Fresh each time,
   never resumed. When it reports, check every finding against the code yourself and read what it says it did *not*
   check. If it skipped changed files (other than generated ones and images), send it back to finish before going on.
3. **Triage with the user.** Show the findings in a table: what, a concrete failure, your suggestion (fix, waive with a reason,
   reject as wrong, or a new issue). Then ask for the decisions one finding at a time ("Questions" in the sdlc
   instructions); don't fix anything first.
   - A fix is build-stage work: a test first if one could catch it, then the code, committed. It changes what was verified and
     reviewed, so the work goes back:
     - code or tests changed: redo the `verify.md` rows it touches and get them approved again;
     - anything outside the review-free paths changed: run a fresh `sdlc:code-reviewer` on the new changes (the hook
       holds the PR until then);
     - only the review-free paths changed: nothing to redo.
   - A new issue for something out of scope: draft it and create it (`gh issue create`, a fitting label), then link it.
4. **Open the PR** when the triage is done. Push the branch, then `gh pr create` against `<default>` with "Closes #<n>"
   and a body like earlier work-item PRs (`gh pr view <recent n>`): what changes, how it was checked (link `verify.md` on
   the branch), what the reviewer should know (evidence only the browser has, waived findings). If the hook denies it,
   do what its reason says; never work around it. Then, if the app offers it, bind the PR to the session (`get_status`,
   `bind_pr`).
5. **Wait for the checks** with one background `sdlc-pr-status <n>` ("PRs" in the sdlc instructions; skip it when
   Auto-fix is on). Red: report the failure with its log and stop; a fix goes back to step 3. Green: read the comments
   and reviews it shows. A review check that skipped itself because the PR changes a workflow file is not a review
   (the action only runs workflows identical to the default branch's): say so in `review.md`.
6. **Write `review.md`** next to `verify.md`, from [template.md](template.md): every finding from step 2, the PR's reviews and
   comments, the checks with their commit and time, and notes (lessons from this item; a process idea also gets a line in
   `docs/process-log.md`). Commit and push it to the PR branch.
7. **Ask for the merge approval** with a link to the PR and to `review.md`: "PR #<n> is ready. Approve for merge?" Say
   plainly what was waived. Offer **Approve for merge** and **Change something**, then stop. Only "approve for merge" in the
   user's own message counts (`${CLAUDE_PLUGIN_ROOT}/rules/work-items.md`).
8. **On approval:** write `Approved for merge by <approver> on <date> (in chat)` under the PR line in `review.md`, commit,
   push, and wait for the checks on that commit as in step 5. Then merge it yourself, pinned to that commit:
   `gh pr merge <n> --merge --match-head-commit <sha>`, unless the user said they'll merge. Keep the branch (the PR links
   to files on it). Check that the issue closed, then update the local `<default>`:
   - In the main checkout: switch to `<default>` and pull.
   - In a worktree session (`<default>` is checked out elsewhere): pull the main checkout instead,
     `git -C "$(dirname "$(git rev-parse --path-format=absolute --git-common-dir)")" pull --ff-only`, but only if it is
     on `<default>` with no uncommitted changes; otherwise say so. Keep it up to date: worktree sessions load the plugin
     from the main checkout when it comes from a local marketplace there (live test, Pass 4b). Say that this worktree
     can now be removed.

After the merge, say what's left from the item (new issues, process-log lines) and that the work item is done.
