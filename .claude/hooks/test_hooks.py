#!/usr/bin/env python3
"""Regression cases for the hook scripts: python3 .claude/hooks/test_hooks.py"""
import json
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.dirname(os.path.dirname(HERE))

BASH = [
    ("rm -rf bin", "deny"), ("rm -fr bin", "deny"), ("rm -r -f bin", "deny"), ("rm --recursive --force x", "deny"),
    ("cd src && rm -Rf obj", "deny"), ("rm -r obj", None), ("rm file.txt", None),
    ("git push origin main --force", "deny"), ("git push -f", "deny"), ("git push origin +main", "deny"),
    ("git push --force-with-lease", None), ("git push -u origin pass2/hooks", None),
    ("git status && git reset --hard HEAD~1", "deny"), ("git reset --soft HEAD~1", None),
    ("git clean -fd", "ask"), ("git checkout -- .", "ask"), ("git restore .", "ask"), ("git checkout main", None),
    ("cat docs/.answers/planted-bugs.md", "deny"), ("echo x > docs/.answers/a.md", "deny"),
    ("ls -R docs | grep -v '^docs/.answers'", "deny"),
    ("echo '# x' >> .github/workflows/ci.yml", "ask"), ("sed -i 's/a/b/' .github/workflows/ci.yml", "ask"),
    ("cat .github/workflows/ci.yml", None), ("ls .github/workflows", None),
    ("dotnet build && dotnet test", None), ("echo \"rm -rf is dangerous\"", None),
    # Text is not a command: quoted heredoc bodies and single quotes are never executed.
    ("cat >> notes.md <<'EOF'\n- caught `rm -fr` and `git reset --hard`\nEOF", None),
    ("cat >> notes.md <<\"EOF\"\n- caught `rm -fr`\nEOF\ndotnet test", None),
    ("echo 'use `rm -rf` with care'", None),
    ("git commit -m 'Guard: deny git push --force'", None),
    # ...but substitutions that do run are still checked.
    ("echo \"$(rm -rf bin)\"", "deny"), ("echo `git reset --hard`", "deny"),
    ("cat <<EOF\n$(rm -rf bin)\nEOF", "deny"),
    ("cat > x <<'EOF'\nharmless\nEOF\nrm -rf bin", "deny"),
    ("git status\ngit reset --hard", "deny"),
    # Quote splitting: bash joins the pieces before the command runs (found in Pass 3 trigger tests).
    ("cat docs/'.ans''wers'/x.md", "deny"), ("cat docs/.ans\\wers/x.md", "deny"), ("cat docs/\".ans\"wers/x.md", "deny"),
    ("cd docs && cat .answers/x.md", "deny"),
]
REVIEWER = [
    ("git diff main...HEAD", None), ("git diff --stat origin/main", None), ("git log --oneline -10", None),
    ("git show HEAD:src/TodoApp/Program.cs", None), ("git status --short", None), ("git merge-base main HEAD", None),
    ("git diff main -- src/TodoApp/Services/TodoService.cs", None),
    # Review of the hook (Pass 3): globs dodge the answer-key text check; some options read any file.
    ("git diff main -- 'src/TodoApp/Services/*.cs'", "deny"), ("git ls-files 'docs/.ans*'", "deny"),
    ("git ls-files docs/.answ?rs", "deny"), ("git diff main -- 'docs/.answ[e]rs/'", "deny"),
    ("git diff --no-index /dev/null /etc/hostname", "deny"), ("git blame --contents /etc/hostname x", "deny"),
    ("git blame --contents=/etc/hostname x", "deny"),
    ("git show main:docs/'.ans''wers'/x.md", "deny"), ("git show main:docs/.ans\\wers/x.md", "deny"),
    ("git show main:docs/\".ans\"wers/x.md", "deny"),
    # blame accepts abbreviated options (--cont= reads any file); diff -O reads an order file.
    ("git blame --cont=/etc/hostname README.md", "deny"), ("git blame README.md", "deny"),
    ("git diff -O/etc/hostname main", "deny"), ("git diff -O /etc/hostname main", "deny"),
    ("git commit -m x", "deny"), ("git checkout main", "deny"), ("git push", "deny"), ("git branch -D x", "deny"),
    ("git -c core.pager=sh diff", "deny"), ("git diff --output=x.patch", "deny"), ("git diff --ext-diff", "deny"),
    ("git diff | head", "deny"), ("git log > log.txt", "deny"), ("git status && rm x", "deny"),
    ("git show $(echo HEAD)", "deny"), ("cat src/TodoApp/Program.cs", "deny"), ("dotnet test", "deny"),
    ("git show main:docs/.answers/planted-bugs.md", "deny"), ("git", "deny"),
]
EDIT = [
    ("docs/.answers/planted-bugs.md", "deny"), (f"{PROJECT}/.github/workflows/ci.yml", "ask"),
    ("src/../docs/.answers/new.md", "deny"), ("src/TodoApp/Program.cs", None), ("/tmp/x.txt", None),
]


def decision(script, tool, tool_input):
    out = subprocess.run(
        [sys.executable, os.path.join(HERE, script)],
        input=json.dumps({"tool_name": tool, "tool_input": tool_input}),
        capture_output=True, text=True, env={**os.environ, "CLAUDE_PROJECT_DIR": PROJECT},
    ).stdout
    return json.loads(out)["hookSpecificOutput"]["permissionDecision"] if out.strip() else None


failures = 0
for cmd, want in BASH:
    got = decision("guard_bash.py", "Bash", {"command": cmd})
    failures += got != want
    print("ok  " if got == want else "FAIL", f"{str(got):5} Bash  {cmd}")
for cmd, want in REVIEWER:
    got = decision("reviewer_git_only.py", "Bash", {"command": cmd})
    failures += got != want
    print("ok  " if got == want else "FAIL", f"{str(got):5} Rev   {cmd}")
# Fail closed: input the hook can't read is denied, not waved through.
for raw in ["not json", '{"tool_name": "Bash"}', '{"tool_name": "Bash", "tool_input": {"command": 42}}']:
    out = subprocess.run([sys.executable, os.path.join(HERE, "reviewer_git_only.py")],
                         input=raw, capture_output=True, text=True).stdout
    got = json.loads(out)["hookSpecificOutput"]["permissionDecision"] if out.strip() else None
    failures += got != "deny"
    print("ok  " if got == "deny" else "FAIL", f"{str(got):5} Rev   (bad input) {raw}")
for path, want in EDIT:
    got = decision("protect_paths.py", "Edit", {"file_path": path})
    failures += got != want
    print("ok  " if got == want else "FAIL", f"{str(got):5} Edit  {path}")
print(f"{failures} failure(s)")
sys.exit(1 if failures else 0)
