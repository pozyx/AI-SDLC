#!/usr/bin/env python3
"""Regression cases for the hook scripts: python3 .claude/hooks/test_hooks.py"""
import json
import os
import subprocess
import sys
import tempfile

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
    # Pass 4: only a write to the folder asks; reading it with a redirect elsewhere doesn't (false alarm on PR #33).
    ("grep -n claude .github/workflows/review.yml 2>/dev/null", None),
    ("cat .github/workflows/ci.yml > /tmp/ci.txt", None), ("cat .github/workflows/ci.yml >&2", None),
    ("cp .github/workflows/ci.yml /tmp/x", None), ("cp /tmp/x .github/workflows/ci.yml", "ask"),
    ("echo x > \".github/workflows/ci.yml\"", "ask"), ("echo x &>.github/workflows/ci.yml", "ask"),
    ("echo x | tee -a .github/workflows/ci.yml", "ask"), ("rm .github/workflows/ci.yml", "ask"),
    ("cd .github/workflows && echo x > ci.yml", "ask"), ("cd .github/workflows && ls 2>/dev/null", None),
    ("git checkout main -- .github/workflows/ci.yml", "ask"),
    # .claude/scripts/ is allowed to run without a prompt, so changing it asks.
    ("echo x >> .claude/scripts/pr_status.sh", "ask"), ("chmod +x .claude/scripts/pr_status.sh", "ask"),
    ("sed -i 's/a/b/' .claude/scripts/pr_status.sh", "ask"), (".claude/scripts/pr_status.sh 34 2>&1", None),
    # Review of that change: writes behind a wrapper, a variable target, cp -t, a partial cd.
    ("ls .github/workflows | xargs rm", "ask"), ("ls .github/workflows | xargs -I {} rm {}", "ask"),
    ("find .github/workflows -name '*.yml' -delete", "ask"), ("find .claude/scripts -exec chmod -x {} +", "ask"),
    ("find .github/workflows -name '*.yml'", None),
    ("bash -c \"rm .github/workflows/ci.yml\"", "ask"), ("sh -c 'echo x > .claude/scripts/a.sh'", "ask"),
    ("FOO=1 rm .github/workflows/ci.yml", "ask"), ("sudo rm .github/workflows/ci.yml", "ask"),
    ("env -u X rm .claude/scripts/a.sh", "ask"), ("nohup tee .claude/scripts/a.sh", "ask"),
    ("time cp x .github/workflows/ci.yml", "ask"), ("timeout 5 cp x .github/workflows/ci.yml", "ask"),
    ("git -C . checkout -- .github/workflows/ci.yml", "ask"), ("git -C . log -- .github/workflows", None),
    ("f=.github/workflows/ci.yml; echo x > $f", "ask"), ("f=.claude/scripts/a.sh; rm \"$f\"", "ask"),
    ("echo x > $HOME/notes.txt", None),
    ("cp -t .github/workflows ci.yml", "ask"), ("cp --target-directory=.claude/scripts a.sh", "ask"),
    ("cd .claude && echo x > scripts/a.sh", "ask"), ("cd .github && rm workflows/ci.yml", "ask"),
    ("cd .claude && cat scripts/pr_status.sh > /tmp/x", None),
    # Wrappers don't hide the deny rules either, and the answer key wins over an ask.
    ("sudo rm -rf bin", "deny"), ("bash -c 'git reset --hard'", "deny"),
    ("echo x > .github/workflows/ci.yml; cat docs/'.ans''wers'/x.md", "deny"),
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
    (f"{PROJECT}/.claude/scripts/pr_status.sh", "ask"),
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
for raw in ["not json", "{}", '{"tool_input": {"file_path": 42}}', '{"tool_input": {"file_path": "a\\u0000b"}}']:
    out = subprocess.run([sys.executable, os.path.join(HERE, "protect_paths.py")],
                         input=raw, capture_output=True, text=True).stdout
    got = json.loads(out)["hookSpecificOutput"]["permissionDecision"] if out.strip() else None
    failures += got != "deny"
    print("ok  " if got == "deny" else "FAIL", f"{str(got):5} Edit  (bad input) {raw}")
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


