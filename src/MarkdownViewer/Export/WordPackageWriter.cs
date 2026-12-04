using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace MarkdownViewer.Export;

/// <summary>
/// Writes a .docx file. A .docx is a zip file with a few XML parts (the document, its styles, list numbering,
/// settings, and links between them) plus the pictures. This class writes those parts with the built-in
/// <see cref="ZipArchive"/>, so no extra NuGet package is needed.
///
/// The styles defined here use Word's own built-in names ("heading 1", "Quote", "Hyperlink", ...), so the exported
/// file works with Word's navigation pane, table of contents and style gallery like a hand-made document.
/// </summary>
public static class WordPackageWriter
{
    /// <summary>Page margin on every side in twips: 2.5 cm.</summary>
    public const int PageMarginTwips = 1417;

    /// <summary>Namespaces declared on the document root (Word text, relationships, drawings, pictures).</summary>
    private const string DocumentNamespaces =
        "xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\" "
        + "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" "
        + "xmlns:wp=\"http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing\" "
        + "xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" "
        + "xmlns:pic=\"http://schemas.openxmlformats.org/drawingml/2006/picture\"";

    /// <summary>Start of every XML part.</summary>
    private const string XmlDeclaration = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>";

    /// <summary>Base address of the relationship types used below.</summary>
    private const string RelationshipTypeBase = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/";

    /// <summary>
    /// Writes the finished .docx. The file is written to a temporary name first and then moved into place,
    /// so a failure never leaves a half-written document behind (and an open copy in Word is detected).
    /// </summary>
    /// <param name="targetFilePath">Where the .docx goes; an existing file is replaced.</param>
    /// <param name="convertedDocument">The converter after <see cref="MarkdownToWordConverter.ConvertToBodyXml"/>.</param>
    /// <param name="bodyXml">The XML returned by ConvertToBodyXml.</param>
    /// <param name="documentTitle">Title stored in the file's properties (shown in Explorer and Word's Info page).</param>
    public static void Write(string targetFilePath, MarkdownToWordConverter convertedDocument, string bodyXml, string documentTitle)
    {
        string targetFolder = Path.GetDirectoryName(Path.GetFullPath(targetFilePath)) ?? ".";
        string temporaryFilePath = Path.Combine(targetFolder, $"~{Guid.NewGuid():N}.docx.tmp");

        try
        {
            using (var temporaryFileStream = new FileStream(temporaryFilePath, FileMode.CreateNew, FileAccess.Write))
            using (var docxArchive = new ZipArchive(temporaryFileStream, ZipArchiveMode.Create))
            {
                var usedImageExtensions = convertedDocument.PictureRelationships
                    .Select(pictureRelationship => pictureRelationship.Image.FileExtension)
                    .Distinct(StringComparer.OrdinalIgnoreCase);

                WriteTextPart(docxArchive, "[Content_Types].xml", CreateContentTypesXml(usedImageExtensions));
                WriteTextPart(docxArchive, "_rels/.rels", CreatePackageRelationshipsXml());
                WriteTextPart(docxArchive, "docProps/core.xml", CreateCorePropertiesXml(documentTitle));
                WriteTextPart(docxArchive, "word/document.xml", CreateDocumentXml(bodyXml));
                WriteTextPart(docxArchive, "word/styles.xml", StylesXml);
                WriteTextPart(docxArchive, "word/numbering.xml", CreateNumberingXml(convertedDocument.NumberedListInstances));
                WriteTextPart(docxArchive, "word/settings.xml", SettingsXml);
                WriteTextPart(docxArchive, "word/_rels/document.xml.rels", CreateDocumentRelationshipsXml(convertedDocument));

                foreach (var (_, mediaFileName, pictureImage) in convertedDocument.PictureRelationships)
                {
                    // Pictures are already compressed; storing them as-is saves time.
                    var pictureEntry = docxArchive.CreateEntry($"word/media/{mediaFileName}", CompressionLevel.NoCompression);
                    using var pictureStream = pictureEntry.Open();
                    pictureStream.Write(pictureImage.ImageBytes);
                }
            }

            File.Move(temporaryFilePath, targetFilePath, overwrite: true);
        }
        finally
        {
            // Only left over when something failed.
            if (File.Exists(temporaryFilePath))
            {
                File.Delete(temporaryFilePath);
            }
        }
    }

