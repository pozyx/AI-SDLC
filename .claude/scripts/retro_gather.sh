#!/usr/bin/env bash
# Read-only: collect the facts a /retro starts from, for the period since a date.
#   .claude/scripts/retro_gather.sh             since the newest record in docs/retros/ (all history if there is none)
#   .claude/scripts/retro_gather.sh <YYYY-MM-DD>
# Prints: the period, the open process-log lines, PRs merged since, work items and their review.md files touched since,
# commits to the process files (CLAUDE.md, .claude/, docs/process-log.md), and the auto-memory files.
# Allowed to run without a permission prompt (/retro's allowed-tools), so it must only ever read.
# The hooks ask before any change to this folder.
set -uo pipefail

root=$(git rev-parse --show-toplevel) || exit 2
cd "$root" || exit 2

since="${1:-}"
if [[ -n "$since" && ! "$since" =~ ^[0-9]{4}-[0-9]{2}-[0-9]{2}$ ]]; then
  echo "usage: $0 [YYYY-MM-DD]" >&2
  exit 2
fi
if [[ -z "$since" ]]; then
  last=$(ls docs/retros/*.md 2>/dev/null | sed -n 's#.*/\([0-9]\{4\}-[0-9]\{2\}-[0-9]\{2\}\)[^/]*\.md$#\1#p' | sort | tail -1)
  since="${last:-1970-01-01}"
fi

echo "## Period"
echo "since $since (until $(date +%F)), branch $(git branch --show-current)"

echo
echo "## Open process-log lines (docs/process-log.md)"
if [[ -f docs/process-log.md ]]; then
  grep -E '^- [0-9]{4}-' docs/process-log.md || echo "(none)"
else
  echo "(no docs/process-log.md)"
fi

echo
echo "## PRs merged since $since"
gh pr list --state merged --search "merged:>=$since" --limit 100 \
  --json number,title,mergedAt --template '{{range .}}#{{.number}}  {{.mergedAt}}  {{.title}}{{"\n"}}{{end}}' 2>&1 \
  || echo "(gh failed)"

echo
echo "## Work items touched since $since (and their review.md)"
items=$(git log --since="$since" --name-only --format= -- docs/work | sed -n 's#^docs/work/\([0-9][^/]*\)/.*#\1#p' | sort -u)
if [[ -z "$items" ]]; then
  echo "(none)"
else
  for i in $items; do
    r="docs/work/$i/review.md"
    if [[ -f "$r" ]]; then echo "$i  -> $r"; else echo "$i  (no review.md)"; fi
  done
fi

echo
echo "## Commits to the process since $since"
git log --since="$since" --format='%h %ad %s' --date=short -- CLAUDE.md '*/CLAUDE.md' .claude docs/process-log.md \
  | head -60

echo
echo "## Auto memory"
# Shared by all worktrees: the folder is named after the main checkout, every non-alphanumeric character as "-".
main=$(dirname "$(git rev-parse --path-format=absolute --git-common-dir)")
mem="$HOME/.claude/projects/$(printf '%s' "$main" | sed 's/[^A-Za-z0-9]/-/g')/memory"
if [[ -d "$mem" ]]; then
  echo "$mem"
  ls -1 "$mem"
else
  echo "(no memory folder: $mem)"
fi
