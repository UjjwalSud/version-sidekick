# Contributing to VersionSidekick

Thank you for your interest. VersionSidekick is a small project, and simple changes are the easiest to accept.

## Report a problem

[Open an issue](https://github.com/UjjwalSud/version-sidekick/issues) with what you did, what you expected and what happened. Add your Windows and Git versions, and the text from the Git Output panel if it helps.

Remove passwords, tokens, private addresses and file names you do not want to share.

## Suggest a change

Open an issue before writing code, so that we can agree on the idea first. The [roadmap](Wiki/Roadmap.md) shows what is planned and what is out of scope.

## Build and test

You need Windows, the .NET 10 SDK and Git for Windows.

```
dotnet build
dotnet test
dotnet run --project src/Host/App -- --dummy
```

The tests use temporary repositories and ignore your Git settings. `--dummy` runs the app on sample data.

## Send a pull request

1. Keep it to one change, and link the issue.
2. Add or update tests. The build must have no warnings, because warnings are errors.
3. Follow the [architecture](Wiki/Architecture/Overview.md) and the [rules](Wiki/Rules/INDEX.md): Views hold no logic, and Git runs only through `GitRunner`.
4. Discuss new packages first.
5. Use only fictional names in sample data and screenshots.

The `MG-` tickets and plans in the Wiki are for the maintainer. You do not need to create one.
