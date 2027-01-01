# MG-0025 — Reliability and Responsiveness

- **Ticket Number:** `MG-0025` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `fix/MG-0025-reliability`
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2027-01-01 (Phase 1 implemented and tested)
- **Last Checkpoint:** `CHG-015`. All three phases signed off 2027-01-01

## Objective

Keep the app open and responsive through a whole working day, also when something unexpected happens, and keep a record of what went wrong. The reasons and measurements are in the [audit](../../Testing/Audit-2027-01.md).

## Requirements

| ID | Requirement | Finding |
|---|---|---|
| R1 | No repository content can close the app, and least of all at every start | `A-01` |
| R2 | An unexpected error is recorded and shown, and the app stays usable | `A-02`, `A-05`, `A-11` |
| R3 | A slow or missing drive never freezes the window | `A-03`, `A-12` |
| R4 | An operation ends when Git ends | `A-04` |
| R5 | A very large file does not make the app heavy | `A-06`, `A-13` |
| R6 | Closing the window never hides a running operation | `A-07` |
| R7 | Sharp text on every screen | `A-08` |

For the log, requested by the owner 2027-01-01:

| ID | Requirement |
|---|---|
| L1 | One file per day, `Data/Logs/YYYY-MM-DD.jsonl`, that only grows at its end |
| L2 | Each entry has the time, severity, operation, exception type, message, stack trace and app version |
| L3 | Information, Warning and Error, for handled and unexpected exceptions in the whole app |
| L4 | Safe from several threads, and never blocks the UI |
| L5 | The same exception is not recorded twice |
| L6 | A failure of the log never closes or disturbs the app |
| L7 | Files older than 30 days are removed automatically |
| L8 | Never contains credentials, tokens or other sensitive information |
| L9 | Separate from Git Output. No logging package, database or telemetry |

The screen that shows the log is a ticket of its own, [MG-0026](../Active/MG-0026--application-logs-screen.plan.md).

## Current Implementation

