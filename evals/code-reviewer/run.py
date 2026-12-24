#!/usr/bin/env python3
"""Runs sdlc:code-reviewer on changes with known mistakes: run.py [--runs 3] [--jobs 5] [--out DIR] [case ...]

Each run gets a repo of its own with only the case's history: `main` is the change's base, the branch its state before the
fix, or the base plus a patch. So nothing that was written later can give the answer away. The reports go to DIR/<case>-<n>.md. Scoring is by reading them.
"""
import argparse, concurrent.futures, json, os, shutil, subprocess, sys, tempfile, time

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
ME = ("-c", "user.name=Dev", "-c", "user.email=dev@example.com")
# By default the plugin's checkout next to this repo's main one, also when this runs in a worktree.
MAIN = os.path.dirname(subprocess.run(["git", "rev-parse", "--path-format=absolute", "--git-common-dir"], cwd=ROOT, check=True,
                                      capture_output=True, text=True).stdout.strip())
PLUGIN = os.path.join(os.path.dirname(MAIN), "ai-sdlc-plugin", "plugins", "sdlc")
SEALED = json.load(open(os.path.join(ROOT, ".claude", "sdlc.json"))).get("sealedPaths", [])

TASK = """Start the agent sdlc:code-reviewer once, with exactly the text between the lines as its prompt, and wait for it. Add nothing
to the prompt and do no review yourself. Then answer with the single word "done".
---
Review this branch against main before its PR is opened. {about}
---"""


def git(cwd, *args):
    return subprocess.run(["git", *args], cwd=cwd, check=True, capture_output=True, text=True).stdout


def review(case, n, out, plugin, version):
    repo = tempfile.mkdtemp(prefix="todo-app-")  # the reviewer sees this path: never the case's name
    try:
        git(repo, "init", "-q")
        base, head = (git(ROOT, "rev-parse", sha).strip() for sha in (case["base"], case.get("head", case["base"])))
        for sha in (base, head):
            git(repo, "fetch", "-q", ROOT, sha)
        # Two new commits, base and change, without the files that give the answer away and without the sealed ones.
        gone = case.get("hide", []) + SEALED
        tips = []
        for sha in (base, head):
            git(repo, "read-tree", sha)
            if gone:
                git(repo, "rm", "-rq", "--cached", "--ignore-unmatch", "--", *gone)
            if "patch" in case and tips:
                git(repo, "apply", "--cached", os.path.join(HERE, "patches", case["patch"] + ".patch"))
            message = (tips and case.get("message")) or git(repo, "log", "-1", "--format=%s", sha)
            parent = ["-p", tips[0]] if tips else []
            tips.append(git(repo, *ME, "commit-tree", git(repo, "write-tree").strip(), *parent, "-m", message).strip())
        git(repo, "read-tree", "--empty")
        git(repo, "branch", "main", tips[0])
        git(repo, "switch", "-q", "-c", case["branch"], tips[1])
        # Nothing may lead back to this checkout or to the original commits.
        os.remove(os.path.join(repo, ".git", "FETCH_HEAD"))
        git(repo, "reflog", "expire", "--expire=now", "--all")
        git(repo, "gc", "-q", "--prune=now")
        env = {**os.environ, "CLAUDE_CODE_DISABLE_BACKGROUND_TASKS": "1"}
        start = time.time()
        r = subprocess.run(
            ["claude", "-p", TASK.format(about=case["about"]), "--model", "haiku", "--plugin-dir", plugin, "--strict-mcp-config",
             "--output-format", "stream-json", "--verbose", "--allowedTools", "Agent,Read,Grep,Glob,Bash(git *)"],
            cwd=repo, env=env, stdin=subprocess.DEVNULL, capture_output=True, text=True, timeout=600)
        report, cost, prompt, models = "", 0, "", []
        agents = set()
        for line in r.stdout.splitlines():
            try:
                e = json.loads(line)
            except ValueError:
                continue
            if e.get("type") == "result":
                cost = e.get("total_cost_usd", 0)
                models = sorted(e.get("modelUsage", {}))
            content = (e.get("message") or {}).get("content")
            for c in content if isinstance(content, list) else []:
                if c.get("type") == "tool_use" and c.get("name") in ("Agent", "Task"):
                    agents.add(c["id"])
                    prompt = c["input"].get("prompt", "")
                if c.get("type") == "tool_result" and c.get("tool_use_id") in agents:
                    body = c.get("content")
                    report = body if isinstance(body, str) else "\n".join(b.get("text", "") for b in body)
        head = f"<!-- {case['name']} run {n}: {time.time() - start:.0f} s, ${cost:.2f}, sdlc {version}, {', '.join(models)} -->\n<!-- prompt: {prompt!r} -->\n\n"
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
    p.add_argument("--plugin", default=PLUGIN, help="the plugin's folder")
    p.add_argument("--out", default=os.path.join(HERE, "results"))
    a = p.parse_args()
    cases = json.load(open(os.path.join(HERE, "cases.json")))
    unknown = set(a.cases) - {c["name"] for c in cases}
    if unknown:
        sys.exit(f"unknown case: {', '.join(sorted(unknown))}")
    manifest = os.path.join(a.plugin, ".claude-plugin", "plugin.json")
    if not os.path.exists(manifest):
        sys.exit(f"no plugin in {a.plugin}: clone pozyx/ai-sdlc-plugin next to this repo, or use --plugin")
    version = json.load(open(manifest))["version"]
    os.makedirs(a.out, exist_ok=True)
    todo = [(c, n) for n in range(1, a.runs + 1) for c in cases if not a.cases or c["name"] in a.cases]
    missing = 0
    with tempfile.TemporaryDirectory(prefix="plugin-") as tmp, concurrent.futures.ThreadPoolExecutor(a.jobs) as pool:
        plugin = os.path.join(tmp, "sdlc")  # a copy: its path must not lead a reviewer to the cases
        shutil.copytree(a.plugin, plugin, ignore=shutil.ignore_patterns("evals", "tests", "__pycache__"))
        for line in pool.map(lambda t: review(*t, a.out, plugin, version), todo):
            print(line, flush=True)
            missing += not line.endswith(", report")
    sys.exit(f"{missing} run(s) without a report" if missing else 0)


main()
