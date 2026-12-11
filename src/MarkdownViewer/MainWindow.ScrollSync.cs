using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace MarkdownViewer;

/// <summary>
/// Synchronised scrolling in edit mode (View → Sync scrolling of editor and preview).
///
/// How it works: when the preview is rendered, the renderer remembers for every block (paragraph, heading, list item,
/// table cell, code block ...) the character index in the Markdown text where it comes from. Here those blocks are
/// measured in the preview, which gives a list of "anchors": (character index in the text, scroll offset in the preview).
///
/// Scrolling the editor: the character at the top of the editor is looked up between two anchors and the preview is
/// scrolled to the matching place in between. Scrolling the preview works the same way in the other direction.
/// </summary>
public partial class MainWindow
{
    /// <summary>
    /// After this pane scrolls the other one, the other pane's own scroll events are ignored until this time
    /// (Environment.TickCount64), so the two panes do not push each other back and forth.
    /// </summary>
    private long ignoreEditorScrollUntilTicks;

    /// <summary>Same as <see cref="ignoreEditorScrollUntilTicks"/>, for the preview.</summary>
    private long ignorePreviewScrollUntilTicks;

    /// <summary>How long (milliseconds) the scroll events of a pane that was scrolled by code are ignored.</summary>
    private const int ProgrammaticScrollQuietMilliseconds = 150;

    /// <summary>
    /// Measured anchors of the current preview: source character indexes (ascending) and the preview scroll offsets
    /// where those blocks start (never decreasing). Null until measured; cleared when the preview changes size or content.
    /// </summary>
    private ScrollSyncAnchors? cachedScrollSyncAnchors;

    /// <summary>Character indexes in the text and the matching preview scroll offsets, both sorted.</summary>
    private sealed record ScrollSyncAnchors(double[] SourceCharacterIndexes, double[] PreviewOffsets);

    /// <summary>True when the panes should follow each other: edit mode is on, sync is on, and a normal document is shown.</summary>
    private bool IsScrollSyncActive =>
        isEditMode
        && appSettings.SyncScrollEditorAndPreview
        && currentRenderer != null
        && DocumentReader.Document != null;

    /// <summary>View → Sync scrolling: turns synchronised scrolling on or off and remembers it in settings.json.</summary>
    private void SyncScrollMenuItem_Click(object sender, RoutedEventArgs clickDetails)
    {
        appSettings.SyncScrollEditorAndPreview = SyncScrollMenuItem.IsChecked;
        SaveSettingsOrWarn();

        // When turned on, bring the preview to where the editor is right away.
        if (IsScrollSyncActive)
        {
            SyncPreviewToEditor();
        }
    }

    /// <summary>Forgets the measured block positions, so they are measured again at the next scroll.</summary>
    private void InvalidateScrollSyncAnchors() => cachedScrollSyncAnchors = null;

    /// <summary>The editor was scrolled (by the user, by typing or by moving the caret): move the preview along.</summary>
    private void MarkdownEditor_ScrollChanged(object sender, ScrollChangedEventArgs scrollDetails)
    {
        // Only the editor's own scroll viewer counts, and only vertical movement.
        if (scrollDetails.OriginalSource is not ScrollViewer || scrollDetails.VerticalChange == 0 && scrollDetails.ExtentHeightChange == 0)
        {
            return;
        }
        if (!IsScrollSyncActive || Environment.TickCount64 < ignoreEditorScrollUntilTicks)
        {
            return;
        }
        SyncPreviewToEditor();
    }

    /// <summary>The preview was scrolled or changed size: move the editor along, or measure the blocks again.</summary>
    private void DocumentReader_ScrollChanged(object sender, ScrollChangedEventArgs scrollDetails)
    {
        // Code blocks and other controls inside the document have scroll viewers of their own; ignore those.
        var previewScrollViewer = FindDescendant<ScrollViewer>(DocumentReader);
        if (previewScrollViewer == null || !ReferenceEquals(scrollDetails.OriginalSource, previewScrollViewer))
        {
            return;
        }

        // A different height or width moves the blocks (for example when a Mermaid diagram has been drawn,
        // or the window or zoom changed). Measure again and let the editor decide where the preview should be.
        if (scrollDetails.ExtentHeightChange != 0 || scrollDetails.ViewportWidthChange != 0 || scrollDetails.ViewportHeightChange != 0)
        {
            InvalidateScrollSyncAnchors();
            if (IsScrollSyncActive)
            {
                SyncPreviewToEditor();
            }
            return;
        }

        if (scrollDetails.VerticalChange == 0 || !IsScrollSyncActive || Environment.TickCount64 < ignorePreviewScrollUntilTicks)
        {
            return;
        }
        SyncEditorToPreview();
    }

