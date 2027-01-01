# MG-0028 — Stage and Undo a Line

- **Ticket Number:** `MG-0028` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `feat/MG-0028-stage-and-undo-a-line`, created when the work starts
- **Owner:** Engineering Owner
- **Status:** Approved (starts after `MG-0027` is signed off and merged)
- **Last Verified:** 2027-01-01 (current code read; no code changed, and no Git command tried yet)
- **Last Checkpoint:** None

## Objective

Commit or undo one changed line without touching the rest of the file.

## Requirements

Requested by the owner 2027-01-01, with a picture from Visual Studio.

| ID | Requirement |
|---|---|
| R1 | Pointing at a changed line shows **Stage line** and an undo button |
| R2 | In the comparison of a staged file, the button is **Unstage line**, without undo |
| R3 | Undo asks first, because the change is lost |
| R4 | If the file changed in the meantime, nothing happens and the app says so. A wrong line must never be staged or undone |
| R5 | The same actions are in the right-click menu, so that they do not need the mouse to hover |

## Current Implementation

- Whole files can be staged, unstaged and discarded, through [`IChangeService`](../../../src/Core/Application/Changes/IChangeService.cs).
- The comparison only shows text. Its lines know their number, but not which change of Git they came from.
- The [Roadmap](../../Roadmap.md) lists staging single lines as not in version 1. Approving this plan changes that, and is recorded as a decision.

## Proposed Solution

A changed line that has a partner next to it, as in the owner's picture, counts as one change: both the old and the new line are staged or undone together. A line that was only added or only removed is a change by itself.

| Action | What Git does |
|---|---|
| Stage line | `git apply --cached` with a patch of only that change |
| Unstage line | The same in reverse, `git apply --cached --reverse` |
| Undo | `git apply --reverse`, on the working file |

1. `IChangeService` gets one method for the three actions. It receives the file and the old and new line numbers.
2. The live service asks Git for a **fresh** comparison, and makes the patch from it. It compares the text of the line with what the user sees. If it differs, it stops with a message.
3. The patch keeps the lines around the change, so that Git itself also refuses it if it does not fit.
4. The patch is made from bytes, not from text, so that line ends and other encodings stay exactly as they are.
5. The dummy service does the same on sample data.
6. The actions run through `RepositorySession`, like all others: one at a time, shown in Git Output, and followed by a refresh. The place in the comparison is kept.

**Where the buttons are not shown:** History, Incoming / outgoing and stashes, files with conflicts, new files that are not staged yet, renamed or deleted files, images, and binary files. Whole files can still be staged there as before.

No new package, project or layer.

## Out of Scope

- Several selected lines, or a whole block, at once. This can follow if single lines work well.
- Editing code in the comparison.

## Applicable Rules, Decisions and Followups

- `RULE-001`, `RULE-002`: only these changes, kept simple.
- `RULE-009`: ViewModels stay free of WPF.
- `RULE-010`: the new method is made in both services.
- `RULE-011`: Git runs only through `GitRunner`, which needs to accept bytes as input.
- **New decision, recorded when this plan is approved:** staging and undoing single lines is part of the app.
- `FU-006`: the actions are also in the menu, but use with the keyboard alone and with a screen reader is not solved here.

## Risks and Compatibility

| Risk | Answer |
|---|---|
| Undo removes work that cannot be brought back | It asks first, like **Discard**. Only one change is affected |
| The file changed after it was shown, so another line would be hit | The line is checked against a fresh comparison, and Git checks the lines around it |
| Windows line ends, or no line end at the end of the file | The patch is made from bytes. Tests for both, and with `core.autocrlf` on and off |
| Buttons that appear while pointing make scrolling slow, or are in the way of selecting text | Only the line under the pointer has buttons. Measured, and tried with a real mouse by the owner |

Settings are not affected.

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Try the three Git commands on temporary repositories, before any other code is written | Changed, added and removed line; first and last line; two changes next to each other; both kinds of line ends; no line end at the end; `core.autocrlf`; another encoding. Results recorded here | Pending |
| CHG-002 | `IChangeService`, the live and the dummy service, and bytes as input for `GitRunner` | Tests for every case of `CHG-001`, and for a file that changed meanwhile | Pending |
| CHG-003 | Actions in the ViewModels, with the question before undo | Tests: stage, unstage, undo, answer no, not offered where it cannot work | Pending |
| CHG-004 | Buttons on the line under the pointer, and the right-click menu | Seen in the window in three themes, side by side and unified; selecting and copying still work | Pending |
| CHG-005 | Wiki: decision, Roadmap, Architecture, Git Operations, Design, End-to-End Checklist | Links checked | Pending |

## Acceptance Criteria

- [ ] After staging one line, a commit contains exactly that change, byte for byte.
- [ ] After undoing one line, every other byte of the file is as before.
- [ ] A file that changed meanwhile is never touched, and the user is told.
- [ ] Undo never happens without a question.
- [ ] The comparison stays at the same place after each action.
- [ ] All tests pass, and the build has no warnings.

## Rollback

Revert the commit. Nothing is saved or migrated.

## Verification Results

None yet.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2027-01-01 | The whole plan, after `MG-0027` | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Pending
