# MG-0008 — Public GitHub Presentation

- **Ticket Number:** `MG-0008` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `main`
- **Owner:** Engineering Owner
- **Status:** Implementing
- **Last Verified:** 2026-12-27 (126 automated tests; README steps followed in a fresh clone; links checked)
- **Last Checkpoint:** 2026-12-27, everything done except the licence and the social preview upload

## Objective

A visitor to the GitHub page understands within a minute what VersionSidekick is, what works today, how it looks and how to run it.

## Requirements

| ID | Requirement |
|---|---|
| R1 | README with the approved logo, the tagline "Your everyday version control companion.", an introduction, a few badges, features, screenshots in both themes, and clone, build, run and dummy-mode instructions |
| R2 | Completed and planned features clearly separated; nothing unfinished shown as available |
| R3 | README links to the roadmap, engineering Wiki and contribution guidelines; engineering detail stays in the Wiki |
| R4 | Better GitHub description, topics and a social preview image |
| R5 | A recommended licence; a review of `CONTRIBUTING.md` and `CHANGELOG.md` |
| R6 | The first downloadable preview planned separately |
| R7 | Links, screenshots and commands verified; nothing private in the screenshots |

## Current Implementation

| Area | Today |
|---|---|
| README | Correct but plain: no logo, screenshots, badges, feature list or clone step |
| GitHub | Public. Description set; no topics, website, social preview, releases or tags |
| Licence | None. Others can read the code but have no general permission to use, change or share it |
| Contribution guidelines | None. The working rules are written for the owner and AI tools |
| Wiki | The documentation is the `Wiki/` folder. GitHub's own Wiki tab is also on, which can confuse visitors |
| Logo | `src/Host/App/Assets/AppIcon.png`, approved in `MG-0006`; not used in the app yet |
| CI | None (`FU-005`), so there is no build status to show |

### Privacy finding

The sample data, UI reference and Wiki contained names of real projects, a real ticket reference, and code of unknown origin. CHG-001 replaces them with fictional data. Names and details are deliberately not repeated here, because this file is public. The people in the sample data are fictional, confirmed by the owner.

Older versions remain in the public Git history. The history was reviewed for sensitive information and the findings were reported to the owner. It is not rewritten without explicit approval.

## Proposed Solution

### README

In this order, and no longer than about two screens of text plus images:

1. **Header:** logo at about 96 px, name, tagline and badges.
2. **Introduction** (draft):
   > VersionSidekick is a Windows desktop app for everyday work with Git®. See what changed, commit, switch branches, and review incoming and outgoing commits before you pull or push. It uses the Git you already have, with your settings and saved credentials.
3. **Screenshots:** the main window in light and in dark, both visible, captioned as sample data.
4. **Features:** see below.
5. **Get started:** requirements, then clone, build, run and dummy mode. One sentence warns that actions on real repositories are real.
6. **Planned and known limits:** see below.
7. **Links:** roadmap, engineering Wiki, contributing, licence.
8. **Trademark notice** from [Branding](../../Design/Branding/Branding.md).

The current "Use" steps are shortened into the features, or moved to a Wiki page if they do not fit.

**Badges,** at most four, all static: status `early preview`, `Windows`, `.NET 10`, and the licence. No build badge until there is CI, and no download or star counts.

**Commands** to verify in a fresh clone:

```
git clone https://github.com/UjjwalSud/version-sidekick.git
cd version-sidekick
dotnet build
dotnet run --project src/Host/App -- --dummy
dotnet run --project src/Host/App
```

### What the README may claim

| Group | Content | Basis |
|---|---|---|
| **Available** | Open, clone and create repositories; stage whole files, commit, amend, discard; history and side-by-side or unified comparison with syntax colours; search, create, switch, merge and delete branches; fetch, pull, push and publish, with a preview of incoming and outgoing commits; stashes; resolve conflicts by side or in your editor, and continue or abort a paused merge or rebase; light and dark themes | [End-to-End Checklist](../../Testing/End-to-End-Checklist.md) |
| **Planned** | Multi-repository workspace (`MG-0005`): approved, not started | [Roadmap](../../Roadmap.md) |
| **Known limits** | No installer or download yet. Sign-in to private remotes and SSH keys are not fully tested (`FU-001`). High display scaling, keyboard-only use and screen readers are not checked (`FU-006`) | [Followups](../../Followups/INDEX.md) |
| **Not claimed** | Staging parts of a file, commit graph, merge editor, starting a rebase, pull requests, tags. They are neither available nor planned, so they are not listed as "coming" | Roadmap |

