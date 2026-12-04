# Markdown Viewer

A small Windows app for **viewing** Markdown documents, with a simple side-by-side editor for quick changes.
It ships as one self-contained `MarkdownViewer.exe`: no installer and no .NET runtime needed.

## Download

Grab `MarkdownViewer.exe` from the latest [release](../../releases/latest). Every pull request merged to `main` produces a new release automatically.

## Using it

- Open a file with **File → Open** (Ctrl+O), by dragging it onto the window, or with *Open with...* in Explorer.
- **Ctrl+E** toggles the editor; the preview updates as you type. **Ctrl+S** saves.
- **Ctrl+F** finds text, **Ctrl+mouse wheel** zooms, **F5** reloads, **Ctrl+P** prints.
- The open file is watched: if another program changes it, the view refreshes (unless you have unsaved edits).
- Links to other `.md` files open in the viewer, `#heading` links jump within the document, and web links open in your browser.
- **Macros** (Tools → Macros): typing a trigger in the editor and then a space, Enter or punctuation replaces it with a template.
  `{n}` stands for a number, so the default macro turns `@730` into `[Task 730](https://devops/dev/_workitem_edit/730)`.
  Ctrl+Z undoes an expansion. Macros are stored in `%APPDATA%\MarkdownViewer\settings.json`.
- **Links** menu: your own list of name + URL shortcuts that open in the default browser.
  Add, edit, reorder or remove them under Links → Edit links. Stored in the same `settings.json`.

- **Bookshelf** (left panel, **Ctrl+B** to show or hide): collect Markdown files from anywhere on disk in one list.
  Add them with **Add...**, **Ctrl+D** (adds the open file), or by dropping files or a folder onto the panel.
  The list shows file names only (hover for the full path). Drag a file up or down to put the shelf in your own order
  (or use Alt+Up / Alt+Down); right-click → *Sort by name* puts it back in alphabetical order.
  Click a file to open it; right-click for *Show in folder*, *Copy path* and *Remove* (the file itself is never deleted).
  Moved or deleted files are greyed out. The bookshelf is stored in `%APPDATA%\MarkdownViewer\settings.json`.
- **Several bookshelves**: the top of the panel is a bookshelf where every shelf is a tall, thin book; click a book to
  switch to that shelf. Right-click a book (or ⋯ → *Book colour, text and order...*) to set its colour, the text on it
  and its order number (lowest number on the left; existing shelves are numbered 10, 20, 30... so you can slot one in
  between with e.g. 15). Archive and Trash are always the last books. The **⋯** button
  creates, renames or deletes shelves (e.g. *Documentation*, *Post-its*). The **Standard** shelf always exists and is
  the one shown when the app starts. A file can be on several shelves: right-click → *Add to bookshelf* or
  *Move to bookshelf*. Each shelf keeps its own order. Deleting a shelf moves it to the Trash and never deletes the files.
- **Folder bookshelves** (⋯ → *New folder bookshelf...*): pick a folder and the shelf always lists every Markdown file
  in it (`.md`, `.markdown`, ...), optionally including subfolders (⋯ → *Include subfolders*). Files that are added,
  removed or renamed in the folder appear and disappear by themselves. The list is sorted by name; files cannot be
  added or removed by hand there, but right-click → *Add to bookshelf* copies them to a normal shelf.
- **Post-it boards** (⋯ → *New post-it board...*): a folder bookshelf whose Markdown files are shown as small yellow
  post-it notes in the document area, one note per file. A note whose text fits is read right on the board; a note
  that does not fit says *Click to read more* and opens as a normal document when clicked (double-click opens any
  note). *← Back to the post-it board* above the document returns to the notes. Notes update by themselves when files
  are added, removed or saved. Any folder bookshelf can be switched with ⋯ → *Show as post-it board*.
  **Ctrl+N** on a board asks for a name and creates a new note (`<name>.md`) in the board's folder, opened for
  editing, so Ctrl+S saves it straight there.
- **Post-it colours**: notes are the standard yellow until you pick another colour: right-click a note → *Colour*.
  The colours come from a fixed palette that you extend in **Tools → Post-it colours...**: each colour has a name,
  a hex value (`#RRGGBB`) and a category that says what it means (for example *Blue – Work*). A legend above the
  board shows which colour means which category. The palette is stored in settings.json (`PostItColours`), and each
  board remembers its notes' colours (`PostItNoteColourIds`); notes in a colour that is removed turn yellow again.
