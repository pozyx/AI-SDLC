#!/usr/bin/env python3
"""PreToolUse hook on Bash for the code-reviewer subagent (registered in its frontmatter, so it runs only while
that agent is active). Allows a single read-only git command; denies everything else.

Allowed: `git <sub> ...` with <sub> in READ_ONLY, no global git options before <sub>, no shell operators,
no --output / --ext-diff (they write files or run programs), no --no-index / --contents / -O<file> (they read files
outside git's view), no blame (it accepts abbreviated options, so a denylist can't hold it), no glob characters (git and the shell expand them, which would dodge the answer-key text check),
nothing that mentions the sealed answer key. Fails closed: input it can't read is denied.

Limit: the answer key is tracked in git, so history commands (`git log -p`, `git show <commit>`) can print it
without naming it. No text filter can stop that; the CLAUDE.md rule is the real seal.
"""
from __future__ import annotations

import json
import shlex
import sys

# No blame: it accepts abbreviated options (--cont=<file> prints any file), so a denylist can't hold it.
READ_ONLY = {"diff", "log", "show", "status", "merge-base", "rev-parse", "ls-files"}
SHELL_OPERATORS = set(";&|<>`$()\n")
GLOB_CHARS = set("*?[")
BANNED_FLAGS = ("--output", "--ext-diff", "--no-index", "--contents")


def check(command: str) -> str | None:
    """Return a reason to deny, or None to allow."""
    if ".answers" in command:
        return "the answer key (docs/.answers/) is sealed"
    if any(ch in SHELL_OPERATORS for ch in command):
        return "one plain git command only: no pipes, redirects, chaining or substitution"
    if any(ch in GLOB_CHARS for ch in command):
        return "no glob characters (* ? [): name paths literally"
    try:
        tokens = shlex.split(command)
    except ValueError:
        return "could not parse the command"
    if any(".answers" in t for t in tokens):  # bash joins quoted pieces ('.ans''wers') before git runs
        return "the answer key (docs/.answers/) is sealed"
    if len(tokens) < 2 or tokens[0] != "git":
        return "only git commands are allowed"
    if tokens[1] not in READ_ONLY:
        return f"only read-only git subcommands are allowed: {', '.join(sorted(READ_ONLY))}"
    if any(t.startswith(BANNED_FLAGS) or t.startswith("-O") for t in tokens[2:]):  # -O<file>: order file
        return f"not allowed: {', '.join(BANNED_FLAGS)}, -O"
    return None


def main() -> int:
    try:
        data = json.load(sys.stdin)
        if data.get("tool_name") != "Bash":
            return 0
        command = data.get("tool_input", {}).get("command", "")
        reason = check(command) if isinstance(command, str) else "command is not a string"
    except Exception as exc:  # fail closed: a hook that crashes would let the command run
        reason = f"hook could not read its input ({type(exc).__name__})"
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
