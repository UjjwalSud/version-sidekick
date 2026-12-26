# Git Operations

The Git command behind each version 1 operation, and what Phase 1 established about it.

- **Tested:** implemented in `src/Infrastructure/Infrastructure` and covered by automated tests.
- **Tried:** run by hand on a temporary repository; implemented in Phase 3.
- **Planned:** not run yet.

| Operation | Command | Status |
|---|---|---|
| Open | `rev-parse --show-toplevel` | Tested |
| Clone | `clone --progress <url> <directory>` | Planned |
| Init | `init` | Planned |
| Git version | `version` | Implemented, no test |
| Identity | `config --get user.name`, `config --get user.email` | Planned |
| Status | `status --porcelain=v2 --branch --untracked-files=all -z` | Tested |
| Merge in progress | `rev-parse --quiet --verify MERGE_HEAD` | Tested |
| File diff | `diff [--cached] -M -- <paths>` | Tested |
| Untracked file diff | `diff --no-index -- /dev/null <path>` | Tested |
| Stage | `add --all --pathspec-from-file=-` | Tested |
| Unstage | `reset --quiet --pathspec-from-file=-` | Tested |
| Discard | `restore -- <paths>`; untracked files are deleted | Tried (`restore` only) |
| Commit | `commit --file=-` | Tested |
| Amend | `commit --amend --file=-` | Implemented, no test |
| History | `log -z --format=... --skip --max-count` | Tested |
| Commit files | `diff-tree -r -z -M --root --no-commit-id --name-status <commit>` | Tried (not on merge commits) |
| Commit file diff | `diff <parent> <commit> -- <paths>` | Planned |
| Branches | `for-each-ref --format=... refs/heads refs/remotes` | Tested |
| Create branch | `switch -c <name>` | Tried |
| Switch, local | `switch <name>` | Tried |
| Switch, remote | `switch --track <remote>/<name>` | Tried |
| Delete branch | `branch -d` or `-D`; remote: `push <remote> --delete <name>` | Planned |
| Merge | `merge --no-edit <name>` | Planned |
| Fetch | `fetch --progress` | Tested |
| Pull | `pull --progress --no-rebase --no-edit` | Tried |
| Push | `push --progress` | Tested |
| Publish | `push -u <remote> <branch>` | Tried |
| Incoming commits | `log HEAD..@{upstream}` | Tested |
| Outgoing commits | `log @{upstream}..HEAD` | Tested |
| Incoming files and diffs | `diff -M HEAD...@{upstream}` | Tested |
| Outgoing files and diffs | `diff -M @{upstream}...HEAD` | Tested |
| Stash | `stash push`, `list`, `show -p`, `apply`, `pop`, `drop` | Tried (`push`, `list`, `pop`) |
| Use ours or theirs | `checkout --ours` or `--theirs -- <path>`, then `add` | Planned |
| Abort merge | `merge --abort` | Planned |

Branch search filters the loaded list, and opening Windows Explorer is a UI action, so neither needs a Git command.

## Findings for later phases

- **Incoming changes are only as fresh as the last fetch.** The UI should fetch before showing a preview, or show when the last fetch happened.
- **Switching to a remote branch** fails if a local branch of the same name exists. In that case MyGit switches to the local branch.
- **Pull** fails on diverged branches unless Git is told how to combine them. Phase 3 needs a decision: always merge, or follow the user's Git configuration.
- **A branch with no upstream has no preview.** Status reports no upstream, and the UI should offer to publish.
- **Only network operations can be cancelled in the window.** Stopping a local write midway could leave a lock file behind.

## Authentication

MyGit runs the user's own Git, so it uses their existing credential helper and SSH setup. It turns off terminal prompts, which would otherwise hang.

| Scenario | Result |
|---|---|
| Configured credential helper supplies a valid password | **Tested** against a local password-protected web server |
| Helper supplies a wrong password | **Tested:** authentication error, no hang |
| No credentials available | **Tested:** authentication error, no hang |
| Server unreachable | **Tested:** network error |
| GitHub over HTTPS | **Partly tested:** a read-only query works, but the repository is public, so this does not prove that saved credentials are used |
| SSH with no accepted key | **Tried by hand:** `Permission denied (publickey)`, no hang |
| Credential Manager with a private remote | **Not tested:** no private test remote |
| Credential Manager sign-in window, including cancelling it | **Not tested:** needs a person and a private test remote |
| Push to a real remote | **Not tested:** needs explicit permission |
| SSH with a working key or a passphrase | **Not tested:** no SSH key on the development machine |
| SSH to an unknown host | **Not tested** |
