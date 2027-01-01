# MG-0027 — Highlight Changed Words

- **Ticket Number:** `MG-0027` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `feat/MG-0027-highlight-changed-words`, created when the work starts
- **Owner:** Engineering Owner
- **Status:** Approved (starts after `MG-0026` is signed off and merged)
- **Last Verified:** 2027-01-01 (current code read; no code changed)
- **Last Checkpoint:** None

## Objective

Show at a glance what changed inside a line. Today the whole line is tinted, so a small change in a long line is hard to find.

## Requirements

Requested by the owner 2027-01-01, with a picture from Visual Studio.

| ID | Requirement |
|---|---|
| R1 | In a changed line, only the words that differ have a stronger colour: red on the old side, green on the new side |
| R2 | Works side by side and unified, in all three themes, and everywhere a comparison is shown |
| R3 | Code colours, selecting, copying and scrolling stay as they are |

Example, with the marked words in brackets:

```
− import { [createdOnColumn], longTextColumn }
+ import { [createdDateTimeColumn], longTextColumn }
```

## Current Implementation

- [`DiffParser`](../../../src/Host/Presentation/Diffs/DiffParser.cs) already puts removed and added lines next to each other, the first with the first, and so on. It runs in the background.
- [`CodeLine`](../../../src/Host/App/Controls/CodeLine.cs) draws the text of a line, and can already tell where a column is on the screen.
- `Added` and `Removed` are the two tints, defined in each theme.

## Proposed Solution

1. A small class, `WordDiff` in `Presentation/Diffs`, compares two lines word by word and returns the parts that differ. A word is a run of letters, digits and `_`. Every other character counts on its own.
2. `DiffParser` calls it for each pair of a removed and an added line, and `DiffLineViewModel` keeps the result in `Changes`.
3. `CodeLine` draws a stronger tint behind those parts, under the text.
4. Each theme gets two colours, `AddedWord` and `RemovedWord`.

**When nothing is marked,** because it would only be noise:

- A line that was only added or only removed. It is new as a whole.
- Two lines that have almost nothing in common. Less than about a third of their text is equal.
- Very long lines, above 2,000 characters, so that a comparison never becomes slow.
- Conflicts, which compare two parents at once.

No new package, project or layer.

## Out of Scope

- Finding the best partner for a line in a block of several changed lines. Lines are paired in order, as today.
- **Stage line** and **Undo**, which are [MG-0028](MG-0028--stage-and-undo-a-line.plan.md).

## Applicable Rules, Decisions and Followups

- `RULE-001`, `RULE-002`: only these changes, kept simple.
- `RULE-009`: the logic is in `Presentation`, without WPF. Only drawing is in `App`.
- `RULE-017`: one type per file.

## Risks and Compatibility

| Risk | Answer |
|---|---|
| A large comparison becomes slower | It is done in the background, and long lines are skipped. Measured before and after |
| Code is hard to read on the stronger colour | The theme tests check the contrast of every code colour on both new colours |
| Marks are in the wrong place after a tab or a wide character | They use the same places as the selection, which is tested with both |

Only the look changes. Repositories and settings are not affected.

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | `WordDiff`, and its use in `DiffParser` and `DiffLineViewModel` | Tests: word replaced, added, removed and moved; spaces; tabs; no common text; only added; very long line; conflict | Pending |
| CHG-002 | Drawing in `CodeLine`, and the two colours in each theme | Seen in the window in three themes, side by side and unified; contrast tests | Pending |
| CHG-003 | Measure a comparison of 20,000 changed lines before and after | Times recorded here | Pending |
| CHG-004 | Wiki: Design, End-to-End Checklist | Links checked | Pending |

## Acceptance Criteria

- [ ] Both examples from the owner's pictures mark the same words as Visual Studio.
- [ ] Selecting and copying give the same text as before.
- [ ] The largest comparison that the app shows takes at most 20% longer to open, and the UI pause does not grow noticeably.
- [ ] All tests pass, and the build has no warnings.

## Rollback

Revert the commit. Nothing is saved or migrated.

## Verification Results

None yet.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2027-01-01 | The whole plan, before `MG-0028` | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Pending