No words such as "fast", "powerful" or "best", and no comparison with other products.

### Screenshots

- Taken from the real window in dummy mode at 100% scaling, about 1360×860, as PNG. Not mock-ups or edited images.
- Same view in both themes: the working file comparison with the branch list and Git Changes visible. One more may show conflicts, if it helps.
- The capture shows only the app window, so no desktop, taskbar or user name.
- Saved in `Wiki/Design/Screenshots/`, with alternative text in the README.

### GitHub settings

| Setting | Proposal |
|---|---|
| Description | `Your everyday version control companion. A Windows desktop app for everyday work with Git: changes, history, branches, sync, stashes and conflicts.` |
| Topics | `git`, `git-client`, `git-gui`, `version-control`, `windows`, `desktop-app`, `wpf`, `dotnet`, `csharp`, `mvvm` |
| Website | Empty |
| Wiki tab | Turn off, so that `Wiki/` is the only documentation. Checked to be empty first |
| Social preview | 1280×640 PNG under 1 MB: logo, name and tagline on a plain background from the app's colours, with a light-theme screenshot beside them. Saved with its SVG source in `Wiki/Design/Branding/` |

The description, topics and Wiki tab can be set with `gh repo edit`. **GitHub has no command for the social preview, so the owner uploads it** under Settings → General → Social preview.

### Licence

**Recommendation: MIT.** It is short, widely understood and right for a small app that welcomes use and contributions. The shipped packages (CommunityToolkit.Mvvm and Microsoft.Extensions.DependencyInjection) are also MIT. xUnit is Apache-2.0, but is only used for tests.

| Option | Choose it if |
|---|---|
| **MIT** | Anyone may use, change and sell it, as long as the notice stays |
| Apache-2.0 | You also want an explicit patent grant. Longer, with more conditions |
| GPL-3.0 | Distributed changes must stay open source |
| No licence | You do not want others to reuse it. Then the README must not call it open source |

None of these gives rights to the VersionSidekick name or requires permission to fork. Copies already shared under a licence keep it, even if the licence changes later. Before adding one, the owner should be sure that they own all the code, and that no employer or client has a claim to it. This is not legal advice.

### Contributing and changelog

| File | Recommendation |
|---|---|
| `CONTRIBUTING.md` | **Add now**, about one page: report a problem, discuss an idea in an issue first, build and test, the main rules, and links to the Wiki. It says that the owner assigns `MG-` tickets, so visitors need not |
| `CHANGELOG.md` | **Wait for the first preview.** With no releases there is nothing to list. Then use one short entry per version |
| Code of conduct, issue and pull request templates, security policy, funding | **Not now.** Reconsider when there are outside contributors or releases |

### First preview release

Kept out of this ticket. Proposed as **`MG-0009`, First downloadable preview**, added only when the owner confirms. Its plan must decide:

- version number, such as `0.1.0-preview.1`, and where it is set
- a ZIP that includes .NET, or a smaller one that needs it installed; an installer or not
- code signing, because Windows warns about unsigned downloads
- third-party licence notices in the download
- the checks to finish first: `FU-001`, `FU-006`, and the search for similar icons that [Branding](../../Design/Branding/Branding.md) asks for
- `CHANGELOG.md`, the Git tag, release notes and checksum

## Owner Decisions

| # | Question | Owner, 2026-12-27 |
|---|---|---|
| Q1 | Licence and copyright holder | MIT, `Copyright (c) 2026 Ujjwal Sud`, once the owner confirms ownership and the right to license |
| Q2 | Fictional sample data | Yes, including the Wiki and all design references |
| Q3 | Turn off GitHub's Wiki tab | Yes |
| Q4 | Screenshots after the icon is in the app | Yes, after `MG-0006` is completed and approved |
| Q5 | First preview release | Stays a separate proposed ticket, `MG-0009` |

