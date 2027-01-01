# Decisions Index

- **Last Verified:** 2026-12-27

Use the [Decision Record](../Templates/Decision-Record.md) template when a decision needs more than a row.

| ID | Decision | Status | Reason |
|---|---|---|---|
| `D-001` | .NET 10 and WPF with CommunityToolkit.Mvvm | Approved 2026-12-27 | Long-term support; little boilerplate |
| `D-002` | Run the installed `git.exe` instead of LibGit2Sharp | Approved 2026-12-27 | Reuses the user's configuration, SSH keys and credentials |
| `D-003` | One `IGitService` with dummy and live providers | Interface split by `D-011`; two providers kept | The UI does not change between providers |
| `D-004` | Three projects, with services created by hand in `App.xaml.cs` | Superseded by `D-011` 2026-12-27 | |
| `D-005` | Three phases, each approved before the next | Approved 2026-12-27 | Owner's development approach |
| `D-006` | Pull requests stay out of version 1 | Approved 2026-12-27 | Keeps the scope small; incoming and outgoing previews are included |
| `D-007` | Solution file at the root, all projects under `src/` | Approved 2026-12-27 | Owner's request |
| `D-008` | Wiki, tickets and plans follow the owner's usual standards | Approved 2026-12-27 | Same way of working across projects |
| `D-009` | The owner's [UI reference](../Design/Design.md) is the visual design, rebuilt in native WPF without WebView2 | Approved 2026-12-27 | Compact, developer-friendly desktop layout |
| `D-010` | Pull follows the user's Git settings, and merges if none are set | Approved 2026-12-27 | Same result as the user's command line; a repository's own setting is respected |
| `D-011` | Clean architecture: separate class libraries, a folder per module, one interface per module, dependency injection | Approved 2026-12-27 | Owner's request; same structure across projects |
| `D-012` | Strict MVVM: Views bind only to ViewModels, which live in a library without WPF | Approved 2026-12-27 | Owner's request |
| `D-013` | Projects grouped in `Core`, `Infrastructure`, `Host` and `Tests`, with short names and `MyGit.*` namespaces set in each project file | Approved 2026-12-27; namespaces are now `VersionSidekick.*` (`D-017`) | Owner's request; same structure across projects |
| `D-014` | All work happens on `main`; no ticket branches | Approved 2026-12-27; replaced by `D-023` | Owner's request |
| `D-015` | The multi-repository workspace (`MG-0005`) is Phase 4 and starts only after `MG-0003` is completed and approved | Approved 2026-12-27 | Keeps version 1 unchanged; both change the same files |
| `D-016` | The repository list is saved in the existing `settings.json`, with no Git data or credentials | Approved 2026-12-27 | One store is enough |
| `D-017` | The application is named VersionSidekick and the repository `version-sidekick`. Before, they were MyGit and `my-git` | Approved 2026-12-27 | The Git trademark policy does not allow "Git" inside another product's name (`MG-0007`) |
| `D-018` | Tickets keep the `MG-` prefix and their IDs, and records from before the rename keep the old name | Approved 2026-12-27 | Owner's request; references stay valid |
| `D-019` | The code is released under the MIT License, `Copyright (c) 2026 Ujjwal Sud` | Approved 2026-12-27 | Short and widely understood, and the same as the shipped packages. The owner confirmed that they own the code and may license it (`MG-0010`) |
| `D-020` | The app saves everything in a `Data` folder next to the program. Without permission to write there, it uses `%LocalAppData%\VersionSidekick` | Approved 2026-12-27 | A copy is complete in itself, and later files have a clear place (`MG-0013`) |
| `D-021` | The app writes to the Windows registry only for the Explorer menu, only for the current user, and only when the user turns it on | Approved 2026-12-27 | Windows offers no other way to add the menu item; no administrator rights are needed (`MG-0014`) |
| `D-022` | **Pull all** only moves a branch forward. It never merges, rebases or stashes, whatever the user's Git settings are. The normal **Pull** still follows them (`D-010`) | Approved 2026-12-30 | A merge or conflict in a repository that is not open would be easy to miss (`MG-0021`) |
| `D-023` | Each ticket gets its own branch, which the owner merges into `main`. Replaces `D-014` | Approved 2027-01-01 | Owner's request; `MG-0019` to `MG-0023` were already done this way |
| `D-024` | The app keeps a log of its errors in daily files in the `Data` folder, for 30 days. It uses no logging package and no telemetry. Git's output is not copied into it, apart from Git's own error lines, and secrets are removed before writing | Approved 2027-01-01 | Errors can be looked up later, and nothing leaves the computer (`MG-0025`) |
