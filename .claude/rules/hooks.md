---
paths:
  - ".claude/hooks/**"
  - ".claude/scripts/**"
---

# Guard hooks

- A guard hook catches **forgetting, not malice**: allow the simple form of a command, deny everything else, and list
  the known holes in the hook's docstring. A deny-list of bad spellings never ends (Pass 4: four review rounds on the
  review gate before this was decided).
- A reviewer finding another way to slip past is fixed only if it is a false denial (a good command blocked) or a real
  bug, not because it is one more spelling.
