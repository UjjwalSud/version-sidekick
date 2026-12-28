# MG-0018 — Daily Use Improvements

- **Ticket Number:** MG-0018
- **Branch:** `main`
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-28 (read against the current code)
- **Last Checkpoint:** 2026-12-28, signed off

## Objective

Small problems that the owner found while using the app every day.

## Requirements

| ID | Requirement |
|---|---|
| R1 | Pull on an unpublished branch gives one clear message, without running Git. |
| R2 | In Git Output, an empty line follows each operation. Errors are red, warnings are blue, and everything else keeps its colour. |
| R3 | Text in Git Output can be selected and copied, and the output can be cleared. |
| R4 | `Shift`+wheel, and a sideways wheel or touchpad, scroll sideways wherever there is a horizontal scroll bar. |
| R5 | Commits that are not pushed are bold in History, and so are the counts of incoming and outgoing commits when they are not zero. |
| R6 | A minimized window opens with one click. |

## Current Implementation

- **Pull:** runs `git pull`, and Git answers with six lines of technical text.
- **Git Output:** a list of plain strings, all in one colour. It has a **Clear** button in its header, but no way to select text.
- **Scrolling:** WPF ignores a sideways wheel, and does not use `Shift`.
- **Minimized window:** `WindowBehavior` refreshes Git at the moment of activation. Measured: 5 of 10 attempts to open the minimized window failed. Plain test windows opened every time.

## Proposed Solution

- **Kinds of messages:** *Error* when something failed. *Warning* when nothing is broken but the user must do something first, such as publish, commit, pull or resolve conflicts, or when an operation was cancelled.
- **Git Output:** a read-only `RichTextBox` (`Controls/OutputBox.cs`), with **Copy**, **Select all** and **Clear** in its right-click menu. Blue is a new named colour, `Info`, in both themes.
- **Sideways scrolling:** once for the whole window, in `ScrollBehavior`.
- **Minimized window:** refresh only after the window is open and drawn.

## Out of Scope

- Colours in the status bar and in the notification
- Sideways scrolling in popups, which have no horizontal scroll bar

## Applicable Rules, Decisions and Followups

- **Rules:** `RULE-001`, `RULE-002`, `RULE-009`, `RULE-017`.
- **Decisions and followups:** none.

## Risks and Compatibility

| Risk | Handling |
|---|---|
| Changes made outside the app appear a moment later when coming back | Only until the window is drawn |
| `Shift`+wheel where there is nothing to scroll sideways | Scrolls up and down as before |
| Many lines in Git Output slow it down | It keeps the limit of 1,000 lines |

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Pull message in `SyncViewModel` | ViewModel test | Done |
| CHG-002 | Kinds and groups in `OutputViewModel` and `RepositorySession`; `OutputBox` with colours, selection and menu | ViewModel and window tests; seen in both themes | Done |
| CHG-003 | Sideways scrolling in `ScrollBehavior` | Window test with the Windows message | Done |
| CHG-004 | Bold commits and counts | Seen in both themes | Done |
| CHG-005 | Refresh after the window is open | Minimize and open 10 times, before and after | Done |
| CHG-006 | Wiki: Design, End-to-End Checklist | Link check | Done |

## Acceptance Criteria

- [x] Pull on an unpublished branch shows one clear, blue message.
- [x] Operations are separated by an empty line, and errors are red.
- [x] Text in Git Output can be selected and copied.
- [x] `Shift`+wheel and a sideways wheel scroll the comparison sideways.
- [x] Unpushed commits and counts above zero are bold.
- [x] The minimized window opens with one click.
- [x] All tests pass, with no build warnings.

## Rollback

Revert the commit.

## Verification Results

Run 2026-12-28.

| Check | Result |
|---|---|
| Build | 0 warnings, 0 errors |
| All tests | 210 of 210 passed |
| Both themes | Output colours, groups, bold commits and counts seen |
| Sideways wheel | The Windows message for it scrolls the comparison and back, in the window test |
| Opening the minimized window | Failed 5 of 10 times before the change, and 0 of 10 after it. Opened by a Windows call, because the taskbar cannot be clicked without taking over the mouse |

**Checked by the owner, 2026-12-28:** one click on the taskbar, `Shift`+wheel and a real sideways wheel all work.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-28 | CHG-001 to CHG-006, as listed by the owner | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Signed off 2026-12-28
- **Status:** Completed
