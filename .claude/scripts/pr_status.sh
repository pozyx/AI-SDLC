#!/usr/bin/env bash
# Read-only: wait for a PR's checks, then show their result, the failed logs and the review comments.
#   .claude/scripts/pr_status.sh <pr-number>          wait for the checks to finish (up to 15 min), then report
#   .claude/scripts/pr_status.sh <pr-number> --now    report without waiting
# Exit code: 0 all green, 1 a check failed, 8 checks still running (--now), 2 usage, timeout, no checks or a gh error.
# Allowed to run without a permission prompt (.claude/settings.json), so it must only ever read.
# The hooks ask before any change to this folder. Tests: .claude/hooks/test_hooks.py (with a fake gh).
set -uo pipefail

pr="${1:-}"
if [[ ! "$pr" =~ ^[0-9]+$ ]]; then
  echo "usage: $0 <pr-number> [--now]" >&2
  exit 2
fi
# Overridable only to keep the tests fast.
budget="${PR_STATUS_TIMEOUT:-900}"      # whole wait, seconds
first_wait="${PR_STATUS_FIRST_WAIT:-120}" # how long checks may take to appear after a push
poll="${PR_STATUS_POLL:-10}"

if [[ "${2:-}" != "--now" ]]; then
  start=$SECONDS
  # Right after a push GitHub lists no checks yet, and `--watch` alone exits at once (Pass 3).
  while :; do
    err=$(gh pr checks "$pr" 2>&1 >/dev/null)
    listed=$(gh pr checks "$pr" 2>/dev/null | grep -c $'\t')
    (( listed > 0 )) && break
    if [[ "$err" != *"no checks reported"* ]]; then
      echo "gh could not list the checks of PR $pr:" >&2
      echo "$err" >&2
      exit 2
    fi
    if (( SECONDS - start >= first_wait )); then
      echo "No checks listed on PR $pr after ${first_wait}s. Is a workflow meant to run on it?" >&2
      exit 2
    fi
    sleep "$poll"
  done
  left=$(( budget - (SECONDS - start) ))
  (( left < 1 )) && left=1
  timeout "$left" gh pr checks "$pr" --watch >/dev/null 2>&1
  if (( $? == 124 )); then
    echo "Timed out after ${budget}s; the checks so far:"
    gh pr checks "$pr"
    exit 2
  fi
fi

echo "== Checks on PR $pr (head $(gh pr view "$pr" --json headRefOid --jq '.headRefOid[0:7]'))"
gh pr checks "$pr"
status=$?   # gh: 0 all passed, 8 some pending, anything else a failure

# Failed jobs: the last lines of their log. Links look like .../actions/runs/<run>/job/<job>.
for job in $(gh pr checks "$pr" --json bucket,link --jq '.[] | select(.bucket == "fail") | .link | capture("/job/(?<id>[0-9]+)").id'); do
  echo
  echo "== Failed job $job (last 60 lines)"
  gh run view --job "$job" --log-failed 2>&1 | tail -n 60
done

repo=$(gh repo view --json nameWithOwner --jq .nameWithOwner)
echo
echo "== PR comments and reviews"
gh pr view "$pr" --json comments,reviews --jq '
  [(.comments[] | {at: .createdAt, who: .author.login, body}),
   (.reviews[] | select(.body != "") | {at: .submittedAt, who: .author.login, body: "[review \(.state)] \(.body)"})]
  | sort_by(.at) | .[] | "--- \(.who) at \(.at)\n\(.body)\n"'
echo "== Inline review comments"
gh api "repos/$repo/pulls/$pr/comments" --paginate \
  --jq '.[] | "--- \(.user.login) on \(.path):\(.line // .original_line) at \(.created_at)\n\(.body)\n"'

case $status in
  0) exit 0 ;;
  8) echo; echo "Checks still running."; exit 8 ;;
  *) exit 1 ;;
esac