def worktree_cases():
    """Session started in the main checkout, work happens in a worktree below it (Pass 4)."""
    with tempfile.TemporaryDirectory() as tmp:
        main = os.path.realpath(os.path.join(tmp, "repo"))
        tree = os.path.join(main, ".claude", "worktrees", "wt")
        other = os.path.join(os.path.realpath(tmp), "other")

        def git(cwd, *args):
            subprocess.run(["git", "-c", "user.name=t", "-c", "user.email=t@example.invalid", *args],
                           cwd=cwd, check=True, capture_output=True)

        for repo, branch in ((main, "main"), (other, "other")):
            os.makedirs(repo)
            git(repo, "init", "-b", branch)
            git(repo, "commit", "--allow-empty", "-m", "x")
        git(main, "worktree", "add", "-b", "topic", tree)
        os.makedirs(os.path.join(tree, "src"))

        def hook(script, cwd, tool_input=None):
            return subprocess.run(
                [sys.executable, os.path.join(HERE, script)], capture_output=True, text=True,
                input=json.dumps({"cwd": cwd, "tool_input": tool_input or {}}),
                env={**os.environ, "CLAUDE_PROJECT_DIR": main},
            ).stdout

        for cwd, path, want in [
            (tree, f"{tree}/docs/.answers/x.md", "deny"), (tree, "docs/.answers/x.md", "deny"),
            (tree, f"{main}/docs/.answers/x.md", "deny"), (main, f"{tree}/docs/.answers/x.md", "deny"),
            (tree, f"{tree}/.github/workflows/ci.yml", "ask"), (tree, f"{tree}/src/a.cs", None),
            (f"{tree}/src", "../docs/.answers/x.md", "deny"),
        ]:
            out = hook("protect_paths.py", cwd, {"file_path": path})
            got = json.loads(out)["hookSpecificOutput"]["permissionDecision"] if out.strip() else None
            yield got == want, f"{str(got):5} Tree  {path.replace(tmp, '')} (cwd {cwd.replace(tmp, '')})"

        for cwd, want in [(tree, "topic"), (f"{tree}/src", "topic"), (main, "main"), (other, "main")]:
            yield f"- Branch: {want};" in hook("session_context.py", cwd), f"{want:5} Start {cwd.replace(tmp, '')}"

        # stop_tests and format_cs run dotnet, so only the folder they pick is checked.
        sys.path.insert(0, HERE)
        import worktree
        before = os.environ.get("CLAUDE_PROJECT_DIR")
        os.environ["CLAUDE_PROJECT_DIR"] = main
        try:
            for cwd, want in [(tree, tree), (f"{tree}/src", tree), (main, main), (other, main), (tmp, main)]:
                yield worktree.work_root({"cwd": cwd}) == want, f"      Root  {cwd.replace(tmp, '') or '(outside)'}"
            got = worktree.locate({"cwd": main}, f"{tree}/src/a.cs")
            yield got == (tree, f"{tree}/src/a.cs"), "      File  worktree file, cwd main"
        finally:
            if before is None:
                del os.environ["CLAUDE_PROJECT_DIR"]
            else:
                os.environ["CLAUDE_PROJECT_DIR"] = before


