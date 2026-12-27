# MG-0010 — Choose and Add a Licence

- **Ticket Number:** `MG-0010` (see [Tickets.csv](../../Tickets/Tickets.csv))
- **Branch:** `main`
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Verified:** 2026-12-27
- **Last Checkpoint:** CHG-004

## Objective

Give others clear permission to use the code. The options were compared in [`MG-0008`](MG-0008--github-presentation.plan.md#licence).

## Ownership

On 2026-12-27 the owner confirmed: "I confirm that I own the code and have the necessary licensing rights." This was asked for all the code, including a sample file in older public commits. The Git history is unchanged.

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | `LICENSE`: the standard MIT text, `Copyright (c) 2026 Ujjwal Sud` | Compared with the text GitHub publishes | Done |
| CHG-002 | README: licence badge and section | Links checked | Done |
| CHG-003 | Decision `D-019` | Links checked | Done |
| CHG-004 | Publish | GitHub detects the MIT License; badge and link work on the public page | Done |

## Out of Scope

- Licence notices for third-party packages in a download (`MG-0009`)
- Licence headers in each file

## Notes

- The licence covers the code. It gives no rights to the Git trademark. See [Branding](../../Design/Branding/Branding.md).
- Copies already shared under this licence keep it, even if the licence changes later.

## Verification Results

- `LICENSE` differs from GitHub's MIT text only in the copyright line.
- No code changed, so the tests were not run again.
- Published 2026-12-27. GitHub reports `MIT License`, and the badge and links work on the public page.

## Approval

- **Implementation:** Approved by the owner 2026-12-27
- **Completion:** Signed off by the owner 2026-12-27
