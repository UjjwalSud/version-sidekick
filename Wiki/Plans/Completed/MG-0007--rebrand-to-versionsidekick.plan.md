# MG-0007 — Rebrand to VersionSidekick

- **Ticket Number:** `MG-0007` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `main`
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-27 (clean build, 126 automated tests, window run in both modes, GitHub checked after the push)
- **Last Checkpoint:** 2026-12-27, signed off by the owner

## Objective

Rename the application from MyGit to **VersionSidekick** and the GitHub repository from `my-git` to **`version-sidekick`**, without losing history, tickets, settings or behaviour.

## Requirements

| ID | Requirement |
|---|---|
| R1 | All existing approved work is committed before the rename. |
| R2 | The existing GitHub repository is renamed with GitHub CLI. No new repository is created. |
| R3 | The local remote points to the new address. |
| R4 | Solution, projects, namespaces, assembly names and metadata use the new name. |
| R5 | The app title, messages and branding use the new name. |
| R6 | README, Wiki and roadmap use the new name. |
| R7 | Settings move to a new folder, and existing user settings are kept. |
| R8 | Build scripts and CI/CD are updated, if there are any. |
| R9 | The solution builds and all tests pass. |
| R10 | Git history is not rewritten. Tickets keep their IDs. |

## Current Implementation

Checked on 2026-12-27:

| Area | Finding |
|---|---|
| Working tree | Clean, apart from this plan and its ticket. `MG-0002`, `MG-0003` and the finished parts of `MG-0006` are committed in `722b12b`. |
| Not pushed | `main` was 2 commits ahead of GitHub (`2b505da`, `722b12b`) when the plan was written. Both had been pushed, outside this plan, by the time work started. |
| GitHub | `UjjwalSud/my-git` is **public**, with no forks, issues, workflows, webhooks, Pages or branch protection. GitHub CLI is signed in with admin rights. `version-sidekick` is not used in this account. |
| Secrets | A pattern search of the committed files found no keys, tokens or personal email addresses. |
| Code | The name is in the namespaces of nearly all source files, 8 project files, 2 resource paths, the architecture tests, 2 user messages, the window title and the title bar. |
| File names | Only `MyGit.slnx` and `MyGit-Desktop-UI-Reference.html`. Project folders and files have short names (`D-013`), so they stay where they are. |
| Settings | Saved in `%LocalAppData%\MyGit\settings.json`. |
| CI/CD and build scripts | None exist (`FU-005`), so R8 needs no change. |

## Proposed Solution

### Names

| Item | From | To |
|---|---|---|
| Application, as shown to users | MyGit | VersionSidekick |
| GitHub repository | `my-git` | `version-sidekick` |
| Solution | `MyGit.slnx` | `VersionSidekick.slnx` |
| Namespaces and assemblies | `MyGit.*` | `VersionSidekick.*` |
| Executable | `MyGit.App.exe` | `VersionSidekick.App.exe` |
| Product and file description | Not set | `VersionSidekick` |
| Settings folder | `%LocalAppData%\MyGit` | `%LocalAppData%\VersionSidekick` |
| Temporary test folders | `mygit-tests-*` | `version-sidekick-tests-*` |
| UI reference | `MyGit-Desktop-UI-Reference.html` | `VersionSidekick-Desktop-UI-Reference.html` |

### What keeps the old name

- **Ticket IDs and prefix:** `MG-0001` onwards, including future tickets.
- **Records of the past:** completed plans, existing ticket rows, approval histories and earlier commits. Only links that would break are changed in them.
- **Earlier decisions:** the text stays. New rows record the new name, and `D-013` is marked as updated.
- **One place in the code:** the old settings folder, so that old settings can be found.
- **The icon:** it has no name in it, so it does not change.

### Settings

When there is no VersionSidekick settings file yet, the app reads the old MyGit file and copies it to the new folder. This happens once.

- The old file is never changed or deleted, so going back stays possible.
- An existing new file always wins.
- If the old file cannot be read or copied, the app starts with defaults, as it does today, and the old file stays in place.

### Branding

This ticket changes the name only. `MG-0006` already covers the icon in the app, the About window and the README image, and its Phase 3 condition is now met. It continues right after this ticket, using the new name.

The new name does not contain "Git", which resolves the naming conflict described in [Branding](../../Design/Branding/Branding.md). The trademark notice still applies.

### Order and Git safety

1. Local work first: rename, build and test, with small commits on `main`.
2. Only when everything passes: rename the GitHub repository, update the remote, and push.

This way the public repository never shows a half-finished rename.

- Files are renamed with `git mv`, so their history can be followed.
- No amend, rebase, reset or forced push. The push is an ordinary one that only adds commits.
- The current commit, `722b12b`, is the reference point. It must still be in the history at the end.
- GitHub redirects the old address. **Do not create a new repository called `my-git`,** because that would end the redirect.

Commands for the GitHub step:

```
gh repo rename version-sidekick --repo UjjwalSud/my-git --yes
git remote set-url origin https://github.com/UjjwalSud/version-sidekick.git
git push origin main
```

### Owner decisions

| # | Question | Recommendation |
|---|---|---|
| Q1 | Push to GitHub at the end? | Yes. Otherwise the renamed public repository still shows the old README. This publishes Phase 3, the Wiki and all plans. |
| Q2 | Rename the local folder `D:\my-git` too? | Not as part of this. Visual Studio, VS Code and this session have it open. Git does not need it, and you can rename it later with everything closed. |

