# MG-0012 — Show Outgoing Commits for Unpublished Branches

- **Ticket Number:** MG-0012
- **Branch:** `main`
- **Status:** Completed

## Current and Expected Behaviour

A branch that is not on the remote yet shows `Outgoing (0)`, even when it has new commits. Its main button in Incoming / outgoing is Pull, which cannot work on such a branch.

| Where | Expected, with one new commit |
|---|---|
| Incoming / outgoing | `Outgoing (1)`, with the commit and its files |
| Blue bar | "… is not published yet. 1 commit to publish." |
| Main button in the bar | Publish instead of Pull |
| Toolbar | `Publish (1)` |
| Git Changes and Repositories | `Not published · ↑ 1` |

Incoming stays 0 until the branch is published. Without a remote, both counts stay 0.

## Root Cause

Outgoing commits were only compared with the branch's upstream. An unpublished branch has none, so the count was always 0. The fix counts the commits that are on no remote branch: `HEAD --not --remotes`.

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Count and list unpublished commits in `RepositoryService` and `SyncService`, and in the sample services | Service tests | Done |
| CHG-002 | Show the count in the toolbar, Incoming / outgoing, Git Changes and Repositories, and offer Publish instead of Pull | ViewModel tests, window check | Done |
| CHG-003 | Update Git Operations and record the results | Link check | Done |

## Acceptance Criteria

- [x] A new branch counts its own commits, and 0 when it has none
- [x] A branch made from another unpublished branch counts the commits of both
- [x] After publishing, the count is 0
- [x] Without a remote, or without a checked-out branch, the count is 0
- [x] The window shows the texts and the button above

## Verification Results

Recorded 2026-12-27:

- Build without warnings; 154 of 154 tests passed, two of them new.
- Live Git tests used temporary repositories: a new branch with and without commits, a branch made from another unpublished branch, publishing, a detached HEAD, and no remote.
- Window checked on sample data: Incoming / outgoing in the light theme, Repositories in the dark theme.
- Not checked: publishing to a real remote (FU-001).

## Approval

- **Implementation:** Approved by the owner 2026-12-27
- **Completion:** Signed off by the owner 2026-12-27
