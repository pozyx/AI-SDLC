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


WORKFLOWS = ".github/workflows"
PROTECTED_SCRIPTS = ".claude/scripts"
# `>`, `>>`, `2>`, `&>`, `>|` and the word after it; `>&2` (to another stream) isn't a file.
REDIRECT = re.compile(r"(?:\d|&)?>>?\|?\s*(?!&)(['\"]?)([^\s;&|<>()'\"]+)\1")
HARMLESS_TARGETS = {"/dev/null", "/dev/stdout", "/dev/stderr"}
# Commands that change the files they name (cp and install only change the last one).
WRITERS = {"tee", "mv", "rm", "truncate", "chmod", "ln", "touch", "mkdir", "rmdir"}


def protected(text: str) -> bool:
    return WORKFLOWS in text or PROTECTED_SCRIPTS in text


def writes_protected(command: str) -> bool:
    """True when the command may write to a workflow file or to .claude/scripts/; reading them is fine."""
    parsed = segments(command)
    # After `cd` into a protected folder, every write lands there, whatever it names.
    inside = any(t[0] == "cd" and len(t) > 1 and protected(t[1].rstrip("/") + "/") for t in parsed)
    for _, target in REDIRECT.findall(command):
        if target not in HARMLESS_TARGETS and (inside or protected(target)):
            return True
    for tokens in parsed:
        cmd, args = tokens[0], tokens[1:]
        if cmd in WRITERS or (cmd == "sed" and any(a.startswith("-i") or a.startswith("--in-place") for a in args)):
            named = args
        elif cmd in ("cp", "install", "rsync") and args:
            named = args[-1:]
        elif cmd == "git" and args[:1] and args[0] in ("checkout", "restore", "rm", "mv"):
            named = args
        else:
            continue
        if inside or any(protected(a) for a in named):
            return True
    return False


def check(command: str):
    command = strip_quoted_heredocs(command)
    # Protected paths: checked on the whole string, so redirections (`> file`) are covered too.
    if "docs/.answers" in command:
        return DENY, "docs/.answers/ is the sealed answer key: no shell access to it before Pass 6."
    if writes_protected(command):
        return ASK, ("Shell write to .github/workflows/ or .claude/scripts/. Workflow files run with repo secrets on GitHub; "
                     "the scripts are allowed to run without a prompt.")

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
