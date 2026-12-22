---
name: review-work
description: Reviews a verified work item and takes it through the PR - runs a fresh code-reviewer, triages its findings with the user, opens the PR linked to the issue, waits for the automated checks, writes review.md, then asks for the merge approval and merges. Use when the user wants to review a work item, open or finish its PR, or continue a work item whose verify.md is approved but has no merged PR yet. Not for reviewing code outside a work item (use the sdlc:code-reviewer agent directly), for questions about a review or PR, for items that aren't verified yet, or for fixing review findings (that's the build stage).
argument-hint: <issue number>
allowed-tools: Bash(sdlc-pr-status *)
---

# Review a work item and take it through the PR

Issue: $ARGUMENTS

The review gate: someone other than the author looks at the change before it reaches the default branch, and the merge
is approved. Here the reviewers are the `sdlc:code-reviewer` agent (before the PR) and the PR's automated review, if the
project has one (its check is the profile's `github.reviewCheck`, default `claude-review`). Who approves the merge
depends on the profile's `github.requiredApprovals`: **solo** (0 or missing), the user, in chat; **team** (1 or more),
teammates with GitHub's Approve, then the user gives the go-ahead ("Gates" in
`${CLAUDE_PLUGIN_ROOT}/rules/work-items.md`). A hook enforces part of it: `gh pr create` is denied until a
`sdlc:code-reviewer` review covers everything outside the review-free paths (profile `paths.reviewFree`, default
`docs/`).

`<default>` is the repo's default branch (the session context names it); the code and test paths are the profile's
`paths.code` and `paths.tests`. Without a profile, ask the user for them and for the build and test commands.

1. **Find the work item.** If no issue number is given above or in the conversation, ask for it. Find the item's branch
   ("Branch" in `${CLAUDE_PLUGIN_ROOT}/rules/work-items.md`), then look for `docs/work/<n>-*/`. Review never creates a branch.
   - No `verify.md`, or one that isn't approved: say so and stop. Verify comes first.
   - `verify.md` approved for an older commit (the last row of its "Re-verification" section, else its header): compare (`git diff --stat <sha> HEAD -- <code and test paths>`). Code or
     tests changed since: say which rows that touches and stop; `/sdlc:verify <n>` redoes them first. Only comments
     changed: the short path ("Comments only" in `${CLAUDE_PLUGIN_ROOT}/rules/work-items.md`), then go on. A review
     under way (below) is the exception: its fixes are reviewed first and verified at the end (step 3).
   - Uncommitted changes in the item's files or code: ask whether to commit them first. A review covers commits.
   - PR already open: go on from step 5, or in team mode from step 8 once `review.md` has its `Merge approval: on
     GitHub` line. Merged: say so and stop.
   - `review.md` exists but there's no PR yet: this review is under way, and its table has the findings and decisions so
     far. Finish what is still to decide or fix (step 3). When nothing is, and nothing outside the review-free paths
     changed since the last commit reviewed (the table names it), go on from step 4 without another review.
2. **Run a fresh `sdlc:code-reviewer`** on the branch: issue number, folder, what the change is for. Fresh each time,
   never resumed. When it reports, check every finding against the code yourself and read what it says it did *not*
   check. If it skipped changed files (other than generated ones and images), send it back to finish before going on.
3. **Triage with the user.** Show the findings in a table: what, a concrete failure, your suggestion (fix, waive with a reason,
   reject as wrong, or a new issue). Then ask for the decisions one finding at a time ("Questions" in the sdlc
   instructions); don't fix anything first.
   - **Write it down as you go:** after each review, save its findings in `review.md` next to `verify.md`, from
     [template.md](template.md), with the commit reviewed and "PR: not opened yet"; add the decisions when they're made,
     and commit it before the next step. The conversation may be cleared at the verify gate below; the file isn't.
   - A fix is build-stage work: a test first if one could catch it, then the code, build and tests green, committed. It
     changes what was reviewed and verified, so both are redone, **the review first and verify once at the end**, so
     that the user approves `verify.md` once and not after every round:
     1. Anything outside the review-free paths changed: run a fresh `sdlc:code-reviewer` on the new changes (the hook
        holds the PR until then) and triage its findings the same way, until nothing is left to fix.
     2. Then, if code or tests changed since the last commit verified: `/sdlc:verify <n>` redoes the rows all the
        fixes touch and asks for the approval again (only comments changed: the short path, no new approval). A bug
        it finds is fixed and goes back to 1.
     3. Only then go on: open the PR, or push to it if it's already open.

     Only the review-free paths changed: nothing to redo.
   - **Only suggestions left** (no bug, spec, rule, test or docs finding): the user picks which to fix, and they're fixed
     in one batch. Tell the fresh reviewer of that batch what changed and to report real problems only. List any new
     suggestions it still makes as waived; the user can pick one after all. A real problem is fixed and reviewed again
     as usual. Without this the rounds don't end: a fresh reviewer nearly always finds one more thing to suggest.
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
6. **Finish `review.md`** (step 3 started it; without findings, write it now): the PR's link, every finding from
   step 2, the PR's reviews and comments, the checks with their commit and time, and notes (lessons from this item; a process idea also gets a line in
   `docs/process-log.md`). Team mode: it also gets the line `Merge approval: on GitHub, <n> required, requested from
   <reviewers> on <date>` under the PR line now, because nothing can be pushed after the approval. The reviewers are the
   profile's `github.reviewers` without the PR's author, or the ones the user named for this PR; if that leaves nobody,
   ask who to request. Commit and push it to the PR branch.

   Then wait for the checks on that push as in step 5, before step 7: the automated review may run on every push, and
   whoever approves the merge should know its result. A new finding goes back to step 3 and into `review.md`. With
   none, leave `review.md` as it is: a push only to record a clean pass would start the next review.
