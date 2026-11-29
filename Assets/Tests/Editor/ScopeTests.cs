using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class ScopeTests
{
    private const string BoltPath = "Assets/Configs/Weapons/BoltActionSniperConfig.asset";
    private const string DmrPath = "Assets/Configs/Weapons/DMRSniperConfig.asset";

    private static WeaponConfig Load(string path)
    {
        var config = AssetDatabase.LoadAssetAtPath<WeaponConfig>(path);
        Assert.That(config, Is.Not.Null, path);
        return config;
    }

    [Test]
    public void BoltActionSniper_HasVariableFourAndEightPowerScope()
    {
        ScopeProfile profile = ScopeProfile.For(Load(BoltPath));

        Assert.That(profile, Is.Not.Null);
        Assert.That(profile.Variable, Is.True);
        Assert.That(profile.Magnifications, Is.EqualTo(new[] { 4f, 8f }));
    }

    [Test]
    public void Dmr_HasFixedScope()
    {
        ScopeProfile profile = ScopeProfile.For(Load(DmrPath));

        Assert.That(profile, Is.Not.Null);
        Assert.That(profile.Variable, Is.False);
        Assert.That(profile.Magnifications, Is.EqualTo(new[] { 3f }));
    }

    [Test]
    public void NonSnipers_HaveNoScopeUnlessConfigured()
    {
        var rifle = ScriptableObject.CreateInstance<WeaponConfig>();
        rifle.weaponType = WeaponType.AssaultRifle;
        Assert.That(ScopeProfile.For(rifle), Is.Null);

        rifle.scopeMagnifications = new[] { 2f };
        ScopeProfile custom = ScopeProfile.For(rifle);
        Assert.That(custom, Is.Not.Null);
        Assert.That(custom.Magnifications, Is.EqualTo(new[] { 2f }));

        Assert.That(ScopeProfile.For(null), Is.Null);
        Object.DestroyImmediate(rifle);
    }

    [Test]
    public void Fov_ShrinksByTheMagnification()
    {
        float fov4 = ScopeProfile.FovFor(60f, 4f);
        float fov8 = ScopeProfile.FovFor(60f, 8f);

        Assert.That(ScopeProfile.FovFor(60f, 1f), Is.EqualTo(60f).Within(0.001f));
        Assert.That(fov4, Is.LessThan(20f));
        Assert.That(fov8, Is.LessThan(fov4));
        Assert.That(Mathf.Tan(fov4 * 0.5f * Mathf.Deg2Rad), Is.EqualTo(Mathf.Tan(30f * Mathf.Deg2Rad) / 4f).Within(1e-4f));
    }

    [Test]
    public void Sensitivity_FollowsTheFieldOfView()
    {
        Assert.That(ScopeProfile.SensitivityScale(60f, 60f), Is.EqualTo(1f).Within(1e-4f));

        float zoomed = ScopeProfile.SensitivityScale(ScopeProfile.FovFor(60f, 4f), 60f);
        Assert.That(zoomed, Is.EqualTo(0.25f).Within(1e-3f));
        Assert.That(ScopeProfile.SensitivityScale(ScopeProfile.FovFor(60f, 8f), 60f), Is.LessThan(zoomed));
        Assert.That(ScopeProfile.SensitivityScale(60f, 0f), Is.EqualTo(1f));
    }

    private static float PeakOffset(ScopeSway sway, bool hold, float seconds, ref float time)
    {
        float peak = 0f;
        float dt = 0.02f;
        for (float t = 0f; t < seconds; t += dt)
        {
            time += dt;
            sway.Tick(dt, time, hold);
            peak = Mathf.Max(peak, sway.Offset.magnitude);
        }
        return peak;
    }

    [Test]
    public void Sway_DriftsWhileFreeAndSettlesWhenHoldingBreath()
    {
        var sway = new ScopeSway(3f);
        float time = 0f;

        float free = PeakOffset(sway, false, 3f, ref time);
        Assert.That(free, Is.GreaterThan(0.02f), "The scope should drift a little with no breath held.");

        PeakOffset(sway, true, 1f, ref time);
        float held = PeakOffset(sway, true, 1f, ref time);
        Assert.That(sway.Holding, Is.True);
        Assert.That(held, Is.LessThan(free), "Holding breath should steady the scope.");
        Assert.That(sway.Amplitude, Is.LessThan(ScopeSway.NormalAmplitude * 0.5f));
    }

    [Test]
    public void Breath_RunsOutThenTheShooterIsWindedUntilRecovered()
    {
        var sway = new ScopeSway(1f);
        float time = 0f;

        PeakOffset(sway, true, ScopeSway.BreathSeconds + 0.5f, ref time);
        Assert.That(sway.Winded, Is.True);
        Assert.That(sway.Holding, Is.False);
        Assert.That(sway.Breath, Is.LessThan(0.2f));

        PeakOffset(sway, true, 1f, ref time);
        Assert.That(sway.Holding, Is.False, "Cannot hold again while winded, even if the key stays down.");

        PeakOffset(sway, false, ScopeSway.RecoverySeconds, ref time);
        Assert.That(sway.Winded, Is.False);
        Assert.That(sway.Breath, Is.GreaterThan(0.95f));
    }

    [Test]
    public void Sway_ResetClearsEverything()
    {
        var sway = new ScopeSway(2f);
        float time = 0f;
        PeakOffset(sway, true, 2f, ref time);

        sway.Reset();

        Assert.That(sway.Breath, Is.EqualTo(1f));
        Assert.That(sway.Holding, Is.False);
        Assert.That(sway.Offset, Is.EqualTo(Vector2.zero));
    }

    [Test]
    public void MaskAlpha_IsClearInTheMiddleAndBlackOutsideTheRim()
    {
        Assert.That(ScopeOverlay.MaskAlpha(0f), Is.EqualTo(0f));
        Assert.That(ScopeOverlay.MaskAlpha(0.5f), Is.EqualTo(0f));
        Assert.That(ScopeOverlay.MaskAlpha(0.9f), Is.InRange(0.05f, 0.55f), "Vignette darkens toward the rim.");
        Assert.That(ScopeOverlay.MaskAlpha(1f), Is.EqualTo(1f));
        Assert.That(ScopeOverlay.MaskAlpha(1.4f), Is.EqualTo(1f));

        float last = 0f;
        for (float r = 0f; r <= 1.1f; r += 0.02f)
        {
            float a = ScopeOverlay.MaskAlpha(r);
            Assert.That(a, Is.GreaterThanOrEqualTo(last - 1e-4f), "Alpha must never decrease toward the rim (r=" + r + ").");
            last = a;
        }
    }
}
