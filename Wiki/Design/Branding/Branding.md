# Branding

- **Status:** Icon approved by the owner 2026-12-27 (Concept D, Fork). Not used in the app yet; that waits for Phase 3 to be completed and approved.
- **Last Verified:** 2026-12-27
- **Ticket:** `MG-0006`, see the [plan](../../Plans/Active/MG-0006--application-branding.plan.md)

## The icon

One commit that splits into two branches: commit nodes joined by lines, on a rounded teal square.

It contains no name or letter, and the file names do not either. A new application name needs no new icon.

## Files

All in [`src/Host/App/Assets`](../../../src/Host/App/Assets). These are the only copies; link to them instead of copying them.

| File | Use |
|---|---|
| `AppIcon.svg` | Master drawing. Used for 32 px and larger |
| `AppIcon.Small.svg` | The same design with thicker lines on the pixel grid. Used for 16 and 24 px |
| `AppIcon.png` | 512×512, transparent. README and web pages |
| `AppIcon.ico` | 16, 24, 32, 48, 64, 128 and 256 px. Executable, window, shortcuts and installer |

The PNG and ICO are made from the SVG files. After changing an SVG, make both again.

## Colours

| Colour | Value | Use |
|---|---|---|
| Teal | `#178290` | Square |
| White | `#FFFFFF` | First commit and main branch |
| Mint | `#A9E8E4` | New branch |

Contrast: white on teal 4.5:1, mint on teal 3.3:1, and teal against the app's light and dark window colours 3.8:1 and 3.2:1.

## Rules

- Keep the square, the colours and the proportions. Do not rotate, stretch or recolour the icon.
- Do not put the application name or a letter inside it.
- Never use the official Git logo, or combine it with this icon.

## Licences and attribution

The icon was drawn for this project from basic shapes. It uses no third-party artwork or fonts, so no attribution is needed. If a third-party asset is ever added, record its source, licence and attribution here first.

No search for similar icons has been done. Do one before a public release, because forks are a common theme in Git tools.

## Git trademarks

Source: the [Git Trademark Policy](https://git-scm.com/about/trademark), read on 2026-12-27. This is a summary, not legal advice.

- **Owner:** Software Freedom Conservancy holds the name "Git" (US registration 4680534) and the Git logos.
- **Logo:** a trademark. Its artwork is licensed under CC BY 3.0, but that does not give trademark permission. This project does not use it. Our icon has no tilted square, no orange or red, and a different arrangement of lines and dots.
- **Describing the app:** saying that it works with Git is allowed. Write "Git®" at the first prominent mention.
- **Impression:** never suggest that the Git Project made or endorses this app.

### Product name

"MyGit" is a **working name only**; the owner is choosing the final name. The policy does not allow "Git" as a syllable of another product's name, or as part of a combined word, so MyGit appears to conflict with it. The notice below does not solve that.

Before any public release, do one of these:

1. Choose a name without "Git" inside it. "[Product Name] for Git" is allowed, if the rest of the policy is followed.
2. Get written permission from the Conservancy: `trademark@sfconservancy.org`.

Also search for other products that already use the chosen name.

### Notice

For the About window and README. Replace `[Application]` with the final name.

> [Application] is an independent project and is not affiliated with or endorsed by the Git Project. Git and the Git logo are either registered trademarks or trademarks of Software Freedom Conservancy, Inc., corporate home of the Git Project, in the United States and/or other countries.
