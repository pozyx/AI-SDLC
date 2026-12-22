#!/usr/bin/env python3
"""The phase indicator in the desktop app: ask Claude to set the session title when the work item's phase changes.

The desktop app gives its sessions a title tool, so this hook tells Claude the new label ('[build] #37 due-date-filter', from phase.py) and Claude sets it. Once the title is Claude's, the app
renames it without asking; taking over a title the user set asks once. (The hooks docs list a `sessionTitle` output
for UserPromptSubmit and SessionStart, not for the tool events, where most changes happen; not tried in the app yet.)

- UserPromptSubmit: at the start of every turn, so the first message of a session gets it too (a note in the
  SessionStart context was passed over in the live check: there's no turn to act in yet).
- PostToolUse on Edit, Write and MultiEdit of a file under docs/work/, and on every Bash command (a shell edit or a
  git command can change the phase; the live check approved an intent with sed). Cheap, and silent unless the label
  changed.
- PreToolUse on Skill, and a typed `/sdlc:<stage>` in UserPromptSubmit (typing a skill skips PreToolUse): a stage's
  skill has started, which phase.py shows before the stage's file exists. Noted in a terminal too, for the status line.
  The intent skill has no work item to show yet, so its title is just the issue number it was given ("[intent] #37"). On
  another item's branch it stays until that item's label changes or the branch does.
- On a branch without a work item (after a merge: the default branch), the session's last item is looked at once more,
  so a team item gets its "[done]" when the merge is pulled. Until it's done the title stays as it is.
- Only in the desktop app: a terminal session has no title tool. The test is CLAUDE_CODE_ENTRYPOINT=claude-desktop,
  which the app sets for its sessions but the docs don't list; if it changes, the title just stops following the
  phase (the status line still shows it).
- Not inside a subagent: a subagent can't rename the session it runs in, so the change waits for the main session.
- State: the last label told to each session and its branch, in the plugin's data folder. Best effort: a problem means no note, never a block.
"""
from __future__ import annotations

import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import phase  # noqa: E402
import sdlc_config as cfg  # noqa: E402
from plugin_rules import state_dir  # noqa: E402
from worktree import locate, work_root  # noqa: E402


SKILL_STAGES = {"intent": "intent", "spec": "spec", "plan-work": "plan", "verify": "verify", "review-work": "review"}


def desktop() -> bool:
    return os.environ.get("CLAUDE_CODE_ENTRYPOINT", "") == "claude-desktop"


def _state_file(session_id: str) -> str:
    return os.path.join(state_dir(), "title-" + re.sub(r"[^\w.-]", "_", session_id or "none") + ".json")


def started_skill(event: dict) -> tuple[str, str] | None:
    """(stage, the skill's arguments) when this event starts a stage's skill, typed by the user or called by Claude."""
    prefix = cfg.plugin_name() + ":"
    if event.get("hook_event_name") == "UserPromptSubmit":
        typed = re.match(r"\s*/(\S+)(.*)", str(event.get("prompt") or ""), re.S)
        name, args = typed.groups() if typed else ("", "")
    elif event.get("hook_event_name") == "PreToolUse" and event.get("tool_name") == "Skill":
        given = event.get("tool_input") or {}
        name, args = str(given.get("skill") or ""), str(given.get("args") or "")
    else:
        return None
    stage = SKILL_STAGES.get(name.removeprefix(prefix)) if name.startswith(prefix) else None
    return (stage, args) if stage else None


def issue_number(args: str) -> str:
    number = re.match(r"\s*#?(\d+)\b", args)
    return number.group(1) if number else ""


def intent_label(event: dict, root: str) -> str:
    """'[intent] #37' when this event starts the intent skill for an issue that has no work-item folder yet."""
    stage, args = started_skill(event) or ("", "")
    num = issue_number(args) if stage == "intent" else ""
    return f"[intent] #{num}" if num and not phase.work_items(root, f"{num}-") else ""


def note_start(event: dict, root: str) -> None:
    """Record a started stage for the item its argument names, else the branch's item; drop a note that isn't due."""
    if event.get("agent_id"):
        return
    begun = started_skill(event)
    if begun and begun[0] != "intent":
        stage, args = begun
        items = phase.work_items(root, phase.branch(root))
        num = issue_number(args) or (os.path.basename(items[0]).partition("-")[0] if items else "")
        if num:
            phase.mark_started(root, num, stage)
    phase.drop_stale(root)


def note(event: dict, root: str) -> str:
    """The instruction to set the title, when this session's label has changed since it was last told; else ''."""
    if not desktop() or event.get("agent_id"):
        return ""
    path = _state_file(event.get("session_id") or "")
    try:
        with open(path, encoding="utf-8") as f:
            last = json.load(f)
    except (OSError, ValueError):
        last = {}
    branch = phase.branch(root)
    own, intent = phase.label(root, branch), intent_label(event, root)
    if not intent and last.get("over") and last["over"] == own:
        return ""  # an intent for another issue was started on this item's branch; nothing has moved since
    label = intent or own
    if not label and last.get("branch"):  # e.g. back on the default branch: has the last item been merged?
        branch = last["branch"]
        label = phase.label(root, branch)
        if not label.startswith("[done]"):
            return ""
    if not label or label == last.get("label"):
        return ""
    try:
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "w", encoding="utf-8") as f:
            # An intent has no branch yet; "over" is the label of the branch's own item, which it replaced.
            json.dump({"label": label, "branch": "" if intent else branch, "over": own if intent else ""}, f)
    except OSError:
        return ""
    return (f"Phase indicator: this session's work item is now at {label}. First, before anything else, set the "
            f"session title to \"{label}\" with the app's session-title tool (session \"self\"). Don't mention it "
            "unless it fails.")


def relevant(event: dict) -> bool:
    if event.get("hook_event_name") == "UserPromptSubmit":
        return True
    tool, args = event.get("tool_name", ""), event.get("tool_input") or {}
    if tool in ("Bash", "Skill"):
        return True
    path = args.get("file_path") or ""
    if not path:
        return False
    _, full = locate(event, path)
    return "/docs/work/" in full.replace(os.sep, "/")


def main() -> int:
    try:
        event = json.load(sys.stdin)
        text = ""
        if relevant(event):
            root = work_root(event)
            note_start(event, root)
            text = note(event, root)
    except Exception:  # best effort: never block a tool call
        return 0
    if text:
        name = event.get("hook_event_name") or "PostToolUse"
        print(json.dumps({"hookSpecificOutput": {"hookEventName": name, "additionalContext": text}}))
    return 0


if __name__ == "__main__":
    sys.exit(main())