7. **Ask for the merge approval.**
   - **Solo:** with a link to the PR and to `review.md`: "PR #<n> is ready. Approve for merge?" Say plainly what was
     waived. Offer **Approve for merge** and **Change something**, then stop. Only "approve for merge" in the user's
     own message counts (`${CLAUDE_PLUGIN_ROOT}/rules/work-items.md`).
   - **Team:** request the reviewers from step 6: `gh pr edit <n> --add-reviewer <login>,<org/team>`. Say who was
     requested, how many approvals are needed, what was waived, and that "continue" picks it up once they've approved.
     Then stop: never wait for or poll human reviewers ("PRs" in the sdlc instructions).
8. **Merge.**
   - **Solo, on approval:** write `Approved for merge by <approver> on <date> (in chat)` under the PR line in
     `review.md`, commit, push, and wait for the checks on that commit as in step 5. A new finding on it: don't
     merge. Take the approval line out again, triage the finding as in step 3, and ask for a new approval (step 7).
     Otherwise merge it pinned to that commit.
   - **Team, on "continue":** read where the PR stands:
     `gh pr view <n> --json author,reviews,reviewRequests,headRefOid,comments`. For each reviewer other than the PR's
     author, their newest review that isn't a plain comment (`state` `APPROVED`, `CHANGES_REQUESTED` or `DISMISSED`)
     is where they stand; a comment after an approval doesn't take it back. Don't rely on `reviewDecision` or
     `latestReviews`: the first stays empty when no ruleset requires reviews (no rulesets on a private repo on
     GitHub's free plan, or a ruleset the user declined), the second keeps only each reviewer's newest review.
     - Changes requested (a reviewer standing at `CHANGES_REQUESTED`) or new comments: triage them with the user as
       in step 3. A fix also updates `review.md` as in step 6 (the new findings and decisions, the "requested … on
       <date>" line), in the same push, since a later push would need yet another approval. It goes through step 5
       and then needs a new approval: re-request the reviewers (`--add-reviewer` again) and stop as in step 7.
     - Count the reviewers standing at `APPROVED` with that review's `commit.oid` = `headRefOid`. A dismissed
       approval, or one on an older commit, counts as none. Fewer than `github.requiredApprovals`: say who is still
       to approve (those reviewers included) and stop.
     - Enough: check that the checks on that commit passed (`sdlc-pr-status <n> --now`). Then ask "PR #<n> is
       approved by <reviewers> on <short sha>. Merge?" Offer **Merge** and **Not yet**, then stop. A clear "merge" in
       the user's own message is the go-ahead; the approval itself is the reviewer's. Write nothing to the branch from
       here on.

   Merge it yourself, pinned to the approved or pushed commit, `gh pr merge <n> --merge --match-head-commit <sha>`,
   unless the user said they'll merge (`--merge` keeps the branch's commits, which the phase indicator looks for in
   `<default>`). If GitHub refuses the merge (e.g. an approval from someone without write access doesn't count), show
   its reason and stop. Keep the branch (the PR links to files on it). Check that the issue closed, then update the
   local `<default>`:
   - In the main checkout: switch to `<default>` and pull.
   - In a worktree session (`<default>` is checked out elsewhere): pull the main checkout instead,
     `git -C "$(dirname "$(git rev-parse --path-format=absolute --git-common-dir)")" pull --ff-only`, but only if it is
     on `<default>` with no uncommitted changes; otherwise say so. Keep it up to date: worktree sessions load the plugin
     from the main checkout when it comes from a local marketplace there (live test, Pass 4b). Say that this worktree
     can now be removed.

After the merge, say what's left from the item (new issues, process-log lines) and that the work item is done.
