using System.Windows.Media;

namespace MarkdownViewer.Rendering;

/// <summary>
/// Title and colour of a GitHub-style alert ("> [!NOTE]", "> [!TIP]", "> [!IMPORTANT]", "> [!WARNING]", "> [!CAUTION]").
/// Shared by the viewer and the Word export so both show alerts the same way.
/// </summary>
/// <param name="TitleText">Title shown above the alert's text, e.g. "Note".</param>
/// <param name="ColourHex">Colour of the title and the bar on the left, as "#RRGGBB" (GitHub's light theme colours).</param>
public sealed record AlertStyle(string TitleText, string ColourHex)
{
    /// <summary>Colour of the title and the bar as a frozen WPF brush.</summary>
    public Brush ColourBrush { get; } = CreateFrozenBrush(ColourHex);

    /// <summary>
    /// Finds the style for an alert kind as Markdig reports it (e.g. "NOTE" or "warning").
    /// Unknown kinds get a neutral grey style titled with the kind itself, so their text is never lost.
    /// </summary>
    public static AlertStyle ForKind(string alertKind)
    {
        return alertKind.ToUpperInvariant() switch
        {
            "NOTE" => new AlertStyle("Note", "#0969DA"),
            "TIP" => new AlertStyle("Tip", "#1A7F37"),
            "IMPORTANT" => new AlertStyle("Important", "#8250DF"),
            "WARNING" => new AlertStyle("Warning", "#9A6700"),
            "CAUTION" => new AlertStyle("Caution", "#CF222E"),
            _ => new AlertStyle(alertKind, "#59636E"),
        };
    }

    /// <summary>Creates an immutable (frozen) brush from a hex colour.</summary>
    private static Brush CreateFrozenBrush(string hexColour)
    {
        var colourBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hexColour));
        colourBrush.Freeze();
        return colourBrush;
    }
}
