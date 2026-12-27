# MG-0009 — First Downloadable Preview

- **Ticket Number:** MG-0009
- **Branch:** `main`
- **Owner:** Engineering Owner
- **Status:** Approved
- **Last Verified:** 2026-12-27 (read against the current code)
- **Last Checkpoint:** None

**Starts when:** `MG-0013` is completed, because it decides where the app keeps its settings.

## Objective

Let people download VersionSidekick, unzip it and run it, without building it or installing .NET.

## Requirements

| ID | Requirement |
|---|---|
| R1 | One publish profile creates one folder with .NET included, from Visual Studio or the command line. |
| R2 | The folder is offered as a ZIP file. There is no installer. |
| R3 | The app shows its real version number. |
| R4 | The published files contain no settings, repository paths or other personal data. |
| R5 | Publishing steps are described in the Wiki, not in the README. |

## Current Implementation

- There is no publish profile, and `.gitignore` excludes `*.pubxml`.
- The version is the default 1.0.0. The About window already shows the assembly's version.
- The README says that there is no download yet.

## Proposed Solution

- **Profile:** `src/Host/App/Properties/PublishProfiles/FolderProfile.pubxml`: Release, `win-x64`, self-contained, not a single file. Its output is `src/Host/App/bin/VersionSidekick/`, which Git already ignores.
- **Command:** `dotnet publish src/Host/App -p:PublishProfile=FolderProfile`
- **Also in the folder:** `LICENSE`, and the licence notices of .NET and the two packages.
- **Version:** `0.1.0`, set once in `src/Directory.Build.props` and shown in About. The release is tagged `v0.1.0` and marked as a pre-release.
- **ZIP:** `VersionSidekick-0.1.0-win-x64.zip`, with one `VersionSidekick` folder in it. Created with one PowerShell command, which is described in the Wiki.
- **Updating:** close the app, then copy the new files over the old ones. `Data` keeps the user's settings.
- **README:** only the sentence "There is no download yet" is replaced, with a link to the release. No publishing or `Data` details are added.

## Out of Scope

- An installer, Start menu shortcuts, automatic updates and code signing
- A build for ARM or 32-bit Windows
- Building releases on GitHub (`FU-005`)

## Applicable Rules, Decisions and Followups

- **Rules:** `RULE-001`, `RULE-002`, `RULE-006`, `RULE-012`, `RULE-015`.
- **Decisions:** `D-019` (MIT License).
- **Followups:** `FU-009` is closed by this work. `FU-001` and `FU-006` are listed as known limits in the release notes.

## Risks and Compatibility

| Risk | Handling |
|---|---|
| Windows warns about an unknown publisher | The files are not signed. The release notes say so. |
| Git for Windows is missing | The app already reports this. The release notes list it as required. |
| The folder is large, because .NET is included | Accepted, so that users need not install .NET. The size is recorded here. |
| Personal data in the ZIP | It is made from a fresh publish that was never run, and its contents are checked. |

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Version `0.1.0` in `Directory.Build.props` | Shown in About | Pending |
| CHG-002 | Publish profile, its `.gitignore` exception and licence files | Publish; list the folder's contents | Pending |
| CHG-003 | Run a copy of the published folder with temporary repositories | Settings are saved in its `Data` folder; copying a new publish over it keeps them; read-only folder | Pending |
| CHG-004 | Wiki page for publishing, sharing and updating; Roadmap and Followups | Link check | Pending |
| CHG-005 | ZIP file and release notes, shown to the owner | Unzip and start it; search it for personal data | Pending |

**Gate: stop here.** Only after the owner approves the ZIP and the release notes:

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-006 | Tag `v0.1.0`, GitHub pre-release with the ZIP, and the README sentence | Download it from GitHub and start it | Pending |

## Acceptance Criteria

- [ ] One command, or Publish in Visual Studio, creates the complete folder.
- [ ] A copy of the folder runs using the .NET it contains, and saves only in its own `Data` folder.
- [ ] Copying a newer publish over it keeps the settings.
- [ ] About shows 0.1.0.
- [ ] The ZIP holds no settings, repository paths or personal data.
- [ ] The downloaded release starts.

## Rollback

Delete the GitHub release and tag, with the owner's permission, and revert the commits.

## Verification Results

Not started. Starting it on a computer without .NET needs a second computer, or a person to try it.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-27 | CHG-001 to CHG-006 | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Pending
