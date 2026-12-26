# MG-0004 — Adopt the Wiki Standards

- **Ticket Number:** `MG-0004` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `docs/MG-0004-adopt-wiki-standards` *(mandatory; not created; work is uncommitted on `main`)*
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-27 (link check, CSV check)
- **Last Checkpoint:** 2026-12-27, CHG-004 done; owner sign-off received

## Objective

Rename `docs` to `Wiki` and follow the standards used in `hiring-solution-app`: AI entry files, tickets in CSV, plans with approval gates, rules, decisions, followups and templates.

## Proposed Solution

Keep the same structure and process, sized for one desktop application: one plan folder instead of one per application, short rules, and followups in a single table. Audits, Legacy, Governance, Operations, Release and Security folders are added only when there is something to put in them.

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Move `docs` to `Wiki`; split the roadmap and architecture | Link check | Done |
| CHG-002 | `AGENTS.md`, `CLAUDE.md`, `Wiki/00-START.md` | Link check | Done |
| CHG-003 | `Tickets.csv` and its README; phase plans renamed to ticket IDs | CSV check | Done |
| CHG-004 | Rules, decisions, followups, development guides, checklist and templates | Link check | Done |

## Acceptance Criteria

- [x] No `docs` folder or reference to it remains.
- [x] Every link in the Wiki and root files resolves.
- [x] Every plan has a ticket and a branch name.

## Approval History

| Revision | Date | Approved Scope | Decision |
|---|---|---|---|
| v1 | 2026-12-27 | Requested directly by the owner | Approved |

## Completion Status

- **Owner Completion Sign-Off:** Approved (2026-12-27)