- **Light boards** (⋯ → *New light board...*): a folder bookshelf of **images** instead of Markdown files (png, jpg,
  gif, bmp, tif, webp), laid out on a bright "light table" in the document area. **Import images...** (the button
  above the board, *Import...* on the shelf, or **Ctrl+N**) copies pictures into the board's folder; you can also drop
  image files on the board, and they land where you drop them. Per image:
  - **move** by dragging it (it comes to the top of the stack);
  - **scale** with the round handle in its bottom-right corner or **Ctrl + mouse wheel**. The proportions are always
    kept: only the width is stored and the height follows the picture. Right-click → *Size* has Bigger, Smaller,
    Default size and Actual size;
  - **rotate** with the handle in its top-right corner (snaps to straight and quarter turns), **Shift + mouse wheel**,
    or right-click → *Rotate 90° right/left* / *Straighten*;
  - **flip** horizontally or vertically (right-click), which mirrors the picture without changing the file;
  - a **note**: double-click the image (or right-click → *Note...*) to read or write it. The note is not drawn on the
    image; a small ✎ badge shows that there is one, and hovering shows it in the tooltip.

  Phone photos are turned upright from their EXIF orientation. Everything is saved per board in settings.json
  (`LightBoardImages`, by file name); the image files themselves are never changed. Right-click → *Line up all images
  in rows* tidies the board while keeping sizes, rotations, flips and notes.
- **Query bookshelves** (⋯ → *New query bookshelf...*): a shelf of saved **Microsoft SQL Server** queries instead of files.
  Click **New...** to open a query's settings page (used instead of the editor): name, server, database, Windows login
  or SQL Server login, the SQL, and what it returns:
  - *Rows and columns*: the result is shown as a Markdown table (one per result set, numbers right-aligned), or, if you
    fill in a **row template**, that Markdown is written once per row with `{ColumnName}` replaced by the value
    (e.g. `## {Title}` and `{Description}` on the next line).
  - *Ready-made Markdown*: the first column of every row is shown exactly as returned, one row per line, so a query
    (or a stored procedure) can build the whole document itself.

  Clicking a query runs it and shows the result like any other document (search, zoom, print, and *Save As* to keep a
  copy as a `.md` file). **F5** runs it again; **Ctrl+E**, the *Edit query...* button in the properties panel, or
  right-click → *Edit query...* opens the settings page. New queries start with the connection of the selected query.
  Safety: only queries that start with `SELECT`, `WITH`, `DECLARE` or `SET` and contain no `INSERT`, `UPDATE`,
  `DELETE`, `EXEC`, `INTO`, `COMMIT`, ... are run, unless *Allow more than SELECT* is ticked for that query; every query
  runs inside a transaction that is rolled back afterwards; and each has a row limit (default 1,000) and a time limit
  (default 30 s). A database login that may only read is still the safest choice.
  Connection strings (including passwords) are stored in `settings.json` **encrypted with Windows DPAPI**, readable only
  by your Windows account on this computer, so Zip all never contains them as plain text. After restoring settings on
  another computer, open each query's settings and enter the connection again (server and database names are kept).
- **Trash**: right-click a file (or a post-it note, or a query) → *Move to trash*, or select it and press
  **Ctrl+Del** (File → *Move this document to the trash* does the same for the open file). Files are moved into a
  `Trash` folder next to the exe (or in `%APPDATA%\MarkdownViewer` if that folder is read-only), one folder per item
  with an `item.json` saying where it came from. Deleted bookshelves and queries go there too. The **Trash** shelf at
  the end of the drop-down lists everything: **Restore** puts a file back where it was and back on its shelves (if a
  file with that name is there now, it offers to keep both), and **Delete** removes items for good; ⋯ → *Empty the
  trash* deletes everything. Items older than 30 days are moved on to the **Windows Recycle Bin** at startup
  (`TrashKeepDays` in `settings.json`; 0 keeps them in the Trash). The trash is not searched and not part of Zip all.
  *Remove from this bookshelf* (Del) still only takes a file off the shelf; the file is not touched.
- **Archive**: right-click a file or post-it note → *Archive* (or File → *Archive this document*) moves it into an
  `Archive` folder next to the exe, in a subfolder named after its bookshelf (e.g. `Archive\Projects\notes.md`), and
  takes it off the everyday shelves. The **Archive** shelf at the end of the drop-down shows the folder; right-click →
  *Restore from archive* (or the **Restore** button) moves a file back to where it was and onto its shelves.
  `archive.json` in the folder remembers where each file came from. Global search still finds archived documents,
  marks them *(archived)* and lists them after the others (untick *Include archive* in the search window to leave them
  out). Zip all includes the archive.
  **Todo → Archive done tasks** moves every ticked task of `todo.md` (with the sub-tasks and notes indented below it)
  into `Archive\todo-archive.md`, newest first under a dated heading and the section it came from.
