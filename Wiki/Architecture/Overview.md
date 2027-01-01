# Architecture Overview

- **Status:** Active
- **Last Verified:** 2027-01-01
- **Reference:** a clean architecture with one service per module, with MVVM for the desktop UI

## Projects

| Project | Contains | May reference |
|---|---|---|
| `src/Core/Shared` | General helpers | Nothing |
| `src/Core/Domain` | Models and enums | Shared |
| `src/Core/Application` | Service interfaces and exceptions | Domain, Shared |
| `src/Infrastructure/Infrastructure` | Live services, which run the installed Git | Application, Domain, Shared |
| `src/Infrastructure/Infrastructure.Dummy` | Dummy services and sample repositories | Application, Domain, Shared |
| `src/Host/Presentation` | ViewModels; no WPF | Application, Domain, Shared |
| `src/Host/App` | Views, styles, Windows services and startup | Presentation; both Infrastructure projects at startup only |
| `src/Tests` | Automated tests, in folders matching the layers | All |

```
                 App
        ┌─────────┼──────────────┐
        ▼         ▼              ▼
 Presentation  Infrastructure  Infrastructure.Dummy
        └─────────┼──────────────┘
                  ▼
      Application → Domain → Shared
```

`ArchitectureTests` fails if a layer references something it should not.

Folders and project files have short names. Each project file sets its `RootNamespace` and `AssemblyName` to `VersionSidekick.<Project>`, such as `VersionSidekick.App`.

## Modules

Each module has its own folder, with the same name, in every project where it has code.

| Module | Interface | Responsibility |
|---|---|---|
| `Repositories` | `IRepositoryService`, `IRecentRepositories` | Open, clone, init, find, status, identity, recent list. `WorkspaceList` in Presentation keeps the user's repository list and its folders through `ISettingsStore` |
| `Changes` | `IChangeService` | Diff, stage, unstage, discard, commit |
| `History` | `IHistoryService` | Commits, their files and diffs |
| `Branches` | `IBranchService` | List, create, switch, delete, merge |
| `Worktrees` | `IWorktreeService` | Open a new or existing branch in a folder of its own, check that folder, and remove it |
| `Sync` | `ISyncService` | Fetch, pull, pull forward for several repositories, push, publish, incoming and outgoing previews |
| `Stashes` | `IStashService` | Save, list, apply, drop |
| `Conflicts` | `IConflictService` | Resolve, continue and abort |
| `Settings` | `ISettingsStore` | Theme, layout, tree or list view, editor, recent repositories, the repository list and its folders, saved in `settings.json`. It is in the `Data` folder next to the program, or if that folder cannot be written to, in `%LocalAppData%\VersionSidekick`. `DataFolder` decides, also for files added later. Each save applies only its own change to the latest file, under a lock shared by all windows, and keeps the previous version as `settings.json.bak`. A damaged file is kept as `settings.json.bad` and the backup is loaded. The dummy provider keeps settings in memory |
| `Logs` | `IAppLog` | The application log: one file per day in `Data/Logs`, kept for 30 days (`D-024`). Entries wait in a queue, and a background task writes them. A failure of the log is ignored. `LogCleaner` removes secrets first. Reading a day keeps only the newest entries that were asked for. The dummy provider keeps entries in memory. The Application logs document reads one day after another, only as many as it needs, and releases the entries when it is left |

- Code used by several modules in one project goes in its `Common` folder.
- Enums are in `Domain/Enums/<Module>`.
- General helpers are in `Shared/Helpers`.
- Views are in `App/Views/<Module>`, and shared styles and templates in `App/Styles`.
- The main window's View and ViewModel are in `Shell`.
- UI-only parts have folders of their own in `Presentation` and `App/Views`: `Diffs`, `Explorer`, `Output`, `Settings`, `Dialogs`.
- `App` also has `Controls`, `Behaviors`, `Converters` and `Services`, for what XAML cannot do alone.

## MVVM

```
View (XAML)  →  ViewModel  →  service interface  →  live or dummy service
```

- **Views bind only to ViewModels.** They never see domain models or services. List items have their own ViewModels, such as `FileChangeViewModel`.
- **No logic in code-behind.** Views use commands, not event handlers.
- **ViewModels have no WPF types.** Windows features are behind interfaces, such as `IDialogService`, and implemented in `App/Services`. `IExplorerMenu` is the only one that writes to the registry (`D-021`).
- **`ScreenViewModel`** is the base for every screen, and **`RepositorySession`** holds the open repository and runs one operation at a time.
- **`MainViewModel`** opens documents (`DocumentViewModel`) as tabs and reloads every panel after an operation.

## Dummy and live providers

Both implement the same interfaces. `App.xaml.cs` registers one of them: `AddDummyInfrastructure()` with `--dummy`, otherwise `AddInfrastructure()`. No View or ViewModel knows which is active.

A folder on the command line is opened instead of the last repository. `StartOptions` reads the arguments. The app opens another window by starting itself with a folder (`IShellService.OpenWindow`). Sample data exists in one window only, so with `--dummy` the folder opens in the same window.

The app works in its own folder, never in a repository, because Windows does not let a folder be removed while a program works in it.

## Conventions

- `app.manifest` tells Windows that the app draws itself at the scale of each screen (`PerMonitorV2`). A control that keeps measured text must drop it in `OnDpiChanged`, as `CodeLine` does.
- Each library registers its own services in its `Startup.cs`.
- Git calls are asynchronous, take a `CancellationToken` and never block the UI. Network operations report progress.
- `GitRunner` runs Git on a background thread. Services also look for folders and files on a background thread, because that can take 20 seconds on a drive that is not connected.
- Expected failures raise a `GitException` with a `GitErrorKind` and Git's original message. Both providers use the same kinds.
- Failures go to the application log through `RepositorySession`: `RunAsync` records those of an operation, `ShowError` records and shows others, and `Record` only records. Git Output is separate, and shows Git's complete text.
- `RepositorySession` handles any exception of an operation, and is always ready again afterwards. `ErrorHandler` in `App/Services` handles what nothing else has handled: it records the error, tells the user and keeps the app open.
- Never give the log file contents, comparisons, commit messages, Git settings or environment variables.
- VersionSidekick requires Git for Windows, and never reads or stores passwords or tokens.

## Adding a feature

1. Add models or enums to `Domain`, in the module's folder.
2. Add the method to the module's interface in `Application`.
3. Implement it in both Infrastructure projects.
4. Add the ViewModel in `Presentation`, then the View in `App`.
5. Register new services and ViewModels in their `Startup.cs`, and add tests.

## Technical decisions

| Decision | Choice | Reason |
|---|---|---|
| Runtime | .NET 10 | Long-term support |
| Git access | Installed `git.exe` | Reuses the user's configuration, hooks, SSH keys and Git Credential Manager |
| MVVM | CommunityToolkit.Mvvm | Removes boilerplate without imposing a framework |
| Object creation | Microsoft.Extensions.DependencyInjection | Same approach as the API; suits one service per module |
| Tests | xUnit, with temporary repositories for Git tests | Exercises real Git without touching user repositories |

No repositories pattern, CQRS or MediatR, the same as in the API.

## Repository layout

| Path | Contents |
|---|---|
| `slnx` | Solution file |
| `global.json`, `nuget.config` | .NET SDK version and package source; must stay at the root |
| `src/` | All projects, including tests |
| `Wiki/` | Documentation, tickets and plans |

Related: [Git Operations](Git-Operations.md), [Decisions](../Decisions/INDEX.md), [Rules](../Rules/INDEX.md).
