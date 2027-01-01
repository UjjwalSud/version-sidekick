# MG-0026 — Application Logs Screen

- **Ticket Number:** `MG-0026` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `feat/MG-0026-application-logs-screen`, created when the work starts
- **Owner:** Engineering Owner
- **Status:** Approved (starts after Phase 1 of `MG-0025` is signed off and merged)
- **Last Verified:** 2027-01-01 (design and current code read; no code changed)
- **Last Checkpoint:** None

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
| Date | A list of the days that have a file, the newest first. One day is shown at a time |
| Severity | The same buttons as **All / Favourites** in Repositories |
| List | The newest entry first, with reused rows as in the other lists. Severity is written as a word and coloured as in Git Output: `Bad` for errors, `Info` for warnings |
| Details | All fields of the selected entry, as text that can be selected. **Copy details** copies them all |
| Open folder | Opens `Logs` in Windows Explorer, with the existing `IShellService` |
| Clear | Asks: "All application logs will be permanently deleted. Git Output and your repositories are not affected." Deletes the log files of all days, and nothing else |

**Loading (R7).** Nothing is read until the screen is shown. The file of the chosen day is then read in the background, one line at a time, and only the newest 200 entries that match the filter are kept. **Show older** adds 200 more. Leaving the screen releases them. A damaged line is skipped.

**Code.** Everything stays in the module `Logs`: `IAppLog` gets methods to list the days, read a day and clear; the live and the dummy version implement them; `LogsViewModel` and `LogEntryViewModel` go in `Presentation/Logs`, and `LogsView` in `App/Views/Logs`. The dummy version gets sample entries of each severity, with fictional names.

## Out of Scope

- Searching for text, sending logs, or showing new entries live. **Refresh** reads the day again.
- Showing several days at once.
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
| CHG-001 | `IAppLog`: list the days, read a day by severity in steps of 200, clear; live and dummy version with sample entries | Tests: newest first, filter, next 200, damaged line, file in use, clear deletes only log files | Pending |
| CHG-002 | `LogsViewModel` and `LogEntryViewModel`: filters, details, copy, open folder, clear | Tests on sample data: each action; clearing asks, and does nothing if the user says no; entries are released when leaving | Pending |
| CHG-003 | `LogsView`, icon, menu item, `DocumentKind.Logs` | The window test opens it in all three themes without binding errors; looked at in the window | Pending |
| CHG-004 | Wiki: Design, Architecture Overview, End-to-End Checklist; README if the owner wants it there | Links checked | Pending |

## Acceptance Criteria

- [ ] All requirements R1 to R8 work on real files and with `--dummy`.
- [ ] A day with 10,000 entries opens without a UI pause above 0.2 s, and adds less than 20 MB of memory.
- [ ] Memory returns to about the earlier value after leaving the screen.
- [ ] Clearing never deletes anything but log files.
- [ ] All tests pass, and the build has no warnings.

## Rollback

Revert the commit. The log is still written.

## Verification Results

None yet.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2027-01-01 | The whole plan, after Phase 1 of `MG-0025` is signed off and merged | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Pending
