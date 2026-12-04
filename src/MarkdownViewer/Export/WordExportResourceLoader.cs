using System.IO;
using System.Net.Http;
using System.Windows.Media.Imaging;
using MarkdownViewer.Rendering;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace MarkdownViewer.Export;

/// <summary>
/// Collects everything a Word export needs that cannot be produced on the spot: the Mermaid diagrams
/// (drawn by the hidden WebView2, which is asynchronous) and the pictures from ![image](...) links
/// (read from disk or downloaded). Run this before <see cref="MarkdownToWordConverter"/>, which then only
/// looks the results up.
///
/// Must be used from the UI thread, because the Mermaid renderer lives there.
/// </summary>
public sealed class WordExportResourceLoader
{
    /// <summary>One shared web client for downloading images (HttpClient is meant to be reused).</summary>
    private static readonly HttpClient ImageDownloadClient = new() { Timeout = TimeSpan.FromSeconds(20) };

    /// <summary>Largest image we are willing to download or read; anything bigger is left out of the export.</summary>
    private const long MaximumImageBytes = 50L * 1024 * 1024;

    /// <summary>Finished Mermaid renders keyed by the diagram text (picture, or the reason it failed).</summary>
    public Dictionary<string, MermaidRenderOutcome> MermaidOutcomesByDiagramText { get; } = new(StringComparer.Ordinal);

