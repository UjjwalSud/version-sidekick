# MG-0021 — Repository Folders with Fetch All and Pull All

- **Ticket Number:** MG-0021
- **Branch:** `feat/MG-0021-repository-folders`
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-30 (current code read; pulling tried in temporary repositories)
- **Last Checkpoint:** 2026-12-30, signed off

## Objective

Keep repositories that belong together, such as a frontend and a backend, in a folder in the explorer, and fetch or pull all of them in one go. The folders work like solution folders in Visual Studio: they exist only in the app, and nothing moves on disk.

## Requirements

| ID | Requirement |
|---|---|
| R1 | The explorer shows folders with their repositories. A folder can be created, renamed and removed, and can be empty. |
| R2 | Repositories are dragged into, out of and between folders, or moved from the right-click menu. Folders can be reordered too. |
| R3 | **Fetch all** and **Pull all** on a folder work through its repositories one at a time. One failure does not stop the others. |
| R4 | **Pull all** never starts a merge or rebase, never causes conflicts and never changes uncommitted work. |
| R5 | A summary says what happened, and names the repositories that need attention. |
| R6 | A folder shows how many incoming commits its repositories have. |

## Current Implementation

- The Repositories document already has **groups**: move a repository to one, rename or remove it, and refresh or fetch it. A group is only a name saved with each repository, so an empty one cannot exist.
- `RepositoriesViewModel.FetchAsync` already fetches several repositories one at a time, with a summary, and can be cancelled.
- The explorer does not show groups. There is no pull for several repositories.
- **Pull** follows the user's Git settings, and merges if there are none (`D-010`).

### Checked in temporary repositories (Git 2.53)

After a fetch, `merge --ff-only` was run in each:

| Repository | Result |
|---|---|
| Only behind | Updated |
| Behind, with uncommitted changes in other files | Updated; the changes stay |
| Behind, with uncommitted changes, or a new file, in the way | Git refuses; nothing changes |
| Local and remote commits, also with `pull.rebase` set | Git refuses; nothing changes |
| Changes in the way, and the user has set `merge.autostash` | **Updates and leaves a conflict.** With `--no-autostash`, Git refuses and nothing changes |

## Proposed Solution

### Folders

```
▾ Shop  ↓5               right-click: Fetch all, Pull all, Rename…, Remove folder…
    shop-api
  ▾ shop-web             open
      History
      …
▸ Tools
  notes                  not in a folder
```

- A folder is today's group, so existing groups appear as folders at once. The app says **folder** everywhere, also in the Repositories document.
- **Order:** folders first, in the user's order, then the repositories without a folder. Both use the drag and drop of `MG-0020`.
- **New folder…** is in the explorer's right-click menu, and **Move to folder** in the menu of a repository.
- **Remove folder…** asks first, and says that its repositories stay in the list and on disk.
- One level only: no folders inside folders.
- `Folders` in `settings.json` keeps the names and their order, so that a folder can be empty.

### Pull all

Each repository pulls the branch that it is on: fetch first, then move forward if that is all it takes.

| Repository | What happens | In the summary |
|---|---|---|
| Behind | Moves forward | Pulled |
| Nothing new | Nothing | Already up to date |
| Local and remote commits | Left as it is, apart from the fetch | Needs its own pull |
| Unpublished branch, no branch, or no remote | Nothing | Nothing to pull from |
| Changes in the way, no connection, sign-in failed, or similar | Left as it is | Failed, with the reason in Git Output |

- Examples: "Pulled 2 of 2." and "Pulled 1 of 2. shop-api needs its own pull."
- It can be cancelled between repositories and during a fetch. Moving forward itself is never interrupted.
- There is no question first, because no work can be lost.
- The normal **Pull** button does not change.

### Incoming count

The folder adds up the incoming commits of its repositories. Their status is read when the app starts and after **Fetch all** and **Pull all**, a few at a time as today. As everywhere, the count is as recent as the last fetch.

### Code

