using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using MarkdownViewer.Bookshelf;
using MarkdownViewer.Export;
using Microsoft.Win32;

namespace MarkdownViewer;

/// <summary>
/// Export to Word: saves a Markdown document as a .docx, with Mermaid diagrams as pictures.
/// Available as File → Export to Word... (the open document, including unsaved edits) and on the
/// bookshelf's right-click menu (the selected files; several at once go into one folder).
/// </summary>
public partial class MainWindow
{
    /// <summary>File extensions the bookshelf export accepts as Markdown.</summary>
    private static readonly HashSet<string> ExportableMarkdownExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".md", ".markdown", ".mdown", ".mkd", ".mkdn", ".txt",
    };

    /// <summary>Tag of the bookshelf menu's "Export to Word..." item, so the menu can hide it where it does not apply.</summary>
    private const string ExportToWordMenuTag = "ExportToWord";

    /// <summary>True while an export runs, so a second one cannot start on top of it.</summary>
    private bool isWordExportRunning;

    /// <summary>File → Export to Word: exports the open document (what is in the editor, saved or not).</summary>
    private async void ExportToWordCommand_Executed(object sender, ExecutedRoutedEventArgs commandDetails)
    {
        // Boards show many notes or images, not one document.
        if (PostItBoardView.Visibility == Visibility.Visible || LightBoardView.Visibility == Visibility.Visible)
        {
            MessageBox.Show(this, "Open a document first, or right-click files in the bookshelf and choose Export to Word.",
                "Export to Word", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        string documentBaseName = currentFilePath != null
            ? Path.GetFileNameWithoutExtension(currentFilePath)
            : currentQueryEntry?.Query?.Name ?? "Untitled";
        string? documentFolder = currentFilePath != null ? Path.GetDirectoryName(currentFilePath) : null;

        string? targetFilePath = AskForWordFilePath(documentBaseName, documentFolder);
        if (targetFilePath == null)
        {
            return;
        }

        bool exportSucceeded = await RunWordExportsAsync(new[] { (MarkdownEditor.Text, documentFolder, documentBaseName, targetFilePath) });
        if (exportSucceeded)
        {
            OfferToOpenExportedFile(targetFilePath);
        }
    }

    /// <summary>
    /// Bookshelf right-click → Export to Word: one selected file asks where to save it; several selected files
    /// ask for a folder and each becomes "&lt;name&gt;.docx" there.
    /// </summary>
    private async void ExportBookshelfEntriesToWordMenuItem_Click(object sender, RoutedEventArgs clickDetails)
    {
        var markdownEntries = SelectedBookshelfEntries
            .Where(bookshelfEntry => !bookshelfEntry.HasNoFile && IsExportableMarkdownFile(bookshelfEntry.FilePath))
            .ToList();
        if (markdownEntries.Count == 0)
        {
            MessageBox.Show(this, "Select one or more Markdown files that exist on disk.",
                "Export to Word", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var exportJobs = new List<(string MarkdownText, string? DocumentFolder, string DocumentTitle, string TargetFilePath)>();
        if (markdownEntries.Count == 1)
        {
            string sourceFilePath = markdownEntries[0].FilePath;
            string? targetFilePath = AskForWordFilePath(Path.GetFileNameWithoutExtension(sourceFilePath), Path.GetDirectoryName(sourceFilePath));
            if (targetFilePath == null)
            {
                return;
            }
            exportJobs.Add((ReadMarkdownForExport(sourceFilePath), Path.GetDirectoryName(sourceFilePath),
                Path.GetFileNameWithoutExtension(sourceFilePath), targetFilePath));
        }
        else
        {
            var folderDialog = new OpenFolderDialog
            {
                Title = $"Choose a folder for the {markdownEntries.Count} Word files",
                InitialDirectory = Path.GetDirectoryName(markdownEntries[0].FilePath),
            };
            if (folderDialog.ShowDialog(this) != true)
            {
                return;
            }

            // Several files with the same name (from different folders) get " (2)", " (3)" ... instead of overwriting each other.
            var usedTargetPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var markdownEntry in markdownEntries)
            {
                string documentBaseName = Path.GetFileNameWithoutExtension(markdownEntry.FilePath);
                string targetFilePath = Path.Combine(folderDialog.FolderName, documentBaseName + ".docx");
                for (int copyNumber = 2; usedTargetPaths.Contains(targetFilePath); copyNumber++)
                {
                    targetFilePath = Path.Combine(folderDialog.FolderName, $"{documentBaseName} ({copyNumber}).docx");
                }
                usedTargetPaths.Add(targetFilePath);
                exportJobs.Add((ReadMarkdownForExport(markdownEntry.FilePath), Path.GetDirectoryName(markdownEntry.FilePath),
                    documentBaseName, targetFilePath));
            }

            // Ask once before replacing Word files that are already there.
            int existingFileCount = exportJobs.Count(exportJob => File.Exists(exportJob.TargetFilePath));
            if (existingFileCount > 0)
            {
                var replaceAnswer = MessageBox.Show(this,
                    $"{existingFileCount} of the Word files already exist in that folder. Replace them?",
                    "Export to Word", MessageBoxButton.OKCancel, MessageBoxImage.Question);
                if (replaceAnswer != MessageBoxResult.OK)
                {
                    return;
                }
            }
        }

        bool exportSucceeded = await RunWordExportsAsync(exportJobs);
        if (!exportSucceeded)
        {
            return;
        }

        if (exportJobs.Count == 1)
        {
            OfferToOpenExportedFile(exportJobs[0].TargetFilePath);
        }
        else
        {
            var openFolderAnswer = MessageBox.Show(this,
                $"{exportJobs.Count} documents were exported to Word.\n\nOpen the folder?",
                "Export to Word", MessageBoxButton.YesNo, MessageBoxImage.Information);
            if (openFolderAnswer == MessageBoxResult.Yes)
            {
                ShowFileInExplorer(exportJobs[0].TargetFilePath);
            }
        }
    }

    /// <summary>True for a Markdown (or plain text) file that exists on disk.</summary>
    private static bool IsExportableMarkdownFile(string filePath)
    {
        return ExportableMarkdownExtensions.Contains(Path.GetExtension(filePath)) && File.Exists(filePath);
    }

    /// <summary>
    /// The Markdown to export for a file: the editor's text when it is the open document (so unsaved edits are
    /// included, like File → Export), otherwise the file on disk.
    /// </summary>
    private string ReadMarkdownForExport(string sourceFilePath)
    {
        bool isOpenDocument = currentFilePath != null
            && string.Equals(Path.GetFullPath(currentFilePath), Path.GetFullPath(sourceFilePath), StringComparison.OrdinalIgnoreCase);
        return isOpenDocument ? MarkdownEditor.Text : File.ReadAllText(sourceFilePath);
    }

    /// <summary>Asks where to save the Word file, suggesting "&lt;name&gt;.docx" next to the Markdown file. Null if cancelled.</summary>
    private string? AskForWordFilePath(string documentBaseName, string? suggestedFolder)
    {
        var saveDialog = new SaveFileDialog
        {
            Title = "Export to Word",
            Filter = "Word document (*.docx)|*.docx",
            DefaultExt = ".docx",
            AddExtension = true,
            FileName = documentBaseName + ".docx",
            InitialDirectory = suggestedFolder != null && Directory.Exists(suggestedFolder) ? suggestedFolder : null,
        };
        return saveDialog.ShowDialog(this) == true ? saveDialog.FileName : null;
    }

    /// <summary>
    /// Runs the exports one after the other with a wait cursor and a status bar message.
    /// Shows a message and returns false when one fails (the ones before it are kept).
    /// </summary>
    private async Task<bool> RunWordExportsAsync(
        IReadOnlyList<(string MarkdownText, string? DocumentFolder, string DocumentTitle, string TargetFilePath)> exportJobs)
    {
        if (isWordExportRunning)
        {
            return false;
        }

        isWordExportRunning = true;
        string previousStatusText = DocumentInfoStatusText.Text;
        Mouse.OverrideCursor = Cursors.Wait;
        try
        {
            for (int jobIndex = 0; jobIndex < exportJobs.Count; jobIndex++)
            {
                var (markdownText, documentFolder, documentTitle, targetFilePath) = exportJobs[jobIndex];
                DocumentInfoStatusText.Text = exportJobs.Count == 1
                    ? "Exporting to Word..."
                    : $"Exporting to Word ({jobIndex + 1} of {exportJobs.Count})...";
                try
                {
                    await MarkdownWordExporter.ExportAsync(markdownText, documentFolder, documentTitle, targetFilePath);
                }
                catch (Exception exportError)
                {
                    Mouse.OverrideCursor = null;
                    // The most common problem: the same file is open in Word, which locks it.
                    string lockedHint = exportError is IOException or UnauthorizedAccessException
                        ? "\n\nIf the file is open in Word, close it there and try again."
                        : string.Empty;
                    MessageBox.Show(this, $"Could not export \"{documentTitle}\" to Word:\n\n{exportError.Message}{lockedHint}",
                        "Export to Word", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
            return true;
        }
        finally
        {
            Mouse.OverrideCursor = null;
            DocumentInfoStatusText.Text = previousStatusText;
            isWordExportRunning = false;
        }
    }

    /// <summary>Tells the user the file is ready and offers to open it in Word (or whatever opens .docx files).</summary>
    private void OfferToOpenExportedFile(string exportedFilePath)
    {
        var openAnswer = MessageBox.Show(this,
            $"The document was exported to:\n{exportedFilePath}\n\nOpen it now?",
            "Export to Word", MessageBoxButton.YesNo, MessageBoxImage.Information);
        if (openAnswer != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(exportedFilePath) { UseShellExecute = true });
        }
        catch (Exception openError)
        {
            MessageBox.Show(this, $"The file was saved, but could not be opened:\n\n{openError.Message}",
                "Export to Word", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
