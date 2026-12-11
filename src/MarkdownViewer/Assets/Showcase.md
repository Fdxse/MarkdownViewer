# Markdown and Mermaid showcase

This page is built into Markdown Viewer and shows everything the app can display: every Markdown feature
first, then every Mermaid diagram type. Each example shows the Markdown you type, followed by how it looks.

- Press **Ctrl+E** to see the source of this page side by side with the result.
- This page is a copy that is not saved anywhere. Use **File → Save As** to keep your own copy, and feel free to
  experiment with it. Open the page again with **Help → Markdown and Mermaid showcase** (F1) to get a fresh copy.

**Contents**

- [Text and emphasis](#text-and-emphasis)
- [Headings](#headings)
- [Links](#links)
- [Images](#images)
- [Lists and tasks](#lists-and-tasks)
- [Quotes and alerts](#quotes-and-alerts)
- [Code](#code)
- [Tables](#tables)
- [Footnotes, abbreviations and definitions](#footnotes-abbreviations-and-definitions)
- [Emoji and special characters](#emoji-and-special-characters)
- [Math](#math)
- [Other extensions](#other-extensions)
- [Features only this app has](#features-only-this-app-has)
- [Mermaid diagrams](#mermaid-diagrams)

## Text and emphasis

```markdown
Normal text. A single line break in the source
is just a space. End a line with a backslash\
to force a new line.

*Italic* or _italic_, **bold** or __bold__, ***bold italic***,
~~strikethrough~~, ==highlighted==, ++inserted (underlined)++,
H~2~O for subscript and x^2^ for superscript.

`Inline code` and \*escaped\* characters that stay \*as they are\*.
```

Normal text. A single line break in the source
is just a space. End a line with a backslash\
to force a new line.

*Italic* or _italic_, **bold** or __bold__, ***bold italic***,
~~strikethrough~~, ==highlighted==, ++inserted (underlined)++,
H~2~O for subscript and x^2^ for superscript.

`Inline code` and \*escaped\* characters that stay \*as they are\*.

A line of three or more dashes, stars or underscores draws a horizontal rule:

```markdown
---
```

---

## Headings

```markdown
#### Heading level 4
##### Heading level 5
###### Heading level 6

Alternative style for level 1 and 2:

Level 2 heading
---------------

### Heading with its own link id {#my-own-id}
```

Levels 1 to 3 are used all over this page. Here are the smaller ones:

#### Heading level 4
##### Heading level 5
###### Heading level 6

Alternative style for level 1 and 2:

Level 2 heading
---------------

### Heading with its own link id {#my-own-id}

Every heading gets a link id made from its text in lower case, with spaces turned into dashes, for example
`#text-and-emphasis`. Add `{#some-id}` after the heading to choose the id yourself.

## Links

```markdown
[Inline link](https://commonmark.org) and [a link with a tooltip](https://commonmark.org "Hover over me").

[Reference link][markdown-guide], defined anywhere in the document.

[markdown-guide]: https://www.markdownguide.org

Plain addresses become links too: https://github.com and www.example.com,
<https://example.com/in/angle/brackets> and <someone@example.com>.

Jump within this page: [back to Headings](#headings) or [to my own id](#my-own-id).
```

[Inline link](https://commonmark.org) and [a link with a tooltip](https://commonmark.org "Hover over me").

[Reference link][markdown-guide], defined anywhere in the document.

[markdown-guide]: https://www.markdownguide.org

Plain addresses become links too: https://github.com and www.example.com,
<https://example.com/in/angle/brackets> and <someone@example.com>.

Jump within this page: [back to Headings](#headings) or [to my own id](#my-own-id).

How links are opened:

| Link target | What happens |
| ----------- | ------------ |
| `#heading-id` | Scrolls to that heading in the same document |
| `other.md` or `notes/other.md#a-heading` | Opens the Markdown file in this window (relative to the open file), and scrolls to the heading |
| Other local files, e.g. `report.pdf` | Asks first, then opens the file with its normal program |
| `http:`, `https:` and `mailto:` | Opens in your web browser or mail program |
| Any other kind of link | Not opened, for safety |

## Images

```markdown
![Alt text is shown if the picture cannot be loaded](https://commonmark.org/help/images/favicon.png "Tooltip")

![A picture next to the Markdown file](pictures/diagram.png)
```

![Alt text is shown if the picture cannot be loaded](https://commonmark.org/help/images/favicon.png "Tooltip")

![A picture next to the Markdown file](pictures/diagram.png)

Relative paths are read from the folder of the open file. This page is not saved in a folder, so the second
picture shows its alt text instead. Large pictures are shrunk to fit; small ones are never enlarged.

## Lists and tasks

```markdown
- Bullet list
- Second item
  - Nested item (indent two spaces)
    - Even deeper
* A star also starts a bullet

1. Numbered list
2. Second item
   1. Nested numbers
5. The number you type does not matter after the first one

3. A list can start at any number
4. Like this one

- [ ] A task that is not done
- [x] A task that is done
- [ ] Click a check box to tick it
```

- Bullet list
- Second item
  - Nested item (indent two spaces)
    - Even deeper
* A star also starts a bullet

1. Numbered list
2. Second item
   1. Nested numbers
5. The number you type does not matter after the first one

3. A list can start at any number
4. Like this one

- [ ] A task that is not done
- [x] A task that is done
- [ ] Click a check box to tick it

Clicking a check box changes `[ ]` to `[x]` in the text and saves the file at once (this page has no file,
so nothing is saved here). The todo list (**Ctrl+T**) uses the same kind of tasks.

## Quotes and alerts

```markdown
> A block quote.
> It can span several lines.
>
> > And quotes can be nested.
```

> A block quote.
> It can span several lines.
>
> > And quotes can be nested.

GitHub-style alerts are quotes with a type on the first line: `NOTE`, `TIP`, `IMPORTANT`, `WARNING` or `CAUTION`.

```markdown
> [!NOTE]
> Useful information that readers should know.

> [!TIP]
> Helpful advice for doing things better.

> [!IMPORTANT]
> Key information readers need.

> [!WARNING]
> Something that needs attention right away.

> [!CAUTION]
> Possible negative outcomes of an action.
```

> [!NOTE]
> Useful information that readers should know.

> [!TIP]
> Helpful advice for doing things better.

> [!IMPORTANT]
> Key information readers need.

> [!WARNING]
> Something that needs attention right away.

> [!CAUTION]
> Possible negative outcomes of an action.

## Code

Put the language name after the three backticks to get syntax colours. Every code block has a **Copy** button
in its header bar.

````markdown
```csharp
// C# with syntax colours
public record Book(string Title, int Pages);
var favourite = new Book("Markdown Basics", 120);
Console.WriteLine($"{favourite.Title} has {favourite.Pages} pages");
```
````

```csharp
// C# with syntax colours
public record Book(string Title, int Pages);
var favourite = new Book("Markdown Basics", 120);
Console.WriteLine($"{favourite.Title} has {favourite.Pages} pages");
```

```sql
-- SQL
SELECT customer.Name, COUNT(*) AS OrderCount
FROM Orders AS orders
JOIN Customers AS customer ON customer.Id = orders.CustomerId
WHERE orders.OrderDate >= '2026-01-01'
GROUP BY customer.Name;
```

```php
<?php
// PHP
$greeting = "Hello";
echo "{$greeting}, Markdown!";
```

```javascript
// JavaScript
const pageCount = [120, 80, 45].reduce((total, pages) => total + pages, 0);
console.log(`Total pages: ${pageCount}`);
```

```powershell
# PowerShell
Get-ChildItem -Path . -Filter *.md | Select-Object Name, Length
```

```xml
<!-- XML -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0-windows</TargetFramework></PropertyGroup>
</Project>
```

```json
{ "name": "Markdown Viewer", "diagrams": true, "version": 1 }
```

Coloured languages: `csharp` (or `cs`, `c#`), `sql`, `php`, `javascript`, `typescript`, `json`, `xml`, `html`,
`css`, `powershell`, `python`, `java`, `cpp`, `fsharp`, `vb.net`, `markdown`, `aspx`, `haskell`, `matlab`, `fortran`
and `koka`. Other languages (for example `yaml` or `bash`) and blocks without a language are shown in a code font
without colours:

```text
A block with no colours. Spacing    and    line breaks
are kept exactly as typed.
```

Lines indented by four spaces are a code block too:

    indented code block

## Tables

```markdown
| Left aligned | Centered | Right aligned |
| :----------- | :------: | ------------: |
| Apples       | Green    | 1.50          |
| Bananas      | Yellow   | 12.00         |
| **Bold** and `code` work in cells | | 100 |
```

| Left aligned | Centered | Right aligned |
| :----------- | :------: | ------------: |
| Apples       | Green    | 1.50          |
| Bananas      | Yellow   | 12.00         |
| **Bold** and `code` work in cells | | 100 |

Tip: **Tools → Table converter** (Ctrl+Shift+L) turns a table copied from Excel or Word into Markdown.
A cell with several lines (Alt+Enter in Excel) becomes a grid table, see below; choose *Write as: Pipe table* to get
`<br>` in a pipe table instead:

```markdown
| Name | Notes                     |
| ---- | ------------------------- |
| Todo | First line<br>Second line |
```

| Name | Notes                     |
| ---- | ------------------------- |
| Todo | First line<br>Second line |

Grid tables are drawn with `+`, `-` and `|`, and a cell can hold several lines. Lines that follow each other are
joined like a normal paragraph; a backslash at the end of a line keeps the line break (the table converter writes
it that way), and a cell can even hold a list:

```markdown
+---------+-----------------------+
| Name    | Notes                 |
+=========+=======================+
| Journal | Ctrl+J adds an entry  |
+---------+-----------------------+
| Todo    | Ctrl+Shift+T adds a   |
|         | task                  |
+---------+-----------------------+
| Address | Storgatan 1\          |
|         | 123 45 Stockholm      |
+---------+-----------------------+
| Steps   | Before you start:     |
|         | - save the file       |
|         | - close Excel         |
+---------+-----------------------+
```

+---------+-----------------------+
| Name    | Notes                 |
+=========+=======================+
| Journal | Ctrl+J adds an entry  |
+---------+-----------------------+
| Todo    | Ctrl+Shift+T adds a   |
|         | task                  |
+---------+-----------------------+
| Address | Storgatan 1\          |
|         | 123 45 Stockholm      |
+---------+-----------------------+
| Steps   | Before you start:     |
|         | - save the file       |
|         | - close Excel         |
+---------+-----------------------+

## Footnotes, abbreviations and definitions

```markdown
Markdown was created in 2004[^history]. Footnotes are numbered automatically[^second].

[^history]: By John Gruber, with help from Aaron Swartz.
[^second]: The footnotes are listed at the end of the document.

The HTML and CSS standards are kept by the W3C. Hover over the abbreviations.

*[HTML]: Hyper Text Markup Language
*[CSS]: Cascading Style Sheets
*[W3C]: World Wide Web Consortium

Bookshelf
:   A list of documents in the left panel.

Light board
:   A shelf of pictures that you can move, scale and rotate.
```

Markdown was created in 2004[^history]. Footnotes are numbered automatically[^second].

[^history]: By John Gruber, with help from Aaron Swartz.
[^second]: The footnotes are listed at the end of the document.

The HTML and CSS standards are kept by the W3C. Hover over the abbreviations.

*[HTML]: Hyper Text Markup Language
*[CSS]: Cascading Style Sheets
*[W3C]: World Wide Web Consortium

Bookshelf
:   A list of documents in the left panel.

Light board
:   A shelf of pictures that you can move, scale and rotate.

## Emoji and special characters

```markdown
Emoji codes: :smile: :thumbsup: :rocket: :warning: :heart: :coffee:
Smileys: :-) ;-) :-(

Characters: &copy; &trade; &rarr; &hearts; &nbsp;and arrows typed directly: → ← ✓
```

Emoji codes: :smile: :thumbsup: :rocket: :warning: :heart: :coffee:
Smileys: :-) ;-) :-(

Characters: &copy; &trade; &rarr; &hearts; &nbsp;and arrows typed directly: → ← ✓

## Math

Formulas are recognised and shown as their source text in a code style (they are not typeset).

```markdown
Inline: $E = mc^2$ and $a^2 + b^2 = c^2$

$$
\sum_{n=1}^{10} n = 55
$$
```

Inline: $E = mc^2$ and $a^2 + b^2 = c^2$

$$
\sum_{n=1}^{10} n = 55
$$

## Other extensions

These are understood by the app but have no special look: their text is shown as normal content.

```markdown
::: note
A custom container: everything between the ::: lines.
:::

""A citation"" in double quotes.

^^^
A figure body.
^^^ The figure caption

^^ A footer line.
```

::: note
A custom container: everything between the ::: lines.
:::

""A citation"" in double quotes.

^^^
A figure body.
^^^ The figure caption

^^ A footer line.

Raw HTML cannot be drawn without a web browser, so it is shown as greyed out source text (only `<br>` inside
a line works):

```markdown
<div style="color: red">This is HTML</div>

One line<br>and the next
```

<div style="color: red">This is HTML</div>

One line<br>and the next

## Features only this app has

| Feature | How to use it |
| ------- | ------------- |
| Copy button on code | Every code block has a **Copy** button in its header bar |
| Clickable tasks | Click a `- [ ]` check box: the file is changed and saved at once |
| Sort sections | Right-click a heading → sort the sections at that level A-Z, by date, by open tasks, or by hand. Ctrl+Z undoes it |
| Text macros | Type a trigger in the editor, for example `@1234` followed by a space, to get `[Task 1234](...)`. Set them up in **Tools → Macros** |
| Live preview | **Ctrl+E** shows the editor beside the page; the page follows as you type |
| Sync scrolling | In edit mode the editor and the page scroll together: scroll either one and the other shows the same place. Turn it off in **View → Sync scrolling of editor and preview** |
| Auto refresh | The open file is watched; changes from other programs show at once |
| Find | **Ctrl+F** finds text in this document, **Ctrl+Shift+F** searches all documents |
| Zoom | **Ctrl + mouse wheel** |
| Print and Word | **Ctrl+P** prints; **File → Export to Word** saves a .docx with diagrams as pictures |
| Table converter | **Ctrl+Shift+L**: paste cells from Excel or Word, get a Markdown table. Cells with several lines give a grid table; select a table first to edit and replace it |
| Todo list and journal | **Ctrl+T** / **Ctrl+Shift+T** for the todo list, **Ctrl+J** / **Ctrl+Shift+J** for the journal |
| Post-it and light boards | Show a bookshelf as post-it notes, or a folder of pictures as a light board |

## Mermaid diagrams

Every ` ```mermaid ` code block is drawn as a picture by the Mermaid library that is built into the exe
(version 12.3.0, shown under **Help → About**). Nothing is downloaded and the diagram text never leaves your computer.
If a diagram has a mistake, the app shows the code with the error message instead of the picture.

Each example below shows the source first and then the drawn diagram. Diagram types whose keyword ends in
`-beta` are new in Mermaid and their syntax may still change in later Mermaid versions.

### Flowchart

````markdown
```mermaid
flowchart LR
    Start([Start]) --> Question{Is it Markdown?}
    Question -- Yes --> View[Open it here]
    Question -- No --> Convert[[Table converter]]
    Convert --> View
    View --> Done((Done))
    View -.-> Print[/Print or Word export/]
```
````

```mermaid
flowchart LR
    Start([Start]) --> Question{Is it Markdown?}
    Question -- Yes --> View[Open it here]
    Question -- No --> Convert[[Table converter]]
    Convert --> View
    View --> Done((Done))
    View -.-> Print[/Print or Word export/]
```

Subgraphs, directions (`TB`, `TD`, `BT`, `LR`, `RL`) and styles:

````markdown
```mermaid
flowchart TB
    subgraph Client
        Browser --> App
    end
    subgraph Server
        Api[Web API] --> Database[(MariaDB)]
    end
    App ==> Api
    classDef important fill:#ffe9a8,stroke:#c99a00
    class Database important
```
````

```mermaid
flowchart TB
    subgraph Client
        Browser --> App
    end
    subgraph Server
        Api[Web API] --> Database[(MariaDB)]
    end
    App ==> Api
    classDef important fill:#ffe9a8,stroke:#c99a00
    class Database important
```

### Sequence diagram

````markdown
```mermaid
sequenceDiagram
    autonumber
    actor User
    participant App as Markdown Viewer
    participant Disk
    User->>App: Ctrl+O
    App->>Disk: Read file
    Disk-->>App: Markdown text
    alt File has diagrams
        App->>App: Draw with Mermaid
    else Plain text
        App->>App: Render directly
    end
    App-->>User: Shows the page
    Note over User,App: The file is watched for changes
```
````

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant App as Markdown Viewer
    participant Disk
    User->>App: Ctrl+O
    App->>Disk: Read file
    Disk-->>App: Markdown text
    alt File has diagrams
        App->>App: Draw with Mermaid
    else Plain text
        App->>App: Render directly
    end
    App-->>User: Shows the page
    Note over User,App: The file is watched for changes
```

### Class diagram

````markdown
```mermaid
classDiagram
    class Bookshelf {
        +string Name
        +List~BookshelfEntry~ Entries
        +AddFile(path)
    }
    class BookshelfEntry {
        +string FilePath
        +string DisplayName
    }
    class FolderShelf
    Bookshelf "1" *-- "many" BookshelfEntry : contains
    Bookshelf <|-- FolderShelf
```
````

```mermaid
classDiagram
    class Bookshelf {
        +string Name
        +List~BookshelfEntry~ Entries
        +AddFile(path)
    }
    class BookshelfEntry {
        +string FilePath
        +string DisplayName
    }
    class FolderShelf
    Bookshelf "1" *-- "many" BookshelfEntry : contains
    Bookshelf <|-- FolderShelf
```

### State diagram

````markdown
```mermaid
stateDiagram-v2
    [*] --> Viewing
    Viewing --> Editing : Ctrl+E
    Editing --> Viewing : Ctrl+E
    Editing --> Saved : Ctrl+S
    Saved --> Viewing
    state Editing {
        [*] --> Typing
        Typing --> Preview : pause
        Preview --> Typing
    }
    Viewing --> [*]
```
````

```mermaid
stateDiagram-v2
    [*] --> Viewing
    Viewing --> Editing : Ctrl+E
    Editing --> Viewing : Ctrl+E
    Editing --> Saved : Ctrl+S
    Saved --> Viewing
    state Editing {
        [*] --> Typing
        Typing --> Preview : pause
        Preview --> Typing
    }
    Viewing --> [*]
```

### Entity relationship diagram

````markdown
```mermaid
erDiagram
    CUSTOMER ||--o{ ORDER : places
    ORDER ||--|{ ORDER_LINE : contains
    PRODUCT ||--o{ ORDER_LINE : "ordered in"
    CUSTOMER {
        int Id PK
        string Name
        string Email
    }
    ORDER {
        int Id PK
        int CustomerId FK
        date OrderDate
    }
```
````

```mermaid
erDiagram
    CUSTOMER ||--o{ ORDER : places
    ORDER ||--|{ ORDER_LINE : contains
    PRODUCT ||--o{ ORDER_LINE : "ordered in"
    CUSTOMER {
        int Id PK
        string Name
        string Email
    }
    ORDER {
        int Id PK
        int CustomerId FK
        date OrderDate
    }
```

### User journey

````markdown
```mermaid
journey
    title Writing release notes
    section Draft
      Collect changes: 3: Developer
      Write text: 4: Developer
    section Review
      Read it through: 5: Reviewer
      Fix typos: 2: Developer, Reviewer
```
````

```mermaid
journey
    title Writing release notes
    section Draft
      Collect changes: 3: Developer
      Write text: 4: Developer
    section Review
      Read it through: 5: Reviewer
      Fix typos: 2: Developer, Reviewer
```

### Gantt chart

````markdown
```mermaid
gantt
    title Release plan
    dateFormat YYYY-MM-DD
    section Build
        Design        :done,    design, 2026-01-05, 5d
        Code          :active,  code, after design, 10d
    section Test
        Testing       :         test, after code, 5d
        Release       :milestone, after test, 0d
```
````

```mermaid
gantt
    title Release plan
    dateFormat YYYY-MM-DD
    section Build
        Design        :done,    design, 2026-01-05, 5d
        Code          :active,  code, after design, 10d
    section Test
        Testing       :         test, after code, 5d
        Release       :milestone, after test, 0d
```

### Pie chart

````markdown
```mermaid
pie showData
    title Time spent this week
    "Meetings" : 12
    "Coding" : 20
    "Reviews" : 6
    "Coffee" : 2
```
````

```mermaid
pie showData
    title Time spent this week
    "Meetings" : 12
    "Coding" : 20
    "Reviews" : 6
    "Coffee" : 2
```

### Quadrant chart

````markdown
```mermaid
quadrantChart
    title Effort and value of ideas
    x-axis Low effort --> High effort
    y-axis Low value --> High value
    quadrant-1 Plan carefully
    quadrant-2 Do it now
    quadrant-3 Maybe later
    quadrant-4 Skip
    Dark mode: [0.3, 0.8]
    Word export: [0.7, 0.75]
    New icon: [0.2, 0.25]
    Rewrite in C++: [0.9, 0.15]
```
````

```mermaid
quadrantChart
    title Effort and value of ideas
    x-axis Low effort --> High effort
    y-axis Low value --> High value
    quadrant-1 Plan carefully
    quadrant-2 Do it now
    quadrant-3 Maybe later
    quadrant-4 Skip
    Dark mode: [0.3, 0.8]
    Word export: [0.7, 0.75]
    New icon: [0.2, 0.25]
    Rewrite in C++: [0.9, 0.15]
```

### XY chart (bars and lines)

````markdown
```mermaid
xychart
    title "Documents opened per month"
    x-axis [Jan, Feb, Mar, Apr, May, Jun]
    y-axis "Documents" 0 --> 100
    bar [20, 35, 50, 45, 70, 90]
    line [20, 35, 50, 45, 70, 90]
```
````

```mermaid
xychart
    title "Documents opened per month"
    x-axis [Jan, Feb, Mar, Apr, May, Jun]
    y-axis "Documents" 0 --> 100
    bar [20, 35, 50, 45, 70, 90]
    line [20, 35, 50, 45, 70, 90]
```

### Requirement diagram

````markdown
```mermaid
requirementDiagram
    requirement offline_rendering {
        id: 1
        text: Diagrams render without internet.
        risk: low
        verifymethod: test
    }
    element mermaid_bundle {
        type: embedded resource
    }
    mermaid_bundle - satisfies -> offline_rendering
```
````

```mermaid
requirementDiagram
    requirement offline_rendering {
        id: 1
        text: Diagrams render without internet.
        risk: low
        verifymethod: test
    }
    element mermaid_bundle {
        type: embedded resource
    }
    mermaid_bundle - satisfies -> offline_rendering
```

### Git graph

````markdown
```mermaid
gitGraph
    commit id: "Initial"
    branch feature
    checkout feature
    commit id: "Add showcase"
    commit id: "Fix typo"
    checkout main
    merge feature tag: "v1.0.32"
    commit id: "Next"
```
````

```mermaid
gitGraph
    commit id: "Initial"
    branch feature
    checkout feature
    commit id: "Add showcase"
    commit id: "Fix typo"
    checkout main
    merge feature tag: "v1.0.32"
    commit id: "Next"
```

### C4 diagram

````markdown
```mermaid
C4Context
    title System context for Markdown Viewer
    Person(user, "User", "Reads and writes Markdown notes")
    System(viewer, "Markdown Viewer", "WPF desktop app")
    SystemDb_Ext(database, "SQL Server", "Source for query bookshelves")
    Rel(user, viewer, "Uses")
    Rel(viewer, database, "Runs read-only queries")
```
````

```mermaid
C4Context
    title System context for Markdown Viewer
    Person(user, "User", "Reads and writes Markdown notes")
    System(viewer, "Markdown Viewer", "WPF desktop app")
    SystemDb_Ext(database, "SQL Server", "Source for query bookshelves")
    Rel(user, viewer, "Uses")
    Rel(viewer, database, "Runs read-only queries")
```

### Mindmap

````markdown
```mermaid
mindmap
  root((Markdown Viewer))
    Reading
      Bookshelf
      Global search
    Writing
      Editor
      Macros
      Journal
    Boards
      Post-its
      Light boards
```
````

```mermaid
mindmap
  root((Markdown Viewer))
    Reading
      Bookshelf
      Global search
    Writing
      Editor
      Macros
      Journal
    Boards
      Post-its
      Light boards
```

### Timeline

````markdown
```mermaid
timeline
    title Markdown Viewer history
    November 2026 : First version : Mermaid diagrams : Bookshelf
    Mid November : Post-it boards : Journal
    December 2026 : Word export : About window : This showcase
```
````

```mermaid
timeline
    title Markdown Viewer history
    November 2026 : First version : Mermaid diagrams : Bookshelf
    Mid November : Post-it boards : Journal
    December 2026 : Word export : About window : This showcase
```

### Kanban board

````markdown
```mermaid
kanban
  todo[To do]
    task1[Write the spec]
    task2[Order coffee]
  doing[In progress]
    task3[Build the feature]
  done[Done]
    task4[Merge pull request]
```
````

```mermaid
kanban
  todo[To do]
    task1[Write the spec]
    task2[Order coffee]
  doing[In progress]
    task3[Build the feature]
  done[Done]
    task4[Merge pull request]
```

### Sankey diagram

````markdown
```mermaid
sankey
Salary,Rent,12000
Salary,Food,5000
Salary,Savings,6000
Salary,Fun,3000
Savings,Pension,2000
Savings,Holiday,4000
```
````

```mermaid
sankey
Salary,Rent,12000
Salary,Food,5000
Salary,Savings,6000
Salary,Fun,3000
Savings,Pension,2000
Savings,Holiday,4000
```

### Packet diagram

````markdown
```mermaid
packet
    title UDP header
    0-15: "Source port"
    16-31: "Destination port"
    32-47: "Length"
    48-63: "Checksum"
    64-95: "Data (variable length)"
```
````

```mermaid
packet
    title UDP header
    0-15: "Source port"
    16-31: "Destination port"
    32-47: "Length"
    48-63: "Checksum"
    64-95: "Data (variable length)"
```

### Block diagram

````markdown
```mermaid
block
    columns 3
    Input["Markdown file"] space Output["Rendered page"]
    space Parser["Markdig"] space
    Input --> Parser
    Parser --> Output
```
````

```mermaid
block
    columns 3
    Input["Markdown file"] space Output["Rendered page"]
    space Parser["Markdig"] space
    Input --> Parser
    Parser --> Output
```

### Architecture diagram

````markdown
```mermaid
architecture-beta
    group nas(server)[Synology NAS]
    service web(internet)[Web server] in nas
    service database(database)[MariaDB] in nas
    service files(disk)[Shared folder] in nas
    web:R -- L:database
    web:B -- T:files
```
````

```mermaid
architecture-beta
    group nas(server)[Synology NAS]
    service web(internet)[Web server] in nas
    service database(database)[MariaDB] in nas
    service files(disk)[Shared folder] in nas
    web:R -- L:database
    web:B -- T:files
```

### Radar chart

````markdown
```mermaid
radar-beta
    title Skills
    axis csharp["C#"], php["PHP"], sql["SQL"], css["CSS"], ops["Ops"]
    curve now["Today"]{5, 4, 4, 2, 3}
    curve goal["Goal"]{5, 4, 5, 4, 4}
    max 5
    min 0
```
````

```mermaid
radar-beta
    title Skills
    axis csharp["C#"], php["PHP"], sql["SQL"], css["CSS"], ops["Ops"]
    curve now["Today"]{5, 4, 4, 2, 3}
    curve goal["Goal"]{5, 4, 5, 4, 4}
    max 5
    min 0
```

### Treemap

````markdown
```mermaid
treemap-beta
"Disk usage"
    "Documents"
        "Notes": 40
        "Journal": 15
    "Pictures"
        "Light boards": 120
    "Backups": 60
```
````

```mermaid
treemap-beta
"Disk usage"
    "Documents"
        "Notes": 40
        "Journal": 15
    "Pictures"
        "Light boards": 120
    "Backups": 60
```

### Tree view (folders and files)

````markdown
```mermaid
treeView-beta
├── MarkdownViewer.exe
├── todo.md
├── journal.md
├── Trash/
└── Archive/
    └── todo-archive.md
```
````

```mermaid
treeView-beta
├── MarkdownViewer.exe
├── todo.md
├── journal.md
├── Trash/
└── Archive/
    └── todo-archive.md
```

### Ishikawa (fishbone) diagram

````markdown
```mermaid
ishikawa-beta
    Release was late
    People
        Holiday season
    Process
        Manual testing
        Late review
    Tools
        Slow build
```
````

```mermaid
ishikawa-beta
    Release was late
    People
        Holiday season
    Process
        Manual testing
        Late review
    Tools
        Slow build
```

### Venn diagram

````markdown
```mermaid
venn-beta
    title What makes a good feature
    set Useful
    set Simple
    set Fast
    union Useful,Simple["Loved"]
    union Useful,Fast["Productive"]
    union Useful,Simple,Fast["Ship it"]
```
````

```mermaid
venn-beta
    title What makes a good feature
    set Useful
    set Simple
    set Fast
    union Useful,Simple["Loved"]
    union Useful,Fast["Productive"]
    union Useful,Simple,Fast["Ship it"]
```

### Use case diagram

````markdown
```mermaid
usecase-beta
direction LR
actor Writer
actor Reader
systemBoundary "Markdown Viewer"
  Write("Write notes")
  Read("Read documents")
  Export("Export to Word")
end
Writer --> Write
Writer --> Export
Reader --> Read
```
````

```mermaid
usecase-beta
direction LR
actor Writer
actor Reader
systemBoundary "Markdown Viewer"
  Write("Write notes")
  Read("Read documents")
  Export("Export to Word")
end
Writer --> Write
Writer --> Export
Reader --> Read
```

### Wardley map

````markdown
```mermaid
wardley-beta
title Note taking
anchor User [0.95, 0.60]
component Notes [0.80, 0.55]
component Markdown [0.60, 0.75]
component Editor [0.45, 0.45]
component Disk [0.15, 0.90]
User -> Notes
Notes -> Markdown
Notes -> Editor
Editor -> Disk
evolve Editor 0.70
```
````

```mermaid
wardley-beta
title Note taking
anchor User [0.95, 0.60]
component Notes [0.80, 0.55]
component Markdown [0.60, 0.75]
component Editor [0.45, 0.45]
component Disk [0.15, 0.90]
User -> Notes
Notes -> Markdown
Notes -> Editor
Editor -> Disk
evolve Editor 0.70
```

### Cynefin framework

````markdown
```mermaid
cynefin-beta
  title Support tickets
  complex
    "Random crash"
  complicated
    "Slow query"
  clear
    "Password reset"
  chaotic
    "Server down"
  confusion
    "Unclear report"
```
````

```mermaid
cynefin-beta
  title Support tickets
  complex
    "Random crash"
  complicated
    "Slow query"
  clear
    "Password reset"
  chaotic
    "Server down"
  confusion
    "Unclear report"
```

### Railroad (syntax) diagrams

Four flavours: `railroad-ebnf-beta`, `railroad-abnf-beta`, `railroad-peg-beta` and `railroad-beta` (Mermaid's own building blocks).

````markdown
```mermaid
railroad-ebnf-beta
title "Task number macro"
macro = "@" , digit , { digit } ;
digit = "0" | "1" | "2" | "3" | "4" | "5" | "6" | "7" | "8" | "9" ;
```
````

```mermaid
railroad-ebnf-beta
title "Task number macro"
macro = "@" , digit , { digit } ;
digit = "0" | "1" | "2" | "3" | "4" | "5" | "6" | "7" | "8" | "9" ;
```

````markdown
```mermaid
railroad-beta
title "Markdown heading"
heading = sequence(oneOrMore(terminal("#")), terminal(" "), nonterminal("text")) ;
```
````

```mermaid
railroad-beta
title "Markdown heading"
heading = sequence(oneOrMore(terminal("#")), terminal(" "), nonterminal("text")) ;
```

### Event modeling

````markdown
```mermaid
eventmodeling
tf 01 ui TodoScreen
tf 02 cmd AddTask
tf 03 evt TaskAdded
tf 04 rmo TodoList
```
````

```mermaid
eventmodeling
tf 01 ui TodoScreen
tf 02 cmd AddTask
tf 03 evt TaskAdded
tf 04 rmo TodoList
```

### Agent flow

````markdown
```mermaid
agentflow-beta TB
  request["Feature request"]@{ shape: input }
  flow builder["Coding agent"]
    plan["Plan the change"]@{ shape: task }
    build["dotnet build"]@{ shape: tool }
    ok["Builds?"]@{ shape: decision }
    plan --> build --> ok
  end
  request --> builder
```
````

```mermaid
agentflow-beta TB
  request["Feature request"]@{ shape: input }
  flow builder["Coding agent"]
    plan["Plan the change"]@{ shape: task }
    build["dotnet build"]@{ shape: tool }
    ok["Builds?"]@{ shape: decision }
    plan --> build --> ok
  end
  request --> builder
```

### Swimlane diagram

````markdown
```mermaid
swimlane-beta LR
    subgraph Customer
        Order[Place order]
    end
    subgraph Shop
        Pack[Pack items] --> Ship[Ship]
    end
    Order --> Pack
```
````

```mermaid
swimlane-beta LR
    subgraph Customer
        Order[Place order]
    end
    subgraph Shop
        Pack[Pack items] --> Ship[Ship]
    end
    Order --> Pack
```

### Titles, themes and comments

Any diagram can start with a small settings header between `---` lines. Lines starting with `%%` are comments.
Themes: `default`, `neutral`, `dark`, `forest` and `base`.

````markdown
```mermaid
---
title: Same flowchart, forest theme
config:
  theme: forest
---
flowchart LR
    %% This line is a comment and is not drawn
    A[Idea] --> B[Draft] --> C[Done]
```
````

```mermaid
---
title: Same flowchart, forest theme
config:
  theme: forest
---
flowchart LR
    %% This line is a comment and is not drawn
    A[Idea] --> B[Draft] --> C[Done]
```

### Not shown here

- `info` only prints the Mermaid version; use **Help → About** instead.
- `zenuml` needs an extra plug-in that is not built into the app, so it shows as code with an error.
- `flowchart-elk` works too and takes the same text as `flowchart`.
