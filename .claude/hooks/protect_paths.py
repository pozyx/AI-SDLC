#!/usr/bin/env python3
"""PreToolUse hook: guard protected paths against file-editing tools.

Claude Code pipes the tool call as JSON on stdin. We answer with JSON on stdout:
  - deny: the edit is cancelled and Claude is told why
  - ask:  the edit goes to the human as a permission prompt
  - (no output, exit 0): normal permission flow continues

Limit: this only sees Edit/Write-style tools. A Bash command such as `echo > file`
bypasses it; that is what the Bash guard and the deny rules are for.

Paths are matched by their ending, so the rules hold in the main checkout and in every worktree without asking
git which one it is. Fails closed: input it can't read is denied (a crashing hook would let the edit through).
"""
import json
import os
import sys
from fnmatch import fnmatch

# (path inside a checkout, decision, reason shown to Claude / the human)
RULES = [
    ("docs/.answers/*", "deny",
     "docs/.answers/ is the sealed answer key. It must not be changed before Pass 6."),
    (".github/workflows/*", "ask",
     "Workflow files run with repo secrets on GitHub. Edit only when the user asked for it."),
    (".claude/scripts/*", "ask",
     "Scripts here are allowed to run without a permission prompt, so a change to one needs the user's OK."),
]


def check(event: dict):
    """Return (decision, reason), or None for the normal permission flow."""
    tool_input = event["tool_input"]
    path = tool_input.get("file_path") or tool_input.get("notebook_path")
    if not path:
        return None
    base = event.get("cwd") or os.environ.get("CLAUDE_PROJECT_DIR") or "."
    # realpath resolves "..", "." and symlinks, so "src/../docs/.answers/x" is caught too.
    target = os.path.realpath(os.path.join(base, path)).replace(os.sep, "/")
    for pattern, decision, reason in RULES:
        if fnmatch(target, f"*/{pattern}"):
            return decision, f"{reason} ({target})"
    return None


def main() -> int:
    try:
        hit = check(json.load(sys.stdin))
    except Exception as exc:
        hit = "deny", f"hook could not read its input ({type(exc).__name__})"
    if hit:
        decision, reason = hit
        print(json.dumps({
            "hookSpecificOutput": {
                "hookEventName": "PreToolUse",
                "permissionDecision": decision,
                "permissionDecisionReason": f"protect_paths: {reason}",
            }
        }))
    return 0


if __name__ == "__main__":
    sys.exit(main())
