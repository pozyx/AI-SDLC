#!/usr/bin/env bash
# Read-only: wait for a PR's checks, then show their result, the failed logs and the review comments.
#   .claude/scripts/pr_status.sh <pr-number>          wait (up to 15 min), then report
#   .claude/scripts/pr_status.sh <pr-number> --now    report without waiting
# Allowed to run without a permission prompt (.claude/settings.json), so it must only ever read.
# The hooks ask before any change to this folder. Exit code: 0 all green, 1 something failed, 2 usage or timeout.
set -uo pipefail

pr="${1:-}"
if [[ ! "$pr" =~ ^[0-9]+$ ]]; then
  echo "usage: $0 <pr-number> [--now]" >&2
  exit 2
fi

if [[ "${2:-}" != "--now" ]]; then
  # Right after a push GitHub lists no checks yet, and `--watch` alone exits at once (Pass 3).
  if ! timeout 15m bash -c "until gh pr checks $pr 2>/dev/null | grep -q .; do sleep 10; done; gh pr checks $pr --watch >/dev/null 2>&1"; then
    if [[ $? -eq 124 ]]; then
      echo "Timed out after 15 minutes; the checks so far:"
      gh pr checks "$pr"
      exit 2
    fi
  fi
fi

echo "== Checks on PR $pr (head $(gh pr view "$pr" --json headRefOid --jq '.headRefOid[0:7]'))"
gh pr checks "$pr"
status=$?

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

exit $(( status == 0 ? 0 : 1 ))
