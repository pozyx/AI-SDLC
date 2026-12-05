#!/usr/bin/env python3
"""SessionStart hook: tell Claude where the work stands when a session starts or resumes.

For SessionStart, plain stdout on exit 0 is added to Claude's context (unlike most events).
It runs on startup, resume, /clear and after compaction, so the summary survives a /compact.
Everything here is best effort: a failing command just leaves its line out, never blocks.
"""
import glob
import json
import os
import re
import subprocess
import sys


def run(*cmd: str, cwd: str, timeout: float = 5) -> str:
    try:
        r = subprocess.run(cmd, cwd=cwd, capture_output=True, text=True, timeout=timeout)
        return r.stdout.strip() if r.returncode == 0 else ""
    except (OSError, subprocess.TimeoutExpired):
        return ""


def main() -> int:
    event = json.load(sys.stdin)
    project = os.environ.get("CLAUDE_PROJECT_DIR") or event.get("cwd", ".")
    lines = [f"Session context ({event.get('source', 'startup')}), from .claude/hooks/session_context.py:"]

    branch = run("git", "branch", "--show-current", cwd=project)
    changes = run("git", "status", "--porcelain", cwd=project).splitlines()
    lines.append(f"- Branch: {branch or '(detached)'}; {len(changes)} uncommitted change(s)")

    if branch and branch != "main":
        prs = run("gh", "pr", "list", "--head", branch, "--state", "all",
                  "--json", "number,title,state,closingIssuesReferences", cwd=project)
        for pr in json.loads(prs or "[]")[:1]:
            issues = ", ".join(f"#{i['number']} {i.get('title', '')}".strip()
                               for i in pr.get("closingIssuesReferences", []))
            lines.append(f"- PR #{pr['number']} ({pr['state'].lower()}): {pr['title']}"
                         + (f"; closes {issues}" if issues else ""))
        # Work-item folder named after an issue number in the branch, e.g. pass2/b1-1-counter -> docs/work/1-*
        for num in re.findall(r"(?<![a-z])(\d+)-", branch.split("/")[-1]):
            for folder in glob.glob(os.path.join(project, "docs", "work", f"{num}-*")):
                lines.append(f"- Work item: {os.path.relpath(folder, project)}/")

    notes = sorted(glob.glob(os.path.join(project, "docs", "journal", "pass-*-notes.md")),
                   key=lambda p: int(re.search(r"pass-(\d+)", p).group(1)))
    if notes:
        lines.append(f"- Current pass notes: {os.path.relpath(notes[-1], project)}")

    print("\n".join(lines))
    return 0


if __name__ == "__main__":
    sys.exit(main())
