---
paths:
  - "docs/work/**"
  - "docs/templates/**"
  - "docs/journal/**"
---

# Work items and journal

- Each piece of work lives in `docs/work/<issue#>-<slug>/`: `intent.md` → `spec.md` → `plan.md` (made in plan mode)
  → code + tests on a branch → PR linked to the issue → `review.md`. Martin approves each gate.
- Spec acceptance criteria must be testable.
- Journal: `docs/journal/pass-N.md` = facts Claude generates + Martin's answers (marked as his) + lessons fed back.
