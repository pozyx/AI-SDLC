#!/usr/bin/env python3
"""PostToolUse hook: run `dotnet format whitespace` on a .cs file Claude just edited.

PostToolUse can't undo or block the edit (it has already happened); it can only act afterwards
and give Claude feedback. If the formatter changed the file, we tell Claude, because its copy of
the file is now stale and an exact-match Edit on the old text would fail.

Whitespace only (~3 s, no project load). Full `dotnet format` (style + analyzers) takes ~12 s,
too slow to run after every edit.
"""
import hashlib
import json
import os
import subprocess
import sys


def digest(path: str) -> str:
    with open(path, "rb") as f:
        return hashlib.sha256(f.read()).hexdigest()


def main() -> int:
    event = json.load(sys.stdin)
    path = event.get("tool_input", {}).get("file_path", "")
    if not path.endswith(".cs"):
        return 0

    project = os.path.realpath(os.environ.get("CLAUDE_PROJECT_DIR") or event.get("cwd", "."))
    target = os.path.realpath(os.path.join(project, path))
    rel = os.path.relpath(target, project)
    if rel.startswith("..") or not os.path.isfile(target):
        return 0  # outside the repo, or deleted

    # Mid-merge: a file with conflict markers isn't C# yet, and formatting can mangle a marker (Pass 3).
    with open(target, encoding="utf-8", errors="replace") as f:
        if any(line.startswith(("<<<<<<< ", ">>>>>>> ")) or line.rstrip("\r\n") == "=======" for line in f):
            return 0

    before = digest(target)
    result = subprocess.run(
        ["dotnet", "format", "whitespace", "--folder", "--include", rel],
        cwd=project, capture_output=True, text=True,
    )
    if result.returncode != 0:
        # Non-blocking: exit 1 shows a hook error, the edit stands.
        print(f"format_cs: dotnet format failed on {rel}:\n{result.stderr or result.stdout}", file=sys.stderr)
        return 1

    if digest(target) != before:
        print(json.dumps({
            "hookSpecificOutput": {
                "hookEventName": "PostToolUse",
                "additionalContext": f"format_cs: dotnet format reformatted {rel} (whitespace). "
                                     "Re-read it before editing it again.",
            }
        }))
    return 0


if __name__ == "__main__":
    sys.exit(main())
