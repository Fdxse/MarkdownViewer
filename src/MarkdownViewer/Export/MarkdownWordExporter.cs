using MarkdownViewer.Rendering;

namespace MarkdownViewer.Export;

/// <summary>
/// The one call the window uses: Markdown text in, .docx file out.
/// Parses with the viewer's own pipeline, draws Mermaid diagrams and loads images, converts, then writes the file.
/// Must be called from the UI thread (Mermaid diagrams are drawn by the window's hidden browser).
/// </summary>
public static class MarkdownWordExporter
{
    /// <summary>Exports Markdown text to a Word file. Throws on file errors (e.g. the target is open in Word).</summary>
    /// <param name="markdownText">The document's Markdown.</param>
    /// <param name="documentFolderPath">Folder of the Markdown file (for relative images and links), or null.</param>
    /// <param name="documentTitle">Title stored in the Word file's properties.</param>
    /// <param name="targetFilePath">The .docx to create or replace.</param>
    public static async Task ExportAsync(string markdownText, string? documentFolderPath, string documentTitle, string targetFilePath)
    {
        var parsedDocument = Markdig.Markdown.Parse(markdownText, MarkdownFlowDocumentRenderer.SharedPipeline);

        // Slow, asynchronous part first: diagrams and images.
        var loadedResources = new WordExportResourceLoader();
        await loadedResources.LoadAsync(parsedDocument, documentFolderPath);

        // Then the conversion and the file itself.
        var wordConverter = new MarkdownToWordConverter(loadedResources, documentFolderPath);
        string bodyXml = wordConverter.ConvertToBodyXml(parsedDocument);
        WordPackageWriter.Write(targetFilePath, wordConverter, bodyXml, documentTitle);
    }
}
