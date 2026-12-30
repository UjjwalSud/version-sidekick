# MG-0022 — New README and Screenshots, and Images in the Comparison

- **Ticket Number:** MG-0022
- **Branch:** `docs/MG-0022-readme`, at the owner's request
- **Owner:** Engineering Owner
- **Status:** Completed
- **Last Checkpoint:** 2026-12-30, signed off

## Objective

Show what the app can do today, in simple words that users and developers both understand, and that sound like the owner.

Added by the owner on 2026-12-30: show a changed image as a picture, the old one next to the new one.

## Current State

Both pictures show the old explorer. Folders, **Pull all**, worktrees, copying code and the Windows Explorer menu are missing (`FU-013`).

For an image, the comparison only says "Binary file. Its contents cannot be compared."

## Atomic Change Register

| CHG ID | Change | Verification | Status |
|---|---|---|---|
| CHG-001 | Pictures of the real window on sample data, at double size: main window in both themes, Repositories, Create branch, worktree | Viewed at full size; only fictional names | Done |
| CHG-002 | README rewritten: what it does, how to try it, shortcuts, a part for developers, and what is not checked yet | Every feature and shortcut compared with the code or the Design page; commands run in a fresh copy; links checked | Done |
| CHG-003 | `social-preview.png` made again from the new picture | Viewed | Done |
| CHG-004 | Images as two pictures in Git Changes, History and Incoming / outgoing; an added image has an empty **Before**. The details are in [Design](../../Design/Design.md#images) | Tests on temporary repositories and in the real window; pictures of a changed, an added and a damaged image viewed | Done |

A picture of the conflict screen was planned if it looked good. It showed little, so it is left out.

## Out of Scope

- Comparing two images, for example by marking what is different
- Images in a stash, which shows all its files as one text
- A download, which is `MG-0009`
- Uploading the social preview. Only the owner can do that, in the repository settings on GitHub

## Acceptance Criteria

- [x] The README mentions no feature that is not in the app, and says what is not checked.
- [x] The pictures show the present look and only sample data.
- [x] An image is shown as it was and as it is now. For an added image, **Before** is empty.
- [x] Other files are shown as before.
- [x] The owner agrees that the text sounds right.
- [x] The owner has signed off the images. No separate test result was recorded.

## Results

- **Build:** no warnings. **Tests:** 240 of 240 passed, 5 of them new.
- **Not checked:** images that Git LFS keeps outside the repository.

## Approval

- **Implementation:** Approved 2026-12-30. `CHG-004` requested by the owner on 2026-12-30, on the same branch
- **Completion:** Signed off 2026-12-30
