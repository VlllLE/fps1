using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class HuntSpawnSpreadTests
{
    [Test]
    public void BuildSoloPoints_SpreadsBeyondStackedPads()
    {
        var layout = new HuntSpawns.Layout();
        var root = new GameObject("SpawnSpreadRoot");
        try
        {
            layout.PlayerSpawn = MakeSpawn(root.transform, "PlayerSpawn", Vector3.zero, 0f);
            for (int i = 0; i < 5; i++)
                layout.Attackers.Add(MakeSpawn(root.transform, "Spawn_A" + (i + 1).ToString("00"), new Vector3(i * 0.5f, 0f, 0f), 0f));
            for (int i = 0; i < 5; i++)
                layout.Defenders.Add(MakeSpawn(root.transform, "Spawn_D" + (i + 1).ToString("00"), new Vector3(i * 0.5f, 0f, 20f), 180f));

            List<HuntSpawnSpread.Point> points = HuntSpawnSpread.BuildSoloPoints(layout, HuntSpawnSpread.DesiredSoloCount);
            Assert.GreaterOrEqual(points.Count, HuntMatchModel.PlayerCount);
            Assert.GreaterOrEqual(points.Count, 12);
            Assert.IsTrue(HuntSpawnSpread.IsSpread(points, HuntSpawnSpread.MinSeparation * 0.8f));
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void PickFarthest_AvoidsOccupiedCluster()
    {
        var pool = new List<HuntSpawnSpread.Point>
        {
            new HuntSpawnSpread.Point(Vector3.zero, 0f),
            new HuntSpawnSpread.Point(new Vector3(30f, 0f, 0f), 0f),
            new HuntSpawnSpread.Point(new Vector3(2f, 0f, 0f), 0f)
        };
        var occupied = new List<Vector3> { Vector3.zero, new Vector3(1f, 0f, 0f) };
        int index = HuntSpawnSpread.PickFarthest(pool, occupied, null);
        Assert.AreEqual(1, index);
    }

    private static Transform MakeSpawn(Transform parent, string name, Vector3 pos, float yaw)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        return go.transform;
    }
}
