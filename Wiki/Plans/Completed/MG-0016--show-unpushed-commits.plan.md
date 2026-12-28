# MG-0016 — Show Unpushed Commits in History

- **Ticket Number:** MG-0016
- **Branch:** `main`
- **Status:** Completed

## Current and Expected Behaviour

- **Now:** History shows all commits alike. Only **Incoming / outgoing → Outgoing** tells which are not pushed.
- **Expected:** a small **↑** in front of each commit in History that is not pushed yet. The tooltip says "Not pushed yet". After a push the arrows go away.
- **Unpublished branch:** the arrow marks commits that are on no remote branch, the same as in Outgoing.
- **No remote:** no arrows, because every commit would have one.
- **Limits:** compared with the last push or fetch, and for at most the newest 1,000 unpushed commits, the same as Outgoing.

## Root Cause

Not a defect: History never used the list of outgoing commits. `SyncViewModel` already loads it on every refresh, so `MainViewModel` passes it on. No extra Git call is needed.

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Mark unpushed commits in `CommitViewModel`, `CommitReviewViewModel` and `HistoryViewModel`, from the outgoing commits in `SyncViewModel` | Tests: commit, push, unpublished branch, no remote, more commits loaded by scrolling, place in the list kept | Done |
| CHG-002 | The arrow in `CommitReviewView.xaml` | Seen in both themes | Done |
| CHG-003 | Wiki: Design | Link check | Done |

## Acceptance Criteria

- [x] Only commits that are not pushed have an arrow, and it goes away after a push.
- [x] Without a remote there are no arrows.
- [x] All tests pass, with no build warnings.

## Verification Results

Run 2026-12-27: 0 build warnings, and 208 of 208 tests passed, together with `MG-0015`. Commit, push and publish were tested on real, temporary Git repositories. The arrow was seen in both themes on sample data, and made slightly larger afterwards.

## Approval

- **Implementation:** Approved 2026-12-27
- **Completion:** Signed off 2026-12-28