    /// <summary>Scrolls the preview so that it shows the part of the document that is at the top of the editor.</summary>
    private void SyncPreviewToEditor()
    {
        if (!IsScrollSyncActive)
        {
            return;
        }
        var editorScrollViewer = FindDescendant<ScrollViewer>(MarkdownEditor);
        var previewScrollViewer = FindDescendant<ScrollViewer>(DocumentReader);
        var anchors = GetScrollSyncAnchors(previewScrollViewer);
        if (editorScrollViewer == null || previewScrollViewer == null || anchors == null)
        {
            return;
        }

        double targetPreviewOffset;
        if (editorScrollViewer.VerticalOffset >= editorScrollViewer.ScrollableHeight - 1 && editorScrollViewer.ScrollableHeight > 0)
        {
            // The editor shows the end of the text, so the preview shows the end of the page too.
            targetPreviewOffset = previewScrollViewer.ScrollableHeight;
        }
        else
        {
            double topCharacterIndex = GetEditorTopCharacterIndex(editorScrollViewer);
            targetPreviewOffset = Interpolate(topCharacterIndex, anchors.SourceCharacterIndexes, anchors.PreviewOffsets);
        }

        targetPreviewOffset = Math.Clamp(targetPreviewOffset, 0, previewScrollViewer.ScrollableHeight);
        if (Math.Abs(targetPreviewOffset - previewScrollViewer.VerticalOffset) < 1)
        {
            return;
        }
        ignorePreviewScrollUntilTicks = Environment.TickCount64 + ProgrammaticScrollQuietMilliseconds;
        previewScrollViewer.ScrollToVerticalOffset(targetPreviewOffset);
    }

    /// <summary>Scrolls the editor so that its top line is the text of the block at the top of the preview.</summary>
    private void SyncEditorToPreview()
    {
        var editorScrollViewer = FindDescendant<ScrollViewer>(MarkdownEditor);
        var previewScrollViewer = FindDescendant<ScrollViewer>(DocumentReader);
        var anchors = GetScrollSyncAnchors(previewScrollViewer);
        double editorLineHeight = GetEditorLineHeight(editorScrollViewer);
        if (editorScrollViewer == null || previewScrollViewer == null || anchors == null || editorLineHeight <= 0)
        {
            return;
        }

        double targetEditorOffset;
        if (previewScrollViewer.VerticalOffset >= previewScrollViewer.ScrollableHeight - 1 && previewScrollViewer.ScrollableHeight > 0)
        {
            // The preview shows the end of the page, so the editor shows the end of the text too.
            targetEditorOffset = editorScrollViewer.ScrollableHeight;
        }
        else
        {
            // Preview offset → character index in the text → (wrapped) line in the editor → editor offset.
            double topCharacterIndex = Interpolate(previewScrollViewer.VerticalOffset, anchors.PreviewOffsets, anchors.SourceCharacterIndexes);
            targetEditorOffset = GetEditorLinePosition(topCharacterIndex) * editorLineHeight;
        }

        targetEditorOffset = Math.Clamp(targetEditorOffset, 0, editorScrollViewer.ScrollableHeight);
        if (Math.Abs(targetEditorOffset - editorScrollViewer.VerticalOffset) < 1)
        {
            return;
        }
        ignoreEditorScrollUntilTicks = Environment.TickCount64 + ProgrammaticScrollQuietMilliseconds;
        editorScrollViewer.ScrollToVerticalOffset(targetEditorOffset);
    }

    // ------------------------------------------------------------------
    // Editor geometry
    // ------------------------------------------------------------------

    /// <summary>
    /// Height of one line in the editor. All lines have the same height (one font, one size), so the total height
    /// divided by the number of (wrapped) lines gives it. Returns 0 if the editor has not been laid out yet.
    /// </summary>
    private double GetEditorLineHeight(ScrollViewer? editorScrollViewer)
    {
        int visualLineCount = MarkdownEditor.LineCount;
        if (editorScrollViewer == null || visualLineCount <= 0 || editorScrollViewer.ExtentHeight <= 0)
        {
            return 0;
        }
        return editorScrollViewer.ExtentHeight / visualLineCount;
    }

