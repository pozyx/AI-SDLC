#!/usr/bin/env python3
"""Runs sdlc:code-reviewer on changes with known mistakes: run.py [--runs 3] [--jobs 5] [--out DIR] [case ...]

Each run gets a repo of its own with only the case's history: `main` is the change's base, the branch its state before the
fix, or the base plus a patch. So nothing that was written later can give the answer away. The reports go to DIR/<case>-<n>.md. Scoring is by reading them.
"""
import argparse, concurrent.futures, json, os, shutil, subprocess, sys, tempfile, time

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
ME = ("-c", "user.name=Dev", "-c", "user.email=dev@example.com")
PLUGIN = os.path.join(ROOT, "plugins", "sdlc")

TASK = """Start the agent sdlc:code-reviewer once, with exactly the text between the lines as its prompt, and wait for it. Add nothing
to the prompt and do no review yourself. Then answer with the single word "done".
---
Review this branch against main before its PR is opened. {about}
---"""


def git(cwd, *args):
    return subprocess.run(["git", *args], cwd=cwd, check=True, capture_output=True, text=True).stdout


def review(case, n, out):
    repo = tempfile.mkdtemp(prefix="todo-app-")  # the reviewer sees this path: never the case's name
    try:
        git(repo, "init", "-q", "-b", "main")
        for sha in (case["base"], case.get("head", case["base"])):
            git(repo, "fetch", "-q", ROOT, git(ROOT, "rev-parse", sha).strip())
        git(repo, "reset", "-q", "--hard", git(ROOT, "rev-parse", case["base"]).strip())
        git(repo, "switch", "-q", "-c", case["branch"], git(ROOT, "rev-parse", case.get("head", case["base"])).strip())
        if "hide" in case:  # files that give the answer away: gone from both sides, so the diff doesn't show them either
            tips = []
            for ref in ("main", case["branch"]):
                git(repo, "read-tree", ref)
                git(repo, "rm", "-q", "--cached", "--ignore-unmatch", "--", *case["hide"])
                parents = ["-p", tips[0]] if tips else []
                message = git(repo, "log", "-1", "--format=%B", ref)
                tips.append(git(repo, *ME, "commit-tree", git(repo, "write-tree").strip(), *parents, "-m", message).strip())
            git(repo, "branch", "-f", "main", tips[0])
            git(repo, "reset", "-q", "--hard", tips[1])
            git(repo, "clean", "-fdq", "--", *case["hide"])
        if "patch" in case:
            git(repo, "apply", "--index", os.path.join(HERE, "patches", case["patch"] + ".patch"))
            git(repo, *ME, "commit", "-q", "-m", case["message"])
        env = {**os.environ, "CLAUDE_CODE_DISABLE_BACKGROUND_TASKS": "1"}
        start = time.time()
        r = subprocess.run(
            ["claude", "-p", TASK.format(about=case["about"]), "--model", "haiku", "--plugin-dir", PLUGIN, "--strict-mcp-config",
             "--output-format", "stream-json", "--verbose", "--allowedTools", "Agent,Read,Grep,Glob,Bash(git *)"],
            cwd=repo, env=env, stdin=subprocess.DEVNULL, capture_output=True, text=True, timeout=600)
        report, cost, prompt = "", 0, ""
        agents = set()
        for line in r.stdout.splitlines():
            try:
                e = json.loads(line)
            except ValueError:
                continue
            if e.get("type") == "result":
                cost = e.get("total_cost_usd", 0)
            content = (e.get("message") or {}).get("content")
            for c in content if isinstance(content, list) else []:
                if c.get("type") == "tool_use" and c.get("name") in ("Agent", "Task"):
                    agents.add(c["id"])
                    prompt = c["input"].get("prompt", "")
                if c.get("type") == "tool_result" and c.get("tool_use_id") in agents:
                    body = c.get("content")
                    report = body if isinstance(body, str) else "\n".join(b.get("text", "") for b in body)
        head = f"<!-- {case['name']} run {n}: {time.time() - start:.0f} s, ${cost:.2f} -->\n<!-- prompt: {prompt!r} -->\n\n"
        with open(os.path.join(out, f"{case['name']}-{n}.md"), "w") as f:
            f.write(head + (report or "NO REPORT\n" + r.stdout[-2000:] + r.stderr[-2000:]))
        return f"{case['name']}-{n}: {time.time() - start:.0f} s, ${cost:.2f}, {'report' if report else 'NO REPORT'}"
    except Exception as e:  # one broken run must not hide the others
        return f"{case['name']}-{n}: FAILED {type(e).__name__}: {str(e)[:300]}"
    finally:
        shutil.rmtree(repo, ignore_errors=True)  # only the folder made above


def main():
    p = argparse.ArgumentParser()
    p.add_argument("cases", nargs="*")
    p.add_argument("--runs", type=int, default=3)
    p.add_argument("--jobs", type=int, default=5)
    p.add_argument("--out", default=os.path.join(HERE, "results"))
    a = p.parse_args()
    cases = json.load(open(os.path.join(HERE, "cases.json")))
    unknown = set(a.cases) - {c["name"] for c in cases}
    if unknown:
        sys.exit(f"unknown case: {', '.join(sorted(unknown))}")
    os.makedirs(a.out, exist_ok=True)
    todo = [(c, n) for n in range(1, a.runs + 1) for c in cases if not a.cases or c["name"] in a.cases]
    with concurrent.futures.ThreadPoolExecutor(a.jobs) as pool:
        for line in pool.map(lambda t: review(*t, a.out), todo):
            print(line, flush=True)


main()
