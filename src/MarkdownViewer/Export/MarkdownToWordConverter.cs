using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using MarkdownViewer.Rendering;
using Markdig.Extensions.Abbreviations;
using Markdig.Extensions.Alerts;
using Markdig.Extensions.Footnotes;
using Markdig.Extensions.Mathematics;
using Markdig.Extensions.Tables;
using Markdig.Extensions.TaskLists;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

// Aliases so the Markdig types do not collide with WPF types of the same name.
using MarkdownBlock = Markdig.Syntax.Block;
using MarkdownInline = Markdig.Syntax.Inlines.Inline;
using MarkdownTable = Markdig.Extensions.Tables.Table;
using MarkdownTableCell = Markdig.Extensions.Tables.TableCell;
using MarkdownTableRow = Markdig.Extensions.Tables.TableRow;
using WpfParagraph = System.Windows.Documents.Paragraph;
using WpfRun = System.Windows.Documents.Run;
using WpfLineBreak = System.Windows.Documents.LineBreak;

namespace MarkdownViewer.Export;

/// <summary>
/// Turns a parsed Markdown document into the body of a Word document (WordprocessingML, the XML inside a .docx).
///
/// It walks the same Markdig syntax tree the viewer renders, and writes Word paragraphs, runs, lists, tables,
/// hyperlinks and pictures. Styles (Heading 1-6, Quote, Source Code, ...) are defined in
/// <see cref="WordPackageWriter"/>, so the exported file uses real Word headings (navigation pane, table of contents).
///
/// The results that need waiting (Mermaid diagrams, downloaded images) come from a <see cref="WordExportResourceLoader"/>
/// that has already run, so the conversion itself is synchronous.
/// </summary>
public sealed class MarkdownToWordConverter
{
    /// <summary>Usable page width in twips (1/20 point): A4 (11906) minus 2.5 cm margins on both sides.</summary>
    public const int ContentWidthTwips = 11906 - 2 * WordPackageWriter.PageMarginTwips;

    /// <summary>English Metric Units per device-independent pixel (1/96 inch); Word measures pictures in EMU.</summary>
    private const long EmuPerPixel = 9525;

    /// <summary>EMU per twip.</summary>
    private const long EmuPerTwip = 635;

    /// <summary>Tallest a picture may be, so it always fits on one page (about 22 cm).</summary>
    private const long MaximumPictureHeightEmu = 22L * 360000;

    /// <summary>How far each list level (and each quote level) is indented, in twips (0.25 inch).</summary>
    private const int IndentStepTwips = 360;

    /// <summary>Numbering id for every bullet list (defined in numbering.xml by <see cref="WordPackageWriter"/>).</summary>
    public const int BulletNumberingId = 1;