    /// <summary>
    /// The character index at the top edge of the editor, with a fraction for a line that is partly scrolled out
    /// (so the preview moves smoothly, also inside a long wrapped paragraph).
    /// </summary>
    private double GetEditorTopCharacterIndex(ScrollViewer editorScrollViewer)
    {
        double editorLineHeight = GetEditorLineHeight(editorScrollViewer);
        int visualLineCount = MarkdownEditor.LineCount;
        if (editorLineHeight <= 0 || visualLineCount <= 0)
        {
            return 0;
        }

        // Which (wrapped) line is at the top, and how much of it is scrolled out.
        double exactTopLine = editorScrollViewer.VerticalOffset / editorLineHeight;
        int topLineIndex = Math.Clamp((int)Math.Floor(exactTopLine), 0, visualLineCount - 1);
        double partOfLineScrolledOut = Math.Clamp(exactTopLine - topLineIndex, 0, 1);

        int lineStartCharacterIndex = MarkdownEditor.GetCharacterIndexFromLineIndex(topLineIndex);
        int nextLineStartCharacterIndex = topLineIndex + 1 < visualLineCount
            ? MarkdownEditor.GetCharacterIndexFromLineIndex(topLineIndex + 1)
            : MarkdownEditor.Text.Length;
        if (lineStartCharacterIndex < 0)
        {
            return 0;
        }
        return lineStartCharacterIndex + partOfLineScrolledOut * Math.Max(0, nextLineStartCharacterIndex - lineStartCharacterIndex);
    }

    /// <summary>
    /// The (wrapped) line in the editor that holds the given character, with a fraction for how far into that
    /// line the character is. Multiply by the line height to get the editor's scroll offset.
    /// </summary>
    private double GetEditorLinePosition(double characterIndex)
    {
        int textLength = MarkdownEditor.Text.Length;
        int wholeCharacterIndex = Math.Clamp((int)Math.Floor(characterIndex), 0, textLength);
        int lineIndex = MarkdownEditor.GetLineIndexFromCharacterIndex(Math.Min(wholeCharacterIndex, Math.Max(0, textLength - 1)));
        if (lineIndex < 0)
        {
            return 0;
        }

        int lineStartCharacterIndex = MarkdownEditor.GetCharacterIndexFromLineIndex(lineIndex);
        int lineLength = MarkdownEditor.GetLineLength(lineIndex);
        double partOfLine = lineLength > 0 ? Math.Clamp((characterIndex - lineStartCharacterIndex) / lineLength, 0, 1) : 0;
        return lineIndex + partOfLine;
    }

    // ------------------------------------------------------------------
    // Preview geometry
    // ------------------------------------------------------------------

    /// <summary>
    /// Returns the anchors of the current preview, measuring them if needed. Null when the preview cannot be
    /// measured yet (not laid out, or no blocks).
    /// </summary>
    private ScrollSyncAnchors? GetScrollSyncAnchors(ScrollViewer? previewScrollViewer)
    {
        if (cachedScrollSyncAnchors != null)
        {
            return cachedScrollSyncAnchors;
        }
        if (previewScrollViewer == null || currentRenderer == null || DocumentReader.Document is not FlowDocument shownDocument)
        {
            return null;
        }
        cachedScrollSyncAnchors = MeasureScrollSyncAnchors(previewScrollViewer, shownDocument);
        return cachedScrollSyncAnchors;
    }

