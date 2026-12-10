#!/usr/bin/env python3
"""PreToolUse hook on Bash: no `gh pr create` without a code-reviewer review of what the PR contains (Pass 4).

review_record.py (SubagentStop on code-reviewer) stores the commit each review saw, per branch. This hook denies
`gh pr create` when the branch has no recorded review, when the reviewed commit is no longer in the branch's history
(rebase, amend), or when anything outside docs/ changed since. Changes under docs/ (verify.md, review.md, the journal)
don't need a new review: a change only reopens the later gates that made claims about what changed.

The match uses guard_bash.py's splitter: any simple command in the line that is `gh pr create` (`cd x && gh pr create`,
`env X=1 gh pr create`), but not text that only mentions it (a commit message, a quoted heredoc). The settings `if`
field could narrow the hook to `Bash(gh pr create*)`, but that wouldn't see a gh call later in a chain.
Fails closed: if git can't answer, the PR is denied with the reason.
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
STATE_FILE = "claude-reviewed.json"
FREE_PREFIX = "docs/"


def git(root: str, *args: str) -> str | None:
    try:
        r = subprocess.run(["git", *args], cwd=root, capture_output=True, text=True, timeout=10)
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


def creates_pr(command: str) -> bool:
    try:
        commands = guard_bash.expand(guard_bash.strip_quoted_heredocs(command))
        commands += [t for sub in guard_bash.substitutions(command) for t in guard_bash.expand(sub)]
    except ValueError:
        return bool(PR_CREATE.search(command))
    return any(tokens[:3] == ["gh", "pr", "create"] for tokens in commands)


def check(root: str) -> str | None:
    """Return a reason to deny, or None to allow."""
    branch = git(root, "rev-parse", "--abbrev-ref", "HEAD")
    head = git(root, "rev-parse", "HEAD")
    path = state_path(root)
    if not branch or not head or not path:
        return "the review gate couldn't read the branch with git, so the PR is held"
    reviewed = load(path).get(branch)
    if not reviewed:
        return (f"no code-reviewer review is recorded for branch {branch}. Run a fresh code-reviewer on it "
                "(the /review-work skill does), then open the PR")
    if git(root, "merge-base", "--is-ancestor", reviewed, head) is None:
        return (f"the reviewed commit {reviewed[:7]} is no longer in {branch}'s history (rebase or amend?). "
                "Run a fresh code-reviewer")
    changed = git(root, "diff", "--name-only", reviewed, head)
    if changed is None:
        return "the review gate couldn't compare the reviewed commit with HEAD, so the PR is held"
    outside = [p for p in changed.splitlines() if p and not p.startswith(FREE_PREFIX)]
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
    if not creates_pr(command):
        return
    reason = check(worktree.work_root(event))
    if reason:
        print(json.dumps({"hookSpecificOutput": {
            "hookEventName": "PreToolUse", "permissionDecision": "deny",
            "permissionDecisionReason": f"Review gate: {reason}."}}))


if __name__ == "__main__":
    main()
