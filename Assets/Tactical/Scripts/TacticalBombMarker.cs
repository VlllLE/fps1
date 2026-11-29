using UnityEngine;

namespace FpsTactical
{
    /// <summary>
    /// Look and visibility rules of the yellow bomb marker. Pure functions so they can be tested without a scene.
    /// A carried bomb is shown to the carrier's team only, a dropped one to the attackers through walls (defenders only
    /// when they can see it), and a planted one to everybody together with its fuse countdown.
    /// </summary>
    public static class BombMarkerStyle
    {
        public static readonly Color Color = new Color(1f, 0.84f, 0.1f);

        /// <summary>Farthest the bomb marker is drawn; much farther than team markers because the bomb is the objective.</summary>
        public const float MaxDistance = 400f;

        /// <summary>Height above the carrier's feet: above the team chevron and name.</summary>
        public const float CarrierHeight = 2.75f;
        public const float DroppedHeight = 0.9f;
        public const float PlantedHeight = 1.15f;

        public static bool Shown(BombState state, CombatTeam viewerSide, bool viewerCarries, bool occluded)
        {
            switch (state)
            {
                case BombState.Carried:
                    return viewerSide != CombatTeam.Defenders && !viewerCarries;
                case BombState.Dropped:
                    return viewerSide != CombatTeam.Defenders || !occluded;
                case BombState.Planted:
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsDrawn(bool shown, float distance, bool onScreen)
        {
            return shown && onScreen && distance <= MaxDistance;
        }

        /// <summary>Marker size multiplier: the team-marker curve, a little bigger so the objective stands out.</summary>
        public static float Scale(float distance, BombState state)
        {
            float scale = TeamMarkerStyle.Scale(distance) * 1.2f;
            return state == BombState.Planted ? scale * 1.15f : scale;
        }

        public static float Alpha(float distance)
        {
            return Mathf.Lerp(1f, 0.6f, Mathf.InverseLerp(40f, MaxDistance, distance));
        }

        public static float HeightOf(BombState state)
        {
            switch (state)
            {
                case BombState.Carried: return CarrierHeight;
                case BombState.Planted: return PlantedHeight;
                default: return DroppedHeight;
            }
        }

        public static string Label(BombState state, string site, float fuseRemaining, float distance)
        {
            string meters = Mathf.RoundToInt(distance) + "m";
            switch (state)
            {
                case BombState.Carried: return "BOMB  " + meters;
                case BombState.Dropped: return "DROPPED BOMB  " + meters;
                case BombState.Planted:
                    string where = string.IsNullOrEmpty(site) ? "BOMB" : "BOMB " + site;
                    return where + "  " + TacticalHudText.Clock(fuseRemaining);
                default: return string.Empty;
            }
        }
    }

    /// <summary>What the bomb marker worked out for the current frame.</summary>
    public struct BombMarkerEntry
    {
        public BombState state;
        public Vector3 worldPosition;
        public float distance;
        public bool occluded;
        public bool shown;
        public bool onScreen;
        public bool drawn;
        public Vector2 guiPosition;
        public float scale;
        public float alpha;
        public string label;
    }

    /// <summary>
    /// Yellow chevron over the bomb, drawn like the team markers (same chevron, distance scaling and drop shadow, visible
    /// through walls): above the carrier for the attackers, on the ground where it was dropped, and over the planted bomb
    /// with the fuse countdown for both sides.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TacticalBombMarker : MonoBehaviour
    {
        private static Texture2D chevron;
        private static GUIStyle labelStyle;

        private TacticalMatch match;
        private BombMarkerEntry entry;
        private bool hasEntry;

        /// <summary>Switch for scripted shots and tests.</summary>
        public static bool Visible { get; set; } = true;

        public bool HasEntry => hasEntry;
        public BombMarkerEntry Entry => entry;

        public void Bind(TacticalMatch owner)
        {
            match = owner;
        }

        private void LateUpdate()
        {
            Refresh(Camera.main);
        }

        /// <summary>Recomputes the marker for <paramref name="camera"/> (the local player's view).</summary>
        public void Refresh(Camera camera)
        {
            hasEntry = false;
            if (match == null || match.Model == null || camera == null)
                return;

            TacticalBombModel bomb = match.Model.Bomb;
            if (bomb.State == BombState.Carried && match.CarrierBot == null)
                return;
            if (bomb.State != BombState.Carried && bomb.State != BombState.Dropped && bomb.State != BombState.Planted)
                return;

            Vector3 basePosition = bomb.State == BombState.Carried ? match.CarrierBot.transform.position : match.BombPosition;
            if (bomb.State == BombState.Planted && match.BombProp != null)
                basePosition = match.BombProp.transform.position;

            Vector3 world = basePosition + Vector3.up * BombMarkerStyle.HeightOf(bomb.State);
            Vector3 eye = camera.transform.position;
            var e = new BombMarkerEntry
            {
                state = bomb.State,
                worldPosition = world,
                distance = Vector3.Distance(eye, basePosition)
            };

            CombatTeam side = match.PlayerSide;
            e.occluded = bomb.State == BombState.Dropped && IsOccluded(eye, basePosition + Vector3.up * 0.3f);
            e.shown = BombMarkerStyle.Shown(bomb.State, side, match.PlayerIsCarrier, e.occluded);

            Vector3 screen = camera.WorldToScreenPoint(world);
            e.onScreen = screen.z > 0.1f && screen.x > -40f && screen.x < Screen.width + 40f
                && screen.y > -40f && screen.y < Screen.height + 40f;
            e.guiPosition = new Vector2(screen.x, Screen.height - screen.y);
            e.scale = BombMarkerStyle.Scale(e.distance, bomb.State);
            e.alpha = BombMarkerStyle.Alpha(e.distance);
            e.label = BombMarkerStyle.Label(bomb.State, bomb.Site, bomb.FuseRemaining, e.distance);
            e.drawn = BombMarkerStyle.IsDrawn(e.shown, e.distance, e.onScreen);
            entry = e;
            hasEntry = true;
        }

        private static bool IsOccluded(Vector3 eye, Vector3 target)
        {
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

        private void OnGUI()
        {
            if (!Visible || Event.current.type != EventType.Repaint || !hasEntry || !entry.drawn)
                return;

            EnsureAssets();
            Color previous = GUI.color;
            int previousDepth = GUI.depth;
            GUI.depth = 19;

            float screenScale = Mathf.Max(1f, Screen.height / 720f);
            float size = 44f * entry.scale * screenScale;
            Rect rect = new Rect(entry.guiPosition.x - size * 0.5f, entry.guiPosition.y - size - 4f, size, size);
            Color color = BombMarkerStyle.Color;

            GUI.color = new Color(0f, 0f, 0f, entry.alpha * 0.6f);
            GUI.DrawTexture(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), chevron);
            GUI.color = new Color(color.r, color.g, color.b, entry.alpha);
            GUI.DrawTexture(rect, chevron);

            labelStyle.fontSize = Mathf.RoundToInt(Mathf.Lerp(13f, 20f, Mathf.InverseLerp(0.6f, 1.6f, entry.scale)) * screenScale);
            Rect labelRect = new Rect(entry.guiPosition.x - 110f, rect.y - labelStyle.fontSize - 4f, 220f, labelStyle.fontSize + 6f);
            GUI.color = new Color(0f, 0f, 0f, entry.alpha * 0.85f);
            GUI.Label(new Rect(labelRect.x + 1f, labelRect.y + 1f, labelRect.width, labelRect.height), entry.label, labelStyle);
            GUI.color = new Color(color.r, color.g, color.b, entry.alpha);
            GUI.Label(labelRect, entry.label, labelStyle);

            GUI.depth = previousDepth;
            GUI.color = previous;
        }

        private static void EnsureAssets()
        {
            if (chevron == null)
                chevron = TeamMarkers.BuildChevron(64);
            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.LowerCenter,
                    fontStyle = FontStyle.Bold,
                    wordWrap = false,
                    clipping = TextClipping.Overflow
                };
                labelStyle.normal.textColor = Color.white;
            }
        }
    }
}
