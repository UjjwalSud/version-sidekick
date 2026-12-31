# Ticket Tracker (`Wiki/Tickets/Tickets.csv`)

- **Status:** Active
- **Last Verified:** 2026-12-27

[Tickets.csv](Tickets.csv) is the only ticket tracker for this project. Open it in Excel or a text editor.

## Columns

| Column | Content |
|---|---|
| `Id` | `MG-NNNN`, a running number. Never reused or renumbered |
| `Title` | Short title, up to 80 characters |
| `Description` | What and why, in 1–3 sentences |
| `Type` | `feat`, `fix`, `refactor`, `docs`, `chore`, `perf`, `test` or `hotfix` |
| `Applications` | Project names without the `VersionSidekick.` prefix (`Shared`, `Domain`, `Application`, `Infrastructure`, `Infrastructure.Dummy`, `Presentation`, `App`, `Tests`), `All` or `Wiki`; separate several with `; `. `MG-0001` uses the original project names |
| `Priority` | `P1`–`P4`, or empty until the owner sets it |
| `Status` | `Open` → `Planned` → `Approved` → `In-Progress` → `In-Review` → `Done`; or `Rejected` / `Parked` |
| `Branch` | The branch of the ticket, `<type>/MG-NNNN-<slug>` (`D-023`). Older rows keep what they were planned with, often `main` |
| `Plan` | Path of the plan from the repository root. Update it when the plan moves |
| `Created` / `Closed` | `YYYY-MM-DD` |
| `Followups` | Related `FU-*` IDs, separated by `; ` |
| `Notes` | Anything else |

## Rules

1. Every plan needs a ticket. Discussion and read-only analysis do not.
2. An agent proposes the next free ID with a title, description and type. The row is added only after the owner confirms.
3. Update `Status` when the plan is saved, approved, started, reviewed and signed off.
4. Format: UTF-8 with BOM, comma-separated, one ticket per line, sorted by `Id`. From Excel, save as **CSV UTF-8 (Comma delimited)**.
5. No secrets, credentials or personal data.
