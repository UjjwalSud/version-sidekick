# AI & Engineering Start Guide (`Wiki/00-START.md`)

- **Scope:** All work in `version-sidekick`, for people and AI tools
- **Status:** Active
- **Owner:** Engineering Owner
- **Last Verified:** 2026-12-27

> **Read this first.** Do not guess the architecture or conventions. Follow the links below, and keep every solution simple.

## 1. Working Modes

State the mode at the start of every task. Default to `Discussion` or read-only `Analysis` when intent is unclear. Never move from `Planning` to `Implementation` without approval.

| Mode | Allowed | Not allowed |
|---|---|---|
| **1. Discussion** | Discuss goals and options; read-only Git (`status`, `diff`, `log`) | Any change |
| **2. Analysis** | Read code, Wiki and followups | Any change |
| **3. Planning** | Create or update the plan and its ticket row | Changing code or configuration |
| **4. Implementation** | Carry out the approved `CHG-###` items | Expanding scope, unapproved packages, Git changes |
| **5. Review** | Check the change against the rules and acceptance criteria | Unapproved fixes, claiming checks that were not run |
| **6. Completion** | Record results, register followups, update the Wiki, ask for sign-off | Moving the plan to `Completed/` without approval |

## 2. Tickets & Branches

- Tickets live in [Tickets.csv](Tickets/Tickets.csv) with `MG-NNNN` IDs. See the [Ticket Tracker README](Tickets/README.md).
- Every plan needs a ticket, documentation work included. Never invent one: propose the next free ID and add the row after the owner confirms.
- Each ticket gets its own branch, `<type>/MG-NNNN-<slug>`, made from an up-to-date `main` when the approved work starts. The owner merges it into `main` (`D-023`). Put the ticket ID in commit messages.
- Keep the ticket's `Status` and `Plan` up to date.

## 3. Where to Look

| Topic | Document |
|---|---|
| Phases and version 1 scope | [Roadmap](Roadmap.md) |
| Design | [Design](Design/Design.md) |
| Architecture | [Overview](Architecture/Overview.md), [Git Operations](Architecture/Git-Operations.md) |
| Mandatory rules | [Rules Index](Rules/INDEX.md) |
| Why things are the way they are | [Decisions Index](Decisions/INDEX.md) |
| Known gaps and deferred work | [Followups Index](Followups/INDEX.md) |
| Plans | [Plans Index](Plans/INDEX.md) |
| Building, running, publishing and testing | [Local Setup](Development/Local-Setup.md), [Publishing](Development/Publishing.md), [Verification Checklist](Testing/Verification-Checklist.md), [End-to-End Checklist](Testing/End-to-End-Checklist.md) |
| Reliability, memory and speed, as last measured | [Audit, January 2027](Testing/Audit-2027-01.md) |
| Branches, commits and reviews | [Git and Reviews](Development/Git-and-Reviews.md) |

## 4. Lifecycle for All Change Work

1. Read this guide and state the working mode.
2. Get the ticket, or propose one and wait for confirmation.
3. Read the relevant architecture, rules, decisions and followups, then the current code.
4. Write the plan from the [Implementation Plan](Templates/Implementation-Plan.md) or [Small Bug-Fix](Templates/Small-Bugfix-Plan.md) template, and save it in `Wiki/Plans/Active/`.
5. Ask for approval and **stop** until it is given.
6. Implement only the approved `CHG-###` items, updating their status as you go.
7. Run the [Verification Checklist](Testing/Verification-Checklist.md) and record the real results.
8. Register out-of-scope findings as followups, and update the affected Wiki pages.
9. Ask for completion approval.
10. After approval, move the plan to `Completed/` and set the ticket to `Done` with its `Closed` date.

`Discussion` and `Analysis` that change no files need no ticket or plan.

## 5. Resuming Approved Work

Find the plan in `Wiki/Plans/Active/`, check the repository state, and continue from the next unfinished `CHG-###`. Do not ask again for scope already approved. Always ask again when the scope changes.
