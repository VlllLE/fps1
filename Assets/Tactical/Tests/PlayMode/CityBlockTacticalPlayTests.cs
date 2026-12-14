using System.Collections.Generic;
using FpsMaps;
using FpsMaps.CityBlock;
using UnityEngine;

/// <summary>City Block as a tactical map: zones, spawns, walkable lanes through the square and interiors, bots plant.</summary>
public class CityBlockTacticalPlayTests : TacticalMapPlayTestBase
{
    protected override string ScenePath => CityBlockLayout.ScenePath;
    protected override string SceneName => CityBlockLayout.SceneName;
    protected override string BuildMenu => "Tools/Maps/Build City Block";
    protected override TacticalMapData CreateLayout() => CityBlockLayout.Create();
    protected override float YardLimit => 54f;
    protected override float DistanceTolerance => 0.12f;
    protected override int MinWaypoints => 55;

    protected override Vector3[] LaneProbes => new[]
    {
        new Vector3(-34f, 0.05f, -40f),
        new Vector3(0f, 0.05f, -10f),
        new Vector3(34f, 0.05f, -40f)
    };

    protected override KeyValuePair<string, string>[] Overlooks => new[]
    {
        // Ground holds with clear sightlines into each plant (elevated climbs stay visual / optional).
        new KeyValuePair<string, string>("SiteA_Side", "A"),
        new KeyValuePair<string, string>("SiteB_Side", "B")
    };
}
