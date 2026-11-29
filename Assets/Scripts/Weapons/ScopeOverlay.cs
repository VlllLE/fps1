using UnityEngine;

/// <summary>
/// Draws the scope picture while a <see cref="WeaponController"/> reports <see cref="WeaponController.IsScoped"/>: a
/// black field around a circular lens with a soft vignette, a duplex reticle with mil dots, the current magnification
/// and a breath gauge. Everything is generated at runtime. One overlay per scene follows whichever weapon attached last.
/// </summary>
[DisallowMultipleComponent]
public sealed class ScopeOverlay : MonoBehaviour
{
    public const string ObjectName = "ScopeOverlay";

    private const int MaskSize = 512;
    private const float LensFraction = 0.94f;

    private static Texture2D maskTexture;
    private static GUIStyle labelStyle;

    public static ScopeOverlay Instance { get; private set; }

    public WeaponController Source { get; private set; }

    /// <summary>True while the overlay is being drawn this frame.</summary>
    public bool Visible => Source != null && Source.IsScoped;

    /// <summary>Points the (single, lazily created) overlay at <paramref name="weapon"/>.</summary>
    public static ScopeOverlay Attach(WeaponController weapon)
    {
        if (Instance == null)
        {
            var go = new GameObject(ObjectName);
            Instance = go.AddComponent<ScopeOverlay>();
        }
        Instance.Source = weapon;
        return Instance;
    }

    private readonly System.Collections.Generic.List<GameObject> hiddenCrosshairs = new System.Collections.Generic.List<GameObject>();

    private void LateUpdate()
    {
        SetCrosshairHidden(Visible);
    }

    private void OnDestroy()
    {
        SetCrosshairHidden(false);
        if (Instance == this)
            Instance = null;
    }

