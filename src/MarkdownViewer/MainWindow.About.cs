using System.Windows;
using MarkdownViewer.About;

namespace MarkdownViewer;

/// <summary>MainWindow part for Help → About.</summary>
public partial class MainWindow
{
    /// <summary>Help → About: shows the app and component versions.</summary>
    private void AboutMenuItem_Click(object sender, RoutedEventArgs clickDetails)
    {
        var aboutWindow = new AboutWindow { Owner = this };
        aboutWindow.ShowDialog();
    }
}
