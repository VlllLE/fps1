using System.Collections.Generic;
using UnityEngine;

namespace FpsMaps
{
    /// <summary>Material family of a bomb site prop; every map turns it into one of its own surfaces.</summary>
    public enum BombSitePaint
    {
        /// <summary>Yellow and black diagonal hazard stripes.</summary>
        Hazard,
        /// <summary>Red explosives (barrels, TNT sticks, red crates).</summary>
        Explosive,
        /// <summary>Emissive yellow used by the tall site letter and the beacon lamp.</summary>
        Beacon,
        /// <summary>Dark metal (letter posts).</summary>
        Metal
    }

    public sealed class BombSiteProp
    {
        public string Name;
        public BombSitePaint Paint;
        public Vector3 Center;
        public Vector3 Size;
        public bool Round;
        public bool Solid;

        public Bounds Aabb => new Bounds(Center, Size);
    }

    public sealed class BombSiteLight
    {
        public string Name;
        public Vector3 Position;
        public Color Color;
        public float Intensity;
        public float Range;
    }

    public sealed class BombSiteSet
    {
        public readonly List<BombSiteProp> Props = new List<BombSiteProp>();
        public readonly List<BombSiteLight> Lights = new List<BombSiteLight>();
    }

    /// <summary>
    /// The explosives dump that marks a bomb site: hazard crates, red barrels, a TNT stack, a warning sign and a tall glowing
    /// letter on two posts that can be read from the far end of the map. Pure data, shared by every tactical map; each map
    /// places one cluster inside its plant zone, off the plant spot and the routes.
    /// <para>
    /// The cluster is laid out in a local frame: the origin is the middle of the south edge on the ground, +X is east and +Z
    /// is north. The solid cover fills <see cref="FootprintWidth"/> by <see cref="FootprintDepth"/> metres; the letter tower
    /// stands right behind the north edge (or in front of the south edge). The letter always reads correctly from the south
    /// (attackers) and, as a mirrored panel on its back, from the north.
    /// </para>
    /// </summary>
    public static class BombSiteProps
    {
        public const float FootprintWidth = 4.6f;
        public const float FootprintDepth = 3.2f;

        public const float LetterCell = 0.9f;
        public const int LetterColumns = 5;
        public const int LetterRows = 7;
        public const float LetterBottom = 5.2f;
        public const float LetterTop = LetterBottom + LetterRows * LetterCell;
        public const float PostSize = 0.3f;

        public static readonly Color LightColor = new Color(1f, 0.78f, 0.3f);

        private static readonly int[][] GlyphA =
        {
            new[] { 0, 1, 0, 7 },
            new[] { 4, 5, 0, 7 },
            new[] { 1, 4, 6, 7 },
            new[] { 1, 4, 3, 4 }
        };

        private static readonly int[][] GlyphB =
        {
            new[] { 0, 1, 0, 7 },
            new[] { 1, 4, 6, 7 },
            new[] { 1, 4, 3, 4 },
            new[] { 1, 4, 0, 1 },
            new[] { 4, 5, 4, 6 },
            new[] { 4, 5, 1, 3 }
        };

        /// <summary>Local Z of the post centres of the letter tower.</summary>
        public static float TowerZ(bool towerInFront)
        {
            return towerInFront ? -0.65f : FootprintDepth + 0.45f;
        }

