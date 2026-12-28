# MG-0015 — Select Code Like in Notepad

- **Ticket Number:** MG-0015
- **Branch:** `main`
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-27 (read against the current code)
- **Last Checkpoint:** 2026-12-28, signed off

## Objective

Select and copy any part of the code in the comparison, from one character to another, as in Notepad. `MG-0014` can select only whole lines.

## Requirements

| ID | Requirement |
|---|---|
| R1 | Dragging selects from any character to any other, on one line or over several. Only that text is highlighted. |
| R2 | Double-click selects a word. Clicking a line number selects the whole line. `Shift`+click extends the selection. |
| R3 | `Ctrl+A` selects everything. `Shift` with the arrow keys, `Home` or `End` extends the selection. |
| R4 | Dragging past the edge scrolls, up, down and sideways. |
| R5 | `Ctrl+C`, or right-click and **Copy**, copies exactly the selected code: no line numbers, `+` or `−`, headings or filler lines. Tabs stay tabs. |
| R6 | Side by side, only one side has a selection. |
| R7 | It works in every place that shows the comparison, in both themes and both layouts. |

## Current Implementation

- `CodeList` is a `ListBox`, so it can select only whole rows. `DiffView.xaml` draws a tint over them.
- `CodeLine` draws the text of one line itself. It does not know which character is under the mouse.
- `DiffLineViewModel` has the line as shown (`Text`, a tab as four spaces) and as in the file (`Source`).
- `DiffViewModel.CopyLines` joins the selected lines.

## Proposed Solution

- **`CodeSelection`**, a new class in `Presentation/Diffs` without WPF types: a start and an end, each a line and a character. It works out the selected part of a line, the word at a position, and the text to copy. This holds the logic, so it can be tested without a window.
- **`CodeLine`** finds the character under the mouse and draws the highlight behind the text.
- **`CodeList`** turns the mouse and keyboard into a selection, and scrolls while dragging. It no longer uses the row selection of `ListBox`. Only the visible lines are redrawn.
- **`DiffViewModel`** copies the text of a selection instead of a list of lines, and says "Copied".
- **Tabs** are selected as a whole, because one tab is shown as four spaces.
- No new package. An editor control such as AvalonEdit would bring its own look and scrolling, and more than is needed here.

This replaces the whole-line selection of `MG-0014`.

## Out of Scope

- Editing the code
- A blinking cursor
- Searching in the comparison
- Selecting text in other places, such as Git Output

## Applicable Rules, Decisions and Followups

- **Rules:** `RULE-001`, `RULE-002`, `RULE-009`, `RULE-017`.
- **Decisions:** `D-012` (strict MVVM). No new decision.
- **Followups:** none closed. Keyboard and screen reader checks stay in `FU-006`.

## Risks and Compatibility

| Risk | Handling |
|---|---|
| Slow with very long files or very long lines | Virtualization stays, and a selection is only two positions. Measured with 30,000 lines and with one very long line. |
| The wrong character is picked with wide or non-English characters | Positions are measured from the drawn text, not from a fixed width. Tested. |
| Lines are reused while scrolling and show an old highlight | The highlight is set again whenever a row gets another line. Tested. |
| Screen readers lose the lines | Every line keeps its name for screen readers. |
| Both sides must still scroll together | Covered by the existing window test. |
| The comparison reloads during a selection | The selection is cleared when the content changes, and kept when it does not. |

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | `CodeSelection` and copying in `DiffViewModel` | Tests: part of a line, several lines, selected backwards, tabs, words, headings and filler lines | Done |
| CHG-002 | `CodeLine`: character under the mouse, and the highlight | Window test, with wide characters; seen in both themes | Done |
| CHG-003 | `CodeList` and `DiffView.xaml`: mouse, keyboard, scrolling while dragging, one side at a time | Window test; speed with 30,000 lines and one very long line; dragging tried by the owner | Done |
| CHG-004 | Wiki: Design, End-to-End Checklist | Link check | Done |

## Acceptance Criteria

- [x] Part of a line, and a part over several lines, can be selected with the mouse and pastes exactly as selected.
- [x] Double-click, line number, `Shift`+click and the keyboard work as described.
- [x] Only one side has a selection, and both sides still scroll together.
- [x] Selecting and scrolling in 30,000 lines stay smooth.
- [x] All tests pass, with no build warnings.
- [x] The owner has tried dragging and copying in the real app.

## Rollback

Revert the commit. Whole-line selection returns.

## Verification Results

Run 2026-12-27.

| Check | Result |
|---|---|
| Build | 0 warnings, 0 errors |
| All tests | 208 of 208 passed. In an earlier run the settings test of `FU-011` failed; its cause is now known |
| 30,001 lines | Drag step under 1 ms; dragging below the edge 16 ms at most; copy all 11 ms at most |
| One line of 317,780 characters | 3 ms at most |
| One line of 27,781 characters, not all English | Drag step 53 ms on average, 74 ms at most |
| Both themes | Seen: the selection starts and ends in the middle of a line, and code keeps its colours |

**Also fixed:** Windows wraps lines of more than about 9,600 characters, so the comparison showed the wrong part of them. Now it shows their start.

**Checked by the owner, 2026-12-28:** selecting and copying with a real mouse works. The tests call the same code with the place of the mouse.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-27 | CHG-001 to CHG-004 | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Signed off 2026-12-28
- **Status:** Completed