FAKE_GH = r"""#!/usr/bin/env bash
# Fake gh for pr_status.sh. FAKE_GH_MODE picks what `gh pr checks` says; everything else is canned.
case "$1 $2" in
  "pr checks")
    if [[ " $* " == *" --json "* ]]; then [[ $FAKE_GH_MODE == fail ]] && echo 222; exit 0; fi
    case $FAKE_GH_MODE in
      green) [[ " $* " == *" --watch "* ]] && exit 0; printf 'build\tpass\t1s\thttps://x/job/111\t\n'; exit 0 ;;
      fail) printf 'build\tfail\t1s\thttps://x/job/222\t\n'; exit 1 ;;
      pending|slow) [[ " $* " == *" --watch "* ]] && sleep 30; printf 'build\tpending\t0\thttps://x/job/333\t\n'; exit 8 ;;
      nochecks) echo "no checks reported on the 'b' branch" >&2; exit 1 ;;
      noauth) echo "To get started with GitHub CLI, please run:  gh auth login" >&2; exit 4 ;;
    esac ;;
  "pr view") [[ " $* " == *headRefOid* ]] && echo abc1234 || echo "--- claude at t"; echo "Review text" ;;
  "repo view") echo owner/repo ;;
  "run view") echo "FAILED LOG LINE" ;;
  "api repos/owner/repo/pulls/7/comments") echo "--- claude on a.cs:3" ;;
esac
"""


def pr_status_cases():
    """pr_status.sh against a fake gh, with the waits shortened (review of the first version, Pass 4)."""
    script = os.path.join(PROJECT, ".claude", "scripts", "pr_status.sh")
    with tempfile.TemporaryDirectory() as tmp:
        with open(os.path.join(tmp, "gh"), "w") as f:
            f.write(FAKE_GH)
        os.chmod(os.path.join(tmp, "gh"), 0o755)
        env = {**os.environ, "PATH": f"{tmp}:{os.environ['PATH']}",
               "PR_STATUS_TIMEOUT": "3", "PR_STATUS_FIRST_WAIT": "1", "PR_STATUS_POLL": "1"}
        for mode, args, code, text in [
            ("green", ["7"], 0, "Review text"), ("green", ["7", "--now"], 0, "claude on a.cs:3"),
            ("fail", ["7"], 1, "FAILED LOG LINE"), ("pending", ["7", "--now"], 8, "still running"),
            ("slow", ["7"], 2, "Timed out"), ("nochecks", ["7"], 2, "No checks listed"),
            ("noauth", ["7"], 2, "gh auth login"), ("green", ["x"], 2, "usage"),
        ]:
            run = subprocess.run([script, *args], capture_output=True, text=True, timeout=30,
                                 env={**env, "FAKE_GH_MODE": mode})
            out = run.stdout + run.stderr
            yield run.returncode == code and text in out, f"{run.returncode:<5} PR    {mode} {' '.join(args)}"


