# MG-0026 — Application Logs Screen

- **Ticket Number:** `MG-0026` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `feat/MG-0026-application-logs-screen`
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2027-01-01
- **Last Checkpoint:** `CHG-005`. Signed off 2027-01-01

## Objective

Let the user see what went wrong, and copy it for a bug report, without searching for files.

**Starts when:** Phase 1 of [MG-0025](../Completed/MG-0025--reliability-and-responsiveness.plan.md), which writes the log, is signed off and merged into `main`.

## Requirements

Requested by the owner 2027-01-01.

| ID | Requirement |
|---|---|
| R1 | A screen of its own, in the existing design |
| R2 | Filter by date and by severity |
| R3 | Show all details of an entry |
| R4 | Copy the details |
| R5 | Open the folder with the log files |
| R6 | Clear the log, after a question |
| R7 | Load entries only when needed, so that they take little memory |
| R8 | Separate from Git Output |
| R9 | More periods to choose from, such as yesterday, if that is a small change and not slow. Added by the owner 2027-01-01, after seeing the screen |

## Current Implementation

Documents such as Settings and Repositories open as tabs in the centre, chosen by `DocumentKind` in `MainViewModel`. `MG-0025` adds `IAppLog`, which can only write.

## Proposed Solution

A document **Application logs**, opened with **Tools > Application logs**. It can be closed like Settings, and also works without an open repository.

```
┌ Application logs ─────────────── [Refresh] [Open folder] [Clear…] ┐
│ [Today ▾]            [ All | Errors | Warnings | Information ]    │
├───────────────────────────────────────────────────────────────────┤
│ 14:03:22  Error    Open shop-api      The date could not be read. │
│ 13:47:10  Warning  git push           The remote has newer commits│
│ 09:00:01  Info     Start              VersionSidekick 0.1.0       │
│                          [Show older]                             │
├───────────────────────── splitter ────────────────────────────────┤
│ Details                                            [Copy details] │
│ Time, severity, operation, exception type, version                │
│ Message                                                           │
│ Stack trace                                                       │
└───────────────────────────────────────────────────────────────────┘
```

| Part | How |
|---|---|
| Date | **Today**, **Yesterday**, **Last 7 days**, **All days**, and then every earlier day that has a file. At first, only days with a file were listed, one at a time (changed for R9) |
| Severity | The same buttons as **All / Favourites** in Repositories |
| List | The newest entry first, with reused rows as in the other lists. Severity is written as a word and coloured as in Git Output: `Bad` for errors, `Info` for warnings |
| Details | All fields of the selected entry, as text that can be selected. **Copy details** copies them all |
| Open folder | Opens `Logs` in Windows Explorer, with the existing `IShellService` |
| Clear | Asks: "All application logs will be permanently deleted. Git Output and your repositories are not affected." Deletes the log files of all days, and nothing else |

**Loading (R7).** Nothing is read until the screen is shown. The file of the chosen day is then read in the background, one line at a time, and only the newest 200 entries that match the filter are kept. **Show older** adds 200 more. Leaving the screen releases them. A damaged line is skipped.

**Code.** Everything stays in the module `Logs`: `IAppLog` gets methods to list the days, read a day and clear; the live and the dummy version implement them; `LogsViewModel` and `LogEntryViewModel` go in `Presentation/Logs`, and `LogsView` in `App/Views/Logs`. The dummy version gets sample entries of each severity, with fictional names.

## Out of Scope

- Searching for text, sending logs, or showing new entries live. **Refresh** reads the day again.
- A period with a start and an end that the user types in, or a calendar to choose them. It would need a new control in three themes (R9).
- A setting for the 30 days.

## Applicable Rules, Decisions and Followups

- `RULE-002`: no new package, and no new control if an existing one works.
- `RULE-009`: the View binds only to ViewModels, and has no code-behind.
- `RULE-010`: `IAppLog` changes together with both versions.
- `RULE-015`: fictional names in the sample entries.
- `RULE-016`: clearing asks first.
- `D-009`: the existing design. One new icon for the tab, drawn like the others.
- `D-024`, once recorded with `MG-0025`: the log itself.
- `FU-006`: the screen can be used with the keyboard and has names for screen readers, but a check by a person is still open.

## Risks and Compatibility

| Risk | Answer |
|---|---|
| A window writes while another one reads or clears | The files can be read while they are written. Clearing tries again for a moment. If a file cannot be deleted, a message says so |
| A new entry appears right after clearing | Expected: the log goes on |
| A very large day | Only the newest 200 matching entries are kept in memory |

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | `IAppLog`: list the days, read a day by severity in steps of 200, clear; live and dummy version with sample entries | Tests: newest first, filter, next 200, damaged line, file in use, clear deletes only log files | Done |
| CHG-002 | `LogsViewModel` and `LogEntryViewModel`: filters, details, copy, open folder, clear | Tests on sample data: each action; clearing asks, and does nothing if the user says no; entries are released when leaving | Done |
| CHG-003 | `LogsView`, icon, menu item, `DocumentKind.Logs` | The window test opens it in all three themes without binding errors; looked at in the window | Done |
| CHG-004 | Wiki: Design, Architecture Overview, End-to-End Checklist; README if the owner wants it there | Links checked | Done. The README was added at the request of the owner with the sign-off |
| CHG-005 | The periods of R9. `IAppLog` stays as it is; `LogsViewModel` reads one day after another until it has enough | Tests: each period, today without entries, older entries that continue on earlier days; measured with a month of large files | Done |

## Acceptance Criteria

- [x] All requirements R1 to R9 work on real files and with `--dummy`. Windows Explorer itself was not opened.
- [x] A day with 10,000 entries opens without a UI pause above 0.2 s, and adds less than 20 MB of memory.
- [x] Memory returns to about the earlier value after leaving the screen.
- [x] Clearing never deletes anything but log files.
- [x] All tests pass, and the build has no warnings.

## Rollback

Revert the commit. The log is still written.

## Verification Results

2027-01-01:

- **Tests:** 348 of 348 pass, 15 of them new. The build has no warnings.
- **Window:** looked at in all three themes, on sample data. The window test opens the screen, selects an entry, shows older entries and filters, without binding errors.
- **A day with 10,000 entries (31 MB),** in the real window, four times in a row:

| Measured | Result |
|---|---|
| Opening | 0.14 to 0.4 s; longest UI pause 37 ms |
| Memory of the app's own objects | 5.4 MB before, 7.1 MB while shown, 5.4 MB after leaving |
| Before unused memory was collected | At most 7.2 MB more than before opening |
| Memory of the whole program | 63 MB before the first time, 62 MB after the last |

**A month of 31 days with 2,000 entries each (193 MB),** for R9: **All days** opens in 0.2 s. A severity with one entry per day, for which every file is read, takes 2.6 to 2.8 s in the background. The longest UI pause was 48 ms, and the memory of the app's own objects was again 5.4 MB after leaving.

**Found and fixed while measuring:** about 7 MB stayed in memory after leaving the screen, because WPF holds on to a replaced list for a while. The list is now emptied instead of replaced.

**Small change to the writing of the log:** after **Clear**, an error that was recorded less than a minute ago is recorded again. Otherwise, a user who clears the log and repeats the problem would see nothing.

**Not checked:** Windows Explorer opening the folder, the keyboard alone, and a screen reader (`FU-006`).

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2027-01-01 | The whole plan, after Phase 1 of `MG-0025` is signed off and merged | Approved |
| v2 | 2027-01-01 | R9 and `CHG-005`, requested by the owner during the review | Approved with the request |

## Completion Status

- **Owner Completion Sign-Off:** 2027-01-01