- **Zip all** (File → Zip all): backs up every bookshelf file plus `settings.json` into a timestamped
  `MarkdownViewer-backup-<date>_<time>.zip` next to the exe (or a place you pick, if that folder is read-only).
  Files keep their original folder structure under `files/` (e.g. `files/C/Notes/README.md`), so files with the same
  name never clash, and `backup-contents.txt` lists each original path plus any missing files. To move to another
  computer, unzip it and copy `settings.json` to `%APPDATA%\MarkdownViewer\`.
- **Todo list** (Todo menu): a plain `todo.md` next to the exe that you can arrange however you like.
  **Ctrl+Shift+T** asks for a task and adds `- [ ] task` at the top of the section *Todo → Section for new tasks*
  (default `## Todo`; matched by heading text, added at the end of the file if missing). If the section already has
  tasks, the new one goes directly above the first of them, so text you put between the heading and the list stays put.
  Nothing else in the file is touched. Macros (e.g. `@730`) expand in the task text too. **Ctrl+T** opens the list. Zip all includes `todo.md` too.
- **Journal** (Journal menu): a plain `journal.md` next to the exe. **Ctrl+J** asks for a note (Enter for a new line,
  Ctrl+Enter to save) and adds it as `### 2026-11-11 18:07` with the note below, directly above the newest entry, so the
  latest is always on top. Text you put above the entries (the `# Journal` title) stays put, and nothing else is touched.
  Macros expand in the note too. **Ctrl+Shift+J** opens the journal. Global search and Zip all include `journal.md`.
- **Table converter** (Tools → *Table converter*, **Ctrl+Shift+L**): paste a table copied from Excel, Word, a web page,
  CSV (comma or semicolon) or Markdown; the format is detected automatically. Options: first row is the header, trim
  cells, swap rows and columns, line up the columns. A preview shows the table the way the viewer renders it.
  **Write as** picks the kind of table: *Automatic* writes a grid table (`+---+` borders) when a cell has several
  lines (Alt+Enter in Excel), so every line stays on its own line, and a normal pipe table otherwise; a Markdown table
  you paste keeps its own kind. *Pipe table* writes line breaks as `<br>` (for GitHub and other viewers without grid
  tables), *Grid table* always writes a grid table. Grid tables are read back in too, so they can be edited and replaced.
  **Insert into document** (Ctrl+Enter) puts the Markdown table at the cursor with a blank line before and after,
  in edit mode, unsaved and undoable with Ctrl+Z. Select a table in the editor first and it is loaded into the converter
  and replaced on insert, which is handy for lining up an existing table. It can also copy the table as Markdown,
  for Excel/Word (real cells) or as CSV.
