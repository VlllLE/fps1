using System.Collections.Generic;
using UnityEngine;

/// <summary>How a combatant relates to the local player.</summary>
public enum TeamRelation
{
    Neutral,
    Friendly,
    Enemy
}

/// <summary>
/// Look and sizing rules for team markers: friends are blue, enemies are red, whichever side (attack or defend)
/// they happen to be on. Pure functions so they can be tested without a scene.
/// </summary>
public static class TeamMarkerStyle
{
    public static readonly Color FriendlyColor = new Color(0.25f, 0.62f, 1f);
    public static readonly Color EnemyColor = new Color(1f, 0.28f, 0.24f);

    /// <summary>Farthest a friendly marker is drawn.</summary>
    public const float FriendlyMaxDistance = 160f;

    /// <summary>Enemy markers are subtle: only close, only in line of sight.</summary>
    public const float EnemyMaxDistance = 45f;

    public static TeamRelation Classify(CombatTeam viewer, CombatTeam other)
    {
        if (viewer == CombatTeam.None || other == CombatTeam.None)
            return TeamRelation.Neutral;
        return viewer == other ? TeamRelation.Friendly : TeamRelation.Enemy;
    }

    public static Color ColorOf(TeamRelation relation)
    {
        switch (relation)
        {
            case TeamRelation.Friendly: return FriendlyColor;
            case TeamRelation.Enemy: return EnemyColor;
            default: return Color.white;
        }
    }

    /// <summary>Colour for a side's HUD element as seen by <paramref name="viewer"/>: friendly blue, enemy red.</summary>
    public static Color HudColor(CombatTeam side, CombatTeam viewer)
    {
        TeamRelation relation = Classify(viewer, side);
        return relation == TeamRelation.Neutral ? CombatTeams.ColorOf(side) : ColorOf(relation);
    }

    /// <summary>Suit colour a body wears so it reads as friend or foe at a glance.</summary>
    public static Color BodyTint(TeamRelation relation)
    {
        switch (relation)
        {
            case TeamRelation.Friendly: return new Color(0.16f, 0.36f, 0.72f);
            case TeamRelation.Enemy: return new Color(0.72f, 0.2f, 0.16f);
            default: return new Color(0.5f, 0.5f, 0.5f);
        }
    }

    /// <summary>Marker size multiplier: big up close, shrinking with distance but never vanishing.</summary>
    public static float Scale(float distance)
    {
        return Mathf.Lerp(1.25f, 0.5f, Mathf.Clamp01(distance / 90f));
    }

    /// <summary>Marker opacity: solid nearby, fading out towards the far end of its range.</summary>
    public static float Alpha(TeamRelation relation, float distance)
    {
        if (relation == TeamRelation.Enemy)
            return 0.55f * (1f - Mathf.Clamp01(distance / EnemyMaxDistance) * 0.5f);
        return Mathf.Lerp(1f, 0.5f, Mathf.InverseLerp(30f, FriendlyMaxDistance, distance));
    }

    /// <summary>Whether a marker is drawn at all (friends show through walls, enemies only when seen).</summary>
    public static bool IsDrawn(TeamRelation relation, float distance, bool occluded, bool onScreen)
    {
        if (!onScreen)
            return false;
        switch (relation)
        {
            case TeamRelation.Friendly: return distance <= FriendlyMaxDistance;
            case TeamRelation.Enemy: return !occluded && distance <= EnemyMaxDistance;
            default: return false;
        }
    }
}

/// <summary>What the marker overlay worked out for one bot this frame.</summary>
public struct TeamMarkerEntry
{
    public BotController bot;
    public TeamRelation relation;
    public float distance;
    public bool occluded;
    public bool onScreen;
    public bool drawn;
    public Vector2 guiPosition;
    public float scale;
    public float alpha;
}

/// <summary>
/// Overlay that tells friends from enemies in every mode with teams: a blue chevron and name above each teammate
/// (visible through walls, sized by distance), a faint red chevron only on enemies you can actually see, and a
/// blue or red suit on every bot. Created automatically; does nothing while the local player has no team.
/// </summary>
[DisallowMultipleComponent]
public sealed class TeamMarkers : MonoBehaviour
{
    private const float HeadOffset = 2.0f;
    private const float RefreshInterval = 0.25f;

