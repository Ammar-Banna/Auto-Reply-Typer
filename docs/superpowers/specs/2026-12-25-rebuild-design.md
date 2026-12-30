# Auto Reply Typer 2: design

**Status:** approved in conversation, 2026-12-25 (single-user edition). This is the design of 2.0; later changes:
- **2.1:** categories were replaced by a favourites filter, the panel became 20% narrower, and the default
  titles are now neutral.
- **2.2:** every clipboard format is restored, not only the common ones, and kept out of the clipboard history.
  A bad value in the replies file costs that value only. Files that cannot be opened stop the start.

## Why
The owner answers the same support questions all day, in Arabic and English. The PowerShell
panel saves that time but types character by character through `SendKeys`, which treats
`+ % ^ ~ ( ) { }` as commands and newlines as key presses, so replies can arrive mangled or be
sent early. It also cannot edit, search or safely delete a reply.

## Goals
- One click inserts the whole reply, exactly as written, without sending it.
- The previous clipboard content comes back afterwards.
- Search, categories, favourites, ordering, editing, delete with undo.
- `[Placeholders]` are asked for before inserting. A field left blank stays as written.
- Global shortcut, dock left or right, light and dark, Arabic (RTL) and English.
- Existing XML replies are imported automatically; JSON export and import.

## Non-goals
Shared team library, sync, auto-sending, cloud services, telemetry, automatic updates.

## Approaches considered
1. **Patch the PowerShell script.** Fastest, but keeps the limited WinForms UI and a converted-batch `.exe`.
2. **C# / WPF on .NET 10 (chosen).** Native, one file, good RTL text, full Win32 access.
3. **Electron.** Easy styling, far too heavy for a side panel.

## Decisions
- `AutoReplyTyper.Core` (plain .NET, unit tested anywhere) holds all rules; the WPF app is a thin shell.
- Insertion: clipboard + Ctrl+V into the last active window. If that window cannot be reached, the
  reply stays on the clipboard and the panel says so.
- Data: `%APPDATA%\AutoReplyTyper\replies.json` and `settings.json`, written atomically with a `.bak`.
  An unreadable file is set aside, never overwritten.
- First run imports `data\text\{AR,EN}\*.xml` beside the `.exe`. A language with none gets starter replies.
- Look: the old maroon `#8C3120` and sand `#F0C68C`, with its curved sweep as the panel header.
- The panel title is editable; the defaults are the old titles.
- The old script and `.exe` are removed from the tree and stay in git history.
