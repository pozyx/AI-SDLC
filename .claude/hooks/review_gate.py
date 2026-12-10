#!/usr/bin/env python3
"""PreToolUse hook on Bash: no `gh pr create` without a code-reviewer review of what the PR contains (Pass 4).

review_record.py (SubagentStop on code-reviewer) stores the commit each review saw, per branch. This hook denies
`gh pr create` when the PR's branch has no recorded review, when the reviewed commit is no longer in the branch's history
(rebase, amend), or when the branch's own commits since then change anything outside docs/. Changes under docs/
(verify.md, review.md, the journal) don't need a new review: a change only reopens the later gates that made claims about
what changed. Commits that came in by merging main aren't the branch's own work and don't count either.

Which branch: the one checked out where the command runs, following a `cd` earlier in the line; `--head <branch>` names
another branch, which is then checked instead. `--repo` (another repository) is denied: the gate can't see it.

Matching uses guard_bash.py's splitter: any simple command in the line that is `gh pr create` (`cd x && gh pr create`,
`env X=1 gh pr create`, `then gh pr create`), but not text that only mentions it (a commit message, a quoted heredoc).
The settings `if` field could narrow the hook to `Bash(gh pr create*)`, but that wouldn't see a gh call later in a chain.

A guardrail against forgetting the review, not a sandbox. Known holes: `gh api` POST to /pulls (asks for permission
anyway), `eval` and scripts, a GitHub MCP tool, editing the record by hand. Fails closed: if git can't answer, it denies.
"""
from __future__ import annotations

import json
import os
import re
import subprocess
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import guard_bash  # noqa: E402
import worktree  # noqa: E402

PR_CREATE = re.compile(r"(?:^|[\s;&|(`$])gh\s+pr\s+create\b")  # fallback when the line can't be parsed
KEYWORDS = {"if", "then", "else", "elif", "do", "while", "until", "!", "{", "}", "time"}
STATE_FILE = "claude-reviewed.json"
FREE_PREFIX = "docs/"


def git(root: str, *args: str) -> str | None:
    try:
        r = subprocess.run(["git", *args], cwd=root, capture_output=True, text=True, timeout=4)
    except (OSError, subprocess.TimeoutExpired):
        return None
    return r.stdout.strip() if r.returncode == 0 else None


def state_path(root: str) -> str | None:
    """Shared by all worktrees of the repo, so a review recorded in one counts in another."""
    common = git(root, "rev-parse", "--path-format=absolute", "--git-common-dir")
    return os.path.join(common, STATE_FILE) if common else None


def load(path: str) -> dict:
    try:
        with open(path, encoding="utf-8") as f:
            data = json.load(f)
        return data if isinstance(data, dict) else {}
    except (OSError, ValueError):
        return {}


def pr_calls(command: str, cwd: str) -> list[tuple[str, list[str]]] | None:
    """(folder it runs in, its arguments) for each `gh pr create` in the line; None if the line can't be parsed."""
    try:
        text = guard_bash.strip_quoted_heredocs(command)
        commands = guard_bash.expand(text)
        commands += [t for sub in guard_bash.substitutions(text) for t in guard_bash.expand(sub)]
    except ValueError:
        return None
    calls, folder = [], cwd
    for tokens in commands:
        while tokens and tokens[0] in KEYWORDS:
            tokens = guard_bash.unwrap(tokens[1:])
        if tokens[:1] == ["cd"] and len(tokens) > 1:
            folder = os.path.normpath(os.path.join(folder, os.path.expanduser(tokens[1])))
        elif tokens[:3] == ["gh", "pr", "create"]:
            calls.append((folder, tokens[3:]))
    return calls


def option(args: list[str], *names: str) -> str | None:
    for i, a in enumerate(args):
        for n in names:
            if a == n and i + 1 < len(args):
                return args[i + 1]
            if n.startswith("--") and a.startswith(n + "="):
                return a[len(n) + 1:]
    return None


def check(root: str, args: list[str] | None = None) -> str | None:
    """Return a reason to deny, or None to allow."""
    args = args or []
    if option(args, "--repo", "-R"):
        return "--repo points at another repository, which the gate can't check. Open the PR from that repository's checkout"
    current = git(root, "rev-parse", "--abbrev-ref", "HEAD")
    branch = option(args, "--head", "-H") or current
    branch = branch.split(":", 1)[-1] if branch else branch  # owner:branch
    head = git(root, "rev-parse", "--verify", "--quiet", f"refs/heads/{branch}") if branch else None
    path = state_path(root)
    if not branch or branch == "HEAD":
        return "HEAD is detached, so there's no branch to check. Switch to the work item's branch first"
    if not head or not path:
        return f"the review gate couldn't read branch {branch} with git, so the PR is held"
    reviewed = load(path).get(branch)
    if not reviewed:
        return (f"no code-reviewer review is recorded for branch {branch}. Run a fresh code-reviewer on it "
                "(the /review-work skill does), then open the PR")
    if git(root, "merge-base", "--is-ancestor", reviewed, head) is None:
        return (f"the reviewed commit {reviewed[:7]} is no longer in {branch}'s history (rebase or amend?). "
                "Run a fresh code-reviewer")
    # The branch's own commits since the review: first parent only, so a merge of main brings nothing in.
    changed = git(root, "log", "--first-parent", "--no-merges", "--format=", "--name-only", f"{reviewed}..{head}")
    if changed is None:
        return "the review gate couldn't compare the reviewed commit with the branch, so the PR is held"
    outside = sorted({p for p in changed.splitlines() if p and not p.startswith(FREE_PREFIX)})
    if outside:
        shown = ", ".join(outside[:5]) + (f" and {len(outside) - 5} more" if len(outside) > 5 else "")
        return (f"changed since the review of {reviewed[:7]} (outside docs/): {shown}. "
                "Run a fresh code-reviewer on the new changes, then open the PR")
    return None


def main() -> None:
    try:
        event = json.load(sys.stdin)
        command = event["tool_input"]["command"]
        if not isinstance(command, str):
            raise TypeError
    except (ValueError, KeyError, TypeError):
        return  # not a Bash call this hook can read; guard_bash.py handles malformed input
    cwd = event.get("cwd") or worktree.project_dir(event)
    calls = pr_calls(command, cwd)
    if calls is None:
        calls = [(cwd, [])] if PR_CREATE.search(command) else []
    for folder, args in calls:
        reason = check(worktree.work_root({**event, "cwd": folder}), args)
        if reason:
            print(json.dumps({"hookSpecificOutput": {
                "hookEventName": "PreToolUse", "permissionDecision": "deny",
                "permissionDecisionReason": f"Review gate: {reason}."}}))
            return


if __name__ == "__main__":
    main()
