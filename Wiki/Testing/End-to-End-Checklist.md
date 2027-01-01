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
| Create a branch from any base, with and without checkout | Pass (automated) |
| Separate folder: new, local and remote branch; folder not empty, inside a repository or not usable; failed create; bare original | Pass (automated) |
| Remove a separate folder: with changes, new files, no branch, an open file, a running program, and very long paths | Pass (automated) |
| Choosing a branch that is open in another folder opens that folder, from the original and from the worktree | Pass (automated) |
| Two windows on two branches of one repository: created, shown side by side and removed in the real program | Pass (window) |
| Create branch window, worktree strip and icon, in both themes | Pass (window) |
| Fetch, pull (fast-forward, merge, rebase), push, publish, previews | Pass (automated) |
| Save, view, apply, pop and drop stashes | Pass (automated) |
| Resolve, continue and abort merges, rebases, cherry-picks and reverts | Pass (automated); rebase banner also seen in the window |
| Refresh keeps the user's place, and notices outside changes | Pass (automated) |
| Theme, layout, editor and last repository return after a restart | Pass (automated) |
| Git missing or too old; another owner; locked; no identity; failing hook | Pass (automated) |
| No commits, no remote, no upstream, detached HEAD | Pass (automated) |
| Push rejected or refused; switch, pull or stash that would lose work | Pass (automated) |
| Long paths (with `core.longpaths`), non-English names, very large comparison | Pass (automated) |
| A changed file of 109 MB | Pass (window): at most 10 MB more memory while it is read. Before `MG-0025`, about 440 MB |
| A hook that leaves a program running; images of more than 50 MB | Pass (automated) |
| Closing during an operation asks first | Pass (automated and window). Shutting down Windows meanwhile: **not checked** |
| 60,000 commits | Pass (window): opens in 0.7 s; the UI never paused longer than 0.2 s |
| Repository list: find, add, locate, remove; refresh, fetch and pull several, with failures and cancelling | Pass (automated) |
| Folders: create, rename, remove, reorder, empty ones, restart, and settings from before folders; dragging into, out of and between them | Pass (automated) |
| Pull all: behind, up to date, commits on both sides, changes or a new file in the way, `pull.rebase` and `merge.autostash` set, not published, no branch, no remote | Pass (automated) |
| Settings damaged, unreadable, or saved by several windows at once | Pass (automated) |
| Select and copy any part of the comparison; unpushed commits marked in History; start with a folder; add and remove the Explorer menu item (on a temporary registry key) | Pass (automated) |
| Themes: same colour names, contrast of text and icons, switching, restart, and settings from older and newer versions | Pass (automated) |
| All three themes, and the icons for 28 file types | Pass (window) |
| Deleted files struck out in Git Changes and in the changed files of a commit | Pass (automated and window) |
| **Open in Windows Explorer** and **Copy path** above the comparison | Pass (automated); Windows Explorer itself was not opened |
| Images: staged, not staged, added, deleted, renamed, in a commit, in a conflict, damaged or locked | Pass (automated) |
| Images from Git LFS | **Not checked** in the app |
| Pull on an unpublished branch; colours, groups and copying in Git Output; sideways wheel | Pass (automated) |
| Order of the repositories in the explorer: dragging, menu, restart, and two windows | Pass (automated) |
| Highlighted rows, bold names, folders, the drop line and the frame around a folder, in both themes | Pass (window) |
| Dragging a repository with a real mouse | Pass (owner) |
| Opening the minimized window | Pass (window): 10 of 10. Before `MG-0018`, 5 of 10 |
| `Shift`+wheel, a real sideways wheel, and one click on the taskbar | Pass (owner) |
| The real Explorer menu | Pass (owner) |
| Selecting part of a line with a real mouse | Pass (owner) |
| Application log: all fields, a new day, 30 days, several threads and windows, no permission to write, repeated errors, made-up secrets | Pass (automated); start, end and a missing repository also seen in the published program |
| Application logs screen: periods, severities, older entries, details, copying, clearing, damaged lines, a file in use | Pass (automated); looked at in all three themes |
| Application logs screen with 10,000 entries in one day (31 MB) | Pass (window): opens in 0.4 s or less, longest UI pause 37 ms |
| Application logs screen with 31 days of 2,000 entries each (193 MB) | Pass (window): **All days** in 0.2 s; 2.8 s, in the background, for a severity that is so rare that every file is read. Longest UI pause 48 ms |
| **Open folder** in the Application logs screen | Pass (automated, for the messages); Windows Explorer itself was not opened |
| An unexpected error in an operation, in the background and in the window: recorded, explained, and the app stays usable | Pass (automated and window) |
| Commits and stashes with time zones that do not exist | Pass (automated); the published program opens such a repository at every start |
| Repositories on a computer that does not answer | Pass (window): longest UI pause at start about 0.1 s, and 0.5 s once on a busy computer. Before `MG-0025`, up to 42 s |
| 50 repositories in the list | Pass (window): refreshes in 4 to 6 s; the UI never paused longer than 0.9 s |
| Start with 50 small repositories, all in folders | Pass (measured without the window): the open one is ready in 0.35 to 0.5 s, about as fast as without folders, and all counts in 3 s |
| Dragging into and out of folders with a real mouse | Signed off by the owner with `MG-0021`; no separate result recorded |
| Push to GitHub and fetch from a private repository, with a saved sign-in | Pass (owner) |
| Pull from a private repository; sign-in window; SSH key | **Not checked** (`FU-001`) |
| Changing the scale of the window to 150%, 125%, 200% and back to 100% | Pass (window, with the message that Windows sends); pictures at 150% and 100% looked at |
| A real screen at another scale; keyboard only; screen reader | **Not checked** (`FU-006`) |
