# Engineering Rules Index

- **Status:** Active
- **Last Verified:** 2026-12-27
- **Enforcement:** Compiler (warnings are errors), automated tests and manual review. There is no CI yet (`FU-005`).

## Working Rules

| ID | Rule |
|---|---|
| `RULE-001` | Change only what the approved plan covers. No drive-by refactoring. |
| `RULE-002` | Keep it simple. Add no layer, framework or package without owner approval. |
| `RULE-003` | State the working mode. Default to read-only when intent is unclear. |
| `RULE-004` | Every plan has a ticket from [Tickets.csv](../Tickets/Tickets.csv). Never invent one. |
| `RULE-005` | Stop for explicit owner approval before implementing, before changing scope and before completing a plan. |
| `RULE-006` | Report only checks that were run, with their real results. Say what was not tested. |
| `RULE-007` | Record out-of-scope findings in [Followups](../Followups/INDEX.md). |

## Architecture Rules

| ID | Rule |
|---|---|
| `RULE-008` | Layers reference only the layers below them, as listed in the [Architecture Overview](../Architecture/Overview.md). Checked by `ArchitectureTests`. |
| `RULE-009` | Views bind only to ViewModels, with no logic or event handlers in code-behind. ViewModels contain no WPF types and use only the Application interfaces. Only `App.xaml.cs` knows which provider is active. |
| `RULE-010` | A contract change updates the interface and both providers together. |
| `RULE-011` | Git runs only through `GitRunner`, asynchronously. Expected failures raise `GitException`. |
| `RULE-017` | Every module has its own folder in each project, one service interface, and one type per file. Shared code goes in `Common`, general helpers in `Shared/Helpers`, and enums in `Domain/Enums`. |

## Git & Safety Rules

| ID | Rule |
|---|---|
| `RULE-012` | Agents never commit, push, merge, reset or create branches in this repository without explicit permission. Read-only Git is allowed. |
| `RULE-013` | Each ticket gets its own branch, with the ticket ID in its name and in every commit message. The owner merges it into `main` (`D-023`). |
| `RULE-014` | Automated Git tests use temporary repositories and an isolated Git configuration. Never modify existing repositories or push to a real remote without permission, dry runs included. |
| `RULE-015` | VersionSidekick never reads, stores or logs passwords or tokens. No secrets, personal data, or real project, client or ticket names in code, sample data or the Wiki. |
| `RULE-016` | Any action that can lose user work asks for confirmation first. |
