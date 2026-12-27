<img src="src/Host/App/Assets/AppIcon.png" alt="VersionSidekick icon" width="96">

# VersionSidekick

**Your everyday version control companion.**

![Status: early preview](https://img.shields.io/badge/status-early_preview-178290)
![Platform: Windows](https://img.shields.io/badge/platform-Windows-178290)
![.NET 10](https://img.shields.io/badge/.NET-10-178290)
[![License: MIT](https://img.shields.io/badge/license-MIT-178290)](LICENSE)

VersionSidekick is a Windows desktop app for everyday work with Git®. See what changed, commit, switch branches, and review incoming and outgoing commits before you pull or push. It uses the Git you already have, with your settings and saved credentials.

![The main window in the light theme, showing incoming commits and a side-by-side comparison](Wiki/Design/Screenshots/main-light.png)

![The same window in the dark theme](Wiki/Design/Screenshots/main-dark.png)

*Both screenshots show the built-in sample data.*

## Features

- **Changes:** stage files, commit, amend and discard, with a side-by-side or unified comparison and syntax colours.
- **History:** browse commits, their files and their changes.
- **Branches:** search local and remote branches; create, switch, merge and delete them.
- **Sync:** fetch, pull, push and publish. See the incoming and outgoing commits first.
- **Stashes:** save, view, apply, pop and drop.
- **Conflicts:** keep one side or edit the file, then finish or abort a paused merge or rebase.
- **Repositories:** open, clone or create one. The last one reopens next time.
- **Many repositories:** find those in a folder, group them, see which need attention, refresh or fetch several, and switch quickly.
- **Light and dark themes.**

## Get started

There is no download yet, so build it from source. You need Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and [Git for Windows](https://git-scm.com/downloads/win) 2.32 or newer.

```
git clone https://github.com/UjjwalSud/version-sidekick.git
cd version-sidekick
dotnet build
```

Try it on sample data, without touching any real repository:

```
dotnet run --project src/Host/App -- --dummy
```

Run it on your own repositories:

```
dotnet run --project src/Host/App
```

In this mode every action is real, including discard, delete and push.

## Planned

- **First downloadable preview.** See the [roadmap](Wiki/Roadmap.md).

## Known limits

- Signing in to private remotes and using SSH keys are not fully tested.
- High display scaling, keyboard-only use and screen readers have not been checked.

## More

- [Roadmap](Wiki/Roadmap.md)
- [Engineering Wiki](Wiki/00-START.md)
- [Contributing](CONTRIBUTING.md)

## License

Copyright (c) 2026 Ujjwal Sud. Released under the [MIT License](LICENSE): you may use, change and share the code, as long as you keep the license notice.

---

VersionSidekick is an independent project and is not affiliated with or endorsed by the Git Project. Git and the Git logo are either registered trademarks or trademarks of Software Freedom Conservancy, Inc., corporate home of the Git Project, in the United States and/or other countries.
