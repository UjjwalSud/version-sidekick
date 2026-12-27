# MG-0005 — Multi-Repository Workspace

- **Ticket Number:** `MG-0005` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `main`
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-27 (Stage B built and tested)
- **Last Checkpoint:** CHG-010. Signed off

## Objective

Let the user keep all their local repositories in one list, see at a glance which ones need attention, and move between them quickly.

**Starts when:** `MG-0003` is completed and approved by the owner (see [Roadmap fit](#roadmap-fit)).

## Requirements

| ID | Requirement |
|---|---|
| R1 | Register and remove local repositories. Removing one never touches its files. |
| R2 | Group repositories by project or client. |
| R3 | Mark repositories as favourite, and pin them. |
| R4 | Find the Git repositories inside a chosen folder. |
| R5 | Show name, current branch, incoming and outgoing counts, and uncommitted changes. |
| R6 | Refresh one or several repositories. |
| R7 | Fetch several repositories. |
| R8 | Open a repository in Windows Explorer, Visual Studio, VS Code or Terminal. |
| R9 | Switch quickly between repositories. |
| R10 | Save the list, groups, favourites and preferences locally. Save no Git data, credentials or tokens. |
| R11 | Work with both the dummy and live providers, in the existing compact design. |
| R12 | List each repository only once. |
| R13 | Handle repositories that were moved or deleted. |
| R14 | Protect saved settings from corruption, and from several VersionSidekick windows saving at once. |
| R15 | Show progress while fetching several repositories, allow cancelling, and continue when one fails. |
| R16 | Keep commit message drafts separate for each repository. |

## Current Implementation

| Area | Today | Effect on this feature |
|---|---|---|
| Saved data | `ISettingsStore` keeps one `AppSettings` record in `%LocalAppData%\VersionSidekick\settings.json`. The dummy store keeps it in memory. | JSON storage already exists. Extend it; add no second store. |
| Damaged or unreadable settings | `SettingsStore` falls back to defaults, and the next change overwrites the file. | Acceptable for a theme, but it would erase the user's repository list. |
| Two VersionSidekick windows | Each writes its own copy of all settings, also on closing. | The window closed last would undo repositories added in the other. |
| Repository list | `IRecentRepositories` keeps the last 20 opened paths. | Still used for start-up and recent order. It cannot hold groups or pins, and it drops old entries. |
| Status | `IRepositoryService.GetStatusAsync(path)` returns the branch, counts and changed files for any path. | Covers R5 without a contract change. |
| Fetch | `ISyncService.FetchAsync(path)` works for any path. | Covers R7 without a contract change. |
| Operations | `RepositorySession` holds one open repository and runs one operation at a time. | Keep this. The list only reads other repositories, or fetches them. |
| Switching | The toolbar picker shows recent names only. A typed commit message, the Amend option and the "Last fetched" time carry over to the next repository. | Must be fixed before switching is made faster. |
| Opening elsewhere | `IShellService` opens Explorer, and opens files in an editor. | Needs Visual Studio, VS Code and Terminal for folders. |

Checked on the development machine:

- `git fetch` succeeds silently when a repository has no remote, so VersionSidekick must check for one or it would claim a fetch.
- In a linked worktree `.git` is a file, not a folder. Discovery must accept both.
- Windows' "App Paths" registry entries list Visual Studio, VS Code and Terminal. VS Code is not in either folder that VersionSidekick searches today.
- The menu style has no template for submenus.

## Roadmap fit

| Phase | Relation |
|---|---|
| 1. Foundation | No change. The layers, `GitRunner` and shared models are reused. |
| 2. UI with dummy data | No change to its scope. It supplies the Repositories document, picker and sample repositories that are extended here. |
| 3. Live Git | A prerequisite: it supplies the saved settings, live status and live fetch. `MG-0003` excludes new features, so this work is not added to it. |

**Approved:** this is **Phase 4**, after version 1 (`D-015`). It repeats the same approach on a small scale: contract, then UI on dummy data with owner feedback, then live. The three existing phases and the version 1 scope stay as they are.

## Proposed Solution

### Shared models and contracts

| Layer | Change |
|---|---|
| `Domain/Repositories` | New record `RegisteredRepository(string Path, string? Group, bool IsFavourite, bool IsPinned)` |
| `Domain/Settings` | `AppSettings` gains `IReadOnlyList<RegisteredRepository>? Repositories`. Null means "never set up". |
| `Application/Repositories` | `IRepositoryService` gains `FindRepositoriesAsync(string folder, IProgress<string>? progress, CancellationToken ct)`, which returns paths. Both providers get it together (`RULE-010`); until stage B, the live one reports that it is not available yet. |
| `Application/Settings` | `ISettingsStore.Update` returns `bool`: false if the change could not be saved. |
| `Presentation/Common` | `IShellService` gains `bool OpenFolder(string path, FolderTool tool)`, with the enum `FolderTool { VisualStudio, VisualStudioCode, Terminal }`. This is not a provider contract. |

`RepositoryStatus`, `ISyncService` and `IRecentRepositories` do not change. No new project, package or service interface is needed.

### Saved data

```json
{
  "IsDark": true,
  "RecentRepositories": [ "D:\\work\\shop-api" ],
  "Repositories": [
    { "Path": "D:\\work\\shop-api", "Group": "Contoso", "IsFavourite": true, "IsPinned": false }
  ]
}
```

- **Only the user's choices are saved.** Names come from the path; branch, counts and changes are read from Git each time and kept in memory.
- **No duplicates:** every repository is added through `OpenAsync`, which returns its top folder. A subfolder, a different letter case or a trailing slash therefore leads to the same entry. Adding it again only says that it is already listed. Duplicates found in the file are merged when it is read.
- **First run:** the list is filled from the recent repositories, so nothing the user has disappears.
- **Protected from corruption:** each save writes a temporary file and then replaces the old one, which is kept as `settings.json.bak`. If the file is damaged, VersionSidekick keeps it as `settings.json.bad`, loads the backup and tells the user. If the file exists but cannot be read, VersionSidekick does not overwrite it.
- **Protected from other windows:** a save takes a lock shared by all VersionSidekick windows (a named mutex), reads the latest file, applies only its own change and saves. Other windows see the change when they next show the list.
- **Failed saves:** the change stays in use, the user is told, and it is saved together with the next change.

### ViewModels

- **`WorkspaceList`** (`Presentation/Repositories`) adds, removes, groups, favourites and pins through `ISettingsStore`. One class serves both providers, because only the store behind it differs.
- **`RepositoriesViewModel`** gains the groups, filter, discovery, refresh and fetch commands.
- **`RepositoryViewModel`** becomes observable and shows its own status. Rows are kept when the list is rebuilt, so their status does not flicker.

### Behaviour

| Topic | Rule |
|---|---|
| Registering | Opening, cloning or creating a repository registers it. Discovery registers what the user ticks. |
| Groups | A repository has at most one group. A group exists while it has a repository in it. Groups can be renamed, or removed without removing their repositories. |
| Pinned and favourite | Pinned repositories come first in their group and in the picker. Favourites have a star and their own filter. |
| Discovery | Looks for `.git` folders and files, up to 6 levels deep. Does not look inside a found repository, linked folders, or hidden and system folders. Skips folders it may not read. Can be cancelled. Bare repositories are not listed. |
| Refresh | One repository, a group, or all shown. Runs in the background, 4 at a time, without blocking the window. Also runs when the Repositories document is shown, but not each time the window regains focus. The open repository's row follows the normal refresh. |
| Fetch | One repository, a group, or all shown. Runs as one operation, one repository at a time, so that sign-in windows never pile up. |
| Fetch progress | The status bar shows "Fetching 3 of 10: shop-api" with Git's own progress. Each row shows waiting, fetching, done or failed. |
| Fetch failure and cancel | A failure is shown on its row and the rest continue. Cancel stops the current fetch and skips the rest; repositories already fetched keep their result. Ends with a summary such as "Fetched 8 of 10. 1 failed, 1 has no remote." |
| Uncommitted changes | The number of different files that are staged, unstaged or conflicted. |
| No upstream | Shows "Not published" instead of 0 and 0. |
| Removing | Removes the repository from VersionSidekick's list and recent list only. The command says "Remove from list", and no file is changed or deleted. |
| Moved or deleted | The row stays and shows "Folder not found". **Locate…** chooses the new folder and keeps the group, favourite and pin. If that repository is already listed, nothing changes and the user is told. VersionSidekick never removes a row by itself, because the drive may only be disconnected. |
| Folder is no longer a repository, or another Git error | The row stays, with a short message, and can be located or removed. |
| Commit drafts | Each repository keeps its own message and Amend choice until VersionSidekick closes. A message that loads late, such as the one Amend fills in, is dropped if the repository has changed meanwhile. |
| Pull and push | Only for the open repository, as today. |

### Screens

**Repositories document** (extended; no new document):

```
Repositories   [Filter…]  (All | Favourites)   Refresh  Fetch all  Find…  Open…  Clone…  Create…
▾ Contoso (2)                                                               Refresh  Fetch
   ★ 📌 shop-api        main             ↓ 3  ↑ 1    4 changes          Open
        shop-web        feature/login    ↓ 0  ↑ 0    Clean              Open
▾ No group (1)
        notes           main             Not published   1 change       Open
```

- One line per repository. The full path is in the tooltip.
- The context menu has: open in Explorer, Visual Studio, VS Code or Terminal; copy path; move to group; favourite; pin; refresh; fetch; locate; remove from list.
- **Find…** shows its results in the same document, with a tick box per repository, an optional group, and "Add selected". Repositories already in the list are left out.

**Quick switch:** the toolbar picker opens with `Ctrl+R`, has a search box, and lists pinned, then recent, then other repositories. Arrow keys and Enter choose one. The Explorer panel does not change.

**Opening elsewhere:** Visual Studio opens the solution if the top folder has exactly one `.sln` or `.slnx`, otherwise the folder. Terminal falls back to Windows PowerShell. Programs are found through App Paths, and a missing one gives a clear message. The path is passed as the working folder or as a separate argument, never as part of a command line.

## Out of Scope

- Pull, push, commit or branch changes on several repositories at once
- Several repositories open at the same time
- Automatic fetching or folder watching
- Nested groups, several groups per repository, tags, drag and drop
- Sharing or syncing the list, and importing Visual Studio or VS Code workspaces
- Worktree and submodule management

## Applicable Rules, Decisions and Followups

- **Rules:** `RULE-001`, `RULE-002`, `RULE-005`, `RULE-008` to `RULE-011`, `RULE-014` to `RULE-017`. Discovery reads folders only and runs no Git command, so `RULE-011` is kept.
- **Decisions:** `D-002`, `D-005`, `D-009`, `D-011`, `D-012`, `D-014`.
- **Followups:** `FU-001` (untested sign-in cases also affect fetching several repositories), `FU-006` (manual checks).

### Owner decisions

The owner accepted every recommendation on 2026-12-27. Q1 is recorded as `D-015` and Q2 as `D-016`.

| # | Question | Approved | Alternative |
|---|---|---|---|
| Q1 | When is it built? | Phase 4, after `MG-0003` is signed off | Before that sign-off: `MG-0003` changes the same files and is still uncommitted, so the two would mix |
| Q2 | Where is the list saved? | In the existing `settings.json` | A separate `workspace.json`: a second store to maintain |
| Q3 | Register automatically on open? | Yes | Ask each time |
| Q4 | Can a group be empty? | No, it is only a name on a repository | Save groups separately, which also allows ordering |
| Q5 | How are several repositories fetched? | One at a time | Several at once: faster, but sign-in windows can pile up |

## Risks and Compatibility

| Risk | Handling |
|---|---|
| `MG-0003` changes before this starts | Check this plan against the final code first. Ask again if the scope changes (`RULE-005`). |
| Slow status on many or very large repositories | 4 at a time, in the background, each row updating by itself. Measured in CHG-009. |
| One unreachable server delays the rest of a fetch | Progress names the repository, and Cancel stops the run. |
| Commit message sent to the wrong repository after a switch | CHG-004 keeps the draft with its repository. |
| Settings cannot be saved | The user is told; see Saved data. |
| An older VersionSidekick runs beside the new one | It does not use the lock. Only new versions are protected. |
| Going back to an older VersionSidekick | It ignores the new list, and removes it from the file when it next saves. Recent repositories are kept. |

## Atomic Change Register

**Stage A — UI on dummy data.** Tried with `--dummy` only.

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | `RegisteredRepository`, `AppSettings.Repositories`, the contract changes, dummy discovery, and sample data with groups, a missing folder and a failing remote | Build; dummy tests | Done |
| CHG-002 | `WorkspaceList`: first-run fill, automatic registration, no duplicates, remove, locate | ViewModel tests | Done |
| CHG-003 | Repositories document: groups, filter, favourites, pins, status, refresh, fetch with progress and cancel, Find, Locate; submenu, star and pin styles | ViewModel tests, including one failure among several and cancelling midway; window run in both themes | Done |
| CHG-004 | Quick switch with search and `Ctrl+R`; draft message, Amend and "Last fetched" kept per repository | ViewModel tests, including a switch while Amend is loading; keyboard-only window run | Done |
| CHG-005 | `OpenFolder` for Visual Studio, VS Code and Terminal, with menu items | ViewModel tests; each program opened by hand, and one missing program | Done |

**Gate: stop here. Stage B starts only after the owner approves the UI.** The approval is recorded in the Approval History.

**Stage B — live integration**

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-006 | Protected saving in `SettingsStore`: backup, recovery, lock between windows | Tests: old, damaged and locked files, a failed save, and two processes saving at once | Done |
| CHG-007 | Live discovery | Tests on temporary folders: nested, worktree, linked, unreadable, cancelled | Done |
| CHG-008 | Live list, status and fetch: moved folder, no remote, no upstream, detached HEAD, no commits | Tests with temporary repositories and local remotes | Done |
| CHG-009 | Full check with 50 temporary repositories | [Verification Checklist](../../Testing/Verification-Checklist.md); measured times recorded here | Done |
| CHG-010 | Wiki: Architecture Overview, Design, Followups, Roadmap status | Links checked | Done |

## Acceptance Criteria

- [x] Repositories can be added, found in a folder, grouped, renamed as a group, made favourite, pinned and removed, and all of it is still there after a restart.
- [x] Removing a repository from the list changes nothing on disk.
- [x] Each row's branch, counts and changes match `git status` for that repository.
- [x] The same repository cannot be listed twice, whichever way it is added.
- [x] A moved repository can be located without losing its group, favourite or pin.
- [x] A damaged settings file is recovered from its backup, and two windows saving at once lose no change.
- [x] One failing or missing repository does not stop a refresh or fetch of the others.
- [x] The window stays usable while 50 repositories refresh, and a fetch can be cancelled.
- [x] Explorer, Visual Studio, VS Code and Terminal open at the repository, or a clear message is shown.
- [x] A repository can be switched with the keyboard alone, and no draft message or Amend choice moves to another repository.
- [x] `settings.json` contains no Git status, credentials or tokens, and an existing file is read without loss.
- [x] Everything except opening external programs can be tried with `--dummy`. The sample folders do not exist, so those actions show "Location not found".
- [x] All automated and architecture tests pass, with no build warnings.

## Rollback

Revert the `MG-0005` commits. No data conversion is needed: `settings.json` stays readable, and only the repository list is lost, as described under Risks.

## Verification Results

**Stage A (2026-12-27, dummy data)**

| Check | Result |
|---|---|
| Build | No warnings or errors |
| Automated tests | 143 of 143 passed, 16 of them new |
| Window, both themes | Repositories document, quick switch and Find viewed at 100% scaling. At the smallest window size the rows leave out the Open button, so that names stay readable |
| Keyboard | Quick switch, menus with submenu, pin, move to group, collapse and open worked. Focus stays on the same row when the list is reordered |
| Fetch all on the samples | "Fetched 4 of 8. 2 failed, 2 have no remote."; cancelling midway is tested |
| Other programs | Visual Studio, VS Code and Terminal opened a temporary folder with spaces and a semicolon in its path. A program that is not registered is reported as missing |

Not checked: the Windows PowerShell fallback, because Terminal is installed; opening a folder with a single solution in Visual Studio; a screen reader; 150% and 200% scaling (`FU-006`).

Small additions to the approved design:

- `GitErrorKind.FolderNotFound`, used by both providers, so that a missing folder and a folder without a repository can be told apart.
- In the dummy provider, a real folder chosen in a folder window counts as a sample repository, so that **Open** and **Locate** can be tried. Find returns the unlisted samples for any folder. Real folders are never read or changed.
- The toolbar and filter of the Repositories document use two rows, because one does not fit the default window.

**Stage B (2026-12-27, live)**, on temporary repositories and local remotes only

| Check | Result |
|---|---|
| Build | No warnings or errors |
| Automated tests | 176 of 176 passed, 22 of them new |
| Saving | Old, damaged, missing and unreadable files, a failed save, two windows, and three processes saving 120 changes at once: nothing lost |
| Discovery | Nested, worktree, bare, hidden, linked, circular and unreadable folders, the depth limit and cancelling |
| List | Moved and former repositories, no remote, unpublished, detached, no commits, a failing remote, and cancelling a stalled fetch |
| Rows compared with `git status` | The same for all 50 repositories |

Measured in the real window, off screen, with 50 small repositories of about 50 changed files:

| Action | Time | Longest pause of the window |
|---|---|---|
| Find | 0.2 s | 0.2 s |
| Add | 10.3 s | 0.9 s |
| Refresh | 4.0 to 5.7 s | 0.1 to 0.5 s |
| Fetch from a local remote | 37.7 s | 0.1 s |
| Cancel a fetch | Below 0.1 s | |

Not checked: large repositories in the list, signing in while fetching several (`FU-001`), 150% and 200% scaling and a screen reader (`FU-006`).

Small additions to the approved design:

- `ISettingsStore.LoadProblem`, in both providers, so that the user is told about damaged or unreadable settings at the start.
- A missing `settings.json` is also restored from its backup.
- A listed folder that is no longer a repository is reported, instead of Git using a repository further up.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-27 | CHG-001 to CHG-009, with the recommendations for Q1 to Q5 | Approved |
| v2 | 2026-12-27 | R12 to R16, Phase 4 after `MG-0003`, and owner approval of the UI before live integration. The change register was reordered to match. | Requested by the owner |
| UI | 2026-12-27 | Stage A, tried with `--dummy` | Approved |
| Stage B | 2026-12-27 | Start of CHG-006 to CHG-010 | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Signed off 2026-12-27
- Move this plan to `Completed/` only after sign-off. No automatic Git operations (`RULE-012`).
