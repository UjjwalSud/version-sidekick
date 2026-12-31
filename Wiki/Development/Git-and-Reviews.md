# Git and Code Reviews

Agents never change Git state without explicit permission (`RULE-012`).

## Branches and commits

- **Branch:** one for each ticket, named `<type>/MG-NNNN-<slug>`, such as `feat/MG-0023-themes-and-file-icons`. The owner merges it into `main` (`D-023`)
- **Commit types:** `feat`, `fix`, `refactor`, `docs`, `chore`, `perf`, `test`, `hotfix`
- Put the ticket ID in commit messages, such as `feat(MG-0002): add the branch picker`.
- Keep each commit to one logical change.

## Review checklist

1. The change matches the approved plan.
2. It follows the [rules](../Rules/INDEX.md), and nothing is more complex than it needs to be.
3. Errors, cancellation and unusual file names are handled.
4. It contains no secrets or personal data.
5. The reported checks were really run.
6. Out-of-scope findings are in [Followups](../Followups/INDEX.md).
