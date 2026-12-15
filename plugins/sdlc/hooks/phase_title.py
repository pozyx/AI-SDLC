#!/usr/bin/env python3
"""The phase indicator in the desktop app: ask Claude to set the session title when the work item's phase changes.

No hook output can set a session title, but the desktop app gives its sessions a title tool, so this hook tells Claude
the new label ('[build] #37 due-date-filter', from phase.py) and Claude sets it. Once the title is Claude's, the app
renames it without asking; taking over a title the user set asks once.

- UserPromptSubmit: at the start of every turn, so the first message of a session gets it too (a note in the
  SessionStart context was passed over in the live check: there's no turn to act in yet).
- PostToolUse on Edit, Write and MultiEdit of a file under docs/work/, and on every Bash command (a shell edit or a
  git command can change the phase; the live check approved an intent with sed). Cheap, and silent unless the label
  changed.
- Only in the desktop app: a terminal session has no title tool. The test is CLAUDE_CODE_ENTRYPOINT=claude-desktop,
  which the app sets for its sessions but the docs don't list; if it changes, the title just stops following the
  phase (the status line still shows it).
- Not inside a subagent: a subagent can't rename the session it runs in, so the change waits for the main session.
- State: the last label told to each session, in the plugin's data folder. A branch without a work item leaves the
  title alone. Best effort: a problem means no note, never a block.
"""
from __future__ import annotations

import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import phase  # noqa: E402
from plugin_rules import state_dir  # noqa: E402
from worktree import locate, work_root  # noqa: E402


def desktop() -> bool:
    return os.environ.get("CLAUDE_CODE_ENTRYPOINT", "") == "claude-desktop"


def _state_file(session_id: str) -> str:
    return os.path.join(state_dir(), "title-" + re.sub(r"[^\w.-]", "_", session_id or "none") + ".txt")


def note(event: dict, root: str) -> str:
    """The instruction to set the title, when this session's label has changed since it was last told; else ''."""
    if not desktop() or event.get("agent_id"):
        return ""
    label = phase.label(root)
    if not label:
        return ""
    path = _state_file(event.get("session_id") or "")
    try:
        with open(path, encoding="utf-8") as f:
            if f.read() == label:
                return ""
    except OSError:
        pass
    try:
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "w", encoding="utf-8") as f:
            f.write(label)
    except OSError:
        return ""
    return (f"Phase indicator: this session's work item is now at {label}. First, before anything else, set the "
            f"session title to \"{label}\" with the app's session-title tool (session \"self\"). Don't mention it "
            "unless it fails.")


def relevant(event: dict) -> bool:
    if event.get("hook_event_name") == "UserPromptSubmit":
        return True
    tool, args = event.get("tool_name", ""), event.get("tool_input") or {}
    if tool == "Bash":
        return True
    path = args.get("file_path") or ""
    if not path:
        return False
    _, full = locate(event, path)
    return "/docs/work/" in full.replace(os.sep, "/")


def main() -> int:
    try:
        event = json.load(sys.stdin)
        text = note(event, work_root(event)) if relevant(event) else ""
    except Exception:  # best effort: never block a tool call
        return 0
    if text:
        name = event.get("hook_event_name") or "PostToolUse"
        print(json.dumps({"hookSpecificOutput": {"hookEventName": name, "additionalContext": text}}))
    return 0


if __name__ == "__main__":
    sys.exit(main())