- `ISyncService.PullForwardAsync`, live and dummy, returns what happened as an enum in `Domain/Enums/Sync`.
- `RepositoriesViewModel` uses one loop for **Fetch all** and **Pull all**.
- `WorkspaceList` keeps the folders.
- No new package, layer or service.

| Operation | Command |
|---|---|
| Fetch | `fetch --progress` |
| Move forward | `merge --ff-only --no-autostash @{upstream}` |
| Tell whether anything was new | `rev-parse HEAD`, before and after |

## Out of Scope

- **Push all**, and committing or switching branch in several repositories
- Folders inside folders
- Fetching in the background or on a timer
- Moving repositories on disk

## Applicable Rules, Decisions and Followups

- **Rules:** `RULE-001`, `RULE-002`, `RULE-009` to `RULE-011`, `RULE-014` to `RULE-017`.
- **Decisions:** `D-010` stays valid for **Pull**; `D-016`. A new decision records that **Pull all** only moves forward.
- **Followups:** none.

## Risks and Compatibility

| Risk | Handling |
|---|---|
| **Remove folder…** sounds like deleting files | The question says that nothing on disk is touched |
| Several sign-in windows at once | One repository at a time, as with fetch today |
| A large folder takes long | Progress shows "Pulling 2 of 5: shop-web", and it can be cancelled |
| Reading every status slows down the start | A few at a time, after the open repository is shown; measured with 50 repositories |
| An older version of the app opens the new settings | It ignores `Folders`, and drops empty folders and the folder order when it saves. No repository is lost |

## Atomic Change Register

Starts after `MG-0020`, whose list and drag and drop it extends.

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | `Folders` in the settings and `WorkspaceList`: create, rename, remove, order, empty folders | Tests, with settings from the current version included | Done |
| CHG-002 | Folders in the explorer, with menus; the word **folder** in the Repositories document | ViewModel tests; seen in both themes | Done |
| CHG-003 | Drag into, out of and between folders, and reorder folders | ViewModel and window tests; a real drag checked by the owner | Done |
| CHG-004 | `PullForwardAsync` in both providers | Tests on temporary repositories for each case in both tables above | Done |
| CHG-005 | **Fetch all** and **Pull all**, with progress, summary and cancel | ViewModel tests, failures and cancelling included | Done |
| CHG-006 | Incoming count on folders | ViewModel test; start measured with 50 repositories | Done |
| CHG-007 | Wiki: Architecture Overview, Git Operations, Decisions, Design, End-to-End Checklist | Link check | Done |

## Acceptance Criteria

- [x] Folders can be created, renamed, reordered and removed, and stay after a restart.
- [x] Repositories can be moved between folders by dragging and from the menu.
- [x] Existing groups appear as folders.
- [x] **Pull all** updates every repository that is only behind, and leaves all others as they were.
- [x] A failure in one repository does not stop the others, and the summary names it.
- [x] A folder shows its incoming commits.
- [x] All tests pass, with no build warnings.

## Rollback

Revert the commit. Repositories keep their groups, because that part of the settings does not change.

## Verification Results

Run on 2026-12-30, with Git 2.53 on Windows 11:

- **Build:** no warnings. **Tests:** 222 of 222 passed.
- **Pull all:** every case in both tables above is tested in temporary repositories, also with `pull.rebase`, `merge.ff` and `merge.autostash` set.
- **Both themes:** folders, menus, the frame around a folder, the line between rows and the summary were seen in pictures of the window on sample data.
- **Start with 50 repositories in folders:** the open one is ready in 0.35 to 0.5 s, about as fast as without folders, and all counts in 3 s. Measured without the window. At first the folders were read too early and slowed the start by up to 0.4 s; fixed.
- **Not checked during the work:** dragging into and out of folders with a real mouse, and **Pull all** on repositories with a real remote server. Handed to the owner to try before signing off.

Difference from the plan: Git itself refuses when both sides have new commits, so they are not counted first with `rev-list`.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-30 | CHG-001 to CHG-007 | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Signed off 2026-12-30
