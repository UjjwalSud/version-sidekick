# MG-0003 — Phase 3: Live Git Integration

- **Ticket Number:** `MG-0003` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `feat/MG-0003-live-git-integration` *(mandatory; not created yet, needs owner authorisation)*
- **Owner:** Engineering Owner
- **Status:** Draft
- **Last Verified:** Unverified (not started)
- **Last Checkpoint:** None

**Goal:** make every UI action work on real repositories, without changing Views or ViewModels to do so.

**Starts when:** Phase 2 is approved and this plan has been updated with its findings.

## Scope

Work proceeds in this order, with each step tested before the next:

1. **Repositories, status, diff and history,** including the saved recent list
2. **Local changes:** stage, unstage, discard, commit and amend
3. **Branches and stashes,** including switching to remote branches with tracking
4. **Sync:** clone, fetch, pull, push and publish, with progress and cancellation, and incoming and outgoing previews
5. **Merge conflicts:** detect, resolve, complete and abort
6. **Refresh:** update after each action and when the window regains focus
7. **End-to-end testing and fixes**

The live provider becomes the default. Dummy mode remains available through `--dummy`.

**Out of scope:** new features and UI redesign. UI bugs found with real data are fixed and recorded.

## Findings from Phase 1

- Decide how pull handles diverged branches: always merge, or follow the user's Git configuration.
- Switching to a remote branch uses the existing local branch if there is one.
- Finish the untested authentication scenarios in `Wiki/Architecture/Git-Operations.md`. They need a private test remote and an SSH key.

## Real-world cases to handle

- Git not installed, or an unsupported version
- Missing name or email when committing
- Authentication failure, no network, or remote not found
- Push rejected because the remote has newer commits
- Switching branches with uncommitted changes that would be overwritten
- Switching to a remote branch when a local branch of the same name already exists
- Detached HEAD, no commits yet, no remote, or no upstream branch
- Repository locked by another Git process, or blocked by Git's ownership check
- Failing commit hooks
- Binary files, very large diffs, long paths and non-English file names
- A merge or rebase already started outside MyGit

## Deliverables

- Complete services in `src/Infrastructure/Infrastructure`
- Integration tests using temporary repositories and local remotes
- End-to-end test checklist with results
- README with requirements, build steps and usage

## Acceptance criteria

- [ ] Every version 1 operation works on a real repository, and its result matches the Git command line.
- [ ] Switching providers required no View or ViewModel changes; any bug fixes there are listed separately.
- [ ] Each case above is tested and gives a clear message or correct behaviour.
- [ ] No failed or cancelled operation loses user work without prior confirmation.
- [ ] HTTPS and SSH remotes work with existing credentials, and MyGit stores no secrets.
- [ ] The window stays responsive on a repository with at least 50,000 commits.
- [ ] All automated tests and the end-to-end checklist pass.

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Repositories, status, diff, history and the saved recent list | Automated tests | Pending |
| CHG-002 | Discard and amend; complete local changes | Automated tests | Pending |
| CHG-003 | Branches and stashes | Automated tests | Pending |
| CHG-004 | Clone, pull, publish; progress and cancellation | Automated tests | Pending |
| CHG-005 | Merge conflicts | Automated tests | Pending |
| CHG-006 | Refresh after actions and on window focus | ViewModel tests, window run | Pending |
| CHG-007 | Real-world cases and end-to-end checklist | Checklist results | Pending |

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | | Phase 3 | Pending |

## Completion Status

- **Owner Completion Sign-Off:** Pending
- Move this plan to `Completed/` only after sign-off. No automatic Git operations (`RULE-012`).
