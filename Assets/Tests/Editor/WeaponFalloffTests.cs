using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class WeaponFalloffTests
{
    private static string[] ConfigGuids() => AssetDatabase.FindAssets("t:WeaponConfig", new[] { "Assets/Configs" });

    [Test]
    public void EveryWeaponConfig_FalloffCurveIsMeasuredInFractionsOfTheRange()
    {
        string[] guids = ConfigGuids();
        Assert.That(guids.Length, Is.GreaterThan(6));
        foreach (string guid in guids)
        {
            var config = AssetDatabase.LoadAssetAtPath<WeaponConfig>(AssetDatabase.GUIDToAssetPath(guid));
            if (config.IsMelee)
                continue;

            AnimationCurve curve = config.damageFalloff;
            Assert.That(curve.length, Is.GreaterThanOrEqualTo(2), config.name);
            Assert.That(curve.keys[0].time, Is.EqualTo(0f).Within(0.001f), config.name + " starts at the muzzle");
            Assert.That(curve.keys[curve.length - 1].time, Is.EqualTo(1f).Within(0.001f), config.name + " ends at the maximum range, not at a metre figure");
            Assert.That(config.FalloffAt(0f), Is.EqualTo(1f).Within(0.001f), config.name);
            Assert.That(config.FalloffAt(config.range), Is.LessThan(0.95f), config.name + " loses damage by the maximum range");
            Assert.That(config.FalloffAt(config.range), Is.GreaterThan(0.1f), config.name + " keeps a useful minimum");

            float previous = 1.0001f;
            for (int i = 0; i <= 20; i++)
            {
                float value = config.FalloffAt(config.range * i / 20f);
                Assert.That(value, Is.LessThanOrEqualTo(previous + 1e-4f), config.name + " never gains damage with distance");
                previous = value;
            }
        }
    }

    [Test]
    public void AssaultRifleAndSmg_LoseAtLeastTenPercentByHalfRange()
    {
        foreach (string guid in ConfigGuids())
        {
            var config = AssetDatabase.LoadAssetAtPath<WeaponConfig>(AssetDatabase.GUIDToAssetPath(guid));
            if (config.weaponType != WeaponType.AssaultRifle && config.weaponType != WeaponType.SMG)
                continue;
            Assert.That(config.FalloffAt(config.range * 0.5f), Is.LessThan(0.9f), config.name + " falloff must matter at mid range");
        }
    }

    [Test]
    public void FalloffAt_ClampsBeyondTheRangeAndHandlesNoCurve()
    {
        var config = ScriptableObject.CreateInstance<WeaponConfig>();
        try
        {
            config.range = 100f;
            config.damageFalloff = AnimationCurve.Linear(0f, 1f, 1f, 0.5f);
            Assert.That(config.FalloffAt(50f), Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(config.FalloffAt(500f), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(config.FalloffAt(-5f), Is.EqualTo(1f).Within(0.001f));
            config.damageFalloff = null;
            Assert.That(config.FalloffAt(50f), Is.EqualTo(1f));
        }
        finally
        {
            Object.DestroyImmediate(config);
        }
    }
}
