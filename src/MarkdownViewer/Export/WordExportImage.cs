namespace MarkdownViewer.Export;

/// <summary>
/// A picture ready to be put into a Word file: the encoded bytes plus the size it should be shown at.
/// Used for both Mermaid diagrams and ![images](...) in the Markdown.
/// </summary>
/// <param name="ImageBytes">The PNG, JPEG or GIF file bytes, stored as-is inside the .docx.</param>
/// <param name="FileExtension">"png", "jpeg" or "gif": the extension of the part inside the .docx.</param>
/// <param name="DisplayWidth">Natural width in device-independent pixels (1/96 inch).</param>
/// <param name="DisplayHeight">Natural height in device-independent pixels (1/96 inch).</param>
public sealed record WordExportImage(byte[] ImageBytes, string FileExtension, double DisplayWidth, double DisplayHeight);
