#!/usr/bin/env python3
"""PreToolUse hook: guard Bash commands.

Covers what prefix-based permission rules (`Bash(rm -rf *)`) miss: other spellings
(`rm -fr`, `rm -r -f`), dangerous commands inside a chain (`cd x && git reset --hard`),
and shell writes to protected paths, which the Edit/Write guard (protect_paths.py) can't see.

This is a guardrail against accidents, not a sandbox: string checks can be bypassed on
purpose (variables, eval, base64). It answers with JSON on stdout, like protect_paths.
"""
import json
import re
import shlex
import sys

DENY, ASK = "deny", "ask"


SEPARATORS = {";", ";;", "&", "&&", "|", "||", "|&", "(", ")"}
QUOTED_HEREDOC = re.compile(r"<<-?\s*(['\"])(\w+)\1[^\n]*\n.*?^\s*\2\s*$", re.S | re.M)


def strip_quoted_heredocs(command: str) -> str:
    """Drop the bodies of <<'EOF' / <<"EOF" heredocs: bash passes them on as plain text."""
    return QUOTED_HEREDOC.sub(lambda m: m.group(0).split("\n", 1)[0], command)


def substitutions(text: str) -> list[str]:
    """Commands inside $(...) and `...` that bash would run. Single-quoted text is skipped."""
    unquoted = re.sub(r"'[^']*'", "''", text)
    return re.findall(r"\$\(([^()]*)\)", unquoted) + re.findall(r"`([^`]*)`", unquoted)


def segments(command: str) -> list[list[str]]:
    """Split a command line into simple commands, respecting quotes, each as a token list."""
    result = []
    for line in command.split("\n"):
        lexer = shlex.shlex(line, posix=True, punctuation_chars=True)
        lexer.whitespace_split = True
        try:
            tokens = list(lexer)
        except ValueError:  # unbalanced quotes: fall back to a whitespace split
            tokens = line.split()
        current = []
        for t in tokens:
            if t in SEPARATORS:
                if current:
                    result.append(current)
                current = []
            else:
                current.append(t)
        if current:
            result.append(current)
    for inner in substitutions(command):
        result.extend(segments(inner))
    return result


def flags(tokens: list[str]) -> tuple[set[str], set[str]]:
    """Return (short flag letters, long flag names) from a token list."""
    short, long_ = set(), set()
    for t in tokens:
        if t.startswith("--"):
            long_.add(t[2:].split("=")[0])
        elif t.startswith("-") and len(t) > 1:
            short.update(t[1:])
    return short, long_


def check_segment(tokens: list[str]):
    cmd, args = tokens[0], tokens[1:]
    short, long_ = flags(args)
    sub = args[0] if args else ""

    if cmd == "rm":
        recursive = bool({"r", "R"} & short) or "recursive" in long_
        force = "f" in short or "force" in long_
        if recursive and force:
            return DENY, "Recursive force delete. If it's really needed, the user runs it themselves."
    if cmd == "git" and sub == "push":
        if "force" in long_ or "f" in short or any(a.startswith("+") for a in args[1:]):
            return DENY, "Force push rewrites shared history. Push a new commit instead."
    if cmd == "git" and sub == "reset" and "hard" in long_:
        return DENY, "git reset --hard throws away uncommitted work."
    if cmd == "git" and sub == "clean" and "f" in short:
        return ASK, "git clean -f deletes untracked files (uncommitted notes, new files)."
    if cmd == "git" and sub in ("checkout", "restore") and "." in args[1:]:
        return ASK, "This discards all unstaged changes in the working tree."
    return None


def check(command: str):
    command = strip_quoted_heredocs(command)
    # Protected paths: checked on the whole string, so redirections (`> file`) are covered too.
    if "docs/.answers" in command:
        return DENY, "docs/.answers/ is the sealed answer key: no shell access to it before Pass 6."
    if ".github/workflows" in command and re.search(r">|\btee\b|\bsed\s+-i|\b(mv|cp|rm|truncate)\b", command):
        return ASK, "Shell write to .github/workflows/. Workflow files run with repo secrets on GitHub."

    for tokens in segments(command):
        # Same check on the parsed words: bash joins quoted pieces ('.ans''wers') before running anything.
        if any(".answers" in t for t in tokens):
            return DENY, "docs/.answers/ is the sealed answer key: no shell access to it before Pass 6."
        hit = check_segment(tokens)
        if hit:
            return hit
    return None


def main() -> int:
    event = json.load(sys.stdin)
    hit = check(event.get("tool_input", {}).get("command", ""))
    if hit:
        decision, reason = hit
        print(json.dumps({
            "hookSpecificOutput": {
                "hookEventName": "PreToolUse",
                "permissionDecision": decision,
                "permissionDecisionReason": f"guard_bash: {reason}",
            }
        }))
    return 0


if __name__ == "__main__":
    sys.exit(main())
