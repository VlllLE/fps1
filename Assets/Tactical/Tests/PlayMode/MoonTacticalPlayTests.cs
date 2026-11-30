using System.Collections;
using System.Collections.Generic;
using FpsMaps;
using FpsMaps.Moon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>Moon as a tactical map: zones, spawns and waypoints exist, every side can walk to both sites (through the base, the crater and the crashed ship), and bots plant.</summary>
public class MoonTacticalPlayTests : TacticalMapPlayTestBase
{
    protected override string ScenePath => MoonLayout.ScenePath;
    protected override string SceneName => MoonLayout.SceneName;
    protected override string BuildMenu => "Tools/Maps/Build Moon";
    protected override TacticalMapData CreateLayout() => MoonLayout.Create();
    protected override float YardLimit => 54f;
    protected override float DistanceTolerance => 0.12f;

    protected override Vector3[] LaneProbes => new[]
    {
        new Vector3(-38f, 0.05f, -18f),
        new Vector3(0f, 0.05f, -15f),
        new Vector3(36f, 0.05f, -20f)
    };

    protected override KeyValuePair<string, string>[] Overlooks => new[]
    {
        new KeyValuePair<string, string>("GA_Deck", "A"),
        new KeyValuePair<string, string>("Ship_Bridge", "B")
    };

    [UnityTest]
    public IEnumerator SkyComets_ArePooledAndNeverCollide()
    {
        yield return Boot();

        var comets = Object.FindAnyObjectByType<MoonSkyComets>();
        Assert.IsNotNull(comets, "the scene has the comet spawner");
        Assert.IsNotNull(RenderSettings.skybox, "the gas giant skybox is assigned");
        Assert.AreEqual("Moon/Sky", RenderSettings.skybox.shader.name);
        Assert.IsTrue(comets.ForceSpawn());
        yield return null;

        Assert.GreaterOrEqual(comets.ActiveCount, 1);
        for (int i = 0; i < comets.PoolSize + 2; i++)
            comets.ForceSpawn();
        Assert.LessOrEqual(comets.ActiveCount, comets.PoolSize, "the pool is bounded");
        Assert.IsFalse(comets.ForceSpawn(), "no free slot once the pool is busy");

        foreach (Collider c in comets.GetComponentsInChildren<Collider>(true))
            Assert.Fail("comet has a collider: " + c.name);

        foreach (TrailRenderer t in comets.GetComponentsInChildren<TrailRenderer>())
            Assert.Less(Vector3.Distance(t.transform.position, comets.transform.position), comets.Radius + 1f);

        yield return new WaitForSeconds(3.2f);
        Assert.LessOrEqual(comets.ActiveCount, comets.PoolSize);
    }

    [UnityTest]
    public IEnumerator Dust_DriftsAsVisualOnlyParticles()
    {
        yield return Boot();

        ParticleSystem dust = GameObject.Find("Drifting Dust")?.GetComponent<ParticleSystem>();
        Assert.IsNotNull(dust);
        Assert.LessOrEqual(dust.main.maxParticles, 400);
        Assert.AreEqual(ParticleSystemSimulationSpace.World, dust.main.simulationSpace);
        Assert.IsFalse(dust.collision.enabled);
        Assert.AreEqual(1f, Physics.gravity.y / -9.81f, 0.5f, "the player's gravity is untouched; the low-gravity look is visual only");
    }
}
