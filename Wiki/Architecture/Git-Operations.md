# Git Operations

The Git command behind each version 1 operation. All are implemented in `src/Infrastructure/Infrastructure` and covered by automated tests on temporary repositories.

VersionSidekick needs Git 2.32 or newer.

| Operation | Command |
|---|---|
| Open | `rev-parse --show-toplevel` |
| Clone | `clone --progress <url> <directory>` |
| Init | `init` |
| Git version | `version` |
| Identity | `config --get user.name`, `config --get user.email` |
| Status | `status --porcelain=v2 --branch --untracked-files=all -z` |
| Operation in progress; worktree and its original | `rev-parse --path-format=absolute --git-dir --git-common-dir`. In a worktree the two differ. The first has the files that Git leaves during an operation |
| File diff | `diff [--cached] -M -- <paths>` |
| Untracked file diff | `diff --no-index -- /dev/null <path>` |
| Image before and after a change | `cat-file --filters <name>`, read as bytes. The name is `HEAD:<path>` or `:0:<path>` (index); in a conflict `:2:<path>` (ours) and `:3:<path>` (theirs), after `rev-parse --verify --quiet` has shown that the side has the file. A file that is not staged is read from the disk. `--filters` also gets the real image when Git LFS keeps it, which can download it |
| Stage | `add --all --pathspec-from-file=-` |
| Unstage | `reset --quiet --pathspec-from-file=-` |
| Discard | `restore`; new files: `clean --force`. Never deletes a repository inside the repository |
| Commit | `commit --file=-` |
| Amend | `commit --amend --file=-` |
| History | `log -z --format=... --skip --max-count` |
| Commit files | `show --diff-merges=first-parent --name-status` |
| Commit file diff | `show --diff-merges=first-parent -- <paths>` |
| Image before and after a commit | `cat-file --filters <commit>^:<path>` and `<commit>:<path>` |
| Branches | `for-each-ref --format=... refs/heads refs/remotes` |
| Create branch | `switch --create <name> --no-track <base>`; without checkout: `branch --no-track -- <name> <base>` |
| New branch in a separate folder | `worktree add --quiet --no-track -b <name> <folder> <base>`. If it fails, `branch -D <name>`, because Git leaves the new branch behind |
| Existing branch in a separate folder | `worktree add --quiet <folder> <name>`; remote: `worktree add --quiet --track -b <name> <folder> <remote>/<name>` |
| Remove a separate folder | `status`, then rename the folder and back to see whether a program uses it, then `-c core.longpaths=true worktree remove <folder>` in the original. Never `--force` |
| Switch, local | `switch <name>` |
| Switch, remote | `switch --track <remote>/<name>` |
| Delete branch | `branch -d` or `-D`; remote: `push <remote> --delete <name>` |
| Merge | `merge --no-edit <name>` |
| Fetch | `fetch --progress` |
| Pull | `pull --progress --no-edit`; adds `--no-rebase` only if the user has configured neither `pull.rebase`, `pull.ff` nor `branch.<name>.rebase` |
| Pull all | In each repository: `fetch --progress`, then `merge --ff-only --no-autostash @{upstream}`. `rev-parse HEAD` before and after tells whether anything was new |
| Push | `push --progress` |
| Publish | `push --set-upstream <remote> HEAD` |
| Incoming commits | `log HEAD..@{upstream}` |
| Outgoing commits | `log @{upstream}..HEAD` |
| Outgoing commits of an unpublished branch | `log HEAD --not --remotes`, counted with `rev-list --count`. Always 0 without a remote |
| Incoming files and diffs | `diff -M HEAD...@{upstream}` |
| Outgoing files and diffs | `diff -M @{upstream}...HEAD` |
| Stash | `stash push`, `list`, `show`, `apply`, `pop`, `drop`. The stash is found by its hash first, because its number can change |
| Use ours or theirs | `checkout --ours` or `--theirs`, then `add`; `rm` if that side deleted the file |
| Continue, abort | `rebase`, `cherry-pick` or `revert` with `--continue`; the same or `merge` with `--abort` |

Branch search filters the loaded list, opening Windows Explorer is a UI action, and finding repositories only looks for `.git` in up to 6 levels of folders, so none of them needs a Git command.

## Behaviour to know

- **Incoming changes are only as fresh as the last fetch.** The status bar shows when that was.
- **Switching to a remote branch** uses the local branch of the same name if there is one.
- **A branch can be checked out in one folder only.** Git refuses to switch to it, or delete it, anywhere else.
- **Removing a worktree** deletes ignored files too, such as `.env`; the question says so. It is refused with uncommitted or new files, without a branch, or while a program uses the folder. Git itself would then delete what it can, and fail.
- **A worktree of a bare repository** has no original to open, and cannot be removed from the app. Git's `worktreepath` names the bare folder for its main branch, although no branch is checked out there; `BranchService` leaves it out.
- **A branch that is open in another folder** is never switched to. The app opens that folder instead.
- **File names are always exact.** `--literal-pathspecs` is added only when a command is given file names. Otherwise it breaks the user's hooks, and `stash push` leaves untracked files behind.
- **During a rebase, Git swaps "ours" and "theirs".** The menu says which side is which.
- **Only network operations can be cancelled.** Stopping a local write midway could leave a lock file behind.
- **The app waits for Git, not for what Git's hooks start.** When Git has ended, `GitRunner` waits at most 2 seconds for the rest of the output. A program that a hook leaves running keeps the output open, possibly for hours.
- **Very long output is not read to the end.** A comparison stops after 5 million characters and an image after 50 MB (`DiffLimits`). Git is then stopped, which is safe because these commands change nothing.
- **Closing the app does not stop Git.** That would be worse than letting it finish, so the app asks first while an operation runs. It does not ask when Windows shuts down.
- **Several repositories** are fetched and pulled one at a time, so that sign-in windows never pile up, and refreshed 4 at a time.
- **Pull all only moves forward** (`D-022`). A repository with commits of its own, or with uncommitted changes in the way, is left as it is, apart from the fetch. `--no-autostash` is needed because the user's own `merge.autostash` could otherwise leave a conflict.
- **A listed folder must have its own `.git`.** Otherwise Git would use a repository further up.
- **Passwords in addresses** are removed from error messages.

## Authentication

VersionSidekick runs the user's own Git, so it uses their existing credential helper and SSH setup. It turns off terminal prompts, which would otherwise hang.

| Scenario | Result |
|---|---|
| Configured credential helper supplies a valid password | **Tested** against a local password-protected web server |
| Helper supplies a wrong password | **Tested:** authentication error, no hang |
| No credentials available | **Tested:** authentication error, no hang |
| Server unreachable | **Tested:** network error |
| GitHub over HTTPS | **Partly tested:** a read-only query works, but the repository is public, so this does not prove that saved credentials are used |
| SSH with no accepted key | **Tried by hand:** `Permission denied (publickey)`, no hang |
| Fetch from a private repository, with a saved sign-in | **Checked by the owner,** 2026-12-28: works |
| Pull from a private repository | **Not tested** |
| Credential Manager sign-in window, including cancelling it | **Not tested:** needs a person and a private test remote |
| Push to GitHub from the app, with a saved sign-in | **Checked by the owner,** 2026-12-28: works |
| SSH with a working key or a passphrase | **Not tested:** no SSH key on the development machine |
| SSH to an unknown host | **Not tested** |
