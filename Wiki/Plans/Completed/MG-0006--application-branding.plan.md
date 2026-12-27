# MG-0006 — Application Branding and Icons

- **Ticket Number:** `MG-0006` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `main`
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-27 (build, all automated tests, window run in both themes)
- **Last Checkpoint:** 2026-12-27, signed off by the owner

## Objective

Give VersionSidekick an original icon, use it everywhere the app is shown, and record the trademark position of the icon and the name.

## Requirements

| ID | Requirement |
|---|---|
| R1 | An original icon inspired by branching and version control. Not a copy of the Git logo. |
| R2 | Simple, professional and recognizable; matches the desktop UI; clear on light and dark backgrounds. |
| R3 | Three concepts for the owner to choose from. |
| R4 | The chosen design as SVG (master), PNG (512×512, transparent) and ICO (16, 24, 32, 48, 64, 128 and 256 px). |
| R5 | Used in the executable, title bar, taskbar, About window and README; in shortcuts and the installer when there is one. |
| R6 | Assets kept in one place, with licences and attribution for anything from third parties. |
| R7 | Git trademark considerations documented, including the name MyGit. |
| R8 | The branding does not depend on the application name, so a rename needs no new icon. |

## Current Implementation

- The executable and window have no icon, so Windows shows its default.
- The custom title bar draws the general branch icon on a teal square.
- There is no About window, installer or shortcut.
- The README has no image.

## Proposed Solution

### Concepts

![The three concepts at several sizes, on light and dark](../../Design/Branding/Concepts/concepts-preview.png)

All three are drawn from scratch for MyGit, using basic shapes and no third-party artwork or fonts. The rounded teal tile is close to the app's accent colour and keeps the symbol readable on any background.

| Concept | Idea | Strength | Weakness |
|---|---|---|---|
| [A — Branch and merge](../../Design/Branding/Concepts/concept-a-branch-and-merge.svg) | A branch leaves the main line, gets a commit and merges back | Says "version control" most directly | The nearest in subject to other Git tools; can look like a "D" at 16 px |
| [B — Commit M](../../Design/Branding/Concepts/concept-b-commit-m.svg) | The letter M drawn as connected commits | Strongest at 16 px | Tied to the name, so it must be redrawn if the name changes |
| [C — Sprout](../../Design/Branding/Concepts/concept-c-sprout.svg) | Two branches growing from one commit | Most distinctive, and independent of the name | The link to Git is less literal; can suggest nature or ecology |

**Owner feedback, 2026-12-27:** C is clean, recognizable and fits the colours ([preview in context](../../Design/Branding/Concepts/concept-c-in-context.png)), but suggests a gardening app. Keep the tile, colours and branching idea; use connected commit nodes, branches and merge lines instead of leaves; look slightly more technical; use no application name or letter.

#### Second round

![Concepts D, E and F at several sizes, on light and dark](../../Design/Branding/Concepts/concepts-preview-2.png)

| Concept | Idea | Strength | Weakness |
|---|---|---|---|
| [D — Fork](../../Design/Branding/Concepts/concept-d-fork.svg) | One commit splits into two branches; C with nodes instead of leaves | Simplest, and clearest at 16 px | Forks are common in Git tools; can look like a "Y" |
| [E — Split and merge](../../Design/Branding/Concepts/concept-e-split-and-merge.svg) | Work splits into two lines and joins again | Shows both branching and merging | More abstract; can look like a ring or network at 16 px |
| [F — Converge](../../Design/Branding/Concepts/concept-f-converge.svg) | Three lines of work merge into one commit | Most technical and distinctive | Most detail, so 16 px needs a simplified drawing |

**Recommendation: F.** It reads as a developer tool at once, and many lines meeting in one place also suits a workspace of several repositories.

**Final choice, 2026-12-27:** the owner approved **D — Fork**, with its colours and design unchanged.

**Difference from the Git logo:** that logo is a tilted orange square with a white branch symbol. None of the six concepts uses a tilted square, orange or red, or its arrangement of lines and dots. Colour contrast is 4.5:1 for white on the tile, and at least 3.1:1 for the tile on both app backgrounds.

### Files

| Path | Contents |
|---|---|
| `src/Host/App/Assets/` | `AppIcon.svg`, `AppIcon.Small.svg` (16 and 24 px), `AppIcon.png`, `AppIcon.ico`; the only copies, also used by the README. Neither the files nor the drawing contain the application name |
| `Wiki/Design/Branding/` | `Branding.md` (use, licences, trademarks) and `Concepts/` |

PNG and ICO files are made once from the SVG and saved in the repository. No package or build step is added. If 16 or 24 px is not sharp enough, that size gets a slightly simplified drawing.

### Integration

| Place | Change |
|---|---|
| Executable and shortcuts | `ApplicationIcon` in `App.csproj`. Windows shortcuts use the executable's icon automatically. |
| Window and taskbar | `Icon` on the main window |
| Title bar | The app icon replaces the general branch icon |
| About window | A small new dialog: icon, name, version, and the Git trademark notice. Opened from a new **Help → About VersionSidekick** menu item, with its own ViewModel (`RULE-009`) |
| README | Icon at the top, trademark notice at the bottom |
| Installer | None exists. The ICO is ready for it; recorded as a followup. |

### Trademarks