        /// <param name="site">'A' or 'B'.</param>
        /// <param name="origin">World position of the middle of the cluster's south edge, on the ground.</param>
        /// <param name="mirrorX">Mirrors the cluster across X (the letter itself is never mirrored).</param>
        /// <param name="towerInFront">Puts the letter tower south of the cluster instead of north of it.</param>
        public static BombSiteSet Build(char site, Vector3 origin, bool mirrorX, bool towerInFront)
        {
            var set = new BombSiteSet();
            string p = "Bomb" + site + "_";
            float sx = mirrorX ? -1f : 1f;

            void Add(string name, BombSitePaint paint, float lx, float y0, float lz, float w, float h, float d, bool round, bool solid, bool flip = true)
            {
                float x = flip ? lx * sx : lx;
                set.Props.Add(new BombSiteProp
                {
                    Name = p + name,
                    Paint = paint,
                    Center = origin + new Vector3(x, y0 + h * 0.5f, lz),
                    Size = new Vector3(w, h, d),
                    Round = round,
                    Solid = solid
                });
            }

            Add("CrateBig", BombSitePaint.Hazard, -1.5f, 0f, 1.0f, 1.6f, 1.6f, 1.6f, false, true);
            Add("CrateTop", BombSitePaint.Explosive, -1.5f, 1.6f, 1.0f, 0.9f, 0.9f, 0.9f, false, true);
            Add("CrateBack", BombSitePaint.Hazard, -1.4f, 0f, 2.5f, 1.2f, 1.2f, 1.2f, false, true);

            float[][] tnt =
            {
                new[] { 0f, 0.62f }, new[] { 0f, 0.98f }, new[] { 0f, 1.34f },
                new[] { 0.36f, 0.80f }, new[] { 0.36f, 1.16f },
                new[] { 0.72f, 0.98f }
            };
            for (int i = 0; i < tnt.Length; i++)
                Add("Tnt" + i, BombSitePaint.Explosive, 0f, tnt[i][0], tnt[i][1], 1.2f, 0.36f, 0.36f, false, true);
            Add("TntLabel", BombSitePaint.Hazard, 0f, 0.07f, 0.43f, 0.9f, 0.22f, 0.04f, false, false);

            float[][] barrels =
            {
                new[] { 1.0f, 0.45f }, new[] { 1.75f, 0.45f },
                new[] { 1.0f, 1.2f }, new[] { 1.75f, 1.2f },
                new[] { 1.0f, 1.95f }, new[] { 1.75f, 1.95f },
                new[] { 1.4f, 2.7f }
            };
            for (int i = 0; i < barrels.Length; i++)
            {
                Add("Barrel" + i, BombSitePaint.Explosive, barrels[i][0], 0f, barrels[i][1], 0.7f, 1f, 0.7f, true, true);
                Add("BarrelBand" + i, BombSitePaint.Hazard, barrels[i][0], 0.42f, barrels[i][1], 0.74f, 0.14f, 0.74f, true, false);
            }

            Add("SignPost", BombSitePaint.Metal, 0f, 0f, 2.4f, 0.1f, 1.6f, 0.1f, false, false);
            Add("SignBoard", BombSitePaint.Hazard, 0f, 1.5f, 2.4f, 1.3f, 0.9f, 0.06f, false, false);

            float tz = TowerZ(towerInFront);
            float postX = (LetterColumns * LetterCell) * 0.5f - PostSize * 0.5f;
            Add("PostW", BombSitePaint.Metal, -postX, 0f, tz, PostSize, LetterTop, PostSize, false, true);
            Add("PostE", BombSitePaint.Metal, postX, 0f, tz, PostSize, LetterTop, PostSize, false, true);

            int[][] glyph = site == 'A' ? GlyphA : GlyphB;
            const float thick = 0.12f;
            float half = PostSize * 0.5f;
            for (int i = 0; i < glyph.Length; i++)
            {
                int c0 = glyph[i][0], c1 = glyph[i][1], r0 = glyph[i][2], r1 = glyph[i][3];
                float w = (c1 - c0) * LetterCell;
                float h = (r1 - r0) * LetterCell;
                float cx = -LetterColumns * LetterCell * 0.5f + (c0 + c1) * 0.5f * LetterCell;
                float y0 = LetterBottom + r0 * LetterCell;
                Add("LetterFront" + i, BombSitePaint.Beacon, cx, y0, tz - half - thick * 0.5f, w, h, thick, false, false, false);
                Add("LetterBack" + i, BombSitePaint.Beacon, -cx, y0, tz + half + thick * 0.5f, w, h, thick, false, false, false);
            }

            Add("BeaconMast", BombSitePaint.Beacon, 0f, LetterTop + 0.35f, tz, 0.35f, 2.6f, 0.35f, false, false, false);
            Add("BeaconLamp", BombSitePaint.Beacon, 0f, LetterTop + 2.95f, tz, 1.0f, 0.7f, 1.0f, false, false, false);

            set.Lights.Add(new BombSiteLight
            {
                Name = p + "LetterLight",
                Position = origin + new Vector3(0f, LetterBottom + 1.5f, towerInFront ? tz - 1.6f : tz + 1.6f),
                Color = LightColor,
                Intensity = 1.8f,
                Range = 16f
            });
            set.Lights.Add(new BombSiteLight
            {
                Name = p + "CacheLight",
                Position = origin + new Vector3(0f, 2.6f, FootprintDepth * 0.5f),
                Color = new Color(1f, 0.55f, 0.22f),
                Intensity = 1.4f,
                Range = 8f
            });
            return set;
        }

        /// <summary>Horizontal bounds of the solid pieces (cover plus letter posts) of a built cluster.</summary>
        public static Bounds SolidBounds(BombSiteSet set)
        {
            bool first = true;
            var bounds = new Bounds();
            for (int i = 0; i < set.Props.Count; i++)
            {
                if (!set.Props[i].Solid)
                    continue;

                if (first)
                {
                    bounds = set.Props[i].Aabb;
                    first = false;
                }
                else
                {
                    bounds.Encapsulate(set.Props[i].Aabb);
                }
            }

            return bounds;
        }
    }
}
