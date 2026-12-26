# MG-0001 — Phase 1: Foundation & POC

- **Ticket Number:** `MG-0001` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `feat/MG-0001-foundation-poc` *(mandatory; not created; work is uncommitted on `main`)*
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-27 (build, 30 automated tests, window run in both modes)
- **Last Checkpoint:** 2026-12-27, CHG-008 done; owner sign-off received

**Goal:** establish the foundation, validate the essential Git capabilities, and draft the contract that Phases 2 and 3 share. This phase does not implement all of version 1.

## Scope

1. **Solution setup.** `MyGit.App`, `MyGit.Core` and `MyGit.Tests`, with MVVM and manual service creation at startup.
2. **Git runner.** One class that runs `git.exe` asynchronously, with UTF-8 output, progress and cancellation.
3. **Models and contract.** Models, `IGitService`, the recent-repositories interface and error categories for version 1. Methods outside the POC throw `NotSupportedException`.
4. **Live POC.** Open, status, file diff, log, branch list, stage, unstage, commit, fetch, push, and the incoming and outgoing preview.
5. **Dummy provider stub.** Just enough data to prove the provider switch.
6. **Authentication check.** Existing credentials are reused, and failures are reported without hanging.
7. **POC window.** One plain window for the operations above.
8. **Operations list.** `Wiki/Architecture/Git-Operations.md` lists the planned Git command for each version 1 operation and says which have been validated.

**Out of scope:** visual design, navigation, a full dummy dataset, and all other live operations.

## Testing rules

- Automated Git tests use temporary repositories, local remotes and an isolated Git configuration.
- Existing repositories are not modified, and nothing is pushed to a real remote, including dry runs.
- Authentication scenarios that cannot be tested are recorded in `Wiki/Architecture/Git-Operations.md`.

## Acceptance criteria

- [x] The solution builds without warnings and all tests pass.
- [x] The POC operations work on real Git repositories.
- [x] File names with spaces and non-English characters are handled correctly.
- [x] Each authentication scenario is tested, or recorded as untested with the reason.
- [x] The window stays responsive during Git operations, and a fetch can be cancelled.
- [x] `--dummy` switches provider without any View or ViewModel change.
- [x] `MyGit.Core` has no WPF reference.
- [x] The contract covers the version 1 scope and can still change in Phase 2.

## Result

All 30 automated tests pass. The window was also run in both modes, and stayed responsive during a stalled fetch, which was then cancelled. Untested authentication scenarios are listed in [Git-Operations.md](../../Architecture/Git-Operations.md#authentication).

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Solution, three projects under `src/`, repo-level NuGet and SDK settings | Build | Done |
| CHG-002 | `GitRunner`, `GitErrors`, `GitParser` | Automated tests | Done |
| CHG-003 | Models, `IGitService`, `IRecentRepositories`, error categories | Build | Done |
| CHG-004 | `GitCliService` for the POC operations | Automated tests | Done |
| CHG-005 | `DummyGitService` stub and the `--dummy` switch | ViewModel tests, window run | Done |
| CHG-006 | Authentication checks | Automated tests; gaps listed in `FU-001` | Done |
| CHG-007 | POC window and `MainViewModel` | ViewModel tests, window run | Done |
| CHG-008 | Git operations list | Review | Done |

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-27 | Phase 1 with the owner's six adjustments | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Approved (2026-12-27)