Source: the [Git Trademark Policy](https://git-scm.com/about/trademark), read on 2026-12-27. This is a summary, not legal advice.

| Topic | What the policy says | Effect on MyGit |
|---|---|---|
| Owner | Software Freedom Conservancy holds "Git" (US registration 4680534) and the Git logos | They need permission outside the allowed uses |
| **Product name** | "Git" may not be used "as a syllable in a new word or as part of a portmanteau" for a third-party product. GitHub and GitLab are named as exceptions, under their own agreements | **The name MyGit appears to conflict with this rule** |
| Allowed naming | "[Product Name] for Git", for a product that works with Git, if the rest of the policy is followed | A new name could use this form |
| Describing the product | Factual references to Git are allowed. The first prominent mention should carry ® or ™ | "Works with Git®" is fine |
| Impression given | No suggestion of a closer link to the Git project than exists | Add the notice below; do not use the Git logo |
| Git logo | A trademark. Its artwork is also licensed under CC BY 3.0, which does not give trademark permission | Not used, so no attribution is needed |

Notice for the About window and README:

> VersionSidekick is an independent project and is not affiliated with or endorsed by the Git Project. Git and the Git logo are either registered trademarks or trademarks of Software Freedom Conservancy, Inc., corporate home of the Git Project, in the United States and/or other countries.

The notice does not solve the naming conflict.

### Owner decisions

| # | Question | Recommendation | Owner, 2026-12-27 |
|---|---|---|---|
| Q1 | Which concept? | F, from the second round | D approved, after a second round |
| Q2 | What about the name? | Before any public release, either choose a name without "Git" inside it (optionally "[Name] for Git"), or ask the Conservancy for written permission at `trademark@sfconservancy.org`. Keep "MyGit" as the working name until then. | Renamed to VersionSidekick in `MG-0007`. The analysis above is about the old name |

## Out of Scope

- Renaming the product, project names or namespaces. That needs its own ticket.
- Creating an installer, a splash screen, a website or marketing material
- Changing the icons inside the app or the colour theme
- A trademark search for other products called MyGit; none was done

## Applicable Rules, Decisions and Followups

- **Rules:** `RULE-001`, `RULE-002`, `RULE-005`, `RULE-006`, `RULE-009`, `RULE-012`.
- **Decisions:** `D-009` (UI reference), `D-012` (MVVM), `D-014`. The chosen concept and the name decision are recorded when made.

## Risks and Compatibility

| Risk | Handling |
|---|---|
| Phase 3 is changing the same project | CHG-004 to CHG-006 wait until `MG-0003` is completed and approved. CHG-002 and CHG-003 only add new files. |
| The name changes later | The second-round concepts do not depend on it. The name appears in few visible places. |
| Another product has a similar icon | The concepts are original, but no image search was done. Check the chosen one before a public release. |
| Windows keeps showing the old icon | It caches icons; check with a fresh copy of the executable. |

## Atomic Change Register

**Gates:** CHG-002 and CHG-003 start after the owner approves the icon. CHG-004 to CHG-006 also wait until `MG-0003` is completed and approved.

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Two rounds of three concepts as SVG, with preview images | Rendered at 16 to 128 px on light and dark | Done; D approved |
| CHG-002 | Final SVG, PNG and ICO | PNG size and transparency; all 7 sizes in the ICO; viewed at each size | Done |
| CHG-003 | `Branding.md`: use of the assets, licences and trademarks | Checked against the policy page | Done: [Branding](../../Design/Branding/Branding.md) |
| CHG-004 | Icon on the executable, window, taskbar and title bar | Window run in both themes; checked in Explorer and the taskbar | Done |
| CHG-005 | About window, ViewModel and Help menu | ViewModel test; window run; keyboard only | Done |
| CHG-006 | README, Design page, and an installer followup | Links and image checked | Done |

## Acceptance Criteria

- [x] The owner has chosen a concept.
- [x] SVG, 512×512 transparent PNG and 7-size ICO files exist in `src/Host/App/Assets`.
- [x] The icon shows in Explorer, the taskbar, title bar, About window and README, and a shortcut to the executable uses it.
- [x] It is clear at 16 px on light and dark.
- [x] The trademark notice is in the About window and README, and the naming question is recorded with the owner's decision.
- [x] No third-party artwork is used, or its licence and attribution are recorded.
- [x] The build has no warnings, and all tests pass.

## Rollback

Revert the `MG-0006` commits. No saved data is affected.

## Verification Results

- **Concepts:** rendered with Chrome and checked by eye from 16 to 128 px on both app backgrounds.
- **PNG:** 512×512, 32-bit, transparent corners.
- **ICO:** WPF reads all 7 sizes, each 32-bit. Every size was checked by eye on both app backgrounds. The older .NET `System.Drawing.Icon` class returns 128 px when asked for 256 px; MyGit does not use it.
- **Small sizes:** the full drawing was soft at 16 and 24 px, so those use `AppIcon.Small.svg`.
- **Integration:** Windows returns the new icon for the program and for a shortcut to it. The window has large and small icons for the taskbar. The title bar and About window were viewed in both themes. About opens with Alt+H, A and closes with Escape. The taskbar button itself was not viewed, and only 100% scaling was used.
- **Tests:** all 127 pass. One was added for the About text, and the window test now also checks the icon and the About window.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-27 | The plan, with R8 added and the gates above | Approved |
| Icon, round 1 | 2026-12-27 | Concept C | Changes requested |
| Icon, round 2 | 2026-12-27 | Concept D as the final icon; CHG-002 and CHG-003 | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Approved 2026-12-27
