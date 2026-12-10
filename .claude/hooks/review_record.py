#!/usr/bin/env python3
"""SubagentStop hook, matcher `code-reviewer`: record which commit the review saw, for review_gate.py (Pass 4).

Stores {branch: HEAD} in the repo's git folder (shared by worktrees, never committed). A reviewer that stopped
without a report (empty last message) doesn't count. It never blocks the subagent from stopping.
"""
from __future__ import annotations

import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import review_gate  # noqa: E402
import worktree  # noqa: E402


def main() -> None:
    try:
        event = json.load(sys.stdin)
    except ValueError:
        return
    if not isinstance(event, dict) or not str(event.get("last_assistant_message") or "").strip():
        return
    root = worktree.work_root(event)
    branch = review_gate.git(root, "rev-parse", "--abbrev-ref", "HEAD")
    head = review_gate.git(root, "rev-parse", "HEAD")
    path = review_gate.state_path(root)
    if not branch or branch == "HEAD" or not head or not path:
        return
    data = review_gate.load(path)
    data[branch] = head
    tmp = path + ".tmp"
    with open(tmp, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=1, sort_keys=True)
    os.replace(tmp, path)


if __name__ == "__main__":
    main()
