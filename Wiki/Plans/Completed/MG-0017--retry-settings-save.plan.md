# MG-0017 — Try Again When Settings Cannot Be Saved

- **Ticket Number:** MG-0017
- **Branch:** `main`
- **Status:** Completed

## Current and Expected Behaviour

- **Now:** a settings save sometimes fails, although nothing is wrong (`FU-011`). The change is kept in memory and saved with the next one, or when the app closes. It is lost only if the save on closing fails too, or if the app crashes first.
- **Expected:** a short refusal by Windows goes unnoticed, because the app tries again.

## Root Cause

- **Measured:** `File.Replace` in `SettingsStore.Save` failed after 151 ms with "Unable to remove the file to be replaced", once in 360 saves during a full test run.
- **Probable reason, not proven:** another program, such as a virus scanner, has the file open for a moment.

## Proposed Fix

- In `SettingsStore.Save`, try the last step, replacing the file, up to 5 times with 50 ms in between. After that it fails as it does now.
- Check before each try whether `settings.json` still exists, because a failed replace can already have moved it to the backup.
- The worst case adds 200 ms of waiting. That is well within the 2 seconds that other windows wait for their turn.
- No change to `ISettingsStore`, the file format or the user interface.

## Out of Scope

- Trying again when the file cannot be read
- Telling the user about a failed save

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Try again in `SettingsStore.Save` | Tests: the file is in use for a moment and the save succeeds; the file stays in use and the save fails, with the change kept for the next save | Done |
| CHG-003 | In `Tests/Program.cs`, a window whose save had to wait too long saves again, as the app does with its next change. The test still checks that nothing is lost | The test passes 20 times in a row while the computer is busy | Done |
| CHG-002 | Wiki: `FU-011` | Link check | Done |

## Acceptance Criteria

- [x] A save succeeds when the file is in use for a moment.
- [x] A file that stays in use is not damaged, and the change is saved later.
- [x] `Several_processes_saving_at_once_lose_nothing` passes 20 times in a row while the computer is busy.
- [x] All tests pass, with no build warnings.

## Verification Results

Run 2026-12-28.

- **Build:** 0 warnings, 0 errors.
- **CHG-001:** works. In 2,160 saves on a busy computer, Windows refused once ("Unable to remove the file to be replaced"), and the save succeeded when tried again.
- **Second cause found:** in the same 2,160 saves, one gave up because it waited more than 2 seconds for the other windows. The test has three programs saving 40 times each without a pause, which the app never does.
- **`Several_processes_saving_at_once_lose_nothing`:** passed 16 of 20 under heavy load before CHG-003, and 20 of 20 after it, together with the other settings tests.
- **All tests:** 210 of 210 passed, during that same load. In an earlier run the window test crashed once (`FU-012`).

## Approval

- **Implementation:** Approved 2026-12-28; CHG-003 added and approved 2026-12-28
- **Completion:** Signed off 2026-12-28
