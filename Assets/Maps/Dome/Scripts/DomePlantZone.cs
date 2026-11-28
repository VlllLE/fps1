using UnityEngine;

namespace FpsMaps.Dome
{
    public enum DomeZoneKind
    {
        Plant,
        Yard
    }

    /// <summary>
    /// Labels a trigger volume on the Dome: a bomb plant zone (site A on the east side, site B on the west side) or a
    /// team's spawn yard. The tactical mode reads these through <see cref="ITacticalZone"/>; the component holds no logic.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DomePlantZone : MonoBehaviour, ITacticalZone
    {
        [SerializeField] private DomeZoneKind kind;
        [SerializeField] private string site;

        public DomeZoneKind Kind => kind;

        /// <summary>"A" or "B" for plant zones, "Attack" or "Defend" for yards.</summary>
        public string Site => site;

        public TacticalZoneKind ZoneKind => kind == DomeZoneKind.Plant ? TacticalZoneKind.Plant : TacticalZoneKind.Buy;

        public string ZoneSite => site;

        public Bounds ZoneBounds
        {
            get
            {
                var box = GetComponent<BoxCollider>();
                return box != null ? box.bounds : new Bounds(transform.position, Vector3.one);
            }
        }

        public void Configure(DomeZoneKind zoneKind, string zoneSite)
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