def review_gate_cases():
    """review_record.py records the reviewed commit; review_gate.py holds `gh pr create` until it covers the branch (Pass 4)."""
    with tempfile.TemporaryDirectory() as tmp:
        repo = os.path.realpath(os.path.join(tmp, "repo"))
        tree = os.path.join(repo, ".claude", "worktrees", "wt")
        os.makedirs(repo)

        def git(cwd, *args):
            r = subprocess.run(["git", "-c", "user.name=t", "-c", "user.email=t@example.invalid", *args],
                               cwd=cwd, capture_output=True, text=True)
            if r.returncode:
                raise RuntimeError(f"git {' '.join(args)}: {r.stderr}{r.stdout}")
            return r.stdout.strip()

        def commit(cwd, path):
            os.makedirs(os.path.dirname(os.path.join(cwd, path)), exist_ok=True)
            with open(os.path.join(cwd, path), "a") as f:
                f.write("x\n")
            git(cwd, "add", path)
            git(cwd, "commit", "-m", path)

        def run(script, event):
            return subprocess.run([sys.executable, os.path.join(HERE, script)], capture_output=True, text=True,
                                  input=json.dumps(event), env={**os.environ, "CLAUDE_PROJECT_DIR": repo}).stdout

        def gate(command, cwd=repo):
            out = run("review_gate.py", {"cwd": cwd, "tool_name": "Bash", "tool_input": {"command": command}})
            return json.loads(out)["hookSpecificOutput"]["permissionDecision"] if out.strip() else None

        def review(cwd=repo, sha=None, report=None, field=False):
            """A code-reviewer stop. The report sits in its transcript as the hand-back call, as seen live."""
            sha = sha or git(cwd, "rev-parse", "HEAD")
            text = report if report is not None else f"No bugs found.\n\nReviewed commit: {sha}"
            event = {"cwd": cwd, "hook_event_name": "SubagentStop", "agent_type": "code-reviewer"}
            if field:
                event["last_assistant_message"] = text
            else:
                transcript = os.path.join(tmp, "agent.jsonl")
                with open(transcript, "w") as f:
                    f.write(json.dumps({"type": "assistant", "message": {"content": [
                        {"type": "tool_use", "name": "Bash", "input": {"command": "git rev-parse HEAD"}}]}}) + "\n")
                    f.write(json.dumps({"type": "assistant", "message": {"content": [
                        {"type": "tool_use", "name": "SubagentHandback", "input": {"message": text}}]}}) + "\n")
                event["agent_transcript_path"] = transcript
            run("review_record.py", event)

        git(repo, "init", "-b", "main")
        commit(repo, "src/a.cs")
        git(repo, "switch", "-c", "31-x")
        commit(repo, "src/a.cs")
        pr = "gh pr create --title t --body-file b.md"
        yield gate(pr) == "deny", "deny  Gate  no review recorded"
        yield gate("git status") is None, "None  Gate  other commands pass"
        for cmd in ["git commit -m 'gate: hold gh pr create'", "cat >> n.md <<'EOF'\nthen gh pr create\nEOF",
                    "python3 - <<'EOF'\nprint('$(gh pr create)')\nEOF"]:
            yield gate(cmd) is None, f"None  Gate  only mentioned: {cmd.splitlines()[0]}"
        review(report="Probe done.")
        yield gate(pr) == "deny", "deny  Gate  reply without 'Reviewed commit:' (probe, crash)"
        review(sha="0" * 40)
        yield gate(pr) == "deny", "deny  Gate  stated commit doesn't exist"
        review(field=True)
        yield gate(pr) is None, "None  Gate  reviewed HEAD (report in the event field)"
        # From here the branch is reviewed, so a deny can only come from the form of the line (review of de613f9).
        yield gate("gh pr create --title 'Fix: a && b' --body-file b.md") is None, "None  Gate  operators inside quotes"
        yield gate("cd src && gh pr create --fill") is None, "None  Gate  plain cd into the repo"
        yield gate("gh pr create --title x --body \"\"") is None, "None  Gate  empty argument"
        yield gate("gh pr create --title 'Fix `parser`, costs $5' --body-file b.md") is None, "None  Gate  $ and ` in single quotes"
        for cmd in ["gh pr create --title \"Costs $5\"", "gh pr create --title \"Fix `parser`\"",
                    "env GH_PROMPT_DISABLED=1 gh pr create --fill",
                    "if true; then gh pr create --fill; fi", "! gh pr create", "{ gh pr create; }",
                    "echo \"$(gh pr create --fill)\"", "bash -c 'gh pr create --fill'", "gh pr create \"unclosed"]:
            yield gate(cmd) == "deny", f"deny  Gate  not the simple form: {cmd}"
        for cmd in [f"{pr} 2>&1", f"{pr} | cat", f"{pr}; echo done", f"git push && {pr}",
                    "gh pr create --title \"$(cat t)\"", f"cd - && {pr}", f"cd ~ && {pr}", f"pushd src && {pr}"]:
            yield gate(cmd) == "deny", f"deny  Gate  not on its own: {cmd}"
        os.makedirs(os.path.join(tmp, "elsewhere"))
        yield gate(f"cd {tmp}/elsewhere && {pr}") == "deny", "deny  Gate  cd outside the repository"
        yield gate(f"cd nowhere && {pr}") == "deny", "deny  Gate  cd into a folder that doesn't exist"
        yield gate(f"GH_REPO=other/repo {pr}") == "deny", "deny  Gate  GH_REPO"
        yield gate(f"GH_PROMPT_DISABLED=1 {pr}") is None, "None  Gate  harmless VAR= prefix"
        for flag in ["-Rother/repo", "-R=other/repo", "--repo=other/repo"]:
            yield gate(f"{pr} {flag}") == "deny", f"deny  Gate  {flag}"
        for text in ["Plain text report.\n\nReviewed commit: SHA", "String content.\nReviewed commit: SHA"]:
            git(repo, "commit", "--allow-empty", "-m", "bump")
            sha = git(repo, "rev-parse", "HEAD")
            transcript = os.path.join(tmp, "plain.jsonl")
            content = text.replace("SHA", sha)
            with open(transcript, "w") as f:
                part = content if text.startswith("String") else [{"type": "text", "text": content}]
                f.write(json.dumps({"type": "assistant", "message": {"content": part}}) + "\n")
            run("review_record.py", {"cwd": repo, "agent_type": "code-reviewer", "agent_transcript_path": transcript})
            stored = json.load(open(git(repo, "rev-parse", "--path-format=absolute", "--git-common-dir")
                                    + "/claude-reviewed.json"))["31-x"]
            yield stored == sha, f"      Rec   report as {text.split()[0].lower()} text"
        commit(repo, "docs/work/31-x/verify.md")
        yield gate(pr) is None, "None  Gate  docs-only commit after the review"
        commit(repo, "src/move.cs")
        review()
        git(repo, "mv", "src/move.cs", "docs/move.cs")
        git(repo, "commit", "-m", "move")
        yield gate(pr) == "deny", "deny  Gate  file moved from src/ into docs/"
        review()
        before = git(repo, "rev-parse", "HEAD")
        commit(repo, "tests/b.cs")
        yield gate(pr) == "deny", "deny  Gate  test changed after the review"
        review(sha=before)
        yield gate(pr) == "deny", "deny  Gate  commit made while the review ran (reviewer states the older one)"
        review()
        yield gate(pr) is None, "None  Gate  reviewed again"
        git(repo, "switch", "-q", "main")
        commit(repo, "src/main-only.cs")
        git(repo, "switch", "-q", "31-x")
        git(repo, "merge", "-q", "--no-edit", "main")
        yield gate(pr) is None, "None  Gate  main merged in: not the branch's own work"
        commit(repo, "src/d.cs")
        review()
        git(repo, "commit", "--amend", "-m", "amended")
        yield gate(pr) == "deny", "deny  Gate  reviewed commit amended away"
        review()
        yield gate("gh pr create --repo other/repo --fill") == "deny", "deny  Gate  --repo another repository"
        git(repo, "branch", "33-never-reviewed")
        yield gate("gh pr create --head 33-never-reviewed") == "deny", "deny  Gate  --head names an unreviewed branch"
        yield gate("gh pr create -H33-never-reviewed") == "deny", "deny  Gate  -H attached to the value"
        yield gate("gh pr create --head=me:31-x") is None, "None  Gate  --head owner:branch, reviewed"
        git(repo, "worktree", "add", "-b", "32-y", tree)
        commit(tree, "src/c.cs")
        yield gate(pr, tree) == "deny", "deny  Gate  other branch in a worktree has no review"
        yield gate(f"cd {tree} && {pr}") == "deny", "deny  Gate  cd into that worktree first"
        review(tree)
        yield gate(pr, tree) is None and gate(pr) is None, "None  Gate  review in a worktree, both branches pass"
        yield gate(f"cd {tree} && {pr}") is None, "None  Gate  cd into the reviewed worktree"
        git(repo, "switch", "-q", "--detach")
        yield gate(pr) == "deny", "deny  Gate  detached HEAD"
        git(repo, "switch", "-q", "31-x")
        state = git(repo, "rev-parse", "--path-format=absolute", "--git-common-dir") + "/claude-reviewed.json"
        with open(state, "w") as f:
            f.write("not json")
        yield gate(pr) == "deny", "deny  Gate  record file corrupt"

for ok, label in [*worktree_cases(), *pr_status_cases(), *review_gate_cases()]:
    failures += not ok
    print("ok  " if ok else "FAIL", label)
print(f"{failures} failure(s)")
sys.exit(1 if failures else 0)
