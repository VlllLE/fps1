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

    protected override Vector3[] LaneProbes => new[]
    {
        new Vector3(-34f, 0.05f, -40f),
        new Vector3(0f, 0.05f, -10f),
        new Vector3(34f, 0.05f, -40f)
    };

    protected override KeyValuePair<string, string>[] Overlooks => new[]
    {
        new KeyValuePair<string, string>("Tenement_Balcony", "A"),
        new KeyValuePair<string, string>("PlazaB_Overlook", "B")
    };
}
