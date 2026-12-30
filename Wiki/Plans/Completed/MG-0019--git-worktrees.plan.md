# MG-0019 — Work on Two Branches at Once (Git Worktrees)

- **Ticket Number:** MG-0019
- **Branch:** `feat/MG-0019-git-worktrees`, at the owner's request
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-30 (current code read; Git's behaviour tried in temporary repositories)
- **Last Checkpoint:** 2026-12-30, signed off, with v7

## Objective

Have two branches open at the same time, each in its own folder and window. Git calls such a folder a *worktree*: it has its own files, and shares branches, commits and stashes with the original repository.

## Requirements

| ID | Requirement |
|---|---|
| R1 | A new **Create branch** window replaces the popup that only asks for a name: **Name**, **Base branch**, **Checkout branch** and **Separate folder (git worktree)**. |
| R2 | Separate folder unticked: a normal branch in the open repository. This is the default. |
| R3 | Separate folder ticked: a folder box with **Browse…**. It suggests a folder next to the original and follows the name until the user changes it. |
| R4 | The folder must be empty or new, and must not be inside any Git repository. |
| R5 | **Open in separate folder…** in the right-click menu of an existing branch, with the same folder box and checks. |
| R6 | The new folder opens in a new window. |
| R7 | A worktree has its own icon, and a strip at the top: `Worktree of abd-api · feature/login`, with **Open original** and **Remove…**. |
| R8 | **Remove…** keeps the branch and its commits, and never deletes uncommitted changes. |
| R9 | **Create branch…** is in the right-click menu of every branch, as in Visual Studio, with that branch as the base. The **+** button in the explorer header is removed. (v2) |
| R10 | A branch that is open in a worktree has the worktree icon, not only the repository. Choosing a branch that is open in another folder opens that folder, instead of showing Git's error. (v3) |
| R11 | **Remove from list…** asks first, and the repository leaves the explorer at once, also when it is the open one. (v7) |

## Current Implementation

- **New branch** asks for a name and runs `git switch -c <name>`, always from the current commit.
- A worktree made elsewhere can already be found, opened and used, but looks like any other repository.
- The app already opens a folder given on its command line, and several windows can already save the same settings safely.

### Checked in temporary repositories (Git 2.53)

| Case | Result |
|---|---|
| Create in an empty or a new folder | Works |
| Create in a folder with files, or in one that cannot be created | Fails, but **the new branch is left behind** |
| New branch based on a remote branch | Tracks that remote branch, unless `--no-track` is given |
| Remove with uncommitted or new files | Git refuses |
| Remove with only ignored files, such as `.env` | **Deleted without a question.** The branch stays |
| Remove while a program uses the folder | **Deletes what it can, forgets the worktree, then reports an error** |
| Branch open in another folder | Cannot be opened a second time, or deleted |

## Proposed Solution

### Create branch window

| Field | Behaviour |
|---|---|
| Name | As typed. Git decides whether it is valid, as today |
| Base branch | Local and remote branches; the current one is chosen. With a detached HEAD, the current commit |
| Checkout branch | Ticked by default. Unticked: the branch is created and the current one stays open. Greyed out with a separate folder, where the branch is always checked out |
| Separate folder | Unticked by default. Greyed out in a repository without commits |

- **Suggested folder:** `D:\my-git` and `feature/login` give `D:\my-git-feature-login`. `/` and characters that Windows does not allow become `-`. From inside a worktree, the name still starts from the original.
- **Create** stays off, with the reason shown, while a name is missing or the folder is not allowed:
  - "This folder is not empty. Choose another one."
  - "This folder is inside the repository abd-api. Choose a folder outside it."
- **Existing branch:** the same window, with only the folder box. For a remote branch, the local branch of that name is used, or created to track it.
- **If creating fails,** a branch that this operation created is removed again.
- A new branch never tracks its base, so that the first push publishes it under its own name.

### New window

The app starts itself with the new folder, and that window adds the folder to the repository list. If no window can be started, the folder opens in the current one. Sample data exists in one window only, so `--dummy` does the same.

### Worktree display and Remove…

- `GetStatusAsync` also reports the original's folder. It asks in a Git call that already runs, so other repositories need no extra call.
- The icon appears in the repository list, the quick switch and the explorer, once the status is known.
- **Remove…** stops, with a clear message, if there are uncommitted or new files, if no branch is checked out (commits could be lost), or if a program is using the folder. The last check renames the folder and back.
- It then asks, and says that ignored files such as `.env` and `node_modules` are deleted too. Afterwards the entry leaves the repository list and the window shows the original.
- `--force` is never used.
- The app never keeps a repository as its own working folder, which would block Remove.

### Code

- **New module `Worktrees`:** `IWorktreeService` (check a folder, create, remove), with a live and a dummy service. No new layer or package.
- **`IBranchService.CreateBranchAsync`** also takes the base and whether to check out.
- **`Branch`** also has the folder it is open in.

| Operation | Command |
|---|---|
| New branch | `switch --create <name> --no-track <base>` |
| New branch without checkout | `branch --no-track -- <name> <base>` |
| New branch in a folder | `worktree add --quiet --no-track -b <name> <folder> <base>` |
| Existing branch in a folder | `worktree add --quiet <folder> <name>`; remote: `worktree add --quiet --track -b <name> <folder> <remote>/<name>` |
| Remove | `-c core.longpaths=true worktree remove <folder>`, run in the original |

## Out of Scope

- Copying ignored files, such as `.env`, or installing packages in the new folder
- Moving, locking or repairing worktrees, and a list of all worktrees
- Creating a branch from a commit in History
- **Open original** and **Remove…** when the original is a bare repository; both are greyed out

## Applicable Rules, Decisions and Followups

- **Rules:** `RULE-001`, `RULE-002`, `RULE-008` to `RULE-011`, `RULE-014`, `RULE-016`, `RULE-017`.
- **Decisions:** `D-002`, `D-011`, `D-012`.
- **Followups:** none before the work. `FU-014` was found during it.

## Risks and Compatibility

| Risk | Handling |
|---|---|
| Removing loses work | The three checks above, then a question; never `--force` |
| A program starts using the folder just after the check | Git's error is shown. Only ignored files and files that are in a commit can be gone |
| The same app runs from both folders | Outside this app: two running copies may need different ports |
| The original is itself inside another repository | The suggested folder is refused too; the user chooses another |
| Git 2.32, the oldest supported version | Only options that it has are used |

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | `Worktrees` module, `CreateBranchAsync`, and the new facts in `Branch` and `RepositoryStatus`, in both providers | Tests on temporary repositories for each case in the table above, and dummy tests | Done |
| CHG-002 | **Create branch** window with folder suggestion and checks | ViewModel tests; seen in both themes | Done |
| CHG-003 | **Open in separate folder…** for existing branches. Off for the current branch and for one already open in another folder | ViewModel and Git tests, local and remote | Done |
| CHG-004 | Open in a new window, or in the current one if that fails | ViewModel test; two real windows seen side by side | Done |
| CHG-005 | Icon, strip, **Open original** and **Remove…** | ViewModel and Git tests, folder in use included; seen in both themes | Done |
| CHG-006 | Wiki: Architecture Overview, Git Operations, Design, End-to-End Checklist | Link check | Done |
| CHG-007 | v2: **Create branch…** in the right-click menu of every branch, without the **+** button. The **Git** menu and `Ctrl+N` stay, also for a repository without branches | ViewModel test for every branch; menu and header seen in both themes | Done |
| CHG-008 | v3: the worktree icon on branches, the toolbar and the status bar, and after a restart also on worktrees that were not opened. **Switch** opens the folder of a branch that is open elsewhere; Git's error has a clear message | ViewModel and Git tests on temporary repositories; seen in both themes | Done |
| CHG-009 | v4: the right-click menu has the same words for every branch, also for one that is open in another folder | Tests; menu seen in both themes | Done |
| CHG-010 | v5: **Open in Windows Explorer** in the right-click menu of a branch that has a worktree, and a more visible worktree icon: filled, in orange | ViewModel test; menu and icon seen in both themes | Done |
| CHG-011 | v6: deleting a branch that is open in another folder is refused before the question, in red, and says what to do first | ViewModel test on a temporary repository, up to the delete that then works | Done |
| CHG-012 | v7: **Remove from list…** asks first. If the repository is the open one, the most recent other one is opened, so that it leaves the explorer at once. Before, it stayed until the user opened another one (`MG-0020`) | ViewModel tests, also without agreement, with a moved folder and with the last repository | Done |

## Acceptance Criteria

- [x] A branch can be created from any base, with or without checkout.
- [x] With the separate folder ticked, the branch opens in its own folder and window, and the original stays on its branch.
- [x] An existing local or remote branch can be opened the same way.
- [x] A folder that is not empty, or is inside a repository, cannot be chosen.
- [x] A failed create leaves no new branch behind.
- [x] A worktree is easy to recognise by its icon and strip.
- [x] Remove keeps the branch, and deletes nothing when there are uncommitted changes or the folder is in use.
- [x] All tests pass, with no build warnings.

## Rollback

Revert the commit. Worktrees already created stay valid, and can be removed with `git worktree remove`.

## Verification Results

Run on 2026-12-30, with Git 2.53 on Windows 11:

- **Build:** no warnings. **Tests:** 235 of 235 passed. In an earlier run, one test group crashed in the Windows spell checker (`FU-012`).
- **Git:** every case in the table above is tested in temporary repositories, also an open file, a running program and a path of more than 260 characters in the folder to remove.
- **Real program:** started on a temporary repository, created `feature/login` in a separate folder, showed both windows side by side, and removed the folder again.
- **Both themes:** the window, its messages, the list of base branches, the strip and the icon were seen in pictures.
- **Not checked:** a large real repository, and a folder that Visual Studio or VS Code has open. Git 2.32, the oldest supported version, was not run either.

Differences from the plan:

- At the start, the status of every repository in the list is now read in the background, after the open one. Before, only those in folders were (`MG-0021`). Otherwise a worktree without a folder would have the normal icon until it is opened. The start was not measured again.
- The last repository in the list stays on screen when it is removed, until another one is opened. The app has no view without a repository once one was open. The message says so.
- For a bare original, Git reports its main branch as open in the bare folder, although it can be switched to. The app leaves that folder out.
- `--quiet` is added, so that an error starts with its reason.
- `core.longpaths` is set while removing. Otherwise Git would stop halfway at long paths, such as in `node_modules`.
- If a hook of the user fails after the folder was created, Git reports an error although everything is there. The folder and branch then stay, and can be opened with **Open…**.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-30 | CHG-001 to CHG-006 | Approved |
| v2 | 2026-12-30 | CHG-007, asked for by the owner | Approved |
| v3 | 2026-12-30 | CHG-008, two faults that the owner found while trying v2 | Approved |
| v4 | 2026-12-30 | CHG-009, the same right-click menu for every branch | Approved |
| v5 | 2026-12-30 | CHG-010, asked for by the owner | Approved |
| v6 | 2026-12-30 | CHG-011, reported by the owner while trying v5 | Approved |
| v7 | 2026-12-30 | CHG-012, asked for by the owner in this ticket, after the sign-off of v6 | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Signed off 2026-12-30
