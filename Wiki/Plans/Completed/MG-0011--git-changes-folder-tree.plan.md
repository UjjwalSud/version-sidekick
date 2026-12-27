# MG-0011 — Git Changes Folder Tree

- **Ticket Number:** `MG-0011` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `main`
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-27 (built and tested)
- **Last Checkpoint:** CHG-006

## Objective

Show uncommitted files in their folders, so that many changes are easy to read, and stage or discard a whole folder at once. The owner gave the Git Changes panel of Visual Studio as the reference.

## Requirements

| ID | Requirement |
|---|---|
| R1 | Show the files of each section in a folder tree that can be collapsed. |
| R2 | Stage, unstage or discard one file, or all files in a folder. |
| R3 | Filter the files by name or path. |
| R4 | Switch between the tree and the flat list, and remember the choice. |
| R5 | Ask before every discard, and say how many files are affected. |
| R6 | Stay smooth with thousands of files, and usable with the keyboard alone. |

## Current Implementation

| Area | Today | Effect |
|---|---|---|
| List | `ChangesViewModel.Rows` is one flat list of section headings and files, so only visible rows are created | Keep it. Folders become rows of the same list, with an indent. |
| File row | Shows the file name only; the path is in the tooltip | Files with the same name look identical. |
| Stage and unstage | `StageAsync` and `UnstageAsync` take a list of files and pass it to Git in one call | Covers folders without a contract change. |
| Discard | Only in the context menu, one file at a time | Needs a button, and a version for several files. |
| Discard, live | New files are deleted one by one, with one Git call each | Too slow for a large folder. |
| Discard, separate repository | Refused when it is reached, after earlier files may already be deleted | It must be checked before anything is deleted. |

## Proposed Solution

~~~
[Filter files…]                              [Tree | List]
▾ Staged changes (1)                         Unstage all
   ▾ src\ViewModels                               –
        OrderViewModel.cs                         –   M
▾ Changes (3)                                Stage all
   ▾ docs                                     ↶   +
        README.md                             ↶   +   A
   ▾ src                                      ↶   +
      ▾ Services
           OrderService.cs                    ↶   +   M
      ▾ Views
           OrderDetails.xaml                  ↶   +   M
~~~

| Topic | Rule |
|---|---|
| Sections | Conflicts, staged and unstaged stay separate, each with its own tree. |
| Folders | Folders first, then files, by name. Folders that contain only one folder are joined in one row, such as `Enums\Common`. |
| Collapsing | Remembered per section and folder until VersionSidekick closes, also after a refresh. |
| Buttons | Shown on the row under the mouse and on the selected row. Discard is offered only for unstaged files. |
| Conflicts | A folder in Conflicts has no buttons. Each conflict is still resolved by itself. |
| Status letter | At the right edge, always visible. |
| Filter | Matches the name or path, ignoring letter case, and opens collapsed folders. While it is active, folder and section buttons affect only the files shown, and the section button says "Stage shown" or "Unstage shown". Cleared when the repository changes. |
| Committing | The filter never limits a commit. All staged files are committed. |
| Discarding | Always confirmed. For several files: "Your changes to 12 files in src\Services will be permanently lost. 3 of them are new files and will be deleted." |
| List view | The flat list, with the folder in grey after the name. |
| Keyboard | Left and Right collapse and expand, Enter opens the comparison, and the context menu has all actions. |

- **ViewModels:** a new `ChangeFolderViewModel`, and a `ChangeTree` helper in `Presentation/Changes` that turns files into rows.
- **Settings:** `AppSettings.IsChangesTree`, true by default.
- **Live Git:** `DiscardAsync` checks for separate repositories first, then deletes new files in batches. Its interface does not change.

## Out of Scope

- The file lists of commits, stashes and incoming changes
- A button that discards all changes at once
- Staging parts of a file, multiple selection, and icons per file type
- The Repositories document

## Applicable Rules, Decisions and Followups

- **Rules:** `RULE-001`, `RULE-002`, `RULE-005`, `RULE-009`, `RULE-010`, `RULE-014`, `RULE-016`.
- **Followups:** `FU-006` (screen reader and display scaling).
- **Order:** before Stage B of [`MG-0005`](../Active/MG-0005--multi-repository-workspace.plan.md). They change different parts.

## Risks and Compatibility

| Risk | Handling |
|---|---|
| A folder discard loses more than the user expects | The confirmation gives the folder and the counts. Only the files shown are affected, never files that appeared later. |
| Slow with thousands of files | Only visible rows are created. Checked with the 1,500-file sample. |
| The tree jumps after a refresh | Rows are rebuilt only when something changed; selection and collapsed folders are kept. |
| A narrow panel cuts long names | Small indents, joined folders, and the full path in the tooltip. |

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | `ChangeTree` and `ChangeFolderViewModel`: sorting, joined folders, collapsing | ViewModel tests | Done |
| CHG-002 | Stage, unstage and discard for a folder, with confirmation | ViewModel tests, including declining | Done |
| CHG-003 | Live discard: check first, delete in batches | Tests on temporary repositories: many new files, and a separate repository inside the folder | Done |
| CHG-004 | Filter, and the tree or list choice saved in the settings | ViewModel and settings tests | Done |
| CHG-005 | The view: tree rows, buttons, status letter, keyboard | Window test; window run in both themes, by keyboard, and with 1,500 files | Done |
| CHG-006 | Wiki: Design and Architecture; new screenshots | Links checked | Done |

## Acceptance Criteria

- [x] Every changed file appears once in its section, in the right folder.
- [x] Staging, unstaging or discarding a folder affects exactly the files shown in it.
- [x] Declining a discard changes nothing, and a separate repository inside the folder is never deleted.
- [x] Collapsed folders and the selected file stay the same after a refresh.
- [x] The tree or list choice is still there after a restart.
- [x] The panel stays smooth with 1,500 files.
- [x] All tests pass, with no build warnings.

## Rollback

Revert the `MG-0011` commits. The extra setting is ignored by older versions.

## Verification Results

| Check (2026-12-27) | Result |
|---|---|
| Build | No warnings or errors |
| Automated tests | 151 of 151 passed. One more test was then added and passed, 152 in total, 9 of them new |
| Live discard, on temporary repositories | 600 new files with long names deleted in one action. With a separate repository in the selection, nothing is discarded |
| Window on sample data | Tree, list and folder menu viewed in the light theme, tree also in the dark theme, at 100% scaling |
| Keyboard | Left, Right, Down and the context menu worked on a folder. The focus stays on its row |
| 1,500 files | Collapsing, switching views and filtering each took less than 0.1 seconds. Only visible rows are created |
| Settings | The choice is still there when the app starts again with the same settings file (automated test) |

Also corrected: a separate repository inside the repository had no name in the list.

Not checked: a screen reader, and 150% and 200% scaling (`FU-006`).

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-27 | CHG-001 to CHG-006 | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Signed off 2026-12-27
