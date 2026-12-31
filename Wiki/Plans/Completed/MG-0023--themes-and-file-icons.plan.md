# MG-0023 — Blue Theme and File Type Icons

- **Ticket Number:** MG-0023
- **Branch:** `feat/MG-0023-themes-and-file-icons`, at the owner's request
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-31, see the results below
- **Last Checkpoint:** 2026-12-31, signed off

## Objective

Let the user choose the blue look they know from Visual Studio 2017, and show the type of each changed file with a small icon.

## Requirements

| ID | Requirement |
|---|---|
| R1 | Three themes: **Default** (today's light look), **Blue** and **Dark**. |
| R2 | **Blue** uses the colours of the theme that the owner uses in Visual Studio. |
| R3 | The theme is chosen in Settings, in the **View** menu, or with the sun button in the toolbar. |
| R4 | The theme that a user has today is kept. |
| R5 | A changed file has an icon for its type in Git Changes, History, Incoming / outgoing and above the comparison. An unknown type has the plain file icon. |
| R6 | Folders have a yellow icon. |
| R7 | The layout stays the same. |
| R8 | The path above the comparison has two buttons at its end: **Open in Windows Explorer** and **Copy path**. Added by the owner on 2026-12-31. |

## Current Implementation

- **Themes:** two colour files with the same names, `Colors.Light.xaml` and `Colors.Dark.xaml`. `ThemeService` swaps them, and `IsDark` is saved.
- **Colour names:** one name, `Chrome`, colours the title bar, panel headings, tab strip, status bar and gaps. In the blue theme these all differ.
- **File icons:** every file has the same grey icon.

## Proposed Solution

- **Colour names:** add names for the parts that differ, such as `Frame`, `Header`, `HeaderActive`, `TabActive`, `MenuBar` and `Status`. In **Default** and **Dark** they have the colours these parts have today.
- **Blue:** a new file, `Colors.Blue.xaml`. The colours come from the "Original Blue Theme" extension by Mads Kristensen, which recreates the blue theme of Visual Studio 2017. A panel heading is yellow while the user works in that panel, and blue otherwise.
- **Name:** **Blue**, because Visual Studio is a name of Microsoft and this app is public.
- **Settings:** the name of the theme is saved as text. `IsDark` is still read, so that older settings keep their theme, and still written, so that an older version of the app understands the file. An unknown name gives **Default**, and never counts as a damaged file.
- **File types:** `FileType` in `Presentation` decides on letters or a picture, and a named colour. `Controls/FileIcon.cs` draws it. All icons are drawn for this app; none are copied from Visual Studio.

## Out of Scope

- Themes that users make themselves
- Following the theme of Windows
- Icons for file types in the text of a stash

## Applicable Rules, Decisions and Followups

`RULE-009` (no WPF types in ViewModels), `RULE-017` (one type per file), `D-012` (strict MVVM), and "Never write a colour in a View" in [Design](../../Design/Design.md). No new packages.

## Risks and Compatibility

- Text can be hard to read on a new background. A test measures the contrast in every theme.
- A colour name that is missing in one theme would show nothing. A test compares the names.

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Theme as a choice of three, saved and read from older settings | Tests | Done |
| CHG-002 | New colour names, and the **Blue** theme | Tests for names and contrast; window viewed in all themes | Done |
| CHG-003 | Theme list in Settings, the **View** menu and the toolbar | Test in the real window | Done |
| CHG-004 | File type icons and yellow folders | Tests; viewed in all themes | Done |
| CHG-005 | Wiki, README and screenshots | Read again; links checked | Done |
| CHG-006 | Two buttons at the end of the path above the comparison | Test in the real window; viewed | Done |

## Acceptance Criteria

- [x] All three themes can be chosen, apply at once and return after a restart.
- [x] Older settings with the dark theme still open dark.
- [x] **Default** and **Dark** look as before, except for the new icons and buttons.
- [x] Normal text has a contrast of at least 4.5 in every theme. Grey text on a selected row stays as it was: 4.28 in **Default** and 4.46 in **Dark**.
- [x] The file icons are easy to tell apart in every theme.
- [x] The path can be copied, and its folder opened, from the line above the comparison.
- [x] The owner has signed off the themes. No separate test result was recorded.

## Rollback

Revert the commit. Older versions of the app still read the settings, and show **Blue** as the light theme.

## Verification Results

- **Build:** no warnings. **Tests:** 264 of 264 passed.
- **Viewed:** the main window in all three themes; Settings, stashes, a worktree and a panel in use in **Blue**; the icons of 28 file types in **Blue** and **Dark**.
- The social preview for GitHub was made again after the merge, with the new icons. The owner still has to upload it in the repository settings.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-31 | Both parts, with the name "Blue", without committing | Approved |
| v2 | 2026-12-31 | `CHG-006`, requested by the owner during the work | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Signed off 2026-12-31