    // The HUD crosshair lives in the UI assembly; the scope reticle replaces it while the lens is up.
    private void SetCrosshairHidden(bool hide)
    {
        if (hide)
        {
            if (hiddenCrosshairs.Count > 0)
                return;
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name == "Crosshair" && t.gameObject.activeSelf)
                {
                    t.gameObject.SetActive(false);
                    hiddenCrosshairs.Add(t.gameObject);
                }
            }
        }
        else if (hiddenCrosshairs.Count > 0)
        {
            foreach (GameObject go in hiddenCrosshairs)
            {
                if (go != null)
                    go.SetActive(true);
            }
            hiddenCrosshairs.Clear();
        }
    }

    /// <summary>
    /// Alpha of the scope mask at distance <paramref name="r"/> from the lens centre, where 1 is the lens rim:
    /// clear in the middle, a soft vignette toward the rim and fully black outside it.
    /// </summary>
    public static float MaskAlpha(float r)
    {
        if (r >= 1f)
            return 1f;
        if (r <= 0.72f)
            return 0f;
        if (r <= 0.96f)
            return Mathf.SmoothStep(0f, 0.55f, (r - 0.72f) / 0.24f);
        return Mathf.Lerp(0.55f, 1f, (r - 0.96f) / 0.04f);
    }

    private static Texture2D BuildMask()
    {
        var tex = new Texture2D(MaskSize, MaskSize, TextureFormat.RGBA32, false)
        {
            name = "ScopeMask",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };

        var pixels = new Color32[MaskSize * MaskSize];
        float half = (MaskSize - 1) * 0.5f;
        for (int y = 0; y < MaskSize; y++)
        {
            for (int x = 0; x < MaskSize; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float a = MaskAlpha(Mathf.Sqrt(dx * dx + dy * dy));
                pixels[y * MaskSize + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(a * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private void OnGUI()
    {
        if (!Visible || Event.current.type != EventType.Repaint)
            return;

        GUI.depth = 5;
        float w = Screen.width;
        float h = Screen.height;
        float diameter = Mathf.Min(w, h) * LensFraction;
        var lens = new Rect((w - diameter) * 0.5f, (h - diameter) * 0.5f, diameter, diameter);

        if (maskTexture == null)
            maskTexture = BuildMask();

        Color previous = GUI.color;
        Texture2D white = Texture2D.whiteTexture;

        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0f, 0f, lens.xMin, h), white);
        GUI.DrawTexture(new Rect(lens.xMax, 0f, w - lens.xMax, h), white);
        GUI.DrawTexture(new Rect(lens.xMin, 0f, lens.width, lens.yMin), white);
        GUI.DrawTexture(new Rect(lens.xMin, lens.yMax, lens.width, h - lens.yMax), white);

        GUI.color = Color.white;
        GUI.DrawTexture(lens, maskTexture);

        DrawReticle(lens);
        DrawReadout(lens);
        GUI.color = previous;
    }

    private static void DrawReticle(Rect lens)
    {
        Texture2D white = Texture2D.whiteTexture;
        Vector2 c = lens.center;
        float r = lens.width * 0.5f;
        float thin = Mathf.Max(1f, lens.width / 700f);
        float thick = thin * 4f;
        float gap = r * 0.06f;
        float inner = r * 0.34f;

        GUI.color = new Color(0f, 0f, 0f, 0.92f);

        // Thin duplex crosshair across the whole lens, with a gap at the centre.
        GUI.DrawTexture(new Rect(c.x - r * 0.96f, c.y - thin * 0.5f, r * 0.96f - gap, thin), white);
        GUI.DrawTexture(new Rect(c.x + gap, c.y - thin * 0.5f, r * 0.96f - gap, thin), white);
        GUI.DrawTexture(new Rect(c.x - thin * 0.5f, c.y - r * 0.96f, thin, r * 0.96f - gap), white);
        GUI.DrawTexture(new Rect(c.x - thin * 0.5f, c.y + gap, thin, r * 0.96f - gap), white);

        // Thick outer posts of the duplex reticle.
        GUI.DrawTexture(new Rect(c.x - r * 0.72f, c.y - thick * 0.5f, r * 0.72f - inner, thick), white);
        GUI.DrawTexture(new Rect(c.x + inner, c.y - thick * 0.5f, r * 0.72f - inner, thick), white);
        GUI.DrawTexture(new Rect(c.x - thick * 0.5f, c.y + inner, thick, r * 0.72f - inner), white);

        // Mil dots along both axes.
        float dot = thick * 1.1f;
        for (int i = 1; i <= 4; i++)
        {
            float d = gap + i * r * 0.075f;
            if (d >= inner)
                break;
            GUI.DrawTexture(new Rect(c.x - d - dot * 0.5f, c.y - dot * 0.5f, dot, dot), white);
            GUI.DrawTexture(new Rect(c.x + d - dot * 0.5f, c.y - dot * 0.5f, dot, dot), white);
            GUI.DrawTexture(new Rect(c.x - dot * 0.5f, c.y + d - dot * 0.5f, dot, dot), white);
        }

        GUI.color = new Color(1f, 0.15f, 0.1f, 0.9f);
        GUI.DrawTexture(new Rect(c.x - thin, c.y - thin, thin * 2f, thin * 2f), white);
    }

    private void DrawReadout(Rect lens)
    {
        if (Source == null)
            return;

        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
        }

        labelStyle.fontSize = Mathf.Max(11, Mathf.RoundToInt(lens.height * 0.028f));
        GUI.color = new Color(0.85f, 0.9f, 1f, 0.9f);
        string zoom = Source.Scope != null && Source.Scope.Variable
            ? $"{Source.ScopeMagnification:0}x  (wheel / Z)"
            : $"{Source.ScopeMagnification:0}x";
        GUI.Label(new Rect(lens.center.x - 120f, lens.yMax - lens.height * 0.19f, 240f, 28f), zoom, labelStyle);

        float barWidth = lens.width * 0.18f;
        var bar = new Rect(lens.center.x - barWidth * 0.5f, lens.yMax - lens.height * 0.12f, barWidth, 5f);
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(bar, Texture2D.whiteTexture);
        GUI.color = Source.ScopeWinded ? new Color(1f, 0.35f, 0.25f, 0.95f)
            : Source.ScopeHoldingBreath ? new Color(0.5f, 0.85f, 1f, 0.95f)
            : new Color(1f, 1f, 1f, 0.7f);
        GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Source.ScopeBreath, bar.height), Texture2D.whiteTexture);
    }
}
