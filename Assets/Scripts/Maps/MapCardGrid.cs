using UnityEngine;

/// <summary>Where every map card goes inside the map picker, in virtual (GuiScale) units.</summary>
public readonly struct MapCardLayout
{
    public readonly Rect[] Cards;
    public readonly int Columns;
    public readonly int Rows;
    public readonly float CardWidth;
    public readonly float ThumbHeight;
    public readonly float CardHeight;
    public readonly float ContentWidth;
    public readonly float ContentHeight;
    public readonly bool NeedsScroll;

    public MapCardLayout(Rect[] cards, int columns, int rows, float cardWidth, float thumbHeight, float cardHeight,
        float contentWidth, float contentHeight, bool needsScroll)
    {
        Cards = cards;
        Columns = columns;
        Rows = rows;
        CardWidth = cardWidth;
        ThumbHeight = thumbHeight;
        CardHeight = cardHeight;
        ContentWidth = contentWidth;
        ContentHeight = contentHeight;
        NeedsScroll = needsScroll;
    }

    /// <summary>Index of the card under <paramref name="point"/> (content coordinates), or -1.</summary>
    public int HitTest(Vector2 point)
    {
        if (Cards == null)
            return -1;
        for (int i = 0; i < Cards.Length; i++)
        {
            if (Cards[i].Contains(point))
                return i;
        }
        return -1;
    }
}

/// <summary>
/// Pure responsive grid for the map picker cards: as many columns as fit the width, cards share the row evenly, the grid
/// wraps into rows and asks for a vertical scroll bar (reserving its width) when the rows are taller than the view.
/// </summary>
public static class MapCardGrid
{
    public const float PreferredCardWidth = 180f;
    public const float MaxCardWidth = 260f;
    public const float Gap = 10f;
    public const float FooterHeight = 46f;
    public const float ThumbAspect = 9f / 16f;
    public const float ScrollbarWidth = 16f;

    public static MapCardLayout Compute(float availableWidth, float viewHeight, int count)
    {
        count = Mathf.Max(0, count);
        MapCardLayout flat = Arrange(Mathf.Max(1f, availableWidth), count, false);
        if (flat.ContentHeight <= viewHeight)
            return flat;
        return Arrange(Mathf.Max(1f, availableWidth - ScrollbarWidth), count, true);
    }

    private static MapCardLayout Arrange(float width, int count, bool scroll)
    {
        int columns = Mathf.Max(1, Mathf.FloorToInt((width + Gap) / (PreferredCardWidth + Gap)));
        if (count > 0)
            columns = Mathf.Min(columns, count);
        float cardWidth = Mathf.Min(MaxCardWidth, (width - Gap * (columns - 1)) / columns);
        float thumb = cardWidth * ThumbAspect;
        float cardHeight = thumb + FooterHeight;
        int rows = count == 0 ? 0 : Mathf.CeilToInt(count / (float)columns);

        var cards = new Rect[count];
        for (int i = 0; i < count; i++)
        {
            int row = i / columns;
            int col = i % columns;
            cards[i] = new Rect(col * (cardWidth + Gap), row * (cardHeight + Gap), cardWidth, cardHeight);
        }

        float contentWidth = columns * cardWidth + Gap * (columns - 1);
        float contentHeight = rows == 0 ? 0f : rows * cardHeight + Gap * (rows - 1);
        return new MapCardLayout(cards, columns, rows, cardWidth, thumb, cardHeight, contentWidth, contentHeight, scroll);
    }
}
