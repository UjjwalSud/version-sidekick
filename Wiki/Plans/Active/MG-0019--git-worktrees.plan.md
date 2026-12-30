# MG-0019 — Work on Two Branches at Once (Git Worktrees)

- **Ticket Number:** MG-0019
- **Branch:** `main`
- **Owner:** Engineering Owner
- **Status:** Awaiting-Approval
- **Last Verified:** 2026-12-30 (current code read; Git's behaviour tried in temporary repositories)
- **Last Checkpoint:** None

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
| New branch without checkout | `branch --no-track <name> <base>` |
| New branch in a folder | `worktree add --no-track -b <name> <folder> <base>` |
| Existing branch in a folder | `worktree add <folder> <name>`; remote: `worktree add --track -b <name> <folder> <remote>/<name>` |
| Remove | `worktree remove <folder>`, run in the original |

## Out of Scope

- Copying ignored files, such as `.env`, or installing packages in the new folder
- Moving, locking or repairing worktrees, and a list of all worktrees
- Creating a branch from a commit in History
- **Open original** and **Remove…** when the original is a bare repository; both are greyed out

## Applicable Rules, Decisions and Followups

- **Rules:** `RULE-001`, `RULE-002`, `RULE-008` to `RULE-011`, `RULE-014`, `RULE-016`, `RULE-017`.
- **Decisions:** `D-002`, `D-011`, `D-012`.
- **Followups:** none.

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
| CHG-001 | `Worktrees` module, `CreateBranchAsync`, and the new facts in `Branch` and `RepositoryStatus`, in both providers | Tests on temporary repositories for each case in the table above, and dummy tests | Pending |
| CHG-002 | **Create branch** window with folder suggestion and checks | ViewModel tests; seen in both themes | Pending |
| CHG-003 | **Open in separate folder…** for existing branches. Off for the current branch and for one already open in another folder | ViewModel and Git tests, local and remote | Pending |
| CHG-004 | Open in a new window, or in the current one if that fails | ViewModel test; two real windows seen side by side | Pending |
| CHG-005 | Icon, strip, **Open original** and **Remove…** | ViewModel and Git tests, folder in use included; seen in both themes | Pending |
| CHG-006 | Wiki: Architecture Overview, Git Operations, Design, End-to-End Checklist | Link check | Pending |

## Acceptance Criteria

- [ ] A branch can be created from any base, with or without checkout.
- [ ] With the separate folder ticked, the branch opens in its own folder and window, and the original stays on its branch.
- [ ] An existing local or remote branch can be opened the same way.
- [ ] A folder that is not empty, or is inside a repository, cannot be chosen.
- [ ] A failed create leaves no new branch behind.
- [ ] A worktree is easy to recognise by its icon and strip.
- [ ] Remove keeps the branch, and deletes nothing when there are uncommitted changes or the folder is in use.
- [ ] All tests pass, with no build warnings.

## Rollback

Revert the commit. Worktrees already created stay valid, and can be removed with `git worktree remove`.

## Verification Results

Not started.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | | CHG-001 to CHG-006 | Pending |

## Completion Status

- **Owner Completion Sign-Off:** Pending
