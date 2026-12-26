# MG-0002 — Phase 2: UI/UX with Dummy Data

- **Ticket Number:** `MG-0002` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `feat/MG-0002-ui-with-dummy-data` *(mandatory; not created yet; work is uncommitted on `main` until the owner authorises it)*
- **Owner:** Engineering Owner
- **Status:** In-Review
- **Last Verified:** 2026-12-27 (build, 45 automated tests, window run in both modes, mock-up click test)
- **Last Checkpoint:** 2026-12-27, all changes built; waiting for owner feedback and the `FU-006` checks

**Goal:** deliver the complete application UI, fully interactive, with no live Git repository.

**Starts when:** Phase 1 is approved and this plan has been updated with its findings.

## Screens

| Screen | Contents |
|---|---|
| Start | Recent repositories; open, clone and init; right-click to open in Explorer |
| Main window | Repository and branch selectors, navigation, fetch/pull/push with ahead/behind counts |
| Changes | Staged and unstaged files, diff, commit message, commit and amend; right-click to open a file's location in Explorer |
| History | Commit list that loads more on scroll, commit details, changed files and diff |
| Incoming and outgoing | Commits, changed files and diffs, reviewed before pulling or pushing |
| Branches | Local and remote lists with search; create, switch, delete and merge. Switching to a remote branch creates a tracking branch if needed |
| Stashes | List and contents; save, apply, pop and drop |
| Conflicts | Conflicted files and resolution actions, shown when a merge is in progress |
| Settings | Light, dark or system theme; external editor; Git version and identity (read-only) |

Shared components are the diff viewer, file list, confirmation dialog, notifications, progress display, and empty and error panels.

## Scope

1. **Design approval first.** Finalize the visual design and theme here, including whether the built-in Fluent theme is good enough. Propose the layout and visual style, then build the main window and Changes screen. Get feedback on these before building the rest.
2. **Dummy provider.** The dummy services keep their state in memory, so actions have visible results. For example, committing clears the staged files and adds a commit to History.
3. **Sample repositories.** Each one demonstrates a situation: normal work, clean, newly created and empty, merge conflict, large history, and failing remote. This makes every state reachable without special test controls in the UI.
4. **All screens and interactions.** Include keyboard shortcuts for common actions, and confirmation before anything that can lose work.
5. **All states.** Every screen handles loading, empty, success and error.
6. **Contract changes.** Adjust the shared contract where the UI needs it, updating both providers together.

Sample repositories have no files on disk, so Explorer actions show a clear "location not found" message for them.

**Out of scope:** new live Git operations and features outside the version 1 scope.

## Findings from Phase 1

- Fetch before showing incoming changes, or show when the last fetch happened.
- A branch with no upstream has nothing to preview, so offer to publish it.
- Enable Cancel only for network operations.
- The POC window and its single ViewModel are replaced by the real screens.

## Deliverables

- Complete UI running on dummy data
- Dummy services with the sample repositories
- ViewModel tests for the main workflows and error handling
- Phase 3 plan updated with any contract changes

## Acceptance criteria

- [ ] Every version 1 operation can be performed in the UI with `--dummy`, without a Git repository or network.
- [ ] Loading, empty, success and error states can be shown on every screen where they apply.
- [ ] Discard, branch deletion, stash drop and merge abort ask for confirmation.
- [ ] Light and dark themes work, and the layout holds at 100%, 150% and 200% scaling.
- [ ] Main workflows can be completed with the keyboard alone.
- [ ] Long file lists, histories and diffs scroll smoothly.
- [ ] ViewModels use only the shared interfaces, and all tests pass.

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Visual design and theme | Owner approval | Done: [approved reference](../../Design/Design.md) |
| CHG-002 | Interactive dummy services, sample repositories and dummy recent list | Automated tests | Done |
| CHG-003 | Main window, navigation, shared components and Changes screen | Owner feedback before CHG-004 | Done, awaiting owner feedback |
| CHG-004 | Start, History, and Incoming and outgoing screens | ViewModel tests, window run | Done |
| CHG-005 | Branches, Stashes and Conflicts screens | ViewModel tests, window run | Done |
| CHG-006 | Settings and themes | Window run at 100%, 150% and 200% scaling | Themes done; 150% and 200% scaling not checked (`FU-006`) |
| CHG-007 | Loading, empty, success and error states, keyboard shortcuts, confirmations | ViewModel tests, window run | Done; keyboard-only run not checked (`FU-006`) |
| CHG-008 | Clean architecture: split `MyGit.Core` into Shared, Domain, Application and two Infrastructure libraries, with a folder per module | Build, automated and architecture tests | Done |
| CHG-009 | Strict MVVM: ViewModels in `Presentation`, one View and ViewModel folder per module, no code-behind logic | Architecture tests, window run in both modes | Done |
| CHG-010 | Group projects in `Core`, `Infrastructure`, `Host` and `Tests`, with short project names | Build, automated tests | Done |
| CHG-011 | Owner feedback: pickers close when clicking elsewhere; syntax colours and indent guides in the comparison | Real mouse clicks before and after the fix, automated tests, window run in both themes | Done |

## Changes from the original plan

- The screens are now documents and docked panels, as in the approved reference. Conflicts are part of Git Changes.
- Settings has Light and Dark only. "System theme" and "external editor" are not in the reference, so they were left out.
- The live provider keeps the recent list in memory. Unfinished live operations show a "Phase 3" message.

## Contract Changes

- `IGitService` is now one interface per module (`D-011`). The operations are unchanged.
- Added the `BranchNotMerged` error, so the UI can offer to force a branch deletion. Both providers use it.
- Committing with unresolved files now reports `Conflict` in both providers.
- `CreateBranchAsync` also switches to the new branch.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-27 | Phase 2; design proposal approved separately before CHG-003 | Approved |
| v2 | 2026-12-27 | CHG-008 and CHG-009, requested by the owner | Approved |
| v3 | 2026-12-27 | Owner's UI reference as the design; CHG-010 | Approved |
| v4 | 2026-12-27 | CHG-011, requested by the owner | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Pending
- Move this plan to `Completed/` only after sign-off. No automatic Git operations (`RULE-012`).
