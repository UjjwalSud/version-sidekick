# MG-0013 — Keep Settings in a Data Folder Next to the App

- **Ticket Number:** MG-0013
- **Branch:** `main`
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-27 (built and tested)
- **Last Checkpoint:** 2026-12-27, CHG-005

## Objective

Keep everything the app saves in one `Data` folder next to the program, so that a copy of the app is complete in itself and later files have a clear place.

## Requirements

| ID | Requirement |
|---|---|
| R1 | The app saves its settings in `Data\settings.json`, next to the program. The backup and any damaged file are kept there too. |
| R2 | If that folder cannot be written to, such as in `C:\Program Files`, the app uses `%LocalAppData%\VersionSidekick`, as today. |
| R3 | This is the same for a published copy and when running from source. |
| R4 | Existing settings are not copied. The app is still in development. |
| R5 | A `Data` folder is never committed to Git. |
| R6 | History and Incoming / outgoing show the date and time of each commit. |

## Current Implementation

`SettingsStore.DefaultFile` always points to `%LocalAppData%\VersionSidekick\settings.json`. If that file is missing, `CopyOldSettings` copies settings from the time the app was called MyGit. `SettingsStore` already accepts any path, and creates its lock from it.

## Proposed Solution

```
VersionSidekick\
├─ VersionSidekick.App.exe
├─ (program files)
└─ Data\
   ├─ settings.json
   └─ settings.json.bak
```

- **One place decides:** a small class, `DataFolder`, in `Infrastructure/Common`, returns the folder. Files added later use it as well.
- **The rule:** use `Data` next to the program and create it if needed. If it cannot be written to, use `%LocalAppData%\VersionSidekick`.
- **From source,** the folder is in the build output, such as `src/Host/App/bin/Debug/net10.0-windows/Data`.
- **Updating is safe:** the published files never contain `settings.json`, so copying a new version over an old one keeps the user's settings.
- **Less code:** the copy from the MyGit folder and its tests are removed, following R4. The old files stay on disk.
- **Date and time:** both screens use the same commit list, so one new column covers them. It shows the author date in the user's own time zone and Windows format. In a narrow list the commit ID is hidden; the tooltip still shows it.

## Out of Scope

- Copying settings between the two locations
- Choosing another folder in Settings
- Saving anything new

## Applicable Rules, Decisions and Followups

- **Rules:** `RULE-001`, `RULE-002`, `RULE-008`, `RULE-015`, `RULE-017`.
- **Decisions:** `D-016` stays: one `settings.json`, without Git data or credentials. A new decision, `D-020`, records its location.

## Risks and Compatibility

| Risk | Handling |
|---|---|
| Someone shares a copy they have already used | `Data` holds repository paths, but no passwords. The Wiki says to share a fresh copy. |
| Two copies of the app have separate settings | Expected. Noted in the Wiki. |
| Deleting `bin` also deletes the settings used when running from source. Debug and Release have separate settings | Accepted by the owner. A normal build does not touch `Data`. |

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | `DataFolder` in `Infrastructure/Common`, used by `Startup.cs` | Tests: folder created, and read-only | Done |
| CHG-002 | Remove the copy from the MyGit folder, with its tests | Build, all tests | Done |
| CHG-003 | Ignore `Data` folders in `.gitignore`, without hiding source folders | `git check-ignore` | Done |
| CHG-004 | Wiki: Architecture Overview, Local Setup, `D-020` | Link check | Done |
| CHG-005 | Date column in `CommitReviewView`, `CommitViewModel.Date`, and new README screenshots | Test; window in both themes and at the smallest size | Done |

## Acceptance Criteria

- [x] Settings are saved in `Data` next to the program, and nothing is written to `%LocalAppData%`.
- [x] If that folder cannot be written to, they are saved in `%LocalAppData%\VersionSidekick`.
- [x] Running from source uses the `Data` folder in the build output.
- [x] History and Incoming / outgoing show the date and time of each commit.
- [x] All tests pass, with no build warnings.

## Rollback

Revert the commit. The settings in `%LocalAppData%` are still there.

## Verification Results

Recorded 2026-12-27:

- Build without warnings; 173 of 173 passed. Two tests for the data folder were added, and the five for the MyGit copy removed.
- A copy of the app with a `Data` folder saved its settings there, and the settings in `%LocalAppData%` stayed the same.
- The date column was seen in the window on sample data: Incoming in both themes, History in the light theme, and at 960 × 700.
- Not checked: a copy in `C:\Program Files`. A folder without write permission is covered by a test.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | | CHG-001 to CHG-004 | Done |

## Completion Status

- **Owner Completion Sign-Off:** Signed off 2026-12-27
