# MG-0014 — Copy Code, Explorer Menu and Fetch Message

- **Ticket Number:** MG-0014
- **Branch:** `main`
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-27 (read against the current code)
- **Last Checkpoint:** 2026-12-27, signed off

## Objective

Three small improvements for daily use: copy lines from the code comparison, open a folder in VersionSidekick from Windows Explorer, and an honest message when there is nothing to fetch from.

## Requirements

| ID | Requirement |
|---|---|
| R1 | One or more whole lines of the comparison can be selected and copied, in every place that shows it (`FU-008`). |
| R2 | The copied text is only the code: no line numbers, no `+` or `−`, no headings and no filler lines. |
| R3 | Side by side, lines are copied from the side that was clicked. |
| R4 | A setting adds or removes **Open in VersionSidekick** in the right-click menu of folders in Windows Explorer. It is off until the user turns it on. |
| R5 | The menu item opens that folder's repository. A folder that is not a repository gives a clear message. |
| R6 | Fetch in the toolbar says so when the repository has no remote (`FU-010`). |

## Current Implementation

- **Comparison:** `DiffView` shows the lines in an `ItemsControl`, which has no selection. All filler lines are the same object, and lines are records that count as equal when their contents are. Both would confuse a list with selection.
- **Explorer:** the app ignores a folder given on the command line, and always opens the last repository. It writes nothing to the registry.
- **Fetch:** `SyncViewModel.FetchAsync` does not look for a remote. The Repositories document already does.

## Proposed Solution

### Copy lines

- Click selects a line; Shift+click, dragging or Shift+arrow keys select several. `Ctrl+A` selects all.
- `Ctrl+C`, or right-click and **Copy**, copies them.
- The three lists become `ListBox` controls with the same look and virtualization. The text to copy is put together in a ViewModel, where it can be tested.

### Explorer menu

- **Setting:** Settings gets a row "Windows Explorer menu", with **On** and **Off**.
- **Registry keys**, for the current user only, so no administrator rights are needed:

  | Key under `HKEY_CURRENT_USER\Software\Classes` | Used when right-clicking |
  |---|---|
  | `Directory\shell\VersionSidekick` | a folder |
  | `Directory\Background\shell\VersionSidekick` | the empty space in an open folder |

  Each has the text, the app's icon and a `command` with the program's path and the folder.
- **Turning it off** deletes only these two keys.
- **The registry is the only place this is kept.** The setting is On only if the keys point to the program that is running. After the app was moved, it shows Off, and turning it on again corrects the path.
- **Starting with a folder:** the app opens its repository instead of the last one, and adds it to the list as usual. A subfolder opens the repository it is in. If it is not a repository, the app shows the Repositories document with a message.
- **Code:** a small interface, `IExplorerMenu`, in `Presentation/Common/Interfaces`, implemented in `App/Services`.

### Fetch

Before fetching, look for a remote. Without one, show "This repository has no remote to fetch from." and do not change the "Last fetched" time.

## Out of Scope

- Selecting part of a line
- Right-clicking files or drives in Explorer
- Using a window that is already open: each use of the menu opens a new one
- The short menu of Windows 11 (see Risks)

## Applicable Rules, Decisions and Followups

- **Rules:** `RULE-001`, `RULE-002`, `RULE-009`, `RULE-014`, `RULE-015`, `RULE-017`.
- **Decisions:** a new decision, `D-021`, records that the app writes to the registry only for this setting and only for the current user.
- **Followups:** closes `FU-008` and `FU-010`.

## Risks and Compatibility

| Risk | Handling |
|---|---|
| Windows 11 shows the item only under **Show more options** (or Shift+right-click) | Its short menu accepts only apps installed as a Windows package. Written in the setting's description and the Wiki. |
| The app is deleted while the menu item is on | The item stays and no longer works. The Wiki says to turn it off first. |
| Selection slows down very long comparisons | Virtualization stays. Measured with a large file. |
| Both sides must still scroll together | Covered by the existing window test. |
| Tests change the real Explorer menu | They use a separate, temporary registry key. |

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Fetch message in `SyncViewModel` | ViewModel test with both providers | Done |
| CHG-002 | Selection and copying in `DiffView`, with the text built in Presentation | Tests: both sides, unified, headings and filler lines left out; window in both themes; speed with a large file | Done |
| CHG-003 | Open the folder given on the command line | Tests: repository, subfolder, not a repository, missing folder | Done |
| CHG-004 | `IExplorerMenu`, its registry keys and the setting | Tests on a temporary key: on, off, moved app; the real menu tried by the owner | Done |
| CHG-005 | Wiki: Design, Architecture Overview, Publishing, `D-021`, Followups | Link check | Done |

## Acceptance Criteria

- [x] Selected lines paste as clean code, from the side that was clicked.
- [x] Turning the setting on shows **Open in VersionSidekick** for folders, and turning it off removes it.
- [x] The menu item opens the right repository, also from a subfolder and with spaces in the path.
- [x] Fetch without a remote no longer says that it completed.
- [x] All tests pass, with no build warnings.

## Rollback

Turn the setting off, then revert the commit.

## Verification Results

Run 2026-12-27.

| Check | Result |
|---|---|
| Build | 0 warnings, 0 errors |
| All tests | 185 of 185 passed. In the run before, 2 failed: a mistake in a new check, now fixed, and an existing settings test that failed once (`FU-011`) |
| Copying | Tested for both sides, with headings and filler lines left out and tabs kept |
| Comparison of 30,001 lines | Select one: 2 ms. Select all: 30 ms. Copy all: 23 ms. Select a range of 1,000: 26 ms, and of 20,000: 1 s |
| Light and dark theme | Selection and code colours seen in both |
| Started with a subfolder, with spaces in the path | The real app opened the right repository |
| Fetch without a remote | Tested with real Git; not with the dummy provider |
| Explorer menu | Tested on a temporary registry key only |

**Checked by the owner after sign-off, 2026-12-27:** the real Explorer menu appears for a folder and inside one, opens the right repository, and goes away when turned off. Dragging selects whole lines, as planned; selecting part of a line is `MG-0015`.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-27 | CHG-001 to CHG-005 | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Signed off 2026-12-27
- **Status:** Completed
