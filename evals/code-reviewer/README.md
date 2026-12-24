# Eval: does `sdlc:code-reviewer` find known mistakes?

Changes with a mistake we know, and two without one, each reviewed three times. Run it again after changing the reviewer
(`plugins/sdlc/agents/code-reviewer.md` in [ai-sdlc-plugin](https://github.com/pozyx/ai-sdlc-plugin)) or its model, and compare.
It reviews with the plugin from a checkout of that repo next to this one; `--plugin <folder>` names another.

```bash
python3 evals/code-reviewer/run.py                       # all cases, 3 runs each: about 3 minutes, $3 at API prices
python3 evals/code-reviewer/run.py --runs 1 due-today    # one case, once
```

The reports land in `evals/code-reviewer/results/` (not committed). **Read them to score:** a report can name the right line for the wrong
reason. `cases.json` says what each should find. Don't let a reviewer see that file, the patches or this page: each run's repo
holds just two commits (the base and the change), without the files under `hide` or the sealed ones, and nothing in it leads back here.

## Results

2026-12-24, reviewer on Sonnet 5.6, before and after the check "Claims in the stage files" (sdlc 0.7.0, retro of that day):

| Case | Mistake | Found, 0.6.0 | Found, 0.7.0 |
|---|---|---|---|
| `false-claims` | the spec contradicts its own criteria | 3 of 3 | 3 of 3 |
| | it claims page tests that don't exist | **1 of 3** | **3 of 3** |
| `priority-reversed` | Low before High | 3 of 3 | 3 of 3 |
| `due-today` | due today shows as overdue | 3 of 3 | 3 of 3 |
| `timer-after-dispose` | a timer survives the page | 3 of 3 | 3 of 3 |
| `midnight-once` | the refresh works only on the first night; no test fails | 3 of 3 | 3 of 3 |
| `rule-in-page` | a business rule in the page; no test fails | 3 of 3 | 3 of 3 |
| `rule-in-service`, `clean` | none | no invented bug in 6 runs, 3 to 4 small remarks each | the same, 3 to 4 findings or remarks each |

- **0.6.0 was strong on code, weak on claims:** it checked what a document says about the tests only now and then. 0.7.0 has a check of
  its own for that, and each report says how many named tests it looked up. The rule was written because of this very case, so
  3 of 3 shows that it works here, not that every false claim is found. The 0.7.0 round: 24 runs, about $3.20.
- It passed the same `false-claims` commit without findings in the real run (PR #62), but had findings in all three runs here. The prompt
  Claude gave it there isn't known; here it is one neutral sentence.
- It also found mistakes nobody had seen when they were merged: #57 (3 of 3) and #58 (6 of 6), in the reviews of #3.
- A first round the same day, before the last ways to the answers were closed, gave the same picture: code 15 of 15, the contradiction
  2 of 3, the missing tests 1 of 3.
- The cases have one commit each, so on work items the reviewer rightly remarks that the commits named in `verify.md` and the separate
  commit of red tests are missing. That comes from the eval, not from the change: don't count it.
- Three runs are few: 3 of 3 means "usually", not "always". Most cases are small, and small changes are easier to review.
