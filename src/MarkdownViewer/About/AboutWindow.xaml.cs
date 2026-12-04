using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using MarkdownViewer.Macros;

namespace MarkdownViewer.About;

/// <summary>
/// Help → About: shows the app's version and the version of every bundled component (Markdig, Mermaid, ...),
/// all read at runtime, plus where the exe and its settings are. Copy to clipboard gives the same as text.
/// </summary>
public partial class AboutWindow : Window
{
    /// <summary>The component rows shown in the grid, kept for Copy to clipboard.</summary>
    private readonly IReadOnlyList<ComponentVersion> componentVersions;

    /// <summary>The app's version text, kept for Copy to clipboard.</summary>
    private readonly string applicationVersion;

    /// <summary>Creates the dialog and fills it with the versions found right now.</summary>
    public AboutWindow()
    {
        InitializeComponent();

        applicationVersion = ComponentVersionReader.ApplicationVersion;
        componentVersions = ComponentVersionReader.ReadAllComponents();

        ApplicationVersionText.Text = $"Version {applicationVersion}";
        ComponentGrid.ItemsSource = componentVersions;
        OperatingSystemText.Text = $"{RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})";
        ExecutablePathText.Text = Environment.ProcessPath ?? AppContext.BaseDirectory;
        SettingsPathText.Text = AppSettings.SettingsFilePath;
    }

    /// <summary>Copies everything in the dialog as plain text, one component per line.</summary>
    private void CopyToClipboardButton_Click(object sender, RoutedEventArgs clickDetails)
    {
        var aboutText = new StringBuilder();
        aboutText.AppendLine($"Markdown Viewer {applicationVersion}");
        foreach (ComponentVersion component in componentVersions)
        {
            aboutText.AppendLine($"{component.ComponentName}: {component.Version}");
        }
        aboutText.AppendLine($"Windows: {OperatingSystemText.Text}");
        aboutText.AppendLine($"Program: {ExecutablePathText.Text}");
        aboutText.AppendLine($"Settings: {SettingsPathText.Text}");

        try
        {
            Clipboard.SetText(aboutText.ToString());
        }
        catch (Exception clipboardError)
        {
            // Another program can hold the clipboard open for a moment; tell the user instead of crashing.
            MessageBox.Show(this, $"Could not copy to the clipboard:\n{clipboardError.Message}", "About",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