    private static Texture2D chevron;
    private static GUIStyle nameStyle;

    private readonly List<TeamMarkerEntry> entries = new List<TeamMarkerEntry>();
    private readonly Dictionary<BotController, TeamRelation> tinted = new Dictionary<BotController, TeamRelation>();
    private readonly List<BotController> stale = new List<BotController>();
    private float nextCleanUp;

    public static TeamMarkers Instance { get; private set; }

    /// <summary>Switch for scripted shots and tests.</summary>
    public static bool Visible { get; set; } = true;

    public IReadOnlyList<TeamMarkerEntry> Entries => entries;

    /// <summary>The relation the bot's suit was last tinted for (friendly blue or enemy red).</summary>
    public bool TryGetTint(BotController bot, out TeamRelation relation)
    {
        return tinted.TryGetValue(bot, out relation);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null)
            return;
        var go = new GameObject("TeamMarkers");
        DontDestroyOnLoad(go);
        go.AddComponent<TeamMarkers>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void LateUpdate()
    {
        Refresh(Camera.main, PlayerHealth.Local);
    }

    /// <summary>Recomputes every marker for <paramref name="camera"/>; the local player's team is the point of view.</summary>
    public void Refresh(Camera camera, PlayerHealth viewer)
    {
        entries.Clear();
        CombatTeam viewerTeam = viewer != null ? viewer.Team : CombatTeam.None;
        if (viewerTeam == CombatTeam.None)
        {
            ClearTints();
            return;
        }

        bool cleanUp = Time.unscaledTime >= nextCleanUp;
        if (cleanUp)
            nextCleanUp = Time.unscaledTime + RefreshInterval;

        IReadOnlyList<BotController> bots = BotController.All;
        for (int i = 0; i < bots.Count; i++)
        {
            BotController bot = bots[i];
            if (bot == null || bot.Team == CombatTeam.None)
                continue;

            TeamRelation relation = TeamMarkerStyle.Classify(viewerTeam, bot.Team);
            ApplyTint(bot, relation);

            if (camera == null || bot.IsDead)
                continue;

            var entry = new TeamMarkerEntry { bot = bot, relation = relation };
            Vector3 eye = camera.transform.position;
            Vector3 head = bot.transform.position + Vector3.up * HeadOffset;
            entry.distance = Vector3.Distance(eye, bot.transform.position);
            entry.occluded = IsOccluded(eye, bot);
            Vector3 screen = camera.WorldToScreenPoint(head);
            entry.onScreen = screen.z > 0.1f && screen.x > -40f && screen.x < Screen.width + 40f
                && screen.y > -40f && screen.y < Screen.height + 40f;
            entry.guiPosition = new Vector2(screen.x, Screen.height - screen.y);
            entry.scale = TeamMarkerStyle.Scale(entry.distance);
            entry.alpha = TeamMarkerStyle.Alpha(relation, entry.distance);
            entry.drawn = TeamMarkerStyle.IsDrawn(relation, entry.distance, entry.occluded, entry.onScreen);
            entries.Add(entry);
        }

        if (cleanUp)
            DropStaleTints();
    }

    private static bool IsOccluded(Vector3 eye, BotController bot)
    {
        Vector3 target = bot.transform.position + Vector3.up * 1.4f;
        Vector3 direction = target - eye;
        float length = direction.magnitude;
        if (length < 0.5f)
            return false;
        RaycastHit[] hits = Physics.RaycastAll(eye, direction / length, length - 0.05f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider collider = hits[i].collider;
            if (collider == null)
                continue;
            if (collider.GetComponentInParent<BotController>() != null || collider.GetComponentInParent<PlayerHealth>() != null)
                continue;
            return true;
        }

        return false;
    }

    private void ApplyTint(BotController bot, TeamRelation relation)
    {
        if (bot.Body == null)
            return;
        if (tinted.TryGetValue(bot, out TeamRelation previous) && previous == relation)
            return;
        tinted[bot] = relation;
        bot.Body.SetPalette(HumanoidPalette.ForTarget(TeamMarkerStyle.BodyTint(relation)));
    }

