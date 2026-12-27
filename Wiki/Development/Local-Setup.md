# Local Setup

Requires Windows, the .NET 10 SDK and Git for Windows. Run from the repository root:

| Task | Command |
|---|---|
| Build | `dotnet build` |
| Test | `dotnet test` |
| Run on real repositories | `dotnet run --project src/Host/App` |
| Run on sample data | `dotnet run --project src/Host/App -- --dummy` |

On real repositories every action is real, including discard, delete and push. Tests create their own temporary repositories and ignore your Git configuration.

## Where settings are saved

In the `Data` folder next to the program. From source, that is `src/Host/App/bin/Debug/net10.0-windows/Data`, so deleting `bin` deletes them too. If the folder cannot be written to, `%LocalAppData%\VersionSidekick` is used.

- Each copy has its own settings. Share a fresh copy instead of one you have used, because `Data` lists your repository paths.
- With sample data, nothing is saved.
