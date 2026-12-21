# Shelf and clipboard

## File shelf

Drag one or more files from Explorer to TopBar. The shelf remembers up to 100 distinct file paths for this run. Drag a row by its name into a destination that accepts file drops. TopBar offers [the copy effect](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/drag-and-drop-overview) only. The destination owns the actual copy. The folder button selects the original in Explorer. Remove and Clear shelf forget paths without editing the files.

The shelf accepts existing drive-qualified files. It skips folders, UNC and device paths, and virtual mail or browser attachments without a filesystem path. A drive letter can refer to mapped or cloud-backed storage. Windows or the destination may access that storage when checking or opening a file. A renamed or moved file requires a fresh drop.

## Clipboard

History begins off on every launch. Choosing **Allow for this session** subscribes to [Windows clipboard change notifications](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-addclipboardformatlistener). Only new copies are considered. Turning off or quitting drops all entries, including pins. **Clear** forgets the entries and keeps listening. Clearing TopBar leaves the Windows clipboard and Windows history alone.

The copy button replaces the current Windows clipboard with the selected plain text or bitmap. TopBar sets the Windows monitor-exclusion marker on these copies. It never sends the content to a server or writes a history file. Other local software can still read the Windows clipboard. Treat memory and previews as sensitive. Avoid recording passwords, private keys and other secrets.

- The default limit is 10 items. Adjust it from 1 to 50. Pinned items count toward the limit. Unpin an item to reduce the limit below the number of pins. When all slots are pinned, new items are skipped.
- A second limit caps retained payload estimates at 24 MiB. Individual copies can contain up to 131,072 UTF-16 code units or 4,194,304 bitmap pixels at up to 32 bits per pixel. Rendering, decoding, managed objects and temporary allocations consume additional memory.
- The reader skips entries with any of the [three Windows clipboard policy formats](https://learn.microsoft.com/en-us/windows/win32/dataxchg/clipboard-formats) or the Clipboard Viewer Ignore marker. This intentionally skips affirmative policy tags too. Untagged content may still contain secrets.
- Text takes precedence when both formats are present. Rich formatting, file lists and custom-only images are unsupported. Rapid changes may coalesce. Busy or delayed clipboard providers can prevent capture.

## Desktop checks to run

1. Drop two disposable files with similar names from separate folders. Drag one to another folder. Verify that both source files remain after the copy, Remove and Clear shelf.
2. Before enabling history, copy an innocuous text sample. After enabling, check that only subsequent copies appear. Copy plain text and a small bitmap from Paint. Recopy each into a compatible target.
3. Pin one entry, lower the limit, copy new items and clear history. Verify that turning history off clears pins and restarting leaves it off.
4. Use a test clipboard publisher with the documented Windows exclusion marker. Confirm the marked sample stays out of history. Avoid real passwords for testing.
