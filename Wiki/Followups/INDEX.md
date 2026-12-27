# Followups Index

- **Last Verified:** 2026-12-27

Known gaps and deferred work. A followup is not approval to start. Use the [Followup Record](../Templates/Followup-Record.md) template when one needs more than a row.

| ID | Title | Detail | Status | Ticket |
|---|---|---|---|---|
| `FU-001` | Untested authentication scenarios | Credential Manager with a private remote, its sign-in window, real pushes and SSH keys. See [Git Operations](../Architecture/Git-Operations.md#authentication). Needs a private test remote and an SSH key. | Not Started | Not assigned |
| `FU-002` | Pull on diverged branches | Always merge, or follow the user's Git configuration (`D-010`). | Done: follows the user's Git settings (`D-010`) | `MG-0003` |
| `FU-003` | Live methods without tests | In the live provider, `GetVersionAsync` and the amend option of `CommitAsync` are implemented but untested. | Done: both tested | `MG-0003` |
| `FU-004` | Freshness of incoming changes | The preview is only as recent as the last fetch. The UI should fetch first or show the time. | Done: the status bar shows the last fetch in this session | `MG-0002` |
| `FU-005` | No CI | Build and tests run only on the development machine. | Not Started | Not assigned |
| `FU-006` | Checks needing a person | Real 150% and 200% display scaling, every workflow with the keyboard alone, a screen reader, the real Windows Explorer menu, and dragging over code lines with the mouse. | Not Started | Not assigned |
| `FU-007` | Remember window layout and theme | Panel sizes and the theme return to their defaults on restart. | Done: saved in `settings.json` | `MG-0003` |
| `FU-008` | Copy text from the comparison | Lines in the code comparison could not be selected. | Done: whole lines can be selected and copied | `MG-0014` |
| `FU-009` | Installer and download | The app can be published as one folder. There is no download on GitHub and no installer yet. If an installer is added, use `AppIcon.ico` for it and its shortcuts. | In progress: publish profile and version 0.1.0 built; the download waits | `MG-0009` |
| `FU-010` | Fetch without a remote | The toolbar's Fetch says "Fetch completed" for a repository without a remote, because Git reports success. The Repositories document already says "No remote". Found during `MG-0005`. | Done: it says that there is no remote | `MG-0014` |
| `FU-011` | Settings test fails now and then | `Several_processes_saving_at_once_lose_nothing` failed once on a busy computer and passed in the next full run. Likely cause, not proven: a save waits at most 2 seconds for other windows, and saves took up to 1.5 seconds when measured. A save that fails is kept and saved with the next change, but the test expects every save to succeed at once. Found during `MG-0014`. | Not Started | Not assigned |
