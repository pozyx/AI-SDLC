#!/usr/bin/env python3
"""Where a work item stands, worked out from its files only: the phase indicator's single source of truth.

The work item is the folder docs/work/<issue#>-<slug>/ named by an issue number in the branch (4-tags, feat/4-tags).
Its phase is the first stage not done yet, or the last one done while the next stage's file doesn't exist yet:

  intent               intent.md missing or not approved
  intent ✓             intent approved, no spec.md yet (the spec hasn't started)
  spec, plan           the file's Status line doesn't say approved
  spec ✓               spec approved, no plan.md yet
  build                plan approved, no verify.md yet (build has no file of its own, so no "plan ✓")
  verify               verify.md not approved yet
  verify ✓             verify approved, no review.md yet
  review               review.md has no merge-approval line yet
  approval             team mode: review.md says the merge approval is on GitHub, and the branch isn't merged yet
  done                 solo: an "Approved for merge" line; team: the GitHub line, and the branch's last commit is in
                       origin/<default> as the last fetch saw it (review-work merges with --merge and then pulls)

"Approved" is a Status line starting with "approved" or "re-approved" (the rule writes "approved" for both; the
second is the likely slip, retro 2026-12-20).

A squash merge done by hand leaves a team item at "approval": its commits aren't in origin/<default>.

No gh call and no network, so the status line can run it after every message. Used by session_context.py (the
session title) and bin/sdlc-statusline.
"""
from __future__ import annotations

import glob
import os
import re
import subprocess

import sdlc_config

STAGES = ("intent", "spec", "plan")
APPROVED = re.compile(r"^Status:[ \t]*(re-)?approved\b", re.IGNORECASE | re.MULTILINE)
MERGE_OK = re.compile(r"^Approved for merge\b", re.IGNORECASE | re.MULTILINE)
ON_GITHUB = re.compile(r"^Merge approval:[ \t]*on GitHub\b", re.IGNORECASE | re.MULTILINE)


def branch(root: str) -> str:
    try:
        r = subprocess.run(["git", "branch", "--show-current"], cwd=root, capture_output=True, text=True, timeout=5)
        return r.stdout.strip() if r.returncode == 0 else ""
    except (OSError, subprocess.TimeoutExpired):
        return ""


def work_items(root: str, branch_name: str) -> list[str]:
    """The work-item folders an issue number in the branch's last segment names (4-tags -> docs/work/4-*)."""
    found = []
    for num in re.findall(r"(?<![a-z\d])(\d+)-", branch_name.split("/")[-1]):
        found += sorted(glob.glob(os.path.join(root, "docs", "work", f"{num}-*")))
    return [f for f in found if os.path.isdir(f)]


def _read(path: str) -> str | None:
    try:
        with open(path, encoding="utf-8") as f:
            return f.read()
    except OSError:
        return None


def merged(root: str, branch_name: str = "") -> bool:
    """Whether the branch's last commit is in origin/<default> (local refs only, as the last fetch left them)."""
    ref = f"refs/heads/{branch_name}" if branch_name else "HEAD"
    upstream = f"refs/remotes/origin/{sdlc_config.default_branch(root)}"
    try:
        r = subprocess.run(["git", "merge-base", "--is-ancestor", ref, upstream], cwd=root, capture_output=True,
                           timeout=5)
    except (OSError, subprocess.TimeoutExpired):
        return False
    return r.returncode == 0


def phase_of(folder: str, root: str | None = None, branch_name: str = "") -> str:
    """The phase of the work item in folder; root (the checkout) is needed only to see a team item merged."""
    for i, stage in enumerate(STAGES):
        text = _read(os.path.join(folder, f"{stage}.md"))
        if text is None:
            return f"{STAGES[i - 1]} ✓" if i else stage
        if not APPROVED.search(text):
            return stage
    verify = _read(os.path.join(folder, "verify.md"))
    if verify is None:
        return "build"
    if not APPROVED.search(verify):
        return "verify"
    review = _read(os.path.join(folder, "review.md"))
    if review is None:
        return "verify ✓"
    if MERGE_OK.search(review):
        return "done"
    if not ON_GITHUB.search(review):
        return "review"
    return "done" if root and merged(root, branch_name) else "approval"


def label(root: str, branch_name: str | None = None) -> str:
    """'[build] #37 due-date-filter' for the branch's work item, or '' when the branch has none."""
    name = branch(root) if branch_name is None else branch_name
    items = work_items(root, name)
    if not items:
        return ""
    folder = items[0]
    num, _, slug = os.path.basename(folder).partition("-")
    return f"[{phase_of(folder, root, name)}] #{num} {slug}"
