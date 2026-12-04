using System.IO;
using System.Reflection;
using System.Windows.Input;

namespace MarkdownViewer;

/// <summary>
/// MainWindow part for Help → Markdown and Mermaid showcase (F1).
/// The page (Assets/Showcase.md) is embedded in the exe and shows one example of every Markdown feature and every
/// Mermaid diagram type the app can display. It opens as an unsaved copy, so the user can experiment with it and
/// keep it with Save As. Every pull request that adds a rendering feature updates that page (see CLAUDE.md).
/// </summary>
public partial class MainWindow
{
    /// <summary>Name of the embedded showcase page, as set by LogicalName in the .csproj.</summary>
    private const string ShowcaseResourceName = "MarkdownViewer.Showcase.md";

    /// <summary>Help → Markdown and Mermaid showcase (F1): opens a fresh copy of the built-in showcase page.</summary>
    private void ShowShowcaseCommand_Executed(object sender, ExecutedRoutedEventArgs commandDetails)
    {
        // The page replaces the open document, so offer to save unsaved edits first.
        if (!ConfirmDiscardUnsavedChanges())
        {
            return;
        }

        using var showcaseStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ShowcaseResourceName);
        string showcaseText = showcaseStream != null
            ? new StreamReader(showcaseStream).ReadToEnd()
            : "# Showcase\n\nThe showcase page is missing from this build.";

        // No file path: the page is an untitled document, so Ctrl+S asks where to save a copy.
        SetDocumentText(showcaseText, filePath: null);
    }
}
