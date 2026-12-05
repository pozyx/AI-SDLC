#!/usr/bin/env python3
"""PreToolUse hook: guard protected paths against file-editing tools.

Claude Code pipes the tool call as JSON on stdin. We answer with JSON on stdout:
  - deny: the edit is cancelled and Claude is told why
  - ask:  the edit goes to the human as a permission prompt
  - (no output, exit 0): normal permission flow continues

Limit: this only sees Edit/Write-style tools. A Bash command such as `echo > file`
bypasses it; that is what the Bash guard and the deny rules are for.
"""
import json
import os
import sys
from fnmatch import fnmatch

# (glob relative to the project root, decision, reason shown to Claude / the human)
RULES = [
    ("docs/.answers/*", "deny",
     "docs/.answers/ is the sealed answer key. It must not be changed before Pass 6."),
    (".github/workflows/*", "ask",
     "Workflow files run with repo secrets on GitHub. Edit only when Martin asked for it."),
]


def main() -> int:
    event = json.load(sys.stdin)
    tool_input = event.get("tool_input", {})
    path = tool_input.get("file_path") or tool_input.get("notebook_path")
    if not path:
        return 0

    project = os.path.realpath(os.environ.get("CLAUDE_PROJECT_DIR") or event.get("cwd", "."))
    # realpath resolves "..", "." and symlinks, so "src/../docs/.answers/x" is caught too.
    target = os.path.realpath(os.path.join(project, path))
    rel = os.path.relpath(target, project).replace(os.sep, "/")

    for pattern, decision, reason in RULES:
        if fnmatch(rel, pattern):
            print(json.dumps({
                "hookSpecificOutput": {
                    "hookEventName": "PreToolUse",
                    "permissionDecision": decision,
                    "permissionDecisionReason": f"protect_paths: {reason} ({rel})",
                }
            }))
            return 0
    return 0


if __name__ == "__main__":
    sys.exit(main())
