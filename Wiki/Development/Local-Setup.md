# Local Setup

Requires Windows, the .NET 10 SDK and Git for Windows. Run from the repository root:

| Task | Command |
|---|---|
| Build | `dotnet build` |
| Test | `dotnet test` |
| Run on real repositories | `dotnet run --project src/Host/App` |
| Run on sample data | `dotnet run --project src/Host/App -- --dummy` |

Commit and Push in the real-repository mode are real. Tests create their own temporary repositories and ignore your Git configuration.