The findings are described with file and line in the [audit](../../Testing/Audit-2027-01.md#confirmed-findings). There is no log today: handled Git errors appear only in Git Output, which is empty again after a restart, and unexpected errors only in the Windows event log.

## Proposed Solution

Three phases. Each ends with test results and a stop for the owner's approval.

| Phase | Changes | Contents |
|---|---|---|
| 1. A log, no crashes, no freezes | `CHG-001` to `CHG-009` | The log, all three High findings, and two small error fixes |
| 2. Heavy and unusual cases | `CHG-010` to `CHG-013` | Rarer, or less harmful |
| 3. Screens and download | `CHG-014` and `CHG-015` | Needs a check by a person, and best done before the first download |

No new package, project or layer. On screen, only two things are new: a short message after an unexpected error, and the question before closing during an operation.

### The log

A new module, `Logs`, built like the others:

| Part | Where |
|---|---|
| `LogLevel` (`Information`, `Warning`, `Error`) | `Domain/Enums/Logs` |
| `LogEntry` | `Domain/Logs` |
| `IAppLog`: write an entry, and finish writing before the app closes | `Application/Logs` |
| `AppLog`, which writes the files, and `LogCleaner`, which removes sensitive text | `Infrastructure/Logs` |
| `DummyAppLog`, which keeps entries in memory, because sample data is never saved | `Infrastructure.Dummy/Logs` |
| `ErrorHandler`, for errors that nothing else has handled | `App/Services` |

One entry is one line. This example is spread over several lines to be readable:

```json
{
  "time": "2027-01-01T14:03:22.481+05:30",
  "level": "Error",
  "operation": "Refresh [D:\\Samples\\shop-api]",
  "exceptionType": "System.FormatException",
  "message": "The date could not be read.",
  "stackTrace": "   at VersionSidekick.Infrastructure.Common.CommitParser.Parse(String output)\n   at …",
  "version": "0.1.0"
}
```

**How each requirement is met**

| Requirement | How |
|---|---|
| L1 | The file is opened to append, and closed again. The day is the local date, so an app that stays open past midnight starts a new file. If `Data` cannot be written to, the log goes to `%LocalAppData%\VersionSidekick\Logs`, like the settings (`D-020`) |
| L4 | Writing an entry only puts it in a queue in memory. One background task writes the file. The queue holds at most 1,000 entries; if it is full, new ones are dropped |
| L4, several windows | Only one window can have the file open for writing. Another one tries again for a moment, in the background |
| L5 | An exception that passes through several places is recorded at the first one. The same error with the same text, coming back within one minute, is also recorded once. This keeps an error that repeats all the time from filling the disk |
| L6 | Any error while writing is ignored, and the next entry is tried again. When the app closes, it waits at most one second for the last entries |
| L7 | Checked at start, and again when a new day begins. Today and the 30 days before are kept. The date comes from the file name, and only names like `2027-01-01.jsonl` are ever deleted |
| L9 | Built with what .NET already contains: `System.Threading.Channels` and `System.Text.Json` |

**What is recorded**

| Level | What |
|---|---|
| Error | Every unexpected exception, and Git failures that Git Output shows as errors, such as a failed sign-in |
| Warning | Git failures where the user only has to do something first, such as a rejected push. Settings that were damaged or could not be saved, a program that could not be started, the clipboard or the Explorer menu that could not be used |
| Information | Start and end of the app, with the versions of the app, Windows and .NET |

**Handled, but not recorded,** because nothing went wrong: operations that the user cancels, a try that works on the next attempt, folders that cannot be read while searching for repositories, a folder name that is still being typed, a branch that is not merged (the app asks), and an image that Windows cannot show (the screen says so).

**What is left out for safety**

- **Git's text is not copied completely.** Git's messages can include the output of hooks and servers, which may contain anything. Only the lines that start with `fatal:` or `error:` are recorded, with the kind of failure. The full text stays in Git Output, as today.
- **Cleaned before writing,** in the operation, message and stack trace, and in inner exceptions: user names and passwords in addresses, everything after `?` in an address, `Authorization` headers, values after words such as `password`, `token` and `secret`, and known forms of tokens, such as those of GitHub, GitLab, Azure DevOps and AWS.
- **Never given to the log:** file contents, comparisons, commit messages, Git's settings and environment variables.
- **Shortened:** the user's own Windows folder becomes `%USERPROFILE%`. A message has at most 4,000 characters, and a stack trace 16,000.
- **What remains:** names of repositories, folders and branches, because an entry is of little use without them. Cleaning by pattern cannot recognise every possible secret, which is why Git's text is limited as well. The log never leaves the computer by itself.

Stack traces name the methods but no line numbers, because the published program contains no debug information. That stays as it is.

### Unexpected errors (`A-02`)

`ErrorHandler` covers the UI, background tasks and the last moment before a crash. It records the error and shows "Something went wrong. The details are in the application log." in the corner of the window. The app stays open. `RepositorySession` handles any exception of an operation in the same way, and always becomes ready again. If the last repository cannot be opened at start, the Repositories document is shown.

## Out of Scope

| Item | Where it goes |
|---|---|
| The Application Logs screen | `MG-0026` |
| Automatic build and tests (`A-09`, `FU-005`) | A ticket of its own, recommended after Phase 1 |
| Signing, installer and download | `MG-0009` |
| Saving drafts of commit messages | The owner's choice. A new feature, not a fix |
| `xunit.v3` (`A-15`) | Later |
| Everything under [Not recommended](../../Testing/Audit-2027-01.md#not-recommended) | Not planned |

## Applicable Rules, Decisions and Followups

- `RULE-001`, `RULE-002`: only these changes, kept simple.
- `RULE-009`: ViewModels stay free of WPF, so `ErrorHandler` is in `App`.
- `RULE-010`, `RULE-017`: `IAppLog` is a new interface with a live and a dummy version, in a module of its own.
- `RULE-011`: Git still runs only through `GitRunner`.
- `RULE-015`: the app never logs passwords or tokens. Test data uses made-up ones.
- `D-020`: the log goes in the existing `Data` folder.
- `D-023`: one branch for the ticket.
- **New decision, recorded when this plan is approved:** `D-024`, a local log in daily files that are kept for 30 days, without packages or telemetry.
- `FU-006`, `FU-012`: touched, not solved.

## Risks and Compatibility

| Risk | Answer |
|---|---|
| A secret in a form that the cleaning does not know | Git's text is limited to two kinds of lines, and contents are never recorded. Tests cover the known forms |
| `Data` is copied to someone else, with the log in it | It already lists the repository paths. The Wiki says to share only a fresh copy, and will name the log too |
| The last entries are lost if Windows or the computer stops suddenly | Accepted. Entries are normally written within moments |
| Moving Git off the UI thread changes the order of events | Results still return to the UI thread. All tests are run, and the window is used on a temporary repository |
| Staying open after an error could leave a screen in an odd state | The next refresh reloads every screen |
| Not waiting for all output could cut off Git's last lines | The short wait starts only after Git has ended, when its own output is already written |
| Another scale setting can change how the window looks | Only in Phase 3, with a check by the owner |

Settings files and repositories are not affected.

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| **Phase 1** | | | |
| CHG-001 | Module `Logs`: level, entry, `IAppLog` and the dummy version | Build; architecture tests | Done |
| CHG-002 | `AppLog`: daily files, queue, one entry per error, 30 days, several windows (L1 to L7) | Tests: all fields; earlier lines unchanged; 8 threads and 2 writers lose nothing; a new day; day 30 kept and day 31 removed; other files untouched; a locked or read-only folder causes no error | Done |
| CHG-003 | `LogCleaner` and the limits on Git's text (L8) | Tests with made-up secrets in each form, in the message, the operation and an inner exception, and a hook that prints one | Done |
| CHG-004 | Record handled failures: `RepositorySession` and the ViewModels that show Git errors, `SettingsStore`, `ShellService`, `ExplorerMenu` | Tests: a failed push gives one entry with the right level; cancelling gives none; Git Output is unchanged | Done |
| CHG-005 | Safety net: `ErrorHandler`, `RepositorySession`, start without the last repository (`A-02`) | Tests: usable after an unexpected error, recorded once; message seen in the window | Done |
| CHG-006 | Read odd commit and stash dates: `CommitParser`, `StashService` (`A-01`) | Test with commits at `+51800` and `+1500`; the published program opens such a repository twice | Done |
| CHG-007 | Run Git and the folder checks on a background thread: `GitRunner`, `GitServiceBase`, `RepositoryService` (`A-03`, `A-12`) | Test that no service blocks the calling thread; the audit's measurement with unreachable computers repeated | Done |
| CHG-008 | Handle failures in `PublishAsync` and `InitAsync` (`A-05`, `A-11`) | One test for each | Done |
| CHG-009 | Wiki: `D-024`, Architecture Overview, Local Setup, Publishing, End-to-End Checklist | Links checked | Done |
| **Phase 2** | | | |
| CHG-010 | Wait at most 2 seconds for output after Git has ended (`A-04`) | Test with a hook that leaves a program running | Done |
| CHG-011 | Stop reading a comparison at the limit, and keep a hash instead of the text (`A-06`) | Test; the audit's memory measurement repeated | Done |
| CHG-012 | Do not read images above 50 MB (`A-13`) | Test with a small limit | Done |
| CHG-013 | Ask before closing during an operation (`A-07`) | Test of the ViewModel; seen in the window | Done |
| **Phase 3** | | | |
| CHG-014 | Manifest with `PerMonitorV2` (`A-08`) | Setting read from the running program; the owner looks at two screens with different scales | Done |
| CHG-015 | Publish only English .NET messages (`A-14`) | Published folder about 9 MB smaller, and it starts | Done |

## Acceptance Criteria

Phase 1:

- [x] The repositories from `A-01` open, also at the next start.
- [x] An unexpected error shows a message and gives one entry with all fields, and the next operation works.
- [x] None of the made-up secrets in the tests appears in a log file.
- [x] Writing 1,000 entries causes no UI pause above 50 ms.
- [x] The app works normally when the log cannot be written.
- [x] Files older than 30 days are gone after a start, and nothing else is deleted.
- [x] Git Output shows the same as before.
- [x] Starting with three repositories that cannot be reached causes no UI pause above 0.5 s.

Phase 2:

- [x] A commit with the hook from `A-04` ends within 3 seconds.
- [x] A 109 MB text file adds less than 50 MB of memory.
- [x] Closing during an operation asks first.

Phase 3:

- [ ] Text is sharp on two screens with different scales, checked by the owner. **Moved to `FU-006`:** both screens of the owner use 100%. The window was checked at other scales without such a screen.

Every phase:

- [x] Memory and handles in the repeated-work check are not clearly higher than in the audit.
- [x] All tests pass, and the build has no warnings.

## Rollback

Revert the commit of the phase. Nothing is migrated. Log files that are left behind can be deleted by hand.

## Verification Results

### Phase 1, 2027-01-01

| Check | Result |
|---|---|
| Build | No warnings, no errors |
| Tests | 328 of 328 passed. 264 before; 64 are new |
| Published program on a repository with the time zone `+51800` | Stayed open 3 times of 3, also when it was the last repository. Before, it ended at every start |
| Published program: start, normal end, and a repository that is missing | Each gave the right entry; the user folder shown as `%USERPROFILE%` |
| Published program when the log cannot be written | Started, worked and closed normally |
| 1,000 errors at once in the real window | Handed over in 1 to 2 ms, longest UI pause 1 ms, none lost (3 rounds) |
| Start with three repositories on computers that do not answer | Longest UI pause 89 to 122 ms in 3 runs. One more run, while three copies of the app started at the same time, had 494 ms. Normal repositories gave 144 to 205 ms. Before: 42.2 s |
| Open a repository on a computer that does not answer | Takes 20 s as before, but the longest UI pause is 31 ms. Before: 21.0 s |
| Unexpected error in the real window | The message is shown in the corner, and the window stays open |
| Refresh of the small repository, 40 times | Median 339 ms (audit: 250 to 450 ms); longest UI pause 31 ms |
| Refresh of the large repository, 15 times | Median 1.4 s (audit: 1.1 to 1.5 s); longest UI pause 18 ms |
| Repeated work, 61 rounds | Managed memory 7.5 → 9.5 MB, private 83 → 91 MB, handles 603 → 617. About the same as in the audit |

**Small differences from the plan**

- The repository that is open is added to the operation in brackets. Without it, "git push" would not say where.
- `GitException` has a new property, `IsGitOutput`. Texts that the app wrote itself are recorded completely, and only Git's output is limited.
- `.gitignore` has an exception for `src/**/Logs/`. Its general rule for log folders would have left the new source code out of the commit. Log files in `Data` are still ignored.
- The services for worktrees and for reading a changed file also do their disk work in the background, for the same reason as the others in `CHG-007`.

**Not checked:** a real drive that disconnects while the app is open, and a whole working day of use.

### Phase 2, 2027-01-01

| Check | Result |
|---|---|
| Build | No warnings, no errors |
| Tests | 332 of 332 passed, 4 of them new |
| Commit with a hook that leaves a 12-second program running | 2.3 s, twice. Before: 12.9 s. What the hook printed is still shown |
| A changed file of 109 MB | Private memory 91 → 101 MB at most, 73 MB afterwards. Before: 87 → 526 MB, and 218 MB of it stayed in use |
| Closing the real window during an operation | Asks, and stays open when the answer is no |
| Published program | Starts, opens the repositories and closes normally |
| Refresh of the small repository, 30 times | Median 343 ms, longest UI pause 18 ms |
| Repeated work, 61 rounds | Managed memory 7.7 → 9.6 MB, private 81 → 91 MB, handles 616 → 612. About the same as in the audit |
| UI pauses during repeated work | Longest 597 ms while the app was also being published, and 236 ms in a run of 15 rounds on a quiet computer |

**Good to know**

- The program that a hook leaves running keeps two background threads of the app waiting until it ends. They use almost nothing.
- An image above 50 MB is read up to the limit before the app stops, because only then is the size of a file in Git LFS known. An image in the working folder is not read at all.

**Not checked:** shutting down Windows during an operation, and images above 50 MB from Git LFS.

### Phase 3, 2027-01-01

| Check | Result |
|---|---|
| Build | No warnings, no errors |
| Tests | 333 of 333 passed, 1 of them new: the program contains the manifest |
| Setting read from the published program | 2, "per monitor". Before: 1, "system" |
| The real window told to change to 150%, 125%, 200% and back to 100% | It draws itself at each scale. Pictures at 150% and 100% are sharp, and nothing is misplaced |
| Published folder | 133 MB instead of 141 MB. Only the translations of .NET messages in 13 languages are gone |
| Published program | Starts in 1.25 s (6.3 s the very first time after publishing), 70 MB private memory, as in the audit |

**Not checked:** a real screen with another scale. Both screens of the development computer use 100%.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2027-01-01 | One file with the last error | Not approved; the owner asked for a log instead |
| v2 | 2027-01-01 | The log in Phase 1, with new change numbers. The screen moved to `MG-0026` | Approved: start Phase 1, without committing. Phases 2 and 3 wait for their own approval |
| v2 | 2027-01-01 | Phase 2, on the same branch | Approved |
| v2 | 2027-01-01 | Phase 3, on the same branch | Approved |

## Completion Status

- **Phase 1:** signed off by the owner 2027-01-01
- **Phase 2:** signed off by the owner 2027-01-01
- **Phase 3:** signed off by the owner 2027-01-01
- **Owner Completion Sign-Off:** 2027-01-01
