# MG-0024 — Strike Out Deleted Files

- **Ticket Number:** MG-0024
- **Branch:** `feat/MG-0024-strike-out-deleted-files`, at the owner's request
- **Status:** Completed

## Current and Expected Behaviour

- **Now:** a deleted file looks like any other file in the lists. Only the red **D** at the end of the row shows that it is gone.
- **Expected:** its name also has a line through it, as in Visual Studio. The icon and the **D** stay as they are.
- **Where:** Git Changes, as a tree and as a list, staged or not; and the changed files of a commit in History and Incoming / outgoing.
- **Not changed:** the folder text next to a name, folders, the path above the comparison, and the comparison itself.

## Solution

One style, `FileName` in `Styles/Lists.xaml`, draws the line when the flag of the file is `D`. `ChangeFlag` already uses the same value for its colour, so no ViewModel changes.

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | `FileName` style, used in `ChangesView.xaml` and `CommitReviewView.xaml` | Test in the real window; viewed in all three themes | Done |
| CHG-002 | A deleted file in the sample data: in the changes of `notes`, and in a commit | Tests | Done |
| CHG-003 | Design page and End-to-End Checklist | Read again; links checked | Done |
| CHG-004 | Branch rule: one branch for each ticket (`D-023`), in the Wiki, the templates and `CLAUDE.md`. Added by the owner on 2027-01-01 | Read again; links checked | Done |

## Acceptance Criteria

- [x] A deleted file is struck out in Git Changes and in the changed files of a commit, and a test covers it.
- [x] Other files, folders and the folder text are not struck out.
- [x] The name is easy to read in every theme, also on a selected row.

## Verification Results

- **Build:** no warnings. **Tests:** 264 of 264 passed, 2027-01-01. The window test now also covers deleted files. Two expected counts for the `notes` sample changed from 1 to 2, because it has a deleted file now.
- **Viewed:** Git Changes with the deleted file selected, and the changed files of a commit in History, in the three themes.
- **Links:** checked.

## Approval

- **Implementation:** Approved 2026-12-31, without committing
- **Completion:** Signed off 2027-01-01