    /// <summary>Matches an HTML line break tag such as &lt;br&gt;, &lt;br/&gt; or &lt;BR /&gt;.</summary>
    private static readonly Regex HtmlLineBreakPattern = new(@"^<br\s*/?>$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>The XML of the document body, built up while walking the document.</summary>
    private readonly StringBuilder bodyXml = new();

    /// <summary>Diagrams and images loaded beforehand.</summary>
    private readonly WordExportResourceLoader loadedResources;

    /// <summary>Resolves relative link targets against the Markdown file's folder, exactly as the viewer does.</summary>
    private readonly MarkdownFlowDocumentRenderer pathResolver;

    /// <summary>Bookmark names given to headings, keyed by the heading id that "#links" use.</summary>
    private readonly Dictionary<string, string> bookmarkNamesByHeadingId = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Relationship id of each external link target, so the same address is stored only once.</summary>
    private readonly Dictionary<string, string> hyperlinkRelationshipIdsByTarget = new(StringComparer.Ordinal);

    /// <summary>Relationship id of each embedded picture, keyed by the picture object, so repeated images are stored once.</summary>
    private readonly Dictionary<WordExportImage, string> pictureRelationshipIdsByImage = new(ReferenceEqualityComparer.Instance);

    /// <summary>Hyperlinks to write into document.xml.rels: (relationship id, target address).</summary>
    public List<(string RelationshipId, string TargetAddress)> HyperlinkRelationships { get; } = new();

    /// <summary>Pictures to store in word/media: (relationship id, file name inside the package, image).</summary>
    public List<(string RelationshipId, string MediaFileName, WordExportImage Image)> PictureRelationships { get; } = new();

    /// <summary>Numbered lists: each one gets its own numbering instance so it restarts at its own start number.</summary>
    public List<(int NumberingId, int ListLevel, int StartNumber)> NumberedListInstances { get; } = new();

    /// <summary>Next free relationship id number (rId1 to rId9 are reserved for styles, numbering and settings).</summary>
    private int nextRelationshipNumber = 10;

    /// <summary>Next free numbering id for numbered lists (1 is the shared bullet list).</summary>
    private int nextNumberingId = 2;

    /// <summary>Next free id for bookmarks and drawing objects (Word wants each to be unique).</summary>
    private int nextObjectId = 1;

    /// <summary>How deep we are inside lists (0 = not in a list), used for the list level of nested lists.</summary>
    private int listDepth;

    /// <summary>How far paragraphs are currently indented because of quotes and lists, in twips.</summary>
    private int currentLeftIndentTwips;

    /// <summary>Paragraph style used for normal text right now: "TableText" inside table cells, "Quote" inside quotes.</summary>
    private string? currentBodyStyleId;

    /// <summary>Numbering for the next paragraph only (the first paragraph of a list item gets the bullet or number).</summary>
    private (int NumberingId, int ListLevel)? pendingListNumbering;

    /// <summary>Text put in front of the next paragraph only (used for footnote numbers).</summary>
    private string? pendingParagraphPrefix;

    /// <summary>Creates a converter for one document.</summary>
    /// <param name="loadedResources">Mermaid diagrams and images, already loaded.</param>
    /// <param name="documentFolderPath">Folder of the Markdown file (for relative links), or null for unsaved text.</param>
    public MarkdownToWordConverter(WordExportResourceLoader loadedResources, string? documentFolderPath)
    {
        this.loadedResources = loadedResources;
        pathResolver = new MarkdownFlowDocumentRenderer(documentFolderPath, (_, _) => { });
    }

    /// <summary>True for fenced code blocks whose language is "mermaid" (```mermaid), same rule as the viewer.</summary>
    public static bool IsMermaidBlock(FencedCodeBlock fencedCodeBlock)
    {
        return string.Equals(fencedCodeBlock.Info?.Trim(), "mermaid", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The text of a code block, with its lines joined by "\n" (the same text the viewer draws diagrams from).</summary>
    public static string GetCodeText(LeafBlock codeBlock)
    {
        return string.Join("\n", codeBlock.Lines.Lines
            .Take(codeBlock.Lines.Count)
            .Select(codeLine => codeLine.Slice.ToString()));
    }

    /// <summary>
    /// Converts the whole document and returns the XML that goes inside &lt;w:body&gt; (without the section properties).
    /// After this call, <see cref="HyperlinkRelationships"/>, <see cref="PictureRelationships"/> and
    /// <see cref="NumberedListInstances"/> hold what the package writer needs.
    /// </summary>
    public string ConvertToBodyXml(MarkdownDocument parsedDocument)
    {
        // Give every heading a bookmark up front, so links that point further down the document also work.
        foreach (var headingBlock in parsedDocument.Descendants<HeadingBlock>())
        {
            string? headingId = headingBlock.GetAttributes().Id;
            if (!string.IsNullOrEmpty(headingId) && !bookmarkNamesByHeadingId.ContainsKey(headingId))
            {
                bookmarkNamesByHeadingId[headingId] = CreateBookmarkName(headingId, bookmarkNamesByHeadingId.Count + 1);
            }
        }

        WriteBlocks(parsedDocument);
        return bodyXml.ToString();
    }

    // ------------------------------------------------------------------
    // Blocks
    // ------------------------------------------------------------------

    /// <summary>Writes every child block of a Markdig container.</summary>
    private void WriteBlocks(ContainerBlock markdownContainer)
    {
        foreach (var markdownBlock in markdownContainer)
        {
            WriteBlock(markdownBlock);
        }
    }

    /// <summary>Writes a single Markdig block as Word paragraphs and tables.</summary>
    private void WriteBlock(MarkdownBlock markdownBlock)
    {
        switch (markdownBlock)
        {
            case HeadingBlock headingBlock:
                WriteHeading(headingBlock);
                break;

            case ParagraphBlock paragraphBlock:
                WriteInlineParagraph(paragraphBlock.Inline, new ParagraphFormat { StyleId = currentBodyStyleId });
                break;

            // Must come before CodeBlock: math blocks are a special kind of fenced code block.
            case MathBlock mathBlock:
                WriteCodeBlock(mathBlock, allowColouring: false);
                break;

            case FencedCodeBlock fencedCodeBlock when IsMermaidBlock(fencedCodeBlock):
                WriteMermaidDiagram(fencedCodeBlock);
                break;

            case CodeBlock codeBlock:
                WriteCodeBlock(codeBlock, allowColouring: true);
                break;

            case QuoteBlock quoteBlock:
                WriteQuote(quoteBlock);
                break;

            case ListBlock listBlock:
                WriteList(listBlock);
                break;

            case MarkdownTable markdownTable:
                WriteTable(markdownTable);
                break;

            case ThematicBreakBlock:
                WriteParagraphXml(new ParagraphFormat { StyleId = "HorizontalRule" }, string.Empty);
                break;

            case HtmlBlock htmlBlock:
                // Raw HTML cannot be shown in Word; like the viewer, show its source in a dimmed code style.
                WriteParagraphXml(new ParagraphFormat { StyleId = "HtmlSource" }, CreatePlainCodeRunsXml(GetCodeText(htmlBlock)));
                break;

            case FootnoteGroup footnoteGroup:
                WriteFootnotes(footnoteGroup);
                break;

            case LinkReferenceDefinitionGroup:
            case LinkReferenceDefinition:
                // [name]: url definitions are not shown.
                break;

            case ContainerBlock otherContainer:
                // Unknown containers (custom containers, definition lists, ...): write their content.
                WriteBlocks(otherContainer);
                break;

            case LeafBlock otherLeaf when otherLeaf.Inline != null:
                WriteInlineParagraph(otherLeaf.Inline, new ParagraphFormat { StyleId = currentBodyStyleId });
                break;
        }
    }

    /// <summary>Writes "# Heading" as a Word "Heading N" paragraph, with a bookmark so "#heading" links can jump to it.</summary>
    private void WriteHeading(HeadingBlock headingBlock)
    {
        int headingLevel = Math.Clamp(headingBlock.Level, 1, 6);
        var runsXml = new StringBuilder();
        AppendInlines(headingBlock.Inline, runsXml, RunFormat.Plain);

        string? headingId = headingBlock.GetAttributes().Id;
        if (!string.IsNullOrEmpty(headingId) && bookmarkNamesByHeadingId.TryGetValue(headingId, out var bookmarkName))
        {
            int bookmarkId = nextObjectId++;
            runsXml.Insert(0, $"<w:bookmarkStart w:id=\"{bookmarkId}\" w:name=\"{EscapeXml(bookmarkName)}\"/>");
            runsXml.Append($"<w:bookmarkEnd w:id=\"{bookmarkId}\"/>");
        }

        WriteParagraphXml(new ParagraphFormat { StyleId = $"Heading{headingLevel}" }, runsXml.ToString());
    }

    /// <summary>Writes a paragraph whose content is Markdown inlines (text, emphasis, links, images, ...).</summary>
    private void WriteInlineParagraph(ContainerInline? paragraphInlines, ParagraphFormat paragraphFormat)
    {
        var runsXml = new StringBuilder();

        // A footnote number in front of the first paragraph of a footnote.
        if (pendingParagraphPrefix != null)
        {
            AppendTextRun(runsXml, pendingParagraphPrefix, RunFormat.Plain with { Bold = true });
            pendingParagraphPrefix = null;
        }

        AppendInlines(paragraphInlines, runsXml, RunFormat.Plain);
        WriteParagraphXml(paragraphFormat, runsXml.ToString());
    }

    /// <summary>
    /// Writes a code block in the "Source Code" style. Languages the viewer colours (C#, SQL, JSON, ...) get the
    /// same colours in Word, taken from the viewer's own highlighter.
    /// </summary>
    private void WriteCodeBlock(LeafBlock codeBlock, bool allowColouring)
    {
        string codeText = GetCodeText(codeBlock);
        string runsXml = CreatePlainCodeRunsXml(codeText);

        if (allowColouring && codeBlock is FencedCodeBlock fencedCodeBlock)
        {
            var codeLanguage = CodeSyntaxHighlighter.FindLanguage(fencedCodeBlock.Info);
            var colouredParagraph = new WpfParagraph();
            if (codeLanguage != null && CodeSyntaxHighlighter.TryAppendHighlightedCode(colouredParagraph, codeText, codeLanguage))
            {
                runsXml = CreateRunsXmlFromColouredParagraph(colouredParagraph);
            }
        }

        WriteParagraphXml(new ParagraphFormat { StyleId = "SourceCode" }, runsXml);
    }

    /// <summary>
    /// Writes a ```mermaid block as a picture of the diagram. If the diagram could not be drawn, the code is written
    /// instead, followed by a short note saying why (the same fallback as the viewer).
    /// </summary>
    private void WriteMermaidDiagram(FencedCodeBlock mermaidBlock)
    {
        string diagramText = GetCodeText(mermaidBlock);
        loadedResources.MermaidOutcomesByDiagramText.TryGetValue(diagramText, out var renderOutcome);

        if (renderOutcome?.DiagramImage != null)
        {
            var diagramPicture = WordExportResourceLoader.CreateImageFromMermaidDiagram(renderOutcome.DiagramImage);
            string pictureXml = CreatePictureRunXml(diagramPicture, "Mermaid diagram");
            WriteParagraphXml(new ParagraphFormat { StyleId = "Diagram" }, pictureXml);
            return;
        }

        WriteCodeBlock(mermaidBlock, allowColouring: false);
        if (!string.IsNullOrWhiteSpace(diagramText))
        {
            string reasonText = renderOutcome?.ErrorMessage ?? "the diagram was not drawn";
            var noteRuns = new StringBuilder();
            AppendTextRun(noteRuns, $"The diagram could not be drawn: {reasonText}", RunFormat.Plain with { Italic = true, ColourHex = "B00020" });
            WriteParagraphXml(new ParagraphFormat { StyleId = currentBodyStyleId }, noteRuns.ToString());
        }
    }

    /// <summary>Writes a "> quote": its content in the "Quote" style, indented one step per quote level.</summary>
    private void WriteQuote(QuoteBlock quoteBlock)
    {
        string? previousBodyStyleId = currentBodyStyleId;
        currentLeftIndentTwips += IndentStepTwips;
        currentBodyStyleId = "Quote";

        // An alert ("> [!NOTE]") starts with its title in bold, e.g. "Note", like in the viewer.
        if (quoteBlock is AlertBlock alertBlock)
        {
            var titleRunsXml = new StringBuilder();
            AppendTextRun(titleRunsXml, AlertStyle.ForKind(alertBlock.Kind.ToString()).TitleText, RunFormat.Plain with { Bold = true });
            WriteParagraphXml(new ParagraphFormat { StyleId = currentBodyStyleId }, titleRunsXml.ToString());
        }

        WriteBlocks(quoteBlock);

        currentBodyStyleId = previousBodyStyleId;
        currentLeftIndentTwips -= IndentStepTwips;
    }

    /// <summary>
    /// Writes a bullet or numbered list. Every numbered list gets its own Word numbering instance, so it starts at
    /// its own number (e.g. "3." for a list that starts with 3) instead of continuing the previous list.
    /// </summary>
    private void WriteList(ListBlock listBlock)
    {
        int listLevel = Math.Min(listDepth, 8); // Word supports levels 0 to 8
        int numberingId = BulletNumberingId;
        if (listBlock.IsOrdered)
        {
            int startNumber = int.TryParse(listBlock.OrderedStart, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedStart)
                ? parsedStart
                : 1;
            numberingId = nextNumberingId++;
            NumberedListInstances.Add((numberingId, listLevel, startNumber));
        }

        listDepth++;
        currentLeftIndentTwips += 2 * IndentStepTwips;

        foreach (var listChild in listBlock)
        {
            if (listChild is not ListItemBlock listItem)
            {
                continue;
            }

            // A task item ("- [ ] text") shows its check box instead of a bullet, like the viewer.
            if (!IsTaskListItem(listItem))
            {
                pendingListNumbering = (numberingId, listLevel);
            }
            WriteBlocks(listItem);
            pendingListNumbering = null; // an empty item must not hand its bullet to the next paragraph
        }

        currentLeftIndentTwips -= 2 * IndentStepTwips;
        listDepth--;
    }

    /// <summary>True when a list item starts with a task check box ("- [ ]" or "- [x]").</summary>
    private static bool IsTaskListItem(ListItemBlock listItem)
    {
        return listItem.FirstOrDefault() is ParagraphBlock { Inline.FirstChild: TaskList };
    }

    /// <summary>
    /// Writes a pipe table: a header row (repeated on every page), cell borders, column alignment and
    /// cells that span several columns. The table fills the width of the page.
    /// </summary>
    private void WriteTable(MarkdownTable markdownTable)
    {
        // A list bullet never belongs inside a table cell (only happens for a list item that starts with a table).
        pendingListNumbering = null;

        int columnCount = Math.Max(1, markdownTable.ColumnDefinitions.Count);
        int tableWidthTwips = Math.Max(ContentWidthTwips / 3, ContentWidthTwips - currentLeftIndentTwips);
        int columnWidthTwips = tableWidthTwips / columnCount;

        bodyXml.Append("<w:tbl><w:tblPr><w:tblStyle w:val=\"MarkdownTable\"/>");
        bodyXml.Append($"<w:tblW w:w=\"{tableWidthTwips}\" w:type=\"dxa\"/>");
        if (currentLeftIndentTwips > 0)
        {
            bodyXml.Append($"<w:tblInd w:w=\"{currentLeftIndentTwips}\" w:type=\"dxa\"/>");
        }
        bodyXml.Append("<w:tblLook w:val=\"04A0\" w:firstRow=\"1\" w:lastRow=\"0\" w:firstColumn=\"0\" w:lastColumn=\"0\" w:noHBand=\"0\" w:noVBand=\"1\"/>");
        bodyXml.Append("</w:tblPr><w:tblGrid>");
        for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
        {
            bodyXml.Append($"<w:gridCol w:w=\"{columnWidthTwips}\"/>");
        }
        bodyXml.Append("</w:tblGrid>");

        // Cell paragraphs use the compact "TableText" style; lists and quotes do not continue into the table.
        string? previousBodyStyleId = currentBodyStyleId;
        int previousLeftIndentTwips = currentLeftIndentTwips;
        currentBodyStyleId = "TableText";
        currentLeftIndentTwips = 0;

        int bodyRowNumber = 0;
        foreach (var markdownRow in markdownTable.OfType<MarkdownTableRow>())
        {
            bodyXml.Append("<w:tr>");
            if (markdownRow.IsHeader)
            {
                // Repeat the header row at the top of every page the table runs over.
                bodyXml.Append("<w:trPr><w:tblHeader/></w:trPr>");
            }

            // Header cells get a grey background; every second body row a light stripe, like the viewer.
            string? cellFillHex = markdownRow.IsHeader ? "EAEEF2" : (bodyRowNumber % 2 == 1 ? "F6F8FA" : null);
            if (!markdownRow.IsHeader)
            {
                bodyRowNumber++;
            }

            int usedColumns = 0;
            foreach (var markdownCell in markdownRow.OfType<MarkdownTableCell>())
            {
                int columnSpan = Math.Clamp(markdownCell.ColumnSpan, 1, Math.Max(1, columnCount - usedColumns));
                if (usedColumns >= columnCount)
                {
                    break; // more cells than columns: Word would reject the table, so the extra cells are dropped
                }
                WriteTableCell(markdownTable, markdownCell, columnSpan, columnWidthTwips, cellFillHex, markdownRow.IsHeader);
                usedColumns += columnSpan;
            }

            // Short rows are filled up with empty cells, because Word needs every row to cover the whole grid.
            for (; usedColumns < columnCount; usedColumns++)
            {
                bodyXml.Append($"<w:tc><w:tcPr><w:tcW w:w=\"{columnWidthTwips}\" w:type=\"dxa\"/>{CreateCellShadingXml(cellFillHex)}</w:tcPr>");
                bodyXml.Append("<w:p><w:pPr><w:pStyle w:val=\"TableText\"/></w:pPr></w:p></w:tc>");
            }
            bodyXml.Append("</w:tr>");
        }
        bodyXml.Append("</w:tbl>");

        currentBodyStyleId = previousBodyStyleId;
        currentLeftIndentTwips = previousLeftIndentTwips;

        // A small empty paragraph after the table gives some space and keeps two tables in a row from merging.
        WriteParagraphXml(new ParagraphFormat { StyleId = "TableSpacer" }, string.Empty);
    }

    /// <summary>Writes one table cell with its alignment, span and background.</summary>
    private void WriteTableCell(MarkdownTable markdownTable, MarkdownTableCell markdownCell, int columnSpan, int columnWidthTwips, string? cellFillHex, bool isHeaderCell)
    {
        bodyXml.Append($"<w:tc><w:tcPr><w:tcW w:w=\"{columnWidthTwips * columnSpan}\" w:type=\"dxa\"/>");
        if (columnSpan > 1)
        {
            bodyXml.Append($"<w:gridSpan w:val=\"{columnSpan}\"/>");
        }
        bodyXml.Append(CreateCellShadingXml(cellFillHex));
        bodyXml.Append("</w:tcPr>");

        // The column alignment from the header line (:--, :-:, --:).
        string? cellAlignment = null;
        int columnIndex = markdownCell.ColumnIndex;
        if (columnIndex >= 0 && columnIndex < markdownTable.ColumnDefinitions.Count)
        {
            cellAlignment = markdownTable.ColumnDefinitions[columnIndex].Alignment switch
            {
                TableColumnAlign.Center => "center",
                TableColumnAlign.Right => "right",
                _ => null,
            };
        }

        int cellStartLength = bodyXml.Length;
        foreach (var cellBlock in markdownCell)
        {
            if (cellBlock is ParagraphBlock cellParagraph)
            {
                var runsXml = new StringBuilder();
                AppendInlines(cellParagraph.Inline, runsXml, RunFormat.Plain with { Bold = isHeaderCell });
                WriteParagraphXml(new ParagraphFormat { StyleId = "TableText", Alignment = cellAlignment }, runsXml.ToString());
            }
            else
            {
                WriteBlock(cellBlock);
            }
        }

        // Word requires every cell to end with a paragraph.
        bool cellEndsWithParagraph = bodyXml.Length > cellStartLength && bodyXml.ToString(bodyXml.Length - 6, 6) == "</w:p>";
        if (!cellEndsWithParagraph)
        {
            bodyXml.Append("<w:p><w:pPr><w:pStyle w:val=\"TableText\"/></w:pPr></w:p>");
        }
        bodyXml.Append("</w:tc>");
    }

    /// <summary>The background colour of a table cell, or nothing for a white cell.</summary>
    private static string CreateCellShadingXml(string? cellFillHex)
    {
        return cellFillHex == null ? string.Empty : $"<w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"{cellFillHex}\"/>";
    }

    /// <summary>
    /// Writes the footnotes Markdig collects at the end of the document: a "Footnotes" line, then each footnote
    /// with its number in front, in a smaller grey style.
    /// </summary>
    private void WriteFootnotes(FootnoteGroup footnoteGroup)
    {
        WriteParagraphXml(new ParagraphFormat { StyleId = "HorizontalRule" }, string.Empty);

        string? previousBodyStyleId = currentBodyStyleId;
        currentBodyStyleId = "FootnoteText";
        foreach (var footnote in footnoteGroup.OfType<Footnote>())
        {
            pendingParagraphPrefix = $"{footnote.Order}. ";
            WriteBlocks(footnote);
            pendingParagraphPrefix = null;
        }
        currentBodyStyleId = previousBodyStyleId;
    }

    /// <summary>
    /// Writes one &lt;w:p&gt;. Adds the pending list bullet/number (first paragraph of a list item) and the current
    /// indentation from lists and quotes.
    /// </summary>
    private void WriteParagraphXml(ParagraphFormat paragraphFormat, string runsXml)
    {
        var paragraphProperties = new StringBuilder();
        if (paragraphFormat.StyleId != null)
        {
            paragraphProperties.Append($"<w:pStyle w:val=\"{paragraphFormat.StyleId}\"/>");
        }

        // Only a list item's first paragraph shows the bullet or number; the rest of the item lines up with its text.
        bool hasListNumbering = false;
        if (pendingListNumbering is { } listNumbering && paragraphFormat.StyleId is not ("HorizontalRule" or "TableSpacer"))
        {
            paragraphProperties.Append($"<w:numPr><w:ilvl w:val=\"{listNumbering.ListLevel}\"/><w:numId w:val=\"{listNumbering.NumberingId}\"/></w:numPr>");
            pendingListNumbering = null;
            hasListNumbering = true;
        }

        // Indentation from enclosing lists and quotes. Numbered paragraphs hang the bullet to the left of the text.
        if (currentLeftIndentTwips > 0)
        {
            string hangingIndent = hasListNumbering ? $" w:hanging=\"{IndentStepTwips}\"" : string.Empty;
            paragraphProperties.Append($"<w:ind w:left=\"{currentLeftIndentTwips}\"{hangingIndent}/>");
        }

        if (paragraphFormat.Alignment != null)
        {
            paragraphProperties.Append($"<w:jc w:val=\"{paragraphFormat.Alignment}\"/>");
        }

        bodyXml.Append("<w:p>");
        if (paragraphProperties.Length > 0)
        {
            bodyXml.Append("<w:pPr>").Append(paragraphProperties).Append("</w:pPr>");
        }
        bodyXml.Append(runsXml);
        bodyXml.Append("</w:p>");
    }

    // ------------------------------------------------------------------
    // Inlines
    // ------------------------------------------------------------------

    /// <summary>Writes every inline of a container (a paragraph, a link's text, an emphasis, ...).</summary>
    private void AppendInlines(ContainerInline? markdownContainer, StringBuilder runsXml, RunFormat runFormat)
    {
        if (markdownContainer == null)
        {
            return;
        }

        foreach (var markdownInline in markdownContainer)
        {
            AppendInline(markdownInline, runsXml, runFormat);
        }
    }

    /// <summary>Writes one Markdig inline as Word runs, hyperlinks or pictures.</summary>
    private void AppendInline(MarkdownInline markdownInline, StringBuilder runsXml, RunFormat runFormat)
    {
        switch (markdownInline)
        {
            case LiteralInline literalInline:
                AppendTextRun(runsXml, literalInline.Content.ToString(), runFormat);
                break;

            case EmphasisInline emphasisInline:
                AppendInlines(emphasisInline, runsXml, ApplyEmphasis(emphasisInline, runFormat));
                break;

            case CodeInline codeInline:
                AppendTextRun(runsXml, codeInline.Content, runFormat with { IsCode = true });
                break;

            case MathInline mathInline:
                AppendTextRun(runsXml, mathInline.Content.ToString(), runFormat with { IsCode = true });
                break;

            case LinkInline { IsImage: true } imageInline:
                AppendImage(imageInline, runsXml, runFormat);
                break;

            case LinkInline linkInline:
                AppendHyperlink(linkInline.Url ?? string.Empty, runsXml, runFormat,
                    linkRunsXml => AppendInlines(linkInline, linkRunsXml, runFormat with { IsLink = true }));
                break;

            case AutolinkInline autolinkInline:
                string autolinkTarget = autolinkInline.IsEmail ? "mailto:" + autolinkInline.Url : autolinkInline.Url;
                AppendHyperlink(autolinkTarget, runsXml, runFormat,
                    linkRunsXml => AppendTextRun(linkRunsXml, autolinkInline.Url, runFormat with { IsLink = true }));
                break;

            case LineBreakInline lineBreakInline:
                // A hard break (two spaces or a backslash at the end of the line) starts a new line;
                // a soft break (a plain line end inside a paragraph) is just a space, as in the viewer.
                if (lineBreakInline.IsHard)
                {
                    runsXml.Append("<w:r><w:br/></w:r>");
                }
                else
                {
                    AppendTextRun(runsXml, " ", runFormat);
                }
                break;

            case HtmlEntityInline htmlEntityInline:
                AppendTextRun(runsXml, htmlEntityInline.Transcoded.ToString(), runFormat);
                break;

            case HtmlInline htmlInline:
                // Only <br> means something in Word; other inline tags are left out and their text kept.
                if (HtmlLineBreakPattern.IsMatch(htmlInline.Tag.Trim()))
                {
                    runsXml.Append("<w:r><w:br/></w:r>");
                }
                break;

            case TaskList taskListInline:
                // Ballot box characters look like the viewer's check boxes and survive copying and printing.
                AppendTextRun(runsXml, taskListInline.Checked ? "☒ " : "☐ ", runFormat with { FontName = "Segoe UI Symbol" });
                break;

            case FootnoteLink { IsBackLink: true }:
                // The "back to text" arrows of footnotes make no sense on paper.
                break;

            case FootnoteLink footnoteLink:
                AppendTextRun(runsXml, $"[{footnoteLink.Footnote.Order}]", runFormat with { Superscript = true });
                break;

            case AbbreviationInline abbreviationInline:
                // "*[HTML]: ..." abbreviations: keep the abbreviated word itself.
                AppendTextRun(runsXml, abbreviationInline.Abbreviation.Label ?? string.Empty, runFormat);
                break;

            case ContainerInline otherContainer:
                AppendInlines(otherContainer, runsXml, runFormat);
                break;
        }
    }

    /// <summary>
    /// Adds the formatting of an emphasis to the run format: *italic*, **bold**, ~~strikethrough~~, ~sub~, ^super^,
    /// ==marked== and ++inserted++ (the same mapping as the viewer).
    /// </summary>
    private static RunFormat ApplyEmphasis(EmphasisInline emphasisInline, RunFormat runFormat)
    {
        return emphasisInline.DelimiterChar switch
        {
            '*' or '_' when emphasisInline.DelimiterCount >= 2 => runFormat with { Bold = true },
            '*' or '_' => runFormat with { Italic = true },
            '~' when emphasisInline.DelimiterCount >= 2 => runFormat with { Strikethrough = true },
            '~' => runFormat with { Subscript = true },
            '^' => runFormat with { Superscript = true },
            '=' => runFormat with { Highlight = true },
            '+' => runFormat with { Underline = true },
            _ => runFormat,
        };
    }

    /// <summary>
    /// Writes a hyperlink around the runs that <paramref name="appendLinkText"/> produces.
    /// "#heading" links jump to the heading's bookmark; web, mail and file links open outside Word.
    /// A link that cannot be resolved is written as plain text.
    /// </summary>
    private void AppendHyperlink(string linkTarget, StringBuilder runsXml, RunFormat runFormat, Action<StringBuilder> appendLinkText)
    {
        var linkRunsXml = new StringBuilder();
        appendLinkText(linkRunsXml);
        if (linkRunsXml.Length == 0)
        {
            // "[](url)" has no text to click on, so the address itself is shown.
            AppendTextRun(linkRunsXml, linkTarget, runFormat with { IsLink = true });
        }

        // Link to a heading in the same document.
        if (linkTarget.StartsWith('#'))
        {
            if (bookmarkNamesByHeadingId.TryGetValue(linkTarget[1..], out var bookmarkName))
            {
                runsXml.Append($"<w:hyperlink w:anchor=\"{EscapeXml(bookmarkName)}\" w:history=\"1\">").Append(linkRunsXml).Append("</w:hyperlink>");
            }
            else
            {
                runsXml.Append(linkRunsXml);
            }
            return;
        }

        // Absolute addresses are kept as written; relative paths become full file:/// addresses next to the Markdown file.
        string? externalAddress = Uri.TryCreate(linkTarget, UriKind.Absolute, out var absoluteUri)
            ? absoluteUri.AbsoluteUri
            : pathResolver.ResolveUri(linkTarget)?.AbsoluteUri;
        if (externalAddress == null)
        {
            runsXml.Append(linkRunsXml);
            return;
        }

        if (!hyperlinkRelationshipIdsByTarget.TryGetValue(externalAddress, out var relationshipId))
        {
            relationshipId = $"rId{nextRelationshipNumber++}";
            hyperlinkRelationshipIdsByTarget[externalAddress] = relationshipId;
            HyperlinkRelationships.Add((relationshipId, externalAddress));
        }
        runsXml.Append($"<w:hyperlink r:id=\"{relationshipId}\" w:history=\"1\">").Append(linkRunsXml).Append("</w:hyperlink>");
    }

    /// <summary>Writes ![alt](image) as an embedded picture, or "[image: alt]" in italics when it could not be loaded.</summary>
    private void AppendImage(LinkInline imageInline, StringBuilder runsXml, RunFormat runFormat)
    {
        string altText = string.Concat(imageInline.Descendants<LiteralInline>().Select(literal => literal.Content.ToString()));
        string imageSource = imageInline.Url ?? string.Empty;

        if (loadedResources.ImagesBySource.TryGetValue(imageSource, out var loadedImage) && loadedImage != null)
        {
            runsXml.Append(CreatePictureRunXml(loadedImage, altText));
            return;
        }

        string fallbackText = $"[image: {(string.IsNullOrWhiteSpace(altText) ? imageSource : altText)}]";
        AppendTextRun(runsXml, fallbackText, runFormat with { Italic = true, ColourHex = "6A737D" });
    }

    /// <summary>
    /// Creates a run holding a picture, sized like on screen but shrunk to fit the page (never enlarged).
    /// </summary>
    private string CreatePictureRunXml(WordExportImage pictureImage, string descriptionText)
    {
        if (!pictureRelationshipIdsByImage.TryGetValue(pictureImage, out var relationshipId))
        {
            relationshipId = $"rId{nextRelationshipNumber++}";
            pictureRelationshipIdsByImage[pictureImage] = relationshipId;
            string mediaFileName = $"image{PictureRelationships.Count + 1}.{pictureImage.FileExtension}";
            PictureRelationships.Add((relationshipId, mediaFileName, pictureImage));
        }

        // Natural size in EMU, then scaled down (keeping the aspect ratio) to the free width and a page's height.
        long naturalWidthEmu = Math.Max(1, (long)Math.Round(pictureImage.DisplayWidth * EmuPerPixel));
        long naturalHeightEmu = Math.Max(1, (long)Math.Round(pictureImage.DisplayHeight * EmuPerPixel));
        long availableWidthEmu = (long)Math.Max(ContentWidthTwips / 3, ContentWidthTwips - currentLeftIndentTwips) * EmuPerTwip;
        double shrinkFactor = Math.Min(1.0, Math.Min(
            (double)availableWidthEmu / naturalWidthEmu,
            (double)MaximumPictureHeightEmu / naturalHeightEmu));
        long pictureWidthEmu = Math.Max(1, (long)(naturalWidthEmu * shrinkFactor));
        long pictureHeightEmu = Math.Max(1, (long)(naturalHeightEmu * shrinkFactor));

        int drawingId = nextObjectId++;
        string escapedDescription = EscapeXml(descriptionText);
        return "<w:r><w:drawing>"
            + "<wp:inline distT=\"0\" distB=\"0\" distL=\"0\" distR=\"0\">"
            + $"<wp:extent cx=\"{pictureWidthEmu}\" cy=\"{pictureHeightEmu}\"/>"
            + "<wp:effectExtent l=\"0\" t=\"0\" r=\"0\" b=\"0\"/>"
            + $"<wp:docPr id=\"{drawingId}\" name=\"Picture {drawingId}\" descr=\"{escapedDescription}\"/>"
            + "<wp:cNvGraphicFramePr><a:graphicFrameLocks noChangeAspect=\"1\"/></wp:cNvGraphicFramePr>"
            + "<a:graphic><a:graphicData uri=\"http://schemas.openxmlformats.org/drawingml/2006/picture\">"
            + "<pic:pic>"
            + $"<pic:nvPicPr><pic:cNvPr id=\"{drawingId}\" name=\"Picture {drawingId}\" descr=\"{escapedDescription}\"/><pic:cNvPicPr/></pic:nvPicPr>"
            + $"<pic:blipFill><a:blip r:embed=\"{relationshipId}\"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill>"
            + "<pic:spPr>"
            + $"<a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"{pictureWidthEmu}\" cy=\"{pictureHeightEmu}\"/></a:xfrm>"
            + "<a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom>"
            + "</pic:spPr>"
            + "</pic:pic>"
            + "</a:graphicData></a:graphic>"
            + "</wp:inline>"
            + "</w:drawing></w:r>";
    }

    // ------------------------------------------------------------------
    // Runs
    // ------------------------------------------------------------------

    /// <summary>
    /// Writes text as one or more runs with the given formatting. Tabs become Word tabs and line breaks
    /// become Word line breaks, so code keeps its layout.
    /// </summary>
    private static void AppendTextRun(StringBuilder runsXml, string text, RunFormat runFormat)
    {
        if (text.Length == 0)
        {
            return;
        }

        runsXml.Append("<w:r>");
        string runProperties = CreateRunPropertiesXml(runFormat);
        if (runProperties.Length > 0)
        {
            runsXml.Append("<w:rPr>").Append(runProperties).Append("</w:rPr>");
        }

        // Split on tabs and line breaks; everything in between is a <w:t> text element.
        var pendingText = new StringBuilder();
        void FlushPendingText()
        {
            if (pendingText.Length > 0)
            {
                runsXml.Append("<w:t xml:space=\"preserve\">").Append(EscapeXml(pendingText.ToString())).Append("</w:t>");
                pendingText.Clear();
            }
        }

        foreach (char textCharacter in text)
        {
            switch (textCharacter)
            {
                case '\t':
                    FlushPendingText();
                    runsXml.Append("<w:tab/>");
                    break;
                case '\n':
                    FlushPendingText();
                    runsXml.Append("<w:br/>");
                    break;
                case '\r':
                    break; // part of a Windows line end; the '\n' does the work
                default:
                    pendingText.Append(textCharacter);
                    break;
            }
        }
        FlushPendingText();
        runsXml.Append("</w:r>");
    }

    /// <summary>Builds the &lt;w:rPr&gt; content for a run format, in the element order Word's schema requires.</summary>
    private static string CreateRunPropertiesXml(RunFormat runFormat)
    {
        var runProperties = new StringBuilder();
        if (runFormat.IsLink)
        {
            runProperties.Append("<w:rStyle w:val=\"Hyperlink\"/>");
        }
        else if (runFormat.IsCode)
        {
            runProperties.Append("<w:rStyle w:val=\"InlineCode\"/>");
        }
        if (runFormat.FontName != null)
        {
            string escapedFontName = EscapeXml(runFormat.FontName);
            runProperties.Append($"<w:rFonts w:ascii=\"{escapedFontName}\" w:hAnsi=\"{escapedFontName}\" w:cs=\"{escapedFontName}\"/>");
        }
        if (runFormat.Bold)
        {
            runProperties.Append("<w:b/><w:bCs/>");
        }
        if (runFormat.Italic)
        {
            runProperties.Append("<w:i/><w:iCs/>");
        }
        if (runFormat.Strikethrough)
        {
            runProperties.Append("<w:strike/>");
        }
        if (runFormat.ColourHex != null)
        {
            runProperties.Append($"<w:color w:val=\"{runFormat.ColourHex}\"/>");
        }
        if (runFormat.Highlight)
        {
            runProperties.Append("<w:highlight w:val=\"yellow\"/>");
        }
        if (runFormat.Underline)
        {
            runProperties.Append("<w:u w:val=\"single\"/>");
        }
        if (runFormat.Superscript)
        {
            runProperties.Append("<w:vertAlign w:val=\"superscript\"/>");
        }
        else if (runFormat.Subscript)
        {
            runProperties.Append("<w:vertAlign w:val=\"subscript\"/>");
        }
        return runProperties.ToString();
    }

    /// <summary>Code text as plain runs (the paragraph's "Source Code" style supplies the font and box).</summary>
    private static string CreatePlainCodeRunsXml(string codeText)
    {
        var runsXml = new StringBuilder();
        AppendTextRun(runsXml, codeText, RunFormat.Plain);
        return runsXml.ToString();
    }

    /// <summary>
    /// Converts the coloured WPF runs made by the viewer's <see cref="CodeSyntaxHighlighter"/> into Word runs,
    /// keeping each run's colour, bold and italic.
    /// </summary>
    private static string CreateRunsXmlFromColouredParagraph(WpfParagraph colouredParagraph)
    {
        var runsXml = new StringBuilder();
        foreach (var colouredInline in colouredParagraph.Inlines)
        {
            if (colouredInline is WpfLineBreak)
            {
                runsXml.Append("<w:r><w:br/></w:r>");
                continue;
            }
            if (colouredInline is not WpfRun colouredRun)
            {
                continue;
            }

            // Only colours the highlighter set itself count; the rest keep the style's text colour.
            string? colourHex = null;
            if (colouredRun.ReadLocalValue(System.Windows.Documents.TextElement.ForegroundProperty) is SolidColorBrush runBrush)
            {
                colourHex = $"{runBrush.Color.R:X2}{runBrush.Color.G:X2}{runBrush.Color.B:X2}";
            }
            var runFormat = RunFormat.Plain with
            {
                ColourHex = colourHex,
                Bold = colouredRun.FontWeight == FontWeights.Bold,
                Italic = colouredRun.FontStyle == FontStyles.Italic,
            };
            AppendTextRun(runsXml, colouredRun.Text, runFormat);
        }
        return runsXml.ToString();
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    /// <summary>
    /// Makes a Word bookmark name from a heading id. Word allows letters, digits and underscores, at most 40
    /// characters; the leading underscore hides the bookmark from Word's bookmark list.
    /// </summary>
    private static string CreateBookmarkName(string headingId, int headingNumber)
    {
        var nameBuilder = new StringBuilder("_md");
        nameBuilder.Append(headingNumber.ToString(CultureInfo.InvariantCulture)).Append('_');
        foreach (char idCharacter in headingId)
        {
            nameBuilder.Append(char.IsAsciiLetterOrDigit(idCharacter) ? idCharacter : '_');
        }
        return nameBuilder.Length > 40 ? nameBuilder.ToString(0, 40) : nameBuilder.ToString();
    }

    /// <summary>
    /// Escapes text for use in XML content or attributes, and drops characters XML does not allow at all
    /// (control characters other than tab and line breaks), which would otherwise make Word refuse the file.
    /// </summary>
    public static string EscapeXml(string text)
    {
        var escapedText = new StringBuilder(text.Length);
        foreach (char textCharacter in text)
        {
            switch (textCharacter)
            {
                case '&': escapedText.Append("&amp;"); break;
                case '<': escapedText.Append("&lt;"); break;
                case '>': escapedText.Append("&gt;"); break;
                case '"': escapedText.Append("&quot;"); break;
                case '\'': escapedText.Append("&apos;"); break;
                case '\t' or '\n' or '\r':
                    escapedText.Append(textCharacter);
                    break;
                default:
                    bool isForbiddenCharacter = textCharacter < 0x20 || textCharacter == '￾' || textCharacter == '￿';
                    if (!isForbiddenCharacter)
                    {
                        escapedText.Append(textCharacter);
                    }
                    break;
            }
        }
        return escapedText.ToString();
    }

    /// <summary>Paragraph settings for <see cref="WriteParagraphXml"/>.</summary>
    private sealed class ParagraphFormat
    {
        /// <summary>Word paragraph style id (e.g. "Heading1", "SourceCode"), or null for the Normal style.</summary>
        public string? StyleId { get; init; }

        /// <summary>"center" or "right", or null for left aligned.</summary>
        public string? Alignment { get; init; }
    }

    /// <summary>The character formatting that is built up while walking nested inlines (bold inside a link, ...).</summary>
    private readonly record struct RunFormat(
        bool Bold,
        bool Italic,
        bool Strikethrough,
        bool Underline,
        bool Superscript,
        bool Subscript,
        bool Highlight,
        bool IsCode,
        bool IsLink,
        string? ColourHex,
        string? FontName)
    {
        /// <summary>No formatting at all.</summary>
        public static RunFormat Plain => default;
    }
}
