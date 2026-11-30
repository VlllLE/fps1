using System;
using UnityEngine;

namespace FpsMaps
{
    /// <summary>Pure-data description of a plant zone or team yard; the editor builders turn it into a trigger volume.</summary>
    [Serializable]
    public sealed class MapZone
    {
        public string Name;
        public TacticalZoneKind Kind;

        /// <summary>"A" or "B" for plant zones, "Attack" or "Defend" for yards.</summary>
        public string Site;

        public Bounds Bounds;

        public static MapZone Plant(string site, Vector3 centre, float width, float depth, float height = 3f)
        {
            return new MapZone
            {
                Name = "PlantZone_" + site,
                Kind = TacticalZoneKind.Plant,
                Site = site,
                Bounds = new Bounds(centre + Vector3.up * (height * 0.5f), new Vector3(width, height, depth))
            };
        }

        public static MapZone Yard(string site, float x0, float x1, float z0, float z1, float height = 3f)
        {
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(Mathf.Min(x0, x1), 0f, Mathf.Min(z0, z1)), new Vector3(Mathf.Max(x0, x1), height, Mathf.Max(z0, z1)));
            return new MapZone { Name = "BuyZone_" + site, Kind = TacticalZoneKind.Buy, Site = site, Bounds = bounds };
        }
    }

    /// <summary>
    /// Labels a trigger volume on a tactical map: a bomb plant zone (site A or B) or a team's spawn yard. The tactical mode
    /// reads these through <see cref="ITacticalZone"/>; the component itself holds no logic. Yards keep the historical "Buy"
    /// kind and BuyZone object names, although the mode has no economy.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TacticalMapZone : MonoBehaviour, ITacticalZone
    {
        [SerializeField] private TacticalZoneKind kind;
        [SerializeField] private string site;

        public TacticalZoneKind ZoneKind => kind;

        public string ZoneSite => site;

        public Bounds ZoneBounds
        {
            get
            {
                var box = GetComponent<BoxCollider>();
                return box != null ? box.bounds : new Bounds(transform.position, Vector3.one);
            }
        }

        public void Configure(TacticalZoneKind zoneKind, string zoneSite)
        {
            kind = zoneKind;
            site = zoneSite;
        }

        public bool Contains(Vector3 worldPoint)
        {
            var box = GetComponent<BoxCollider>();
            return box != null && box.bounds.Contains(worldPoint);
        }
    }
}
