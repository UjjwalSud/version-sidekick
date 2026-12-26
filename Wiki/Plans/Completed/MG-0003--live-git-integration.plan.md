# MG-0003 — Phase 3: Live Git Integration

- **Ticket Number:** `MG-0003` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `main`
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-27 (build with no warnings, 121 automated tests, window run on temporary repositories)
- **Last Checkpoint:** 2026-12-27, signed off by the owner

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

- [x] Every version 1 operation works on a real repository, and its result matches the Git command line.
- [x] Switching providers required no View or ViewModel changes; other changes there are listed below.
- [x] Each case above is tested and gives a clear message or correct behaviour.
- [x] No failed or cancelled operation loses user work without prior confirmation.
- [ ] HTTPS and SSH remotes work with existing credentials, and MyGit stores no secrets. *HTTPS is tested against a local server only; see `FU-001`.*
- [x] The window stays responsive on a repository with at least 50,000 commits.
- [ ] All automated tests and the end-to-end checklist pass. *Tests pass; the checklist has open items for a person.*

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Repositories, status, diff, history and the saved recent list | Automated tests | Done |
| CHG-002 | Discard and amend; complete local changes | Automated tests | Done |
| CHG-003 | Branches and stashes | Automated tests | Done |
| CHG-004 | Clone, pull, publish; progress and cancellation | Automated tests | Done |
| CHG-005 | Merge conflicts | Automated tests | Done |
| CHG-006 | Refresh after actions and on window focus | ViewModel tests, window run | Done |
| CHG-007 | Real-world cases and end-to-end checklist | Checklist results | Done, except sign-in and real pushes (`FU-001`) and the checks in `FU-006` |

## Contract and UI changes

- `RepositoryStatus.Operation` replaces `MergeInProgress`, so a rebase, cherry-pick or revert started elsewhere can also be continued or aborted. `IConflictService` has `ContinueAsync` and `AbortAsync`.
- New `ISettingsStore`, for the theme, layout, comparison mode, editor and recent repositories.
- New errors: `UnsupportedGit`, `PushDeclined` and `Diverged`.
- `ISyncService.GetRemotesAsync` finds where to publish. Previews show at most 1,000 commits.
- A stash is identified by its hash, because its number can change.
- UI: Continue button, Open in editor, editor setting, and a refresh without messages when the window is activated.

## Bugs found by testing

| Bug | Fix |
|---|---|
| Saving a stash left the untracked files in place, because of the `--literal-pathspecs` option | The option is only used with commands that are given file names |
| The same option reached the user's hooks and broke file patterns in them | Same fix |
| A conflict when applying a stash was reported as "nothing to commit" | Error rules reordered |
| Passwords containing `@` were only partly removed from error messages | Whole user part is removed |
| The commit message, Amend and "Last fetched" carried over to the next repository, so the wrong commit could be amended | Each repository keeps its own message; Amend is cleared |
| File names such as `lib/a.cs` were shown incorrectly in stash comparisons | Header parsing corrected |

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-27 | Phase 3, in the order listed; pull follows the user's Git settings (`D-010`); work on `main` | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Approved 2026-12-27
- Signed off with the checks in `FU-001` and `FU-006` still open. They need a person.
