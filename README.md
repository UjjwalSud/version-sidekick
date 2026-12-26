# VersionSidekick
A simple, intuitive tool for managing Git repositories and everyday Git operations.

VersionSidekick is a Windows desktop app. It uses the Git you already have, with your settings and saved credentials.

## Requirements

Windows, the .NET 10 SDK, and Git for Windows 2.32 or newer.

## Run

```
dotnet run --project src/Host/App
```

Add `-- --dummy` to try it on sample data, with no real repositories.

## Use

1. **Open, clone or create** a repository. VersionSidekick reopens the last one next time.
2. **Git Changes** (right): stage files with `+`, write a message and commit. Right-click a file to discard it, open it in your editor or show it in Explorer.
3. **Toolbar:** fetch, review incoming and outgoing commits, then pull or push. Pull follows your Git settings.
4. **Repository Explorer** (left): search branches; double-click to switch, right-click to merge or delete.
5. **Conflicts:** right-click a file to use one side, or edit it and mark it resolved with `✓`. Then commit or continue, or abort.

## More

- [Start here](Wiki/00-START.md)
- [Roadmap](Wiki/Roadmap.md)
- [Build and run](Wiki/Development/Local-Setup.md)
- [Tickets](Wiki/Tickets/README.md)
