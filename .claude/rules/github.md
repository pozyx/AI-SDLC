---
paths:
  - ".github/**"
---

# GitHub workflows and rulesets

- `claude-review` **skips itself and reports success** when a PR changes a workflow file (the action only runs
  workflows identical to `main`). On such PRs, a green check is not a review: say so in `review.md`.
- `.github/rulesets/main.json` is a copy of the live ruleset (id 28764830). GitHub doesn't sync it:
  change the live ruleset with `gh api -X PUT repos/pozyx/AI-SDLC/rulesets/28764830 --input .github/rulesets/main.json`
  and commit the copy in the same PR.
- Check the latest major version of an action before adding or bumping it (`gh api repos/<owner>/<action>/releases/latest`).
- Pushing workflow files needs the `workflow` scope on the `gh` token.