## Out of Scope

- Application features or behaviour, installer, release, CI, website
- Rewriting Git history
- The app's About window and window icon (`MG-0006`)

## Applicable Rules, Decisions and Followups

- **Rules:** `RULE-001`, `RULE-002`, `RULE-005`, `RULE-006`, `RULE-012`, `RULE-013`, `RULE-015`
- **Decisions:** `D-009`, `D-014`, `D-017`, `D-018`. The licence is recorded as a new decision.
- **Followups:** `FU-001`, `FU-005`, `FU-006`
- **Overlap:** CHG-003 here covers the README part of `MG-0006` CHG-006. The rest of that item stays there.

## Risks and Compatibility

| Risk | Handling |
|---|---|
| README promises too much | Every feature line is checked against the table above |
| Private data in an image | CHG-001 first, then each image is viewed at full size before it is added |
| Screenshots become outdated | Few images; the Verification Checklist gets a line to retake them after visible changes |
| Badge service is unavailable | Badges are static and optional; the README reads well without them |
| Another session edits the README or Wiki | Check `git status` before each item |

## Atomic Change Register

**Order:** `MG-0007` is signed off first, because `MG-0006` waits for it. CHG-006 and CHG-007 each need separate permission.

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Fictional names, branch and code in the sample data, its tests and the UI reference | All tests pass; search for the old names in current files | Done |
| CHG-002 | `LICENSE` and a decision row, after Q1 | Text matches the standard licence, so GitHub can detect it | Waiting for the owner to confirm the rights |
| CHG-003 | Screenshots and the README | Images viewed at full size; features checked line by line; commands run in a fresh clone; links and images checked | Done; the licence line waits for CHG-002 |
| CHG-004 | `CONTRIBUTING.md`; screenshot line in the Verification Checklist | Commands run; links checked | Done |
| CHG-005 | Social preview image and its source | 1280×640, under 1 MB; readable at small size | Image done; the owner uploads it |
| CHG-006 | Commit and push, with owner permission | README viewed on GitHub in light and dark, and on a narrow screen; every link opened; licence detected | Done, except licence detection (CHG-002) |
| CHG-007 | GitHub description, topics and Wiki tab, with owner permission; the owner uploads the social preview | Settings read back with `gh`; preview checked on the public page | Settings done; the owner still has to upload the social preview |

## Acceptance Criteria

- [x] The README has everything in R1, and a new visitor can follow it from clone to a running app.
- [x] Every feature listed as available is in the End-to-End Checklist or was checked in the window.
- [x] Planned features and known limits are clearly separate.
- [x] Both screenshots are of the real app and show only fictional data.
- [x] No broken link or image, locally or on GitHub.
- [ ] Licence, contribution guidelines, description, topics and social preview are in place as approved. *Open: licence and social preview.*
- [x] No application behaviour has changed, and all tests pass.

## Rollback

Revert the commits. The old description is `A simple, intuitive tool for managing Git repositories and everyday Git operations.`, with no topics and the Wiki tab on. A published licence cannot be withdrawn from people who already have a copy.

## Verification Results

Run on 2026-12-27, before any commit:

- **Tests:** build with no warnings; all 126 tests pass.
- **Private names:** none left in current files, checked by search. The images in the Wiki were viewed.
- **README steps:** clone, build and dummy mode work in a fresh clone with these changes added. Live mode was not run there.
- **Links:** all local and external links work, including the badges.
- **Public history:** reviewed read-only; reported to the owner.
- **Images:** both screenshots are of the real window with sample data, viewed at full size. The social preview is 1280×640 and 122 KB.
- **On GitHub:** the page was viewed in light, dark and a narrow layout. Every README image and local link opens. Description, topics and Wiki tab were read back and are as approved.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-27 | All items, with these changes: remove every real project, client and ticket reference and possibly proprietary code, also from the Wiki and design references; review the public history and report separately; no history rewrite; licence waits for confirmation of rights; approval before commits, pushes and GitHub settings | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Pending
- Move this plan to `Completed/` only after sign-off.
