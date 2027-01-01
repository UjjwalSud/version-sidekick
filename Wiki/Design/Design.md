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
| Colours of the themes | `Styles/Colors.Default.xaml`, `Styles/Colors.Blue.xaml`, `Styles/Colors.Dark.xaml` (same names in all) |
| Icons | `Styles/Icons.xaml`, drawn by `Controls/Icon.cs` |
| File type icons | `Controls/FileIcon.cs`; the types are listed in `FileType` in `Presentation/Common` |
| Application icon | `Assets/`; see [Branding](Branding/Branding.md) |
| Buttons, text boxes, panels, scroll bars | `Styles/Controls.xaml` |
| Lists, tree and document tabs | `Styles/Lists.xaml` |
| Menus | `Styles/Menus.xaml` |
| Window layout | `Views/Shell/MainWindow.xaml` |
| Code comparison | `Views/Diffs/DiffView.xaml` |
| Syntax colours and indent guides | `Controls/CodeLine.cs`; code is split up by `SyntaxHighlighter` in `Presentation/Diffs` |

Use the named colours through `DynamicResource`, so that a theme change applies at once. Never write a colour in a View.

## Themes

The user picks **Default**, **Blue** or **Dark** in Settings, under **View > Theme**, or with the sun button in the toolbar (`MG-0023`).

