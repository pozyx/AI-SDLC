---
paths:
  - "docs/work/**"
  - "docs/templates/**"
  - "docs/journal/**"
---

# Work items and journal

- Each piece of work lives in `docs/work/<issue#>-<slug>/`: `intent.md` → `spec.md` → `plan.md` (made in plan mode)
  → code + tests on a branch → `verify.md` (browser smoke test) → PR linked to the issue → `review.md`. Martin approves each gate.
- Spec acceptance criteria must be testable.
- Journal: `docs/journal/pass-N.md` = facts Claude generates + Martin's answers (marked as his) + lessons fed back.
- Verify: run a second app instance on another port with a throwaway DB (`ConnectionStrings__Todos`,
  `ASPNETCORE_ENVIRONMENT=Development`, `--no-launch-profile --urls`), never Martin's `todos.db`.
- Plan gate (same as intent/spec: Martin's own edit is the gate, not a button):
  - Plan mode writes its draft to `docs/work/.plans/` (`plansDirectory`, git-ignored), so Martin can watch it in VS Code.
  - The plan-mode approval button only means "leave plan mode". Then Claude saves the plan as
    `docs/work/<issue#>-<slug>/plan.md` with `Status: draft` and **stops**. Build starts only after Martin
    has changed the Status line to approved himself.
