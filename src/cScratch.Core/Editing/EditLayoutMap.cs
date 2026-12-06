namespace cScratch.Core.Editing;

/// <summary>Lays out the paragraphs of a document on demand and keeps their heights, so a very large document can scroll without being measured as a whole.</summary>
public sealed class EditLayoutMap
{
    /// <summary>Characters of cached paragraph layouts above which the ones far from the view are dropped.</summary>
    public const int MaxCachedCharacters = 2_000_000;

    private readonly EditDocument document;
    private readonly IEditTextMeasurer measurer;
    private readonly EditHeightTree heights = new();
    private readonly List<EditParagraphLayout?> layouts = [];
    private EditLayoutOptions options;
    private double measuredWidth;
    private long cachedCharacters;
    private long estimatedWidthVersion = -1;
    private double estimatedWidth;

    public EditLayoutMap(EditDocument document, IEditTextMeasurer measurer, EditLayoutOptions options)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(measurer);
        ArgumentNullException.ThrowIfNull(options);
        this.document = document;
        this.measurer = measurer;
        this.options = options;
        document.Changed += OnDocumentChanged;
        Reset();
    }

    /// <summary>Raised when measuring a paragraph shows a height other than the one assumed for it.</summary>
    public event EventHandler<EditParagraphHeightChangedEventArgs>? HeightChanged;

    public EditLayoutOptions Options => options;

    public int ParagraphCount => document.Lines.LineCount;

    public double TotalHeight => heights.Total;

    /// <summary>Width of the widest row seen or, without wrapping, the widest line estimated from its length.</summary>
    public double ContentWidth
    {
        get
        {
            if (options.IsWrapping)
            {
                return options.WrapWidth;
            }

            return Math.Max(measuredWidth, GetEstimatedWidth());
        }
    }

    /// <summary>Drops every measurement and starts again from estimates, after the font or the layout options changed.</summary>
    public void Reset(EditLayoutOptions newOptions)
    {
        ArgumentNullException.ThrowIfNull(newOptions);
        options = newOptions;
        Reset();
    }

    public void Reset()
    {
        layouts.Clear();
        layouts.AddRange(Enumerable.Repeat<EditParagraphLayout?>(null, ParagraphCount));
        heights.Rebuild(Enumerable.Range(0, ParagraphCount).Select(EstimateHeight).ToArray());
        measuredWidth = 0;
        cachedCharacters = 0;
        estimatedWidthVersion = -1;
    }

    public double GetParagraphTop(int paragraph)
    {
        return heights.GetTop(paragraph);
    }

    public double GetParagraphHeight(int paragraph)
    {
        return heights.GetHeight(paragraph);
    }

    public int FindParagraphAt(double y)
    {
        return heights.FindIndex(y);
    }

    /// <summary>The laid-out paragraph, measured now when it has not been.</summary>
    public EditParagraphLayout GetLayout(int paragraph)
    {
        if (layouts[paragraph] is { } cached)
        {
            return cached;
        }

        EditLineTable lines = document.Lines;
        EditParagraphLayout layout = EditLayoutBuilder.Build(measurer, document.GetLineText(paragraph), lines.GetLineStart(paragraph), options);
        layouts[paragraph] = layout;
        cachedCharacters += layout.Length;
        measuredWidth = Math.Max(measuredWidth, layout.Width);
        UpdateHeight(paragraph, layout.Height);
        return layout;
    }

    /// <summary>Drops the layouts of paragraphs outside the range once the cache outgrows its budget; their heights stay.</summary>
    public void Prune(int keepFirst, int keepLast)
    {
        if (cachedCharacters <= MaxCachedCharacters)
        {
            return;
        }

        for (int paragraph = 0; paragraph < layouts.Count; paragraph++)
        {
            if ((paragraph < keepFirst || paragraph > keepLast) && layouts[paragraph] is { } layout)
            {
                cachedCharacters -= layout.Length;
                layouts[paragraph] = null;
            }
        }
    }

    /// <summary>Where the position is drawn in document coordinates.</summary>
    public EditLayoutPoint GetPoint(int position, bool isUpstream)
    {
        EditLineTable lines = document.Lines;
        int clamped = Math.Clamp(position, 0, document.Length);
        int paragraph = lines.GetLineOfPosition(clamped);
        EditParagraphLayout layout = GetLayout(paragraph);
        int index = clamped - lines.GetLineStart(paragraph);
        int row = layout.FindRow(index, isUpstream);
        EditLayoutRow found = layout.GetRow(row);
        return new EditLayoutPoint(paragraph, row, layout.GetX(row, index), GetParagraphTop(paragraph) + found.Top, found.Height);
    }

    /// <summary>The position nearest to a point in document coordinates; a point below the text is the end of the document.</summary>
    public EditHitResult HitTest(double x, double y)
    {
        if (y >= TotalHeight)
        {
            return new EditHitResult(document.Length, false);
        }

        int paragraph = FindParagraphAt(y);
        EditParagraphLayout layout = GetLayout(paragraph);
        int row = layout.FindRowAtY(y - GetParagraphTop(paragraph));
        EditHitResult hit = layout.HitTest(row, x);
        return hit with { Position = document.Lines.GetLineStart(paragraph) + hit.Position };
    }

    /// <summary>The position a number of rows above or below, as close to goalX as the row allows; past the first or last row it is the start or end of the document.</summary>
    public EditHitResult MoveByRows(int position, bool isUpstream, double goalX, int rowDelta)
    {
        EditLayoutPoint point = GetPoint(position, isUpstream);
        int paragraph = point.Paragraph;
        int row = point.Row;
        int remaining = rowDelta;
        while (remaining != 0)
        {
            int rowCount = GetLayout(paragraph).RowCount;
            if (row + remaining >= 0 && row + remaining < rowCount)
            {
                row += remaining;
                break;
            }

            if (remaining > 0)
            {
                if (paragraph == ParagraphCount - 1)
                {
                    return new EditHitResult(document.Length, false);
                }

                remaining -= rowCount - row;
                paragraph++;
                row = 0;
            }
            else
            {
                if (paragraph == 0)
                {
                    return new EditHitResult(0, false);
                }

                remaining += row + 1;
                paragraph--;
                row = GetLayout(paragraph).RowCount - 1;
            }
        }

        EditHitResult hit = GetLayout(paragraph).HitTest(row, goalX);
        return hit with { Position = document.Lines.GetLineStart(paragraph) + hit.Position };
    }

    /// <summary>The first and last position of the row that holds the position, for Home and End.</summary>
    public EditRowBounds GetRowBounds(int position, bool isUpstream)
    {
        EditLineTable lines = document.Lines;
        int clamped = Math.Clamp(position, 0, document.Length);
        int paragraph = lines.GetLineOfPosition(clamped);
        EditParagraphLayout layout = GetLayout(paragraph);
        EditLayoutRow row = layout.GetRow(layout.FindRow(clamped - lines.GetLineStart(paragraph), isUpstream));
        int lineStart = lines.GetLineStart(paragraph);
        return new EditRowBounds(lineStart + row.Start, lineStart + row.End, row.End >= layout.Length);
    }

    private void UpdateHeight(int paragraph, double height)
    {
        double old = heights.GetHeight(paragraph);
        heights.SetHeight(paragraph, height);
        double current = heights.GetHeight(paragraph);
        if (current != old)
        {
            HeightChanged?.Invoke(this, new EditParagraphHeightChangedEventArgs(paragraph, old, current));
        }
    }

    private double EstimateHeight(int paragraph)
    {
        if (!options.IsWrapping)
        {
            return measurer.LineHeight;
        }

        double rows = Math.Ceiling(document.Lines.GetLineLength(paragraph) * measurer.SpaceWidth / options.WrapWidth);
        return Math.Max(1, rows) * measurer.LineHeight;
    }

    private double GetEstimatedWidth()
    {
        if (estimatedWidthVersion == document.Version)
        {
            return estimatedWidth;
        }

        EditLineTable lines = document.Lines;
        int longest = 0;
        for (int line = 0; line < lines.LineCount; line++)
        {
            longest = Math.Max(longest, lines.GetLineLength(line));
        }

        estimatedWidth = longest * measurer.SpaceWidth;
        estimatedWidthVersion = document.Version;
        return estimatedWidth;
    }

    private void OnDocumentChanged(object? sender, EditDocumentChangedEventArgs e)
    {
        List<EditLineChange> structural = [];
        foreach (EditLineChange change in e.LineChanges)
        {
            if (change.IsStructural)
            {
                SpliceParagraphs(change);
                structural.Add(change);
                continue;
            }

            for (int paragraph = change.FirstLine; paragraph < change.FirstLine + change.NewCount; paragraph++)
            {
                Invalidate(paragraph);
            }
        }

        foreach (EditLineChange change in structural)
        {
            for (int paragraph = change.FirstLine; paragraph < change.FirstLine + change.NewCount && paragraph < ParagraphCount; paragraph++)
            {
                heights.SetHeight(paragraph, EstimateHeight(paragraph));
            }
        }
    }

    /// <summary>Forgets the measurement of a paragraph, for when something that sizes its content changed; a measured paragraph keeps its height until it is measured again.</summary>
    public void Invalidate(int paragraph)
    {
        if (layouts[paragraph] is not { } layout)
        {
            heights.SetHeight(paragraph, EstimateHeight(paragraph));
            return;
        }

        cachedCharacters -= layout.Length;
        layouts[paragraph] = null;
    }

    private void SpliceParagraphs(EditLineChange change)
    {
        for (int paragraph = change.FirstLine; paragraph < change.FirstLine + change.OldCount; paragraph++)
        {
            if (layouts[paragraph] is { } layout)
            {
                cachedCharacters -= layout.Length;
            }
        }

        layouts.RemoveRange(change.FirstLine, change.OldCount);
        layouts.InsertRange(change.FirstLine, Enumerable.Repeat<EditParagraphLayout?>(null, change.NewCount));
        heights.Splice(change.FirstLine, change.OldCount, Enumerable.Repeat(measurer.LineHeight, change.NewCount).ToArray());
    }
}
