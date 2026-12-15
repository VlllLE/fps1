using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Collects spawn transforms from generated maps without scene edits.</summary>
public static class HuntSpawns
{
    public sealed class Layout
    {
        public readonly List<Transform> FreeForAll = new List<Transform>();
        public readonly List<Transform> Attackers = new List<Transform>();
        public readonly List<Transform> Defenders = new List<Transform>();
        public Transform PlayerSpawn;
    }

    public static bool TryCollect(Layout layout, out string failure)
    {
        layout.FreeForAll.Clear();
        layout.Attackers.Clear();
        layout.Defenders.Clear();
        layout.PlayerSpawn = null;
        failure = null;

        GameObject[] tagged = GameObject.FindGameObjectsWithTag("Respawn");
        for (int i = 0; i < tagged.Length; i++)
            ClassifyByName(tagged[i].transform, layout);

        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            Walk(root.transform, layout);

        if (layout.PlayerSpawn == null)
        {
            failure = "no PlayerSpawn";
            return false;
        }

        if (layout.FreeForAll.Count < HuntMatchModel.PlayerCount
            && (layout.Attackers.Count < HuntMatchModel.SquadSize || layout.Defenders.Count < HuntMatchModel.SquadSize))
        {
            failure = "not enough spawn points for Hunt";
            return false;
        }

        return true;
    }

    private static void Walk(Transform node, Layout layout)
    {
        ClassifyByName(node, layout);
        for (int i = 0; i < node.childCount; i++)
            Walk(node.GetChild(i), layout);
    }

    private static void ClassifyByName(Transform spawn, Layout layout)
    {
        if (spawn == null)
            return;

        string name = spawn.name;
        if (string.Equals(name, "PlayerSpawn", StringComparison.OrdinalIgnoreCase))
        {
            layout.PlayerSpawn = spawn;
            return;
        }

        if (name.StartsWith("Spawn_FFA", StringComparison.OrdinalIgnoreCase))
        {
            layout.FreeForAll.Add(spawn);
            return;
        }

        if (name.StartsWith("Spawn_A", StringComparison.OrdinalIgnoreCase))
        {
            layout.Attackers.Add(spawn);
            return;
        }

        if (name.StartsWith("Spawn_D", StringComparison.OrdinalIgnoreCase))
        {
            layout.Defenders.Add(spawn);
            return;
        }

        if (name.StartsWith("Spawn_", StringComparison.OrdinalIgnoreCase)
            && name.Length >= 8
            && char.IsDigit(name[name.Length - 2])
            && char.IsDigit(name[name.Length - 1]))
        {
            layout.FreeForAll.Add(spawn);
        }
    }
}