# VersionSidekick Roadmap

A simple, intuitive Windows desktop app for everyday Git work, built in phases. Version 1 is Phases 1 to 3. Each phase is completed, verified and approved before the next one starts.

| Phase | Goal | Plan | Status |
|---|---|---|---|
| 1. Foundation & POC | Prove the architecture, Git integration and authentication | [MG-0001](Plans/Completed/MG-0001--foundation-poc.plan.md) | Completed 2026-12-27 |
| 2. UI/UX with dummy data | Build the complete, interactive UI without a live repository | [MG-0002](Plans/Completed/MG-0002--ui-with-dummy-data.plan.md) | Completed 2026-12-27 |
| 3. Live Git integration | Run the same UI against real repositories | [MG-0003](Plans/Completed/MG-0003--live-git-integration.plan.md) | Completed 2026-12-27 |
| 4. Multi-repository workspace | Keep, group, check and switch between many repositories | [MG-0005](Plans/Active/MG-0005--multi-repository-workspace.plan.md) | Plan approved 2026-12-27; starts after Phase 3 is completed and approved |

## Version 1 scope

| Area | Included |
|---|---|
| Repositories | Open, clone, init, recent list; right-click to open the repository in Windows Explorer |
| Changes | Status, file diff, stage and unstage whole files, discard, commit, amend; right-click to open a file's location in Windows Explorer |
| History | Paged commit list, commit details and diff |
| Branches | List and search local and remote branches, create, switch, delete, merge. Switching to a remote branch creates a local tracking branch if there isn't one |
| Sync | Fetch, pull, push, publish a branch, ahead/behind counts. Preview incoming and outgoing commits, changed files and diffs before pulling or pushing |
| Authentication | Reuse existing Git credentials (Git Credential Manager and SSH); no separate VersionSidekick login |
| Stash | Save, list, apply, pop, drop |
| Conflicts | List conflicted files, use ours or theirs, open in an external editor, mark resolved, abort the merge. Also continue or abort a rebase, cherry-pick or revert that is already in progress |

Not in version 1: staging individual hunks or lines, starting a rebase or cherry-pick, tags, a commit graph, a built-in merge editor, submodule and LFS screens, pull requests, and account management.

Architecture and technical choices are in the [Architecture Overview](Architecture/Overview.md).

## Working agreement

1. A phase starts only after its plan is approved.
2. A phase ends with a demonstration, test results and a check against its acceptance criteria.
3. The next phase's plan is updated with what was learned, then submitted for approval.
4. Changes to scope or to the shared contract are recorded in the relevant plan.
5. The shared contract may change during Phase 2 as the UI shows what it needs. Each change is made to the interface and both providers together.
6. Automated Git tests use temporary repositories only. Existing repositories are not modified, nothing is pushed to a real remote, and no commits are made to this repository without explicit permission.
