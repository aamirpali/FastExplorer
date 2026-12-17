# FastExplorer

A fast, modern-looking desktop file manager for Windows 7 SP1 through Windows 11 (x64), with a UI modeled on the Windows 11 File Explorer.

Built on **.NET Framework 4.8 + WinForms**, compiled with the in-box C# 5 `csc.exe` - no SDK, no NuGet packages, no runtime install beyond what ships with Windows. The entire UI is custom-drawn with GDI+ so it renders identically on Windows 7 and Windows 11.

![FastExplorer screenshot](docs/screenshot.png)

## Run

`FastExplorer.exe` is portable - no installer, no registry changes, no admin rights. Keep it next to `FastExplorer.exe.config` and run it.

- **Windows 10 (1903+) / Windows 11:** .NET Framework 4.8 is already included.
- **Windows 7 SP1 / 8.1:** install .NET Framework 4.8 once from Microsoft.

Or start it in a specific folder:

```bat
FastExplorer.exe "D:\Downloads"
```

## Highlights

- **Windows 11 style shell** - flat command bar with vector icons, navigation sidebar, rounded address and search fields, tall owner-drawn rows with hover states, and a themed status bar.
- **Live search filter** - the search box filters the current folder as you type (`39 items` becomes `1 of 39 items`), with an empty-state overlay when nothing matches. Plain text matches as a substring; patterns like `*.mp4` or `report?.txt` match as wildcards.
- **View options** - a View button in the command bar toggles the preview pane (thumbnail for images, type, size, dates and location for the selected item), compact rows, and hidden items.
- **Fast directory listing** - `FindFirstFileExW` with `FindExInfoBasic` and `FIND_FIRST_EX_LARGE_FETCH`; results stream into the list in batches of 512 on a background thread so the first rows appear almost immediately.
- **Virtual-mode ListView** - only the visible rows are materialized; a 100,000-file folder costs no extra UI allocations.
- **Extension-keyed icon cache** - shell icons are fetched once per extension (plus per-file only for `.exe` / `.lnk` / `.ico`), so scrolling a huge folder never calls the shell again.
- **Natural sort** - `StrCmpLogicalW` gives Explorer-style ordering (`file2` before `file10`). Click any column header to sort, click again to reverse; sorting works even while a scan is still streaming.
- **Navigation** - back / forward history, up one level, editable path bar, drive selector, sidebar shortcuts (Home, Desktop, Downloads, Documents, Pictures, Music, Videos, This PC and all drives), refresh.
- **Hidden items toggle** - `Ctrl+H` or the "more" menu.
- **Shell-integrated file operations** - Open, Open with, Copy, Cut, Paste, Rename, New folder, New text document, Copy as path, Properties, Delete to Recycle Bin (with the native progress dialog, collision prompts and undo semantics).
- **Type-ahead** - start typing to jump to a matching item.
- **Help and About dialogs** - themed, borderless dialogs; About links to the author's GitHub and Instagram.
- **Per-monitor DPI aware** - `PerMonitorV2` -> `PerMonitor` -> `System` fallback ladder, so the same binary behaves on Windows 7 and on mixed-DPI Windows 11 setups.

## Keyboard shortcuts

| Keys | Action |
|---|---|
| `Enter` / double-click | Open file or enter folder |
| `Backspace` | Go up one folder |
| `Alt+Left` / `Alt+Right` | Back / Forward |
| `F1` | Help |
| `F5` | Refresh |
| `F2` | Rename selected item |
| `Delete` | Move selection to Recycle Bin (asks first) |
| `Ctrl+A` | Select all |
| `Ctrl+C` / `Ctrl+X` / `Ctrl+V` | Copy / Cut / Paste (also puts files on the Windows clipboard) |
| `Ctrl+Shift+N` | New folder |
| `Ctrl+H` | Toggle hidden and system items |
| Typing | Jump to next matching name |

## Building

