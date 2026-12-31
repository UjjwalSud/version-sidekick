# CLAUDE.md — VersionSidekick

@Wiki/00-START.md

> **Single mandatory entry point:** follow [`Wiki/00-START.md`](Wiki/00-START.md) for all tasks. Do not keep a second set of rules here.

## Mandatory Session Protocol

1. **Start:** read [`Wiki/00-START.md`](Wiki/00-START.md) and state the working mode (`Discussion`, `Analysis`, `Planning`, `Implementation`, `Review` or `Completion`). Default to read-only when intent is unclear.
2. **Context:** read the [Architecture](Wiki/Architecture/Overview.md), [Rules](Wiki/Rules/INDEX.md), [Decisions](Wiki/Decisions/INDEX.md) and [Followups](Wiki/Followups/INDEX.md) that apply, then check them against the code.
3. **Ticket and plan:** every change needs an `MG-NNNN` ticket from [`Tickets.csv`](Wiki/Tickets/Tickets.csv) and a plan in `Wiki/Plans/Active/`. Each ticket gets its own branch, `<type>/MG-NNNN-<slug>`, which the owner merges into `main`. Never invent a ticket; propose one and wait for confirmation. **Stop for owner approval before implementing.**
4. **Resume:** continue approved plans from the next unfinished `CHG-###`. Ask again only if the scope changes.
5. **Verify and complete:** report real results, register followups, update the Wiki, and get completion approval before moving a plan to `Completed/`.
6. **Guardrails:** keep the layers, module folders and MVVM rules in the [Architecture Overview](Wiki/Architecture/Overview.md). Keep it simple, with no new layers or packages without approval. Never commit, push, merge, reset or create branches without explicit permission. Never modify existing repositories or push to real remotes when testing.
