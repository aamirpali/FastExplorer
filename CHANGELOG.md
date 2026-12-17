# Changelog

## 2.0 - 2026-12-17

- Windows 11 style shell: command bar with vector icons, navigation sidebar, rounded address and search fields, themed status bar.
- Owner-drawn file rows with hover and selection states; column layout adapts to the window width.
- Live search filter, including wildcard patterns such as `*.mp4` and `report?.txt`.
- Preview pane (resizable by dragging its edge) with image thumbnails and file metadata.
- View menu: preview pane, compact rows, hidden items.
- Help (F1) and About dialogs.
- Context menu extras: Open with, Copy as path, New text document, Properties.
- Faster loading: background drive probing, batched streaming with immediate repaint, geometric row-cache growth, no per-batch disk queries.
- Command-line start folder: `FastExplorer.exe "D:\Folder"`.

## 1.0

- Initial release: fast directory listing, virtual list, extension-keyed icon cache, natural sort, navigation history, shell file operations, type-ahead, DPI awareness.