- **Default** is the light look of the reference.
- **Blue** follows the blue theme of Visual Studio 2017. Most of its colours come from the extension [Original Blue Theme](https://github.com/madskristensen/BlueColorTheme) by Mads Kristensen. The heading of a panel is yellow while the user works in that panel. The theme is not called "Visual Studio", because that is a name of Microsoft.
- **To add a theme,** add its name to `Theme` in `Presentation/Common` and a file `Styles/Colors.<name>.xaml`. `ThemeTests` checks that no colour name is missing and that text is easy to read.
- **Contrast:** at least 4.5 for text. The one exception is grey text on a selected row or menu item, which is 4.3 in **Default** and just under 4.5 in **Dark**.

## File type icons

A changed file has a small icon for its type, such as **C#**, **TS**, **JS**, **{ }** or a picture for images, in the colour of that type. It is shown in Git Changes, in the changed files of a commit, and above the comparison. A type that is not in `FileType` has the plain file icon. The icons are drawn for this app and not copied from Visual Studio. Folders are yellow.

The name of a deleted file has a line through it in Git Changes and in the changed files of a commit, as in Visual Studio (`MG-0024`). The style is `FileName` in `Styles/Lists.xaml`.

## Code comparison

Shown as in Visual Studio, at the owner's request: syntax colours, indent guides every four columns, and 13 px code. Added and removed lines have a tinted background and keep their code colours. File types are listed in `SyntaxLanguage`; other files are shown plain. No package is used.

The line with the path has two buttons at its end: **Open in Windows Explorer** and **Copy path**, which copies the full path. They are hidden for a stash, which covers several files.

Any part of the code can be selected and copied, as in Notepad:

- **Select:** drag, `Shift`+click, or `Shift` with the arrow keys, `Page Up`, `Page Down`, `Home` or `End`. Double-click selects a word, a click on a line number selects the line, and `Ctrl+A` selects everything.
- **Copy:** `Ctrl+C`, or right-click and **Copy**. Only the code is copied, from the side that was clicked, and tabs stay tabs.
- **Look:** the selection is a tint over the code, so that added and removed lines keep their colour.
- **Code:** `CodeSelection` in `Presentation/Diffs` has the logic. `Controls/CodeList.cs` handles the mouse and keys, and `Controls/CodeLine.cs` draws.
- **Limit:** of a line with more than about 9,600 characters only the start is shown, followed by "…". Selecting past it takes the rest of the line.

### Images

An image is shown as two pictures next to each other, at the owner's request (`MG-0022`). They are only shown, not compared.

- **File types:** PNG, JPEG, GIF, BMP, ICO, TIFF and WebP, by file name. The list is in `DiffImage`. SVG files are text, so they are shown as code.
- **Sides:** **Before** and **After**, or **Ours** and **Theirs** in a conflict. A side without the file says **Empty**: before for an added image, after for a deleted one.
- **Size:** a large image shrinks to fit, and a small one keeps its size. The size in pixels and in KB is above each picture.
- **Where:** Git Changes, History and Incoming / outgoing. A stash shows all its files as one text, so an image there is only named.
- **Limits:** of an animation only the first picture is shown. A damaged image, one with more than 40 million pixels, or a type that Windows cannot read says "This image cannot be shown." One of more than 50 MB is not read, and says "This image is too large to show."

## Additions to the reference

The reference does not show these version 1 features. They use the same styles.

| Feature | Where |
|---|---|
| Conflicts; continue or abort a merge or rebase | A bar and a Conflicts group in Git Changes; right-click a file to use ours or theirs |
| Open in editor | Right-click a file; the editor is chosen in Settings |
| Merge, delete and switch branch | Right-click or double-click a branch in the explorer |
| Create branch | Right-click any branch, local or remote, and choose **Create branch…**, as in Visual Studio. That branch is then the base. The **Git** menu and `Ctrl+N` start from the current branch. A window opens with **Name**, **Base branch**, **Checkout branch** and **Separate folder (git worktree)**. **Create** stays off while something is missing, and the window says what |
| Separate folder | Suggested next to the original, such as `shop-api-feature-login`, and follows the name until the user changes it. It must be empty or new, and outside every repository. The branch opens there in a new window. For an existing branch, right-click it and choose **Open in separate folder…** |
| Worktree | A filled orange icon with two sheets, on the repository and on its branch, and a strip below the toolbar: "Worktree of shop-api · **feature/login**", with **Open original** and **Remove…** |
| Branch open in another folder | Its tooltip names the folder. The right-click menu has the same words as for other branches. **Switch to this branch**, or a double click, opens that folder in the same window. **Open in separate folder…** is greyed out. **Delete…** is refused, in red, with what to do first |
| Folder of a worktree | **Open in Windows Explorer** in the right-click menu of its branch. Other branches do not have this item |
| Discard changes | The arrow button on a file or folder in Git Changes, or right-click it |
| Many changed files | Git Changes shows them in their folders or in one list, with a filter. While filtering, the buttons affect only the files shown |
| Create repository; stash, view and drop | Repositories and Stashes documents |
| Repository list | Repositories document: folders, filter, favourites, pins, status, refresh, fetch and pull; **Find…** lists the repositories in a folder. Right-click a row for its other actions |
| All repositories in the explorer | Folders first, then the repositories without one, both in the user's own order and new ones last. Drag a repository or folder up or down, or right-click it for **Move up** and **Move down**; a repository also has **Remove from list…**, described below. Only the open one has its pages and branches below it. While dragging, a faint copy of the row follows the mouse, and a line shows where it will land, or a frame around the folder that it goes into; outside the list it cannot be dropped. `ReorderBehavior` handles the mouse, `DragPreview` draws, and the order is that of the saved list. The Repositories document and the quick switch sort by name |
| Remove from list | Asks first. Nothing on disk changes. If the repository is the open one, the most recent other one is opened; one that cannot be opened is skipped. The last one stays on screen until another one is opened, and the message says so |
| Folders | Like solution folders in Visual Studio: only in the app, one level, and nothing moves on disk. Right-click an empty place or a folder for **New folder…**. Drag a repository onto a folder, or right-click it for **Move to folder**. Right-click a folder for **Fetch all**, **Pull all**, **Rename…** and **Remove folder…**, which keeps its repositories in the list. The number after its name, such as **↓5**, is the sum of the incoming commits of its repositories |
| Pull all | Works through the repositories one at a time. The summary counts those that were pulled and names those that need attention, up to three by name; Git Output has the reasons |
| Highlighted row | A tint (`Selected`) with a 3-pixel bar (`AccentText`) on the left. The current branch and the open repository are bold. Text colours are chosen to be easy to read on the tint: at least 4.2:1 for grey text |
| Quick switch | Repository picker in the toolbar, or `Ctrl+R` |
| Unpushed commits | Bold, with an **↑** in front, in History; the tooltip says "Not pushed yet" |
| Counts of incoming and outgoing commits | Bold when above zero, everywhere they are shown |
| Git Output | An empty line after each operation. Errors use the colour `Bad`, warnings `Info` (blue): nothing is broken, but the user must do something first. The text can be selected; right-click for **Copy**, **Select all** and **Clear** |
| Application logs | **Tools > Application logs**, a document that can be closed like Settings. The period is **Today**, **Yesterday**, **Last 7 days**, **All days**, or one earlier day that has entries. The newest entry comes first, with its date if there are several days. Entries can be filtered by severity. 200 entries are shown, and **Show older** adds 200 more. The colours are those of Git Output. The selected entry is shown completely below the list, with **Copy details**. **Open folder** shows the files, and **Clear…** deletes the logs of all days after a question. New entries appear with **Refresh** |
| Sideways scrolling | `Shift`+wheel, or a sideways wheel or touchpad, over anything with a horizontal scroll bar |
| Windows Explorer menu | Settings: **On** or **Off** adds or removes **Open in VersionSidekick** for folders |
| Progress and cancel | Status bar |
| About | Help menu: icon, version and trademark notice |
