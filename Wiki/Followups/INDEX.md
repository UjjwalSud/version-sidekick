# Followups Index

- **Last Verified:** 2026-12-27

Known gaps and deferred work. A followup is not approval to start. Use the [Followup Record](../Templates/Followup-Record.md) template when one needs more than a row.

| ID | Title | Detail | Status | Ticket |
|---|---|---|---|---|
| `FU-001` | Untested authentication scenarios | Pull from a private repository, the sign-in window, and SSH keys. A push to GitHub, and a fetch from a private repository, work with a saved sign-in, checked by the owner 2026-12-28. See [Git Operations](../Architecture/Git-Operations.md#authentication). Needs a private test remote and an SSH key. | In progress | Not assigned |
| `FU-002` | Pull on diverged branches | Always merge, or follow the user's Git configuration (`D-010`). | Done: follows the user's Git settings (`D-010`) | `MG-0003` |
| `FU-003` | Live methods without tests | In the live provider, `GetVersionAsync` and the amend option of `CommitAsync` are implemented but untested. | Done: both tested | `MG-0003` |
| `FU-004` | Freshness of incoming changes | The preview is only as recent as the last fetch. The UI should fetch first or show the time. | Done: the status bar shows the last fetch in this session | `MG-0002` |
| `FU-005` | No CI | Build and tests run only on the development machine. | Not Started | Not assigned |
| `FU-006` | Checks needing a person | Two real screens with different scales (the window itself was checked at 125%, 150% and 200% in `MG-0025`), every workflow with the keyboard alone, and a screen reader. | Not Started | Not assigned |
| `FU-007` | Remember window layout and theme | Panel sizes and the theme return to their defaults on restart. | Done: saved in `settings.json` | `MG-0003` |
| `FU-008` | Copy text from the comparison | Lines in the code comparison could not be selected. | Done: whole lines can be selected and copied | `MG-0014` |
| `FU-009` | Installer and download | The app can be published as one folder. There is no download on GitHub and no installer yet. If an installer is added, use `AppIcon.ico` for it and its shortcuts. | In progress: publish profile and version 0.1.0 built; the download waits | `MG-0009` |
| `FU-010` | Fetch without a remote | The toolbar's Fetch says "Fetch completed" for a repository without a remote, because Git reports success. The Repositories document already says "No remote". Found during `MG-0005`. | Done: it says that there is no remote | `MG-0014` |
| `FU-011` | A settings save sometimes fails | Windows now and then refuses to replace `settings.json` for a moment ("Unable to remove the file to be replaced"), probably because another program, such as a virus scanner, is reading it. The change is kept and saved with the next one or when the app closes. It is lost only if that save fails too, or if the app crashes first. It also makes the test `Several_processes_saving_at_once_lose_nothing` fail now and then. The app now tries again (`MG-0017`). The test also failed when a save waits more than 2 seconds for other windows, which was seen once in 2,160 saves on a busy computer; it now saves again, as the app does. Found during `MG-0014`, cause found during `MG-0015`. | Done: the app tries again | `MG-0017` |
| `FU-012` | Crash in the Windows spell checker | The window test crashed once (0xC0000005) while the spell checker of the commit message box started, on a very busy computer. The crash is inside Windows and WPF, not in the app's code. Not known whether it can happen in the app itself. Found during `MG-0017`; seen once more in a test run of `MG-0019`. | Not Started | Not assigned |
| `FU-013` | Screenshots show the old look | The two pictures in the README were taken before the explorer and the highlighted rows changed (`MG-0020`). Best taken again after `MG-0021`, which changes the explorer once more. The feature list in the README does not mention folders, **Pull all** and separate folders for branches yet. | Done: new pictures and README | `MG-0022` |
| `FU-014` | A worktree folder deleted by hand blocks its branch | If a separate folder is deleted in Windows Explorer instead of with **Remove…**, Git still counts it. Its branch cannot be switched to, deleted or opened in another folder until `git worktree prune` is run in the original. Nothing is lost. The app could notice this and offer to clean up. Found during `MG-0019`. | Not Started | Not assigned |
