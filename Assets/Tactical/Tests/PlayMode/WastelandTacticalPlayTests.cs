using System.Collections.Generic;
using FpsMaps;
using FpsMaps.Wasteland;
using UnityEngine;

/// <summary>Wasteland as a tactical map: zones, spawns and waypoints exist, every side can walk to both sites, and bots plant.</summary>
public class WastelandTacticalPlayTests : TacticalMapPlayTestBase
{
    protected override string ScenePath => WastelandLayout.ScenePath;
    protected override string SceneName => WastelandLayout.SceneName;
    protected override string BuildMenu => "Tools/Maps/Build Wasteland";
    protected override TacticalMapData CreateLayout() => WastelandLayout.Create();
    protected override float YardLimit => 54f;
    protected override float DistanceTolerance => 0.12f;

    protected override Vector3[] LaneProbes => new[]
    {
        new Vector3(-42f, 0.05f, -41f),
        new Vector3(0f, 0.05f, -17f),
        new Vector3(30f, 0.05f, -43f)
    };

    protected override KeyValuePair<string, string>[] Overlooks => new[]
    {
        new KeyValuePair<string, string>("HW_DeckN", "A"),
        new KeyValuePair<string, string>("Hub_Roof", "B")
    };
}