## Out of Scope

- Creating a repository, changing its visibility, or adding a licence
- New ticket prefix, or edits to past commits
- Adding the icon to the app, and the About window (`MG-0006`)
- The multi-repository workspace (`MG-0005`), an installer, and CI

## Applicable Rules, Decisions and Followups

- **Rules:** `RULE-001`, `RULE-005`, `RULE-006`, `RULE-008`, `RULE-012` (approval of this plan gives permission for the commits and GitHub actions listed here, and nothing else), `RULE-013` to `RULE-015`.
- **Decisions:** `D-007`, `D-011`, `D-013`, `D-014`. New rows record the name and the unchanged ticket prefix.
- **Followups:** `FU-005` (no CI).

## Risks and Compatibility

| Risk | Handling |
|---|---|
| Another session or Visual Studio changes files during the rename | Before starting, no other session may be working here, and the solution must be closed in Visual Studio. The working tree is checked before every commit. |
| Text replacement changes something it should not | Case-sensitive replacement in a listed set of files, then every remaining use of the old name is reviewed by hand. |
| Old build output hides a missed name | `bin` and `obj` folders are removed before the final build. They hold only generated files. |
| Settings are lost | The old file is only read. Tests cover each case. |
| MyGit and VersionSidekick are both used for a while | Each keeps its own settings after the first start. |
| Taskbar pins and shortcuts to the old executable stop working | Pin the new one. There is no installer to update. |
| Another product already uses the name | The owner's first search found no software with this exact name. That is not a formal trademark clearance. |

## Atomic Change Register

**Gate: everything below starts only after owner approval.**

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Check that the tree holds only this plan and its ticket; commit them; build and test the starting point | Clean tree; test count recorded for comparison | Done |
| CHG-002 | Rename the solution, namespaces, assemblies, metadata, resource paths, architecture tests, titles, messages and sample text | Clean build with no warnings; all tests pass | Done |
| CHG-003 | New settings folder, with a one-time copy from the old one | Tests: old file only, both files, neither, damaged old file; old file unchanged | Done |
| CHG-004 | README, `AGENTS.md`, `CLAUDE.md`, Wiki, roadmap, active plans and the UI reference | Links checked; every remaining old name is on the "keeps the old name" list | Done |
| CHG-005 | Full check before GitHub is touched | Clean build; same tests as the starting point plus the new ones; window run with `--dummy` and on a temporary repository | Done |
| CHG-006 | Rename the GitHub repository and update the remote | `gh repo view`; `git remote -v`; `git fetch`; old address redirects | Done |
| CHG-007 | Push `main` normally, if Q1 is approved | Local and GitHub `main` are the same commit | Done |
| CHG-008 | Check the history and record the results | `722b12b` and all earlier commits are still in `main`; `git fsck`; `git log --follow` on renamed files | Done |

Commits: one for this plan, then one each for CHG-002, CHG-003 and CHG-004, all with `MG-0007` in the message. The results from CHG-008 are committed after your sign-off.

## Acceptance Criteria

- [x] The app shows VersionSidekick everywhere, and nothing shown to users says MyGit.
- [x] Solution, namespaces, assemblies and file properties use the new name.
- [x] Existing settings are used on the first start, and the old file is unchanged.
- [x] The build has no warnings, every earlier test still passes, and the new settings tests pass.
- [x] `UjjwalSud/version-sidekick` is the same repository, with its history, and the local remote points to it.
- [x] All commits from before the rename are unchanged and still in `main`.
- [x] All tickets keep their IDs, and no Wiki link is broken.

## Rollback

- **Code:** revert the `MG-0007` commits with new commits.
- **GitHub:** rename it back with `gh repo rename my-git`, and set the remote address back.
- **Settings:** the old file is still in place.

## Verification Results

Run on 2026-12-27:

- **Build and tests:** clean build with no warnings. All 121 tests from before the rename still pass, and so do 5 new settings tests.
- **Functional changes:** in the rename commit, every changed line is the name only, apart from two new metadata lines. The settings copy is the only new behaviour.
- **Settings:** tests cover old only, both, none, damaged and locked files. In the real app, a MyGit settings file with the dark theme, a panel width and a recent repository was picked up, and the old file was unchanged. These test files were removed afterwards.
- **Window:** opened on sample data and on a temporary repository. The title and file properties say VersionSidekick.
- **Unpublished commits:** no credentials, personal addresses in files or local user paths. The commit author address is the one already public on GitHub.
- **GitHub:** the repository ID is the same before and after the rename. The old address redirects. One normal push, `722b12b` to `1db2d42`.
- **History:** `aaa9c10`, `2b505da` and `722b12b` are unchanged and in `main`. `git fsck` found no problems, and renamed files can be followed.
- **Found, not changed:** names of other projects were already public in earlier commits.
- **Checked again before sign-off:** 126 tests; program properties; the only old names left in code belong to the settings copy and its test; same repository ID, remote and redirect; `aaa9c10`, `2b505da` and `722b12b` in `origin/main`. The settings copy was checked by its tests this time, not in the real app.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-27 | CHG-001 to CHG-008: push once after verification, keep the local folder name. Before the push: review unpublished commits, pass all tests, check history, test the settings migration and check for functional changes. `MG-0006` integration waits for the sign-off of this ticket. | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Approved 2026-12-27
