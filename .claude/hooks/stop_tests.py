#!/usr/bin/env python3
"""Stop hook: Claude may not finish a turn while the tests are red.

When Claude tries to stop, run `dotnet build` + `dotnet test`. If they fail, answer
{"decision": "block", "reason": ...}: Claude can't stop and gets the failures as its next instruction.

- Skip when the code is unchanged since the last green run (hash of code files under src/ and
  tests/), so chat-only turns cost nothing. Committed changes still count: it's a content hash.
- Loop guard (Martin's choice): keep blocking even when stop_hook_active is true. Claude Code's own
  cap ends it after 8 blocks in a row (CLAUDE_CODE_STOP_HOOK_BLOCK_CAP).
"""
import hashlib
import json
import os
import re
import subprocess
import sys

CODE = re.compile(r"^(src|tests)/.*\.(cs|razor|csproj|json|props|targets)$|^[^/]+\.(slnx|props|targets)$")
MAX_REASON = 4000


def code_hash(project: str) -> str:
    files = subprocess.run(
        ["git", "ls-files", "--cached", "--others", "--exclude-standard"],
        cwd=project, capture_output=True, text=True, check=True,
    ).stdout.splitlines()
    h = hashlib.sha256()
    for rel in sorted(f for f in files if CODE.match(f)):
        path = os.path.join(project, rel)
        if os.path.isfile(path):  # deleted but still in the index
            h.update(rel.encode() + b"\0")
            with open(path, "rb") as f:
                h.update(f.read())
    return h.hexdigest()


def summary(output: str) -> str:
    """Keep the lines that say what broke: compiler errors, failed tests and their messages."""
    lines = output.splitlines()
    keep = []
    for i, line in enumerate(lines):
        if re.search(r"error [A-Z]+\d+|^\s*Failed |Assert\.|Expected|Actual|^\s*at .*Tests", line):
            keep.append(line.rstrip())
    keep += [l for l in lines if re.search(r"^(Passed|Failed)!", l.strip())]
    text = "\n".join(dict.fromkeys(keep)) or "\n".join(lines[-40:])
    return text[:MAX_REASON]


def main() -> int:
    event = json.load(sys.stdin)
    project = os.path.realpath(os.environ.get("CLAUDE_PROJECT_DIR") or event.get("cwd", "."))
    state_dir = os.path.join(project, ".claude", "hooks", ".state")
    stamp = os.path.join(state_dir, "last-green")

    current = code_hash(project)
    if os.path.exists(stamp) and open(stamp).read().strip() == current:
        return 0  # nothing changed since the last green run

    result = subprocess.run(["dotnet", "test"], cwd=project, capture_output=True, text=True)
    if result.returncode == 0:
        os.makedirs(state_dir, exist_ok=True)
        with open(stamp, "w") as f:
            f.write(current)
        return 0

    again = " (still failing after a previous block)" if event.get("stop_hook_active") else ""
    print(json.dumps({
        "decision": "block",
        "reason": f"stop_tests: `dotnet test` is red{again}. Fix it before finishing, "
                  f"or tell Martin why it can't be fixed now.\n\n{summary(result.stdout + result.stderr)}",
    }))
    return 0


if __name__ == "__main__":
    sys.exit(main())
