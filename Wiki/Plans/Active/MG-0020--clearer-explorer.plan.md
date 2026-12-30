# MG-0020 — Clearer Explorer and Highlights

- **Ticket Number:** MG-0020
- **Branch:** `main`
- **Owner:** Engineering Owner
- **Status:** Awaiting-Approval
- **Last Verified:** 2026-12-30 (read against the current code)
- **Last Checkpoint:** None

## Objective

Show all repositories in one list, in the user's own order, and make it easy to see what is open and selected.

## Requirements

| ID | Requirement |
|---|---|
| R1 | The explorer shows all repositories at the same level. The **Other repositories** folder goes away. |
| R2 | The user sets the order by drag and drop, or with **Move up** and **Move down** in the right-click menu. |
| R3 | New repositories are added at the end. Opening a repository never moves it. |
| R4 | The order is kept after a restart, and is the same in other windows. |
| R5 | The current branch and the open repository are in full bold. |
| R6 | The highlighted row has a stronger colour and a coloured bar on the left, in both themes. |

## Current Implementation

- **Explorer:** the open repository is always first. **Other repositories** lists the rest of the 20 most recently opened, the last one first, so rows move with every open.
- **Repository list:** `WorkspaceList` already saves all repositories in order, and adds new ones at the end. The Repositories document sorts them by name.
- **Bold:** names use `SemiBold`.
- **Highlight:** the colour `Selected` is very close to the panel behind it: a contrast of 1.15 in the light theme and 1.40 in the dark one, where 1.0 means no difference.

## Proposed Solution

### One list in the user's order

```
  abd-tools
▾ abd-app            open: bold, with its branches and pages
    Incoming / outgoing
    History
    Branches
    Stashes (0)
  abd-api
```

- The explorer shows the whole saved list in its saved order. Only the open repository can be expanded. Double-click opens another one, as today.
- The order starts as the one in which the repositories were added.
- **Drag and drop:** only repositories can be dragged, and a line shows where they will land. `Esc` cancels.
- **Right-click a repository:** **Open**, **Move up**, **Move down** and **Remove from list** are added to the present items. Remove does not touch any files.
- An open repository that was removed from the list stays visible, at the end, until another one is opened.
- While branches are being searched, only the open repository is shown, as today.
- The Repositories document and the quick switch keep their own sorting, groups and pins.

### Highlights

| Where | Now | New |
|---|---|---|
| Current branch and open repository in the explorer; open repository in the Repositories document; branch name in Git Changes | Semi-bold | Bold |
| Highlighted row in the explorer and in all lists | Light tint | Stronger tint, with a 3-pixel `Accent` bar on the left |

- `Selected` changes in both themes, so menus and pickers match, without the bar.
- The final tint is chosen on screen. Grey text on a highlighted row must be at least as readable as today; if the tint makes it harder to read, it uses the normal text colour there.

### Code

- `WorkspaceList.Move`, which saves through the existing settings.
- `Behaviors/ReorderBehavior.cs` in `App` handles the mouse and draws the line. The ViewModel gets only "move this one before that one".
- No new package, service or setting.

## Out of Scope

- Dragging in the Repositories document, or between groups
- Dragging branches, files or commits
- Expanding a repository that is not open

## Applicable Rules, Decisions and Followups

- **Rules:** `RULE-001`, `RULE-002`, `RULE-009`, `RULE-015`, `RULE-017`.
- **Decisions:** `D-009` (the design; the owner asked for these differences), `D-016`.
- **Followups:** `FU-006` stays open. The menu items make reordering possible without a mouse.

## Risks and Compatibility

| Risk | Handling |
|---|---|
| A long list pushes repositories out of view | The tree scrolls and draws only what is visible; repositories can be removed from the list |
| A double-click or a small mouse movement starts a drag | A drag starts only after the distance set in Windows |
| Two windows change the order at the same time | Each save applies its own change to the latest list, as today |
| A refresh during a drag | The tree is rebuilt only when its content changed. A move whose repository is gone does nothing |

## Atomic Change Register

Starts after `MG-0019`, which changes the same files.

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | `WorkspaceList.Move`; the explorer shows the whole list in its order | ViewModel tests: order, new ones last, opening does not move, restart, two windows | Pending |
| CHG-002 | Right-click items for repositories | ViewModel tests, first and last row included | Pending |
| CHG-003 | Drag and drop with `ReorderBehavior` | Window test of the drop; a real drag checked by the owner | Pending |
| CHG-004 | Bold names, stronger `Selected` and the bar | Contrast measured; seen in both themes | Pending |
| CHG-005 | Wiki: Design, End-to-End Checklist | Link check | Pending |

## Acceptance Criteria

- [ ] All repositories are at one level, without **Other repositories**.
- [ ] A repository can be moved by dragging and from the menu, and the order is kept after a restart.
- [ ] New repositories appear last, and opening one does not move it.
- [ ] The current branch, the open repository and the highlighted row stand out in both themes.
- [ ] Text on a highlighted row is at least as readable as before.
- [ ] All tests pass, with no build warnings.

## Rollback

Revert the commit. The saved list stays valid, because its format does not change.

## Verification Results

Not started.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | | CHG-001 to CHG-005 | Pending |

## Completion Status

- **Owner Completion Sign-Off:** Pending
