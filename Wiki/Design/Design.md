# Design

- **Status:** Approved by the owner 2026-12-27 (`D-009`)
- **Reference:** [VersionSidekick-Desktop-UI-Reference.html](VersionSidekick-Desktop-UI-Reference.html). Open it in a browser.

## Rules

- A compact desktop layout with docked panels, tree views, resizable splitters, a toolbar and a code comparison. Not a web-style dashboard.
- Native WPF and XAML only. No WebView2 or embedded HTML.
- Keep it simple, consistent and developer-friendly.

## Where it lives in `src/Host/App`

| Part of the design | File |
|---|---|
| Light and dark colours | `Styles/Colors.Light.xaml`, `Styles/Colors.Dark.xaml` (same names in both) |
| Icons | `Styles/Icons.xaml`, drawn by `Controls/Icon.cs` |
| Application icon | `Assets/`; see [Branding](Branding/Branding.md) |
| Buttons, text boxes, panels, scroll bars | `Styles/Controls.xaml` |
| Lists, tree and document tabs | `Styles/Lists.xaml` |
| Menus | `Styles/Menus.xaml` |
| Window layout | `Views/Shell/MainWindow.xaml` |
| Code comparison | `Views/Diffs/DiffView.xaml` |
| Syntax colours and indent guides | `Controls/CodeLine.cs`; code is split up by `SyntaxHighlighter` in `Presentation/Diffs` |

Use the named colours through `DynamicResource`, so that a theme change applies at once. Never write a colour in a View, except the status light.

## Code comparison

Shown as in Visual Studio, at the owner's request: syntax colours, indent guides every four columns, and 13 px code. Added and removed lines have a tinted background and keep their code colours. File types are listed in `SyntaxLanguage`; other files are shown plain. No package is used.

Whole lines can be selected and copied: click, `Shift`+click, drag or `Ctrl+A`, then `Ctrl+C` or right-click and **Copy**. Only the code is copied, from the side that was clicked. The selection is a tint over the line, so that added and removed lines keep their colour. The list is `Controls/CodeList.cs`.

## Additions to the reference

The reference does not show these version 1 features. They use the same styles.

| Feature | Where |
|---|---|
| Conflicts; continue or abort a merge or rebase | A bar and a Conflicts group in Git Changes; right-click a file to use ours or theirs |
| Open in editor | Right-click a file; the editor is chosen in Settings |
| Merge, delete and switch branch | Right-click or double-click a branch in the explorer |
| New branch | Button in the explorer header |
| Discard changes | The arrow button on a file or folder in Git Changes, or right-click it |
| Many changed files | Git Changes shows them in their folders or in one list, with a filter. While filtering, the buttons affect only the files shown |
| Create repository; stash, view and drop | Repositories and Stashes documents |
| Repository list | Repositories document: groups, filter, favourites, pins, status, refresh and fetch; **Find…** lists the repositories in a folder. Right-click a row for its other actions |
| Quick switch | Repository picker in the toolbar, or `Ctrl+R` |
| Windows Explorer menu | Settings: **On** or **Off** adds or removes **Open in VersionSidekick** for folders |
| Progress and cancel | Status bar |
| About | Help menu: icon, version and trademark notice |