    private void DropStaleTints()
    {
        stale.Clear();
        foreach (KeyValuePair<BotController, TeamRelation> pair in tinted)
        {
            if (pair.Key == null)
                stale.Add(pair.Key);
        }

        for (int i = 0; i < stale.Count; i++)
            tinted.Remove(stale[i]);
    }

    private void ClearTints()
    {
        if (tinted.Count > 0)
            tinted.Clear();
    }

    private void OnGUI()
    {
        if (!Visible || Event.current.type != EventType.Repaint || entries.Count == 0)
            return;

        EnsureAssets();
        Color previous = GUI.color;
        int previousDepth = GUI.depth;
        GUI.depth = 20;
        for (int i = 0; i < entries.Count; i++)
        {
            TeamMarkerEntry entry = entries[i];
            if (entry.drawn)
                DrawMarker(entry);
        }

        GUI.depth = previousDepth;
        GUI.color = previous;
    }

    private static void DrawMarker(TeamMarkerEntry entry)
    {
        Color color = TeamMarkerStyle.ColorOf(entry.relation);
        bool friendly = entry.relation == TeamRelation.Friendly;
        float size = (friendly ? 40f : 24f) * entry.scale * Mathf.Max(1f, Screen.height / 720f);
        Rect rect = new Rect(entry.guiPosition.x - size * 0.5f, entry.guiPosition.y - size - 4f, size, size);

        GUI.color = new Color(0f, 0f, 0f, entry.alpha * 0.55f);
        GUI.DrawTexture(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), chevron);
        GUI.color = new Color(color.r, color.g, color.b, entry.alpha);
        GUI.DrawTexture(rect, chevron);

        if (!friendly)
            return;

        string label = string.IsNullOrEmpty(entry.bot.DisplayName) ? entry.bot.name : entry.bot.DisplayName;
        label += "  " + Mathf.RoundToInt(entry.distance) + "m";
        nameStyle.fontSize = Mathf.RoundToInt(Mathf.Lerp(12f, 18f, Mathf.InverseLerp(0.5f, 1.25f, entry.scale)) * Mathf.Max(1f, Screen.height / 720f));
        Rect labelRect = new Rect(entry.guiPosition.x - 90f, rect.y - nameStyle.fontSize - 4f, 180f, nameStyle.fontSize + 6f);
        GUI.color = new Color(0f, 0f, 0f, entry.alpha * 0.8f);
        GUI.Label(new Rect(labelRect.x + 1f, labelRect.y + 1f, labelRect.width, labelRect.height), label, nameStyle);
        GUI.color = new Color(color.r, color.g, color.b, entry.alpha);
        GUI.Label(labelRect, label, nameStyle);
    }

    private static void EnsureAssets()
    {
        if (chevron == null)
            chevron = BuildChevron(64);
        if (nameStyle == null)
        {
            nameStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.LowerCenter,
                fontStyle = FontStyle.Bold,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            nameStyle.normal.textColor = Color.white;
        }
    }

    /// <summary>A downward-pointing chevron with a hollow notch, anti-aliased by supersampling.</summary>
    public static Texture2D BuildChevron(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "TeamMarkerChevron",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };

        var pixels = new Color32[size * size];
        const int samples = 3;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int covered = 0;
                for (int sy = 0; sy < samples; sy++)
                {
                    for (int sx = 0; sx < samples; sx++)
                    {
                        float u = (x + (sx + 0.5f) / samples) / size;
                        float v = (y + (sy + 0.5f) / samples) / size;
                        if (InsideChevron(u, v))
                            covered++;
                    }
                }

                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * covered / (samples * samples)));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        return texture;
    }

    // v runs upward in texture space: the tip of the downward chevron sits at small v and its arms rise to the sides.
    private static bool InsideChevron(float u, float v)
    {
        float t = Mathf.Abs(u - 0.5f) / 0.4f;
        if (t > 1f)
            return false;
        float low = 0.1f + 0.55f * t;
        return v >= low && v <= low + 0.3f;
    }
}