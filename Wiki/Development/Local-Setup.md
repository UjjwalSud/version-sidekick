# Local Setup

Requires Windows, the .NET 10 SDK and Git for Windows. Run from the repository root:

| Task | Command |
|---|---|
| Build | `dotnet build` |
| Test | `dotnet test` |
| Run on real repositories | `dotnet run --project src/Host/App` |
| Run on sample data | `dotnet run --project src/Host/App -- --dummy` |

On real repositories every action is real, including discard, delete and push. Tests create their own temporary repositories and ignore your Git configuration.