    /// <summary>Loaded pictures keyed by the raw image address from the Markdown. Null means "could not be loaded".</summary>
    public Dictionary<string, WordExportImage?> ImagesBySource { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Draws every Mermaid diagram and loads every image used in the document.
    /// Never throws for a single bad diagram or image; those are simply missing from the results.
    /// </summary>
    /// <param name="parsedDocument">The Markdown document, parsed with the app's shared pipeline.</param>
    /// <param name="documentFolderPath">Folder of the Markdown file, for relative image paths; null for unsaved text.</param>
    public async Task LoadAsync(MarkdownDocument parsedDocument, string? documentFolderPath)
    {
        // Mermaid diagrams: start all renders first, then wait, so the browser can work through them in one go.
        var mermaidTexts = parsedDocument.Descendants<FencedCodeBlock>()
            .Where(MarkdownToWordConverter.IsMermaidBlock)
            .Select(MarkdownToWordConverter.GetCodeText)
            .Where(diagramText => !string.IsNullOrWhiteSpace(diagramText))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var mermaidRenderTasks = mermaidTexts
            .Select(diagramText => (DiagramText: diagramText, RenderTask: MermaidDiagramRenderer.Shared.RenderAsync(diagramText)))
            .ToList();
        foreach (var (diagramText, renderTask) in mermaidRenderTasks)
        {
            // RenderAsync never throws: failures come back as an outcome with an error message.
            MermaidOutcomesByDiagramText[diagramText] = await renderTask;
        }

        // Images: resolve paths the same way the viewer does, so the export shows what the screen shows.
        var pathResolver = new MarkdownFlowDocumentRenderer(documentFolderPath, (_, _) => { });
        var imageSources = parsedDocument.Descendants<LinkInline>()
            .Where(linkInline => linkInline.IsImage && !string.IsNullOrWhiteSpace(linkInline.Url))
            .Select(linkInline => linkInline.Url!)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        foreach (string imageSource in imageSources)
        {
            ImagesBySource[imageSource] = await TryLoadImageAsync(imageSource, pathResolver);
        }
    }

    /// <summary>
    /// Converts a finished Mermaid diagram (a WPF bitmap drawn at twice its size) into PNG bytes for Word.
    /// </summary>
    public static WordExportImage CreateImageFromMermaidDiagram(MermaidDiagramImage diagramImage)
    {
        var pngEncoder = new PngBitmapEncoder();
        pngEncoder.Frames.Add(BitmapFrame.Create(diagramImage.DiagramBitmap));
        using var pngStream = new MemoryStream();
        pngEncoder.Save(pngStream);
        return new WordExportImage(pngStream.ToArray(), "png", diagramImage.DisplayWidth, diagramImage.DisplayHeight);
    }

    /// <summary>
    /// Reads one image (local file, web address or data: URL) and makes it Word-ready.
    /// Returns null when it cannot be found, downloaded or decoded (SVG, for example, is not supported).
    /// </summary>
    private static async Task<WordExportImage?> TryLoadImageAsync(string imageSource, MarkdownFlowDocumentRenderer pathResolver)
    {
        try
        {
            byte[]? imageBytes = await ReadImageBytesAsync(imageSource, pathResolver);
            return imageBytes == null ? null : CreateWordImage(imageBytes);
        }
        catch (Exception)
        {
            // Missing file, network error, unknown format: the export shows the alt text instead.
            return null;
        }
    }

    /// <summary>Gets the raw bytes of an image from a data: URL, a web address or a (relative) file path.</summary>
    private static async Task<byte[]?> ReadImageBytesAsync(string imageSource, MarkdownFlowDocumentRenderer pathResolver)
    {
        // Inline pictures: data:image/png;base64,....
        const string base64Marker = ";base64,";
        if (imageSource.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
        {
            int markerIndex = imageSource.IndexOf(base64Marker, StringComparison.OrdinalIgnoreCase);
            return markerIndex < 0 ? null : Convert.FromBase64String(imageSource[(markerIndex + base64Marker.Length)..]);
        }

        var resolvedImageUri = pathResolver.ResolveUri(imageSource);
        if (resolvedImageUri == null)
        {
            return null;
        }

        if (resolvedImageUri.IsFile)
        {
            var imageFile = new FileInfo(resolvedImageUri.LocalPath);
            if (!imageFile.Exists || imageFile.Length > MaximumImageBytes)
            {
                return null;
            }
            return await File.ReadAllBytesAsync(imageFile.FullName);
        }

        // Web images are downloaded, just like the viewer does when it shows them.
        if (resolvedImageUri.Scheme == Uri.UriSchemeHttp || resolvedImageUri.Scheme == Uri.UriSchemeHttps)
        {
            using var downloadResponse = await ImageDownloadClient.GetAsync(resolvedImageUri, HttpCompletionOption.ResponseHeadersRead);
            if (!downloadResponse.IsSuccessStatusCode || downloadResponse.Content.Headers.ContentLength > MaximumImageBytes)
            {
                return null;
            }
            return await downloadResponse.Content.ReadAsByteArrayAsync();
        }

        return null;
    }

    /// <summary>
    /// Decodes the image to learn its size. PNG, JPEG and GIF are kept byte for byte; any other format WPF can read
    /// (BMP, TIFF, ICO, ...) is converted to PNG, because those are the formats every Word version shows.
    /// </summary>
    private static WordExportImage CreateWordImage(byte[] imageBytes)
    {
        using var imageStream = new MemoryStream(imageBytes);
        var imageDecoder = BitmapDecoder.Create(
            imageStream, BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);
        var firstFrame = imageDecoder.Frames[0];

        // Width/Height are in 1/96 inch and honour the image's own DPI, which matches how the viewer sizes it.
        double displayWidth = firstFrame.Width;
        double displayHeight = firstFrame.Height;

        string? keptExtension = imageDecoder switch
        {
            PngBitmapDecoder => "png",
            JpegBitmapDecoder => "jpeg",
            GifBitmapDecoder => "gif",
            _ => null,
        };
        if (keptExtension != null)
        {
            return new WordExportImage(imageBytes, keptExtension, displayWidth, displayHeight);
        }

        var pngEncoder = new PngBitmapEncoder();
        pngEncoder.Frames.Add(firstFrame);
        using var pngStream = new MemoryStream();
        pngEncoder.Save(pngStream);
        return new WordExportImage(pngStream.ToArray(), "png", displayWidth, displayHeight);
    }
}
