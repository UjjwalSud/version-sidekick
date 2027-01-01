<img src="src/Host/App/Assets/AppIcon.png" alt="VersionSidekick icon" width="96">

# VersionSidekick

**Your everyday version control companion.**

![Status: early preview](https://img.shields.io/badge/status-early_preview-178290)
![Platform: Windows](https://img.shields.io/badge/platform-Windows-178290)
![.NET 10](https://img.shields.io/badge/.NET-10-178290)
[![License: MIT](https://img.shields.io/badge/license-MIT-178290)](LICENSE)

VersionSidekick is a Git® app for Windows. I wanted the things I do with Git every day in one simple window: see what changed, commit it, switch branches, and check what is coming in before I pull.

If you know the Git windows in Visual Studio, you will find your way around quickly. It uses the Git you already have, with your settings and your saved sign-in.

![The main window: repositories and branches on the left, incoming commits and a side-by-side comparison in the middle, and your changes on the right](Wiki/Design/Screenshots/main-light.png)

*All screenshots show the sample data that comes with the app.*

## What you can do with it

### See what changed, then commit

Compare files side by side or in one column, with the colours you know from your code editor. Stage the files you want, write a message and commit. Forgot something? Amend the last commit. You can also select code with the mouse and copy it. Images are shown as pictures, the old one next to the new one. Deleted files have a line through their name.

### Look before you pull or push

**Incoming / outgoing** shows the commits you are about to get and the ones you are about to send, with every changed file. So you know what a pull will bring before you do it.

### Work on two branches at once

You are in the middle of something and need to fix a bug on another branch? Tick **Separate folder** when you create a branch. It opens in its own folder and its own window, and your current work stays exactly as it is. Git calls this a *worktree*. You don't have to remember any commands for it.

<img src="Wiki/Design/Screenshots/create-branch.png" alt="The Create branch window, with Separate folder ticked and a folder suggested" width="480">

The orange icon shows which branches have their own folder. When you are done, **Remove…** deletes the folder and keeps the branch and its commits.

![A branch open in its own folder, with an orange icon and a strip at the top](Wiki/Design/Screenshots/worktree.png)

### Keep all your repositories in one place

Put them in folders, like solution folders in Visual Studio, and drag them into the order you like. If your frontend and backend are two repositories, put them in one folder and pull both with one click.

**Pull all** is careful: it only pulls where your branch can simply move forward. The others stay as they are, and it tells you which ones need a look.

![The list of repositories in folders, after pulling a whole folder](Wiki/Design/Screenshots/repositories.png)

### And the rest

- **Branches:** search, create, switch, merge and delete, local and remote
- **History:** browse commits and their changes. The ones you have not pushed yet are bold
- **Stashes:** put changes aside, look at them and bring them back
- **Conflicts:** keep your side or theirs, or edit the file, then finish or abort the merge
- **Windows Explorer:** turn on **Open in VersionSidekick** in the settings, then right-click any folder
- **Application logs:** if something goes wrong, open **Tools > Application logs** to see what happened. Filter by day or by severity, and copy the details. The logs stay on your computer and are deleted after about 30 days
- **Themes:** a light one, a dark one, and a blue one for everyone who misses Visual Studio 2017. Pick one with the sun button in the toolbar

![The main window in the blue theme](Wiki/Design/Screenshots/main-blue.png)

![The main window in the dark theme](Wiki/Design/Screenshots/main-dark.png)

## Try it

There is no download yet, so you build it yourself. It takes three commands. You need Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and [Git for Windows](https://git-scm.com/downloads/win) 2.32 or newer.

```
git clone https://github.com/UjjwalSud/version-sidekick.git
cd version-sidekick
dotnet run --project src/Host/App -- --dummy
```

This starts the app with sample data, so you can click on everything without touching your own repositories.

When you are ready to use it for real:

```
dotnet run --project src/Host/App
```

From here on everything is real, also discard, delete and push.

### Handy shortcuts

| Keys | What it does |
|---|---|
| `Ctrl+R` | Switch to another repository |
| `Ctrl+B` | Switch to another branch |
| `Ctrl+N` | Create a branch |
| `Ctrl+Shift+F` | Fetch |
| `Ctrl+Shift+L` | Pull |
| `Ctrl+Shift+P` | Push |
| `F5` | Refresh |

## For developers

It is a WPF app in C# on .NET 10, with MVVM and a few clear layers:

| Folder | What is inside |
|---|---|
| `src/Core` | The models, and the interfaces for everything the app does with Git |
| `src/Infrastructure` | The code that runs `git.exe`, and a second version with the sample data |
| `src/Host` | The windows and their view models |
| `src/Tests` | The tests. They use temporary repositories, never yours |

Run the tests with `dotnet test`.

Want to change something? Start with [Contributing](CONTRIBUTING.md). The [Wiki](Wiki/00-START.md) explains how it is built and why, and the [roadmap](Wiki/Roadmap.md) shows what is in and what is not.

## Good to know

This is an early preview, so please keep this in mind:

- SSH keys and signing in for the first time are not fully tested. A sign-in that Git has already saved works with GitHub.
- I have not checked it yet on a real screen with high display scaling, with only the keyboard, or with a screen reader.
- You can stage whole files, not single lines.

Found a problem or have an idea? [Open an issue](https://github.com/UjjwalSud/version-sidekick/issues). If it is an error, **Copy details** in **Tools > Application logs** gives you the text to add. Read it before you post it, because it can contain the names of your repositories and folders.

## License

Copyright (c) 2026 Ujjwal Sud. Released under the [MIT License](LICENSE): you may use, change and share the code, as long as you keep the license notice.

---

VersionSidekick is an independent project and is not affiliated with or endorsed by the Git Project. Git and the Git logo are either registered trademarks or trademarks of Software Freedom Conservancy, Inc., corporate home of the Git Project, in the United States and/or other countries.