    /// <summary>Adds one UTF-8 XML part to the zip.</summary>
    private static void WriteTextPart(ZipArchive docxArchive, string partPath, string partXml)
    {
        var partEntry = docxArchive.CreateEntry(partPath, CompressionLevel.Optimal);
        using var partStream = partEntry.Open();
        // No byte order mark: the XML declaration already says UTF-8.
        using var partWriter = new StreamWriter(partStream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        partWriter.Write(partXml);
    }

    /// <summary>[Content_Types].xml: tells Word what each part is.</summary>
    private static string CreateContentTypesXml(IEnumerable<string> usedImageExtensions)
    {
        var contentTypesXml = new StringBuilder(XmlDeclaration);
        contentTypesXml.Append("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
        contentTypesXml.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
        contentTypesXml.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
        foreach (string imageExtension in usedImageExtensions)
        {
            contentTypesXml.Append($"<Default Extension=\"{imageExtension}\" ContentType=\"image/{imageExtension}\"/>");
        }
        contentTypesXml.Append("<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>");
        contentTypesXml.Append("<Override PartName=\"/word/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml\"/>");
        contentTypesXml.Append("<Override PartName=\"/word/numbering.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.numbering+xml\"/>");
        contentTypesXml.Append("<Override PartName=\"/word/settings.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.settings+xml\"/>");
        contentTypesXml.Append("<Override PartName=\"/docProps/core.xml\" ContentType=\"application/vnd.openxmlformats-package.core-properties+xml\"/>");
        contentTypesXml.Append("</Types>");
        return contentTypesXml.ToString();
    }

    /// <summary>_rels/.rels: points to the main document and the file properties.</summary>
    private static string CreatePackageRelationshipsXml()
    {
        return XmlDeclaration
            + "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
            + $"<Relationship Id=\"rId1\" Type=\"{RelationshipTypeBase}officeDocument\" Target=\"word/document.xml\"/>"
            + "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties\" Target=\"docProps/core.xml\"/>"
            + "</Relationships>";
    }

    /// <summary>docProps/core.xml: the document's title and creation time.</summary>
    private static string CreateCorePropertiesXml(string documentTitle)
    {
        string createdTime = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return XmlDeclaration
            + "<cp:coreProperties xmlns:cp=\"http://schemas.openxmlformats.org/package/2006/metadata/core-properties\" "
            + "xmlns:dc=\"http://purl.org/dc/elements/1.1/\" xmlns:dcterms=\"http://purl.org/dc/terms/\" "
            + "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">"
            + $"<dc:title>{MarkdownToWordConverter.EscapeXml(documentTitle)}</dc:title>"
            + $"<dcterms:created xsi:type=\"dcterms:W3CDTF\">{createdTime}</dcterms:created>"
            + $"<dcterms:modified xsi:type=\"dcterms:W3CDTF\">{createdTime}</dcterms:modified>"
            + "</cp:coreProperties>";
    }

    /// <summary>word/document.xml: the converted body plus the page setup (A4, 2.5 cm margins).</summary>
    private static string CreateDocumentXml(string bodyXml)
    {
        return XmlDeclaration
            + $"<w:document {DocumentNamespaces}><w:body>"
            + bodyXml
            + "<w:sectPr>"
            + "<w:pgSz w:w=\"11906\" w:h=\"16838\"/>"
            + $"<w:pgMar w:top=\"{PageMarginTwips}\" w:right=\"{PageMarginTwips}\" w:bottom=\"{PageMarginTwips}\" w:left=\"{PageMarginTwips}\" w:header=\"708\" w:footer=\"708\" w:gutter=\"0\"/>"
            + "</w:sectPr>"
            + "</w:body></w:document>";
    }

    /// <summary>word/_rels/document.xml.rels: styles, numbering, settings, every external link and every picture.</summary>
    private static string CreateDocumentRelationshipsXml(MarkdownToWordConverter convertedDocument)
    {
        var relationshipsXml = new StringBuilder(XmlDeclaration);
        relationshipsXml.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
        relationshipsXml.Append($"<Relationship Id=\"rId1\" Type=\"{RelationshipTypeBase}styles\" Target=\"styles.xml\"/>");
        relationshipsXml.Append($"<Relationship Id=\"rId2\" Type=\"{RelationshipTypeBase}numbering\" Target=\"numbering.xml\"/>");
        relationshipsXml.Append($"<Relationship Id=\"rId3\" Type=\"{RelationshipTypeBase}settings\" Target=\"settings.xml\"/>");

        foreach (var (relationshipId, targetAddress) in convertedDocument.HyperlinkRelationships)
        {
            relationshipsXml.Append($"<Relationship Id=\"{relationshipId}\" Type=\"{RelationshipTypeBase}hyperlink\" ");
            relationshipsXml.Append($"Target=\"{MarkdownToWordConverter.EscapeXml(targetAddress)}\" TargetMode=\"External\"/>");
        }

        foreach (var (relationshipId, mediaFileName, _) in convertedDocument.PictureRelationships)
        {
            relationshipsXml.Append($"<Relationship Id=\"{relationshipId}\" Type=\"{RelationshipTypeBase}image\" Target=\"media/{mediaFileName}\"/>");
        }

        relationshipsXml.Append("</Relationships>");
        return relationshipsXml.ToString();
    }

    /// <summary>
    /// word/numbering.xml: one list definition for bullets (•, ◦, ▪ by level) and one for numbers (1., a., i. by level).
    /// All bullet lists share one instance; every numbered list gets its own, starting at its own start number.
    /// </summary>
    private static string CreateNumberingXml(IEnumerable<(int NumberingId, int ListLevel, int StartNumber)> numberedListInstances)
    {
        const int bulletDefinitionId = 0;
        const int numberDefinitionId = 1;
        string[] bulletSymbols = { "•", "◦", "▪" };
        string[] numberFormats = { "decimal", "lowerLetter", "lowerRoman" };

        var numberingXml = new StringBuilder(XmlDeclaration);
        numberingXml.Append("<w:numbering xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\">");

        // Bullet list definition.
        numberingXml.Append($"<w:abstractNum w:abstractNumId=\"{bulletDefinitionId}\"><w:multiLevelType w:val=\"hybridMultilevel\"/>");
        for (int listLevel = 0; listLevel < 9; listLevel++)
        {
            numberingXml.Append($"<w:lvl w:ilvl=\"{listLevel}\"><w:start w:val=\"1\"/><w:numFmt w:val=\"bullet\"/>");
            numberingXml.Append($"<w:lvlText w:val=\"{bulletSymbols[listLevel % bulletSymbols.Length]}\"/><w:lvlJc w:val=\"left\"/>");
            numberingXml.Append(CreateListLevelIndentXml(listLevel));
            numberingXml.Append("<w:rPr><w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\"/></w:rPr></w:lvl>");
        }
        numberingXml.Append("</w:abstractNum>");

        // Numbered list definition.
        numberingXml.Append($"<w:abstractNum w:abstractNumId=\"{numberDefinitionId}\"><w:multiLevelType w:val=\"hybridMultilevel\"/>");
        for (int listLevel = 0; listLevel < 9; listLevel++)
        {
            numberingXml.Append($"<w:lvl w:ilvl=\"{listLevel}\"><w:start w:val=\"1\"/><w:numFmt w:val=\"{numberFormats[listLevel % numberFormats.Length]}\"/>");
            numberingXml.Append($"<w:lvlText w:val=\"%{listLevel + 1}.\"/><w:lvlJc w:val=\"left\"/>");
            numberingXml.Append(CreateListLevelIndentXml(listLevel));
            numberingXml.Append("</w:lvl>");
        }
        numberingXml.Append("</w:abstractNum>");

        // The shared bullet list instance.
        numberingXml.Append($"<w:num w:numId=\"{MarkdownToWordConverter.BulletNumberingId}\"><w:abstractNumId w:val=\"{bulletDefinitionId}\"/></w:num>");

        // One instance per numbered list, restarting at the list's own first number.
        foreach (var (numberingId, listLevel, startNumber) in numberedListInstances)
        {
            numberingXml.Append($"<w:num w:numId=\"{numberingId}\"><w:abstractNumId w:val=\"{numberDefinitionId}\"/>");
            numberingXml.Append($"<w:lvlOverride w:ilvl=\"{listLevel}\"><w:startOverride w:val=\"{startNumber}\"/></w:lvlOverride></w:num>");
        }

        numberingXml.Append("</w:numbering>");
        return numberingXml.ToString();
    }

    /// <summary>Default indentation of a list level (the paragraphs also set their own, which wins).</summary>
    private static string CreateListLevelIndentXml(int listLevel)
    {
        int leftIndentTwips = 720 * (listLevel + 1);
        return $"<w:pPr><w:ind w:left=\"{leftIndentTwips}\" w:hanging=\"360\"/></w:pPr>";
    }

    /// <summary>word/settings.xml: modern Word layout mode and the default tab width.</summary>
    private const string SettingsXml = XmlDeclaration
        + "<w:settings xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\">"
        + "<w:defaultTabStop w:val=\"720\"/>"
        + "<w:characterSpacingControl w:val=\"doNotCompress\"/>"
        + "<w:compat><w:compatSetting w:name=\"compatibilityMode\" w:uri=\"http://schemas.microsoft.com/office/word\" w:val=\"15\"/></w:compat>"
        + "</w:settings>";

    /// <summary>
    /// word/styles.xml: the look of the exported document, close to the viewer's (dark headings with a rule
    /// under levels 1 and 2, grey code boxes, a bar left of quotes, grey table header).
    /// </summary>
    private const string StylesXml = XmlDeclaration
        + "<w:styles xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\">"

        // Defaults for all text: Calibri 11 pt, 8 pt after each paragraph.
        + "<w:docDefaults>"
        + "<w:rPrDefault><w:rPr><w:rFonts w:ascii=\"Calibri\" w:eastAsia=\"Calibri\" w:hAnsi=\"Calibri\" w:cs=\"Calibri\"/>"
        + "<w:sz w:val=\"22\"/><w:szCs w:val=\"22\"/></w:rPr></w:rPrDefault>"
        + "<w:pPrDefault><w:pPr><w:spacing w:after=\"160\" w:line=\"264\" w:lineRule=\"auto\"/></w:pPr></w:pPrDefault>"
        + "</w:docDefaults>"

        + "<w:style w:type=\"paragraph\" w:default=\"1\" w:styleId=\"Normal\"><w:name w:val=\"Normal\"/><w:qFormat/>"
        + "<w:rPr><w:color w:val=\"24292F\"/></w:rPr></w:style>"

        // Headings 1-6 (built-in names, so they show in the navigation pane and a table of contents).
        + "<w:style w:type=\"paragraph\" w:styleId=\"Heading1\"><w:name w:val=\"heading 1\"/><w:basedOn w:val=\"Normal\"/><w:next w:val=\"Normal\"/><w:qFormat/>"
        + "<w:pPr><w:keepNext/><w:keepLines/><w:pBdr><w:bottom w:val=\"single\" w:sz=\"6\" w:space=\"4\" w:color=\"D0D7DE\"/></w:pBdr>"
        + "<w:spacing w:before=\"360\" w:after=\"160\"/><w:outlineLvl w:val=\"0\"/></w:pPr>"
        + "<w:rPr><w:b/><w:bCs/><w:sz w:val=\"40\"/><w:szCs w:val=\"40\"/></w:rPr></w:style>"
        + "<w:style w:type=\"paragraph\" w:styleId=\"Heading2\"><w:name w:val=\"heading 2\"/><w:basedOn w:val=\"Normal\"/><w:next w:val=\"Normal\"/><w:qFormat/>"
        + "<w:pPr><w:keepNext/><w:keepLines/><w:pBdr><w:bottom w:val=\"single\" w:sz=\"4\" w:space=\"4\" w:color=\"D0D7DE\"/></w:pBdr>"
        + "<w:spacing w:before=\"320\" w:after=\"160\"/><w:outlineLvl w:val=\"1\"/></w:pPr>"
        + "<w:rPr><w:b/><w:bCs/><w:sz w:val=\"32\"/><w:szCs w:val=\"32\"/></w:rPr></w:style>"
        + "<w:style w:type=\"paragraph\" w:styleId=\"Heading3\"><w:name w:val=\"heading 3\"/><w:basedOn w:val=\"Normal\"/><w:next w:val=\"Normal\"/><w:qFormat/>"
        + "<w:pPr><w:keepNext/><w:keepLines/><w:spacing w:before=\"280\" w:after=\"120\"/><w:outlineLvl w:val=\"2\"/></w:pPr>"
        + "<w:rPr><w:b/><w:bCs/><w:sz w:val=\"28\"/><w:szCs w:val=\"28\"/></w:rPr></w:style>"
        + "<w:style w:type=\"paragraph\" w:styleId=\"Heading4\"><w:name w:val=\"heading 4\"/><w:basedOn w:val=\"Normal\"/><w:next w:val=\"Normal\"/><w:qFormat/>"
        + "<w:pPr><w:keepNext/><w:keepLines/><w:spacing w:before=\"240\" w:after=\"120\"/><w:outlineLvl w:val=\"3\"/></w:pPr>"
        + "<w:rPr><w:b/><w:bCs/><w:sz w:val=\"24\"/><w:szCs w:val=\"24\"/></w:rPr></w:style>"
        + "<w:style w:type=\"paragraph\" w:styleId=\"Heading5\"><w:name w:val=\"heading 5\"/><w:basedOn w:val=\"Normal\"/><w:next w:val=\"Normal\"/><w:qFormat/>"
        + "<w:pPr><w:keepNext/><w:keepLines/><w:spacing w:before=\"240\" w:after=\"120\"/><w:outlineLvl w:val=\"4\"/></w:pPr>"
        + "<w:rPr><w:b/><w:bCs/><w:sz w:val=\"22\"/><w:szCs w:val=\"22\"/></w:rPr></w:style>"
        + "<w:style w:type=\"paragraph\" w:styleId=\"Heading6\"><w:name w:val=\"heading 6\"/><w:basedOn w:val=\"Normal\"/><w:next w:val=\"Normal\"/><w:qFormat/>"
        + "<w:pPr><w:keepNext/><w:keepLines/><w:spacing w:before=\"240\" w:after=\"120\"/><w:outlineLvl w:val=\"5\"/></w:pPr>"
        + "<w:rPr><w:b/><w:bCs/><w:color w:val=\"57606A\"/><w:sz w:val=\"22\"/><w:szCs w:val=\"22\"/></w:rPr></w:style>"

        // Quotes: grey text with a bar on the left.
        + "<w:style w:type=\"paragraph\" w:styleId=\"Quote\"><w:name w:val=\"Quote\"/><w:basedOn w:val=\"Normal\"/><w:qFormat/>"
        + "<w:pPr><w:pBdr><w:left w:val=\"single\" w:sz=\"24\" w:space=\"8\" w:color=\"D0D7DE\"/></w:pBdr></w:pPr>"
        + "<w:rPr><w:color w:val=\"57606A\"/></w:rPr></w:style>"

        // Code blocks: monospace in a light grey box.
        + "<w:style w:type=\"paragraph\" w:customStyle=\"1\" w:styleId=\"SourceCode\"><w:name w:val=\"Source Code\"/><w:basedOn w:val=\"Normal\"/><w:qFormat/>"
        + "<w:pPr><w:pBdr>"
        + "<w:top w:val=\"single\" w:sz=\"4\" w:space=\"4\" w:color=\"D0D7DE\"/><w:left w:val=\"single\" w:sz=\"4\" w:space=\"4\" w:color=\"D0D7DE\"/>"
        + "<w:bottom w:val=\"single\" w:sz=\"4\" w:space=\"4\" w:color=\"D0D7DE\"/><w:right w:val=\"single\" w:sz=\"4\" w:space=\"4\" w:color=\"D0D7DE\"/>"
        + "</w:pBdr><w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"F6F8FA\"/><w:spacing w:before=\"80\" w:after=\"240\" w:line=\"240\" w:lineRule=\"auto\"/>"
        + "<w:ind w:left=\"113\" w:right=\"113\"/></w:pPr>"
        + "<w:rPr><w:rFonts w:ascii=\"Consolas\" w:hAnsi=\"Consolas\" w:cs=\"Consolas\"/><w:noProof/><w:sz w:val=\"19\"/><w:szCs w:val=\"19\"/></w:rPr></w:style>"

        // Raw HTML blocks: small, dimmed monospace text (as in the viewer).
        + "<w:style w:type=\"paragraph\" w:customStyle=\"1\" w:styleId=\"HtmlSource\"><w:name w:val=\"HTML Source\"/><w:basedOn w:val=\"Normal\"/>"
        + "<w:rPr><w:rFonts w:ascii=\"Consolas\" w:hAnsi=\"Consolas\" w:cs=\"Consolas\"/><w:noProof/><w:color w:val=\"6A737D\"/><w:sz w:val=\"18\"/><w:szCs w:val=\"18\"/></w:rPr></w:style>"

        // Mermaid diagrams: centred pictures.
        + "<w:style w:type=\"paragraph\" w:customStyle=\"1\" w:styleId=\"Diagram\"><w:name w:val=\"Diagram\"/><w:basedOn w:val=\"Normal\"/>"
        + "<w:pPr><w:keepLines/><w:spacing w:before=\"120\" w:after=\"240\" w:line=\"240\" w:lineRule=\"auto\"/><w:jc w:val=\"center\"/></w:pPr></w:style>"

        // Horizontal rule (---): an empty paragraph with a line under it.
        + "<w:style w:type=\"paragraph\" w:customStyle=\"1\" w:styleId=\"HorizontalRule\"><w:name w:val=\"Horizontal Rule\"/><w:basedOn w:val=\"Normal\"/>"
        + "<w:pPr><w:pBdr><w:bottom w:val=\"single\" w:sz=\"12\" w:space=\"1\" w:color=\"D0D7DE\"/></w:pBdr>"
        + "<w:spacing w:before=\"120\" w:after=\"240\" w:line=\"120\" w:lineRule=\"exact\"/></w:pPr></w:style>"

        // Text inside table cells: no space after paragraphs.
        + "<w:style w:type=\"paragraph\" w:customStyle=\"1\" w:styleId=\"TableText\"><w:name w:val=\"Table Text\"/><w:basedOn w:val=\"Normal\"/>"
        + "<w:pPr><w:spacing w:before=\"40\" w:after=\"40\"/></w:pPr></w:style>"

        // The small gap under a table.
        + "<w:style w:type=\"paragraph\" w:customStyle=\"1\" w:styleId=\"TableSpacer\"><w:name w:val=\"Table Spacer\"/><w:basedOn w:val=\"Normal\"/>"
        + "<w:pPr><w:spacing w:after=\"0\" w:line=\"160\" w:lineRule=\"exact\"/></w:pPr><w:rPr><w:sz w:val=\"8\"/></w:rPr></w:style>"

        // Footnotes at the end of the document.
        + "<w:style w:type=\"paragraph\" w:customStyle=\"1\" w:styleId=\"FootnoteText\"><w:name w:val=\"Markdown Footnote\"/><w:basedOn w:val=\"Normal\"/>"
        + "<w:pPr><w:spacing w:after=\"80\"/></w:pPr><w:rPr><w:color w:val=\"57606A\"/><w:sz w:val=\"19\"/><w:szCs w:val=\"19\"/></w:rPr></w:style>"

        // Links and `inline code`.
        + "<w:style w:type=\"character\" w:styleId=\"Hyperlink\"><w:name w:val=\"Hyperlink\"/><w:uiPriority w:val=\"99\"/><w:unhideWhenUsed/>"
        + "<w:rPr><w:color w:val=\"0969DA\"/><w:u w:val=\"single\"/></w:rPr></w:style>"
        + "<w:style w:type=\"character\" w:customStyle=\"1\" w:styleId=\"InlineCode\"><w:name w:val=\"Inline Code\"/>"
        + "<w:rPr><w:rFonts w:ascii=\"Consolas\" w:hAnsi=\"Consolas\" w:cs=\"Consolas\"/><w:noProof/><w:sz w:val=\"20\"/><w:szCs w:val=\"20\"/>"
        + "<w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"EFF1F3\"/></w:rPr></w:style>"

        // Tables: thin grey borders around every cell.
        + "<w:style w:type=\"table\" w:default=\"1\" w:styleId=\"TableNormal\"><w:name w:val=\"Normal Table\"/><w:uiPriority w:val=\"99\"/><w:semiHidden/>"
        + "<w:tblPr><w:tblInd w:w=\"0\" w:type=\"dxa\"/><w:tblCellMar><w:top w:w=\"0\" w:type=\"dxa\"/><w:left w:w=\"108\" w:type=\"dxa\"/>"
        + "<w:bottom w:w=\"0\" w:type=\"dxa\"/><w:right w:w=\"108\" w:type=\"dxa\"/></w:tblCellMar></w:tblPr></w:style>"
        + "<w:style w:type=\"table\" w:customStyle=\"1\" w:styleId=\"MarkdownTable\"><w:name w:val=\"Markdown Table\"/><w:basedOn w:val=\"TableNormal\"/>"
        + "<w:tblPr><w:tblBorders>"
        + "<w:top w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"D0D7DE\"/><w:left w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"D0D7DE\"/>"
        + "<w:bottom w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"D0D7DE\"/><w:right w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"D0D7DE\"/>"
        + "<w:insideH w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"D0D7DE\"/><w:insideV w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"D0D7DE\"/>"
        + "</w:tblBorders><w:tblCellMar><w:top w:w=\"40\" w:type=\"dxa\"/><w:left w:w=\"144\" w:type=\"dxa\"/>"
        + "<w:bottom w:w=\"40\" w:type=\"dxa\"/><w:right w:w=\"144\" w:type=\"dxa\"/></w:tblCellMar></w:tblPr></w:style>"

        + "</w:styles>";
}
