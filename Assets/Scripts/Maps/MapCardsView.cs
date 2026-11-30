using UnityEngine;

/// <summary>
/// IMGUI view of the map picker: a responsive, scrollable grid of cards (thumbnail, name, hotkey badge, kind tag) with the
/// current map highlighted. Positions come from <see cref="MapCardGrid"/>; a click or tap returns the card's catalog index.
/// </summary>
public static class MapCardsView
{
    private static readonly Color CardBackground = new Color(0.09f, 0.11f, 0.15f, 1f);
    private static readonly Color CardBorder = new Color(0.32f, 0.36f, 0.44f, 1f);
    private static readonly Color HoverBorder = new Color(0.95f, 0.97f, 1f, 1f);
    private static readonly Color CurrentBorder = new Color(0.35f, 0.95f, 0.45f, 1f);
    private static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);
    private static readonly Color Pill = new Color(0.04f, 0.05f, 0.08f, 0.82f);

    private static GUIStyle nameStyle;
    private static GUIStyle badgeStyle;
    private static GUIStyle tagStyle;

    /// <summary>
    /// Draws the grid in a scroll view of <paramref name="width"/> by <paramref name="height"/> virtual units and returns the
    /// catalog index that was clicked this frame, or -1.
    /// </summary>
    public static int Draw(float width, float height, ref Vector2 scroll, int currentIndex, MapSelector selector)
    {
        EnsureStyles();
        MapCardLayout layout = MapCardGrid.Compute(width, height, MapCatalog.Count);

        scroll = GUILayout.BeginScrollView(scroll, false, layout.NeedsScroll, GUI.skin.horizontalScrollbar,
            GUI.skin.verticalScrollbar, GUIStyle.none, GUILayout.Width(width), GUILayout.Height(height));
        Rect area = GUILayoutUtility.GetRect(layout.ContentWidth, layout.ContentHeight, GUILayout.ExpandWidth(false));

        int clicked = -1;
        for (int i = 0; i < MapCatalog.Count; i++)
        {
            Rect card = layout.Cards[i];
            card.x += area.x;
            card.y += area.y;
            if (DrawCard(card, layout.ThumbHeight, i, i == currentIndex, selector))
                clicked = i;
        }

        GUILayout.EndScrollView();

        if (layout.NeedsScroll)
            DragScroll(ref scroll, layout, height);
        return clicked;
    }

    private static void DragScroll(ref Vector2 scroll, MapCardLayout layout, float height)
    {
        Event e = Event.current;
        if (e.type != EventType.MouseDrag || !Input.touchSupported || Input.touchCount == 0)
            return;
        if (!GUILayoutUtility.GetLastRect().Contains(e.mousePosition))
            return;
        scroll.y = Mathf.Clamp(scroll.y - e.delta.y, 0f, Mathf.Max(0f, layout.ContentHeight - height));
    }

    private static bool DrawCard(Rect card, float thumbHeight, int index, bool isCurrent, MapSelector selector)
    {
        MapEntry map = MapCatalog.Maps[index];
        bool available = selector.IsMapAvailable(index);
        bool selectable = available && !isCurrent && !selector.IsLoading;
        bool hover = selectable && Event.current.type == EventType.Repaint && card.Contains(Event.current.mousePosition);

        Fill(card, isCurrent ? CurrentBorder : hover ? HoverBorder : CardBorder);
        Rect inner = new Rect(card.x + 2f, card.y + 2f, card.width - 4f, card.height - 4f);
        Fill(inner, CardBackground);

        Rect thumb = new Rect(inner.x, inner.y, inner.width, inner.width * MapCardGrid.ThumbAspect);
        if (Event.current.type == EventType.Repaint)
            GUI.DrawTexture(thumb, MapThumbnails.Get(map), ScaleMode.ScaleAndCrop, false);
        if (!available)
            Fill(thumb, Dim);

        DrawBadge(new Rect(thumb.x + 6f, thumb.y + 6f, 0f, 18f), MapCatalog.HotKeyLabel(map.HotKey), Pill, Color.white, false);
        if (isCurrent)
            DrawBadge(new Rect(thumb.xMax - 6f, thumb.y + 6f, 0f, 18f), "CURRENT", CurrentBorder, new Color(0.02f, 0.12f, 0.04f), true);
        else if (!available)
            DrawBadge(new Rect(thumb.xMax - 6f, thumb.y + 6f, 0f, 18f), "NOT BUILT", new Color(0.75f, 0.2f, 0.2f), Color.white, true);

        GUI.Label(new Rect(inner.x + 8f, thumb.yMax + 3f, inner.width - 16f, 22f), map.DisplayName, nameStyle);
        tagStyle.normal.textColor = KindColor(map.Kind);
        GUI.Label(new Rect(inner.x + 8f, thumb.yMax + 25f, inner.width - 16f, 16f), map.KindLabel, tagStyle);

        bool wasEnabled = GUI.enabled;
        GUI.enabled = wasEnabled && selectable;
        bool pressed = GUI.Button(card, GUIContent.none, GUIStyle.none);
        GUI.enabled = wasEnabled;
        return pressed;
    }

    private static void DrawBadge(Rect anchor, string text, Color background, Color textColor, bool rightAligned)
    {
        float width = badgeStyle.CalcSize(new GUIContent(text)).x + 12f;
        Rect rect = new Rect(rightAligned ? anchor.x - width : anchor.x, anchor.y, width, anchor.height);
        Fill(rect, background);
        badgeStyle.normal.textColor = textColor;
        GUI.Label(rect, text, badgeStyle);
    }

    public static Color KindColor(MapKind kind)
    {
        switch (kind)
        {
            case MapKind.Tactical: return new Color(1f, 0.68f, 0.25f);
            case MapKind.Practice1v1: return new Color(0.45f, 0.78f, 1f);
            default: return new Color(0.75f, 0.8f, 0.85f);
        }
    }

    private static void Fill(Rect rect, Color color)
    {
        if (Event.current.type == EventType.Repaint)
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);
    }

    private static void EnsureStyles()
    {
        if (nameStyle != null)
            return;
        nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
        nameStyle.normal.textColor = Color.white;
        badgeStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        badgeStyle.padding = new RectOffset(0, 0, 0, 0);
        tagStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
    }
}