Requirements: Windows with .NET Framework 4.8 (included in Windows 10 1903+ and Windows 11; installed on Windows 7 SP1-8.1).

```bat
build.cmd
```

This compiles every file in `src\` with the in-box x64 `csc.exe` (C# 5) and writes:

- `build\FastExplorer.exe`
- `build\FastExplorer.exe.config`

> `csc.exe` fails to generate its Win32 resource when the output path contains spaces (CS1567), so `build.cmd` compiles into `%TEMP%\FastExplorerBuild` and copies the result into `build\`.

### Visual Studio

`FastExplorer.csproj` is a classic non-SDK WinForms project targeting .NET Framework 4.8 / x64 (`LangVersion` 5, no designer files). Opening it in Visual Studio requires the **.NET Framework 4.8 targeting pack**; `build.cmd` does not.

## Project layout

| File | Responsibility |
|---|---|
| `src\Native.cs` | All P/Invoke: directory enumeration, shell icons, `SHFileOperationW`, `ShellExecuteExW`, natural compare, DPI ladder |
| `src\FileEntry.cs` | Plain-field row model plus type/size formatting |
| `src\DirectoryScanner.cs` | Batched, cancellable directory scan (long-path aware, streams batches) |
| `src\IconCache.cs` | `ImageList` + extension-keyed icon dictionary |
| `src\ShellOps.cs` | Open / Open with / Properties / copy / move / recycle via the shell; filename validation |
| `src\Theme.cs` | Palette, fonts, vector icons and rounded-rect drawing helpers |
| `src\IconButton.cs` | Flat vector-icon button used by the command bar and dialogs |
| `src\MainForm.cs` | Core window, state, control assembly |
| `src\MainForm.Shell.cs` | Command bar, address bar, search field, overflow menu |
| `src\MainForm.Sidebar.cs` | Navigation pane items and owner-draw |
| `src\MainForm.Navigation.cs` | History, path handling, drives, location sync |
| `src\MainForm.Scanning.cs` | Background scan, batching, sorting, virtual item provider |
| `src\MainForm.Filtering.cs` | Live search filter, rebuild, empty-state overlay |
| `src\MainForm.Drawing.cs` | Owner-draw rows/headers, hover, column sizing |
| `src\MainForm.View.cs` | View menu, preview pane, compact rows |
| `src\MainForm.Menu.cs` | Context menu and its commands |
| `src\MainForm.Status.cs` | Status bar content and chrome renderers |
| `src\MainForm.Dialogs.cs` | Help / About wiring |
| `src\MainForm.Ops.cs` | Input handling (keyboard, mouse, type-ahead) and file operations |
| `src\Dialogs.cs` | Themed Help and About dialogs |
| `src\PromptDialog.cs` | Small modal single-line prompt for rename |
| `src\Program.cs` | Entry point: DPI awareness, visual styles, message loop |
| `App.config` | `v4.0` runtime + PerMonitorV2 WinForms DPI setting |
| `app.manifest` | `asInvoker`, compatibility GUIDs for Win7-Win11, DPI awareness, common controls v6 |

## Performance notes

- Enumeration avoids `DirectoryInfo` (which opens a handle per entry and materializes 8.3 short names). `FindExInfoBasic` skips short-name lookups and `FIND_FIRST_EX_LARGE_FETCH` fetches larger blocks per syscall - the biggest single win on directories with thousands of entries.
- Scans run on a worker `Task`, cancel immediately when navigation changes, and post batches of 512 entries to the UI; the list grows geometrically and is sorted once per completed scan rather than per batch.
- The full scan is kept in `_allEntries`; the visible list is a filtered, sorted view, so filtering never rescans the disk.
- Icons are resolved lazily during owner-draw and cached by extension, so the steady-state cost per row is a dictionary lookup and a `SHGetFileInfo` call for at most one row per distinct extension.
- Rows are drawn by hand into a double-buffered `ListView`, so memory and paint time stay flat as folders grow.