    /// <summary>
    /// Measures where every rendered block starts in the preview and pairs it with its source character index.
    /// </summary>
    private ScrollSyncAnchors? MeasureScrollSyncAnchors(ScrollViewer previewScrollViewer, FlowDocument shownDocument)
    {
        // Top of every block, in the viewer's own coordinates. Blocks the viewer cannot place are left out.
        var measuredBlocks = new List<(int SourceCharacterIndex, double BlockTop)>();
        foreach (var (renderedBlock, sourceCharacterIndex) in currentRenderer!.SourceAnchors)
        {
            if (TryGetTop(renderedBlock.ContentStart, out double blockTop))
            {
                measuredBlocks.Add((sourceCharacterIndex, blockTop));
            }
        }
        if (measuredBlocks.Count == 0)
        {
            return null;
        }

        // The document's first and last positions give its height in the same coordinates.
        double documentTop = measuredBlocks.Min(measuredBlock => measuredBlock.BlockTop);
        double documentBottom = TryGetBottom(shownDocument.ContentEnd, out double contentEndBottom)
            ? contentEndBottom
            : measuredBlocks.Max(measuredBlock => measuredBlock.BlockTop);

        // Depending on the zoom, the measured positions are either already zoomed or not. Compare the measured
        // height with the scrollable height to find out which, so the offsets match the scroll bar.
        double zoomFactor = DocumentReader.Zoom / 100.0;
        double pagePaddingHeight = (shownDocument.PagePadding.Top + shownDocument.PagePadding.Bottom) * zoomFactor;
        double measuredContentHeight = documentBottom - documentTop;
        double errorIfNotZoomed = Math.Abs(measuredContentHeight * zoomFactor + pagePaddingHeight - previewScrollViewer.ExtentHeight);
        double errorIfZoomed = Math.Abs(measuredContentHeight + pagePaddingHeight - previewScrollViewer.ExtentHeight);
        double positionScale = errorIfNotZoomed < errorIfZoomed ? zoomFactor : 1.0;

        // Build the anchor list: the start of the text is the top of the page, then every block in text order.
        // Blocks that would go upwards (for example footnotes, which are shown at the end) are skipped, so the
        // offsets never decrease and the lookup stays simple.
        var sourceCharacterIndexes = new List<double> { 0 };
        var previewOffsets = new List<double> { 0 };
        foreach (var (sourceCharacterIndex, blockTop) in measuredBlocks.OrderBy(measuredBlock => measuredBlock.SourceCharacterIndex))
        {
            double previewOffset = (blockTop - documentTop) * positionScale;
            if (sourceCharacterIndex <= sourceCharacterIndexes[^1] || previewOffset < previewOffsets[^1])
            {
                continue;
            }
            sourceCharacterIndexes.Add(sourceCharacterIndex);
            previewOffsets.Add(previewOffset);
        }

        // The end of the text is the end of the page content.
        int textLength = MarkdownEditor.Text.Length;
        double endOffset = Math.Max(previewOffsets[^1], measuredContentHeight * positionScale);
        if (textLength > sourceCharacterIndexes[^1])
        {
            sourceCharacterIndexes.Add(textLength);
            previewOffsets.Add(endOffset);
        }

        return new ScrollSyncAnchors(sourceCharacterIndexes.ToArray(), previewOffsets.ToArray());
    }

    /// <summary>Top edge of the character at a position in the preview; false if the viewer cannot tell.</summary>
    private static bool TryGetTop(TextPointer position, out double topEdge)
    {
        var characterRect = position.GetCharacterRect(LogicalDirection.Forward);
        topEdge = characterRect.IsEmpty ? 0 : characterRect.Top;
        return !characterRect.IsEmpty && !double.IsNaN(characterRect.Top) && !double.IsInfinity(characterRect.Top);
    }

    /// <summary>Bottom edge of the character before a position in the preview; false if the viewer cannot tell.</summary>
    private static bool TryGetBottom(TextPointer position, out double bottomEdge)
    {
        var characterRect = position.GetCharacterRect(LogicalDirection.Backward);
        bottomEdge = characterRect.IsEmpty ? 0 : characterRect.Bottom;
        return !characterRect.IsEmpty && !double.IsNaN(characterRect.Bottom) && !double.IsInfinity(characterRect.Bottom);
    }

    /// <summary>
    /// Straight-line lookup: finds the two known points around <paramref name="inputValue"/> in <paramref name="knownInputs"/>
    /// (sorted ascending) and returns the value the same share of the way between the matching <paramref name="knownOutputs"/>.
    /// </summary>
    private static double Interpolate(double inputValue, IReadOnlyList<double> knownInputs, IReadOnlyList<double> knownOutputs)
    {
        if (knownInputs.Count == 0)
        {
            return 0;
        }
        if (inputValue <= knownInputs[0])
        {
            return knownOutputs[0];
        }
        if (inputValue >= knownInputs[^1])
        {
            return knownOutputs[^1];
        }

        // Binary search for the last known input that is not larger than the value.
        int lowerIndex = 0;
        int upperIndex = knownInputs.Count - 1;
        while (upperIndex - lowerIndex > 1)
        {
            int middleIndex = (lowerIndex + upperIndex) / 2;
            if (knownInputs[middleIndex] <= inputValue)
            {
                lowerIndex = middleIndex;
            }
            else
            {
                upperIndex = middleIndex;
            }
        }

        double inputSpan = knownInputs[upperIndex] - knownInputs[lowerIndex];
        double shareOfTheWay = inputSpan > 0 ? (inputValue - knownInputs[lowerIndex]) / inputSpan : 0;
        return knownOutputs[lowerIndex] + shareOfTheWay * (knownOutputs[upperIndex] - knownOutputs[lowerIndex]);
    }
}
