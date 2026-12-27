# End-to-End Checklist

- **Last Run:** 2026-12-27, for `MG-0005`, with Git 2.53 on Windows 11
- **Data:** temporary repositories and local remotes only

**Automated** means a test in `src/Tests` covers it with real Git. **Window** means it was seen in the running window.

| Check | Result |
|---|---|
| Open, clone, cancel a clone, create | Pass (automated) |
| Stage, unstage, discard, commit, amend | Pass (automated) |
| History, with merge, first, renamed and binary changes | Pass (automated) |
| Create, switch, merge and delete branches, local and remote | Pass (automated) |
| Fetch, pull (fast-forward, merge, rebase), push, publish, previews | Pass (automated) |
| Save, view, apply, pop and drop stashes | Pass (automated) |
| Resolve, continue and abort merges, rebases, cherry-picks and reverts | Pass (automated); rebase banner also seen in the window |
| Refresh keeps the user's place, and notices outside changes | Pass (automated) |
| Theme, layout, editor and last repository return after a restart | Pass (automated) |
| Git missing or too old; another owner; locked; no identity; failing hook | Pass (automated) |
| No commits, no remote, no upstream, detached HEAD | Pass (automated) |
| Push rejected or refused; switch, pull or stash that would lose work | Pass (automated) |
| Long paths (with `core.longpaths`), non-English names, very large comparison | Pass (automated) |
| 60,000 commits | Pass (window): opens in 0.7 s; the UI never paused longer than 0.2 s |
| Repository list: find, add, group, locate, remove; refresh and fetch several, with failures and cancelling | Pass (automated) |
| Settings damaged, unreadable, or saved by several windows at once | Pass (automated) |
| Select and copy any part of the comparison; unpushed commits marked in History; start with a folder; add and remove the Explorer menu item (on a temporary registry key) | Pass (automated) |
| The real Explorer menu | Pass (owner) |
| Selecting part of a line with a real mouse | **Not checked** (`MG-0015`) |
| 50 repositories in the list | Pass (window): refreshes in 4 to 6 s; the UI never paused longer than 0.9 s |
| Private remote with saved credentials; sign-in window; real push; SSH key | **Not checked** (`FU-001`) |
| 150% and 200% scaling; keyboard only; screen reader | **Not checked** (`FU-006`) |
