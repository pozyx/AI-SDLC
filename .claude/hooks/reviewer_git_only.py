#!/usr/bin/env python3
"""PreToolUse hook on Bash for the code-reviewer subagent (registered in its frontmatter, so it runs only while
that agent is active). Allows a single read-only git command; denies everything else.

Allowed: `git <sub> ...` with <sub> in READ_ONLY, no global git options before <sub>, no shell operators,
no --output / --ext-diff (they write files or run programs), nothing that mentions the sealed answer key.
"""
import json
import shlex
import sys

READ_ONLY = {"diff", "log", "show", "status", "merge-base", "rev-parse", "ls-files", "blame"}
SHELL_OPERATORS = set(";&|<>`$()\n")
BANNED_FLAGS = ("--output", "--ext-diff")


def check(command: str) -> str | None:
    """Return a reason to deny, or None to allow."""
    if ".answers" in command:
        return "the answer key (docs/.answers/) is sealed"
    if any(ch in SHELL_OPERATORS for ch in command):
        return "one plain git command only: no pipes, redirects, chaining or substitution"
    try:
        tokens = shlex.split(command)
    except ValueError:
        return "could not parse the command"
    if len(tokens) < 2 or tokens[0] != "git":
        return "only git commands are allowed"
    if tokens[1] not in READ_ONLY:
        return f"only read-only git subcommands are allowed: {', '.join(sorted(READ_ONLY))}"
    if any(t.startswith(BANNED_FLAGS) for t in tokens[2:]):
        return "--output and --ext-diff are not allowed"
    return None


def main() -> int:
    data = json.load(sys.stdin)
    if data.get("tool_name") != "Bash":
        return 0
    reason = check(data.get("tool_input", {}).get("command", ""))
    if reason:
        json.dump({
            "hookSpecificOutput": {
                "hookEventName": "PreToolUse",
                "permissionDecision": "deny",
                "permissionDecisionReason": f"reviewer_git_only: {reason}",
            }
        }, sys.stdout)
    return 0


if __name__ == "__main__":
    sys.exit(main())