- **Export to Word** (File → *Export to Word...*, or right-click files in the bookshelf → *Export to Word...*): saves
  a Markdown document as a `.docx`. Headings become real Word headings (navigation pane, table of contents), and
  lists, tables, code blocks (with the viewer's colours), quotes, links (also `#heading` links), images, task check
  boxes and footnotes come along. **Mermaid diagrams become pictures**, drawn the same way as on screen; a diagram
  that cannot be drawn is exported as its code with a note. File → Export uses what is in the editor, saved or not.
  Several files selected in the bookshelf are exported into one folder you choose. The `.docx` is written with
  .NET's built-in zip support, so no extra package is needed.
- **Global search** (Search → *Search all documents*, **Ctrl+Shift+F**): searches every file on every bookshelf
  (folder bookshelves included), `todo.md`, `journal.md` and every saved query at once. Results appear as you type, one row per
  document with its bookshelf, folder and up to three matching lines (with line numbers and the words highlighted).
  All words must occur, in any order, ignoring upper/lower case, and a word also finds longer words that contain it
  (`ord` finds *orders*). Put text in `"quotes"` for an exact phrase. **Enter** or a double-click opens the document
  and selects the first hit; the search window stays open so you can go through several results.
  The search uses a lookup file, `search-index.json`, next to the exe (or in `%APPDATA%\MarkdownViewer` if that
  folder is read-only). It stores each document's **different words once each**, not the full text; the matching
  lines are read from the files when shown. At startup and every time the search window opens, only files whose
  modified time or size changed are read again, and saving in the app updates the file at once. **Refresh index**
  (in the search window, or Search → *Refresh search index*) reads everything again. For a query the index holds its
  name, SQL, server and database, plus the words of its result from the last time you opened it: searching never
  runs queries, so a query you have not opened since can only be found by its name and SQL. The file can be deleted
  at any time; it is rebuilt at the next start. It is not part of Zip all.
- The **version number** (e.g. *v1.0.42*) is shown in the title bar.
- **Sort sections**: right-click a heading in the viewer → *Sort the N "###" sections under "Parent"*. It sorts that
  heading and its siblings (same level, same parent); each section's text and subsections move with it. Flavours:
  alphabetical A→Z / Z→A (natural numbers: 2 before 10), date in heading newest/oldest first (2026-11-07, 07/11/2026,
  7 nov 2026; headings without a date go last), most open tasks first, reverse, or *Reorder by hand...* (drag and drop,
  Alt+Up/Down). The file is saved at once; **Ctrl+Z** (or *Undo last sort* in the same menu) puts it back.
- **Task check boxes** in any document are clickable: ticking one changes `[ ]` to `[x]` (or back) in the file
  and saves it straight away.
- **Properties** (under the bookshelf): location, size, created and modified dates, characters, words, lines,
  paragraphs, headings per level, links, images, code blocks, tables, tasks done and an estimated reading time
  for the open document. The numbers follow along while you edit.

Supported Markdown: CommonMark plus tables, task lists, strikethrough, footnotes, emoji and auto-linked URLs.
**Code coloring**: fenced code blocks with a language (```` ```csharp ````, `cs`, `sql`, `json`, `xml`, `html`, `js`, `ts`,
`powershell`, `python`, `css`, `vb`, `fsharp`, `cpp`, `java`, `php` and a few more) get syntax colors. Other languages
and blocks without a language are shown as plain code.
**Copy code**: every code block has a header with its language and a **Copy** button that puts the block's code
on the clipboard (shows "Copied ✓" for a moment). Not shown when printing or on post-it notes.
**Mermaid diagrams**: a ```` ```mermaid ```` code block is drawn as a diagram (flowcharts, sequence, class, state, ER,
Gantt, pie, mindmaps and the rest of Mermaid). This uses the Microsoft Edge WebView2 Runtime that comes with
Windows 10 and 11, started invisibly only when a document has a diagram. mermaid.js is built into the exe, so it
works offline and diagram text never leaves your computer. If a diagram has an error (or WebView2 is missing),
the code is shown with a short note explaining why.
Raw HTML is shown as source text, and SVG images are not supported (their alt text is shown instead).

**Showcase page** (**Help → Markdown and Mermaid showcase**, F1): a page built into the exe with one example of every
Markdown feature and every Mermaid diagram type the app can show, each with its source. It opens as an unsaved copy,
so you can experiment with it or keep it with *Save As*. The page is `src/MarkdownViewer/Assets/Showcase.md`.

## Contributing: keep the showcase up to date

Every pull request that adds or changes something the viewer can display (Markdown syntax, a rendering detail, an
app-specific feature such as the code Copy button, or a new Mermaid version) must also update
`src/MarkdownViewer/Assets/Showcase.md` with an example that shows the source and the result.
When Mermaid is updated, check the new version's diagram types and add any new ones.

## Building

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet run --project src/MarkdownViewer
dotnet publish src/MarkdownViewer -c Release -o publish   # produces publish/MarkdownViewer.exe
```

## Dependencies

Help → About shows the versions actually inside the running exe (read at runtime), plus the installed WebView2 runtime.


- [Markdig](https://github.com/xoofx/markdig) (BSD-2-Clause) for parsing Markdown. Rendering into native WPF is done in `src/MarkdownViewer/Rendering`.
- [ColorCode.Core](https://github.com/CommunityToolkit/ColorCode-Universal) (MIT) for syntax coloring in code blocks.
- [Microsoft.Data.SqlClient](https://github.com/dotnet/SqlClient) (MIT) to run the saved queries on query bookshelves.
- [Microsoft.Web.WebView2](https://www.nuget.org/packages/Microsoft.Web.WebView2) (BSD-style) to run mermaid.js for diagrams.
- [Mermaid](https://mermaid.js.org) 12.3.0 (MIT), bundled as `src/MarkdownViewer/Assets/Mermaid/mermaid.min.js`.
  To update it, replace that file with `dist/mermaid.min.js` from the [npm package](https://www.npmjs.com/package/mermaid).
