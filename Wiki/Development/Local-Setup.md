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

- Each copy has its own settings. Share a fresh copy instead of one you have used, because `Data` lists your repository paths and contains the application log.
- With sample data, nothing is saved.

## Application log

In the `Logs` folder inside that `Data` folder, with one file per day, such as `2027-01-01.jsonl`. Each line is one entry in JSON: `time`, `level`, `operation`, `exceptionType`, `message`, `stackTrace` and `version`. The open repository is in brackets after the operation.

- **What is in it:** unexpected errors, failed Git operations, problems with settings or other programs, and the start and end of the app.
- **What is not:** operations that were cancelled, file contents, commit messages, and the output of hooks and servers. Passwords and tokens are removed, and your user folder is shown as `%USERPROFILE%`. Look through a file before you share it, because no cleaning can recognise every secret, and names of repositories, folders and branches stay.
- **How long:** today and the 30 days before. Older files are deleted automatically.
- **The same error** within one minute is written once.
- **To see it:** **Tools > Application logs**. Without the app: `Get-Content Data\Logs\2027-01-01.jsonl -Tail 5 -Encoding utf8`
