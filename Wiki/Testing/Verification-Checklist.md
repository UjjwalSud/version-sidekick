# Verification Checklist

Tick only what was run and observed. State anything that could not be checked, and why (`RULE-006`).

- [ ] Changes match the approved `CHG-###` items.
- [ ] `dotnet build` succeeds with no warnings.
- [ ] `dotnet test` passes.
- [ ] For UI changes: the window was run with `--dummy`, and with a temporary repository if live data is affected.
- [ ] If the look of the main window changed: the README screenshots were retaken with `--dummy`.
- [ ] No existing repository was modified and nothing was pushed to a real remote.
- [ ] No secrets or personal data were added.
- [ ] Affected Wiki pages, the plan and the ticket row are up to date.
- [ ] Followups are registered.
