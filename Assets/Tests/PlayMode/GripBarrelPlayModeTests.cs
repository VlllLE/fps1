using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Grips, long barrel and stock in the running game, plus the one-of-four magazine and ammo slot in the loadout service.</summary>
public class GripBarrelPlayModeTests
{
    private sealed class DamageSink : MonoBehaviour, IHitDamageReceiver
    {
        public float Total;
        public int Hits;

        public void ApplyHitDamage(HitDamageInfo damage)
        {
            Total += damage.Amount;
            Hits++;
        }
    }

    private static void Report(string line)
    {
        Debug.Log("[GripBarrel] " + line);
        System.IO.File.AppendAllText(System.IO.Path.Combine(Application.dataPath, "..", "Temp", "grip-barrel-numbers.txt"), line + "\n");
    }

    private static readonly Vector3 FarAway = new Vector3(2400f, 0f, 2400f);

    private WeaponLoadoutService service;
    private GameObject root;
    private WeaponController shooter;
    private GameObject target;
    private DamageSink sink;

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        if (root != null)
            Object.DestroyImmediate(root);
        if (target != null)
            Object.DestroyImmediate(target);
        root = target = null;
    }

    private IEnumerator SpawnShooter(string weaponId, WeaponAttachment attachments)
    {
        if (root != null)
            Object.DestroyImmediate(root);
        root = new GameObject("GripShooter");
        root.transform.position = FarAway;
        root.AddComponent<HitDetection>();
        var cameraObject = new GameObject("Camera");
        cameraObject.transform.SetParent(root.transform, false);
        Camera camera = cameraObject.AddComponent<Camera>();

        LoadoutWeaponEntry entry = WeaponLoadoutCatalog.LoadFromResources().FindWeapon(weaponId);
        Assert.That(entry, Is.Not.Null, weaponId);
        shooter = Object.Instantiate(entry.prefab, root.transform).GetComponent<WeaponController>();
        shooter.SetPlayerCamera(camera);
        if (attachments != WeaponAttachment.None)
            WeaponAttachmentHost.Apply(shooter, attachments);
        yield return null;
        shooter.Equip();
        yield return new WaitForSeconds(1.0f);
    }

    private IEnumerator ShootAt(float distance)
    {
        if (target != null)
            Object.DestroyImmediate(target);

        target = new GameObject("RangeTarget");
        target.transform.position = FarAway + new Vector3(0f, 0f, distance);
        target.AddComponent<BoxCollider>().size = new Vector3(80f, 80f, 0.5f);
        sink = target.AddComponent<DamageSink>();
        Physics.SyncTransforms();

        shooter.StartFiring();
        shooter.StopFiring();
        yield return new WaitForSeconds(0.45f);
    }

    // ------------------------------------------------------------ long barrel

    private IEnumerator MeasureDamage(string weaponId, WeaponAttachment fit, float[] distances, float[] damage)
    {
        yield return SpawnShooter(weaponId, fit);
        for (int i = 0; i < distances.Length; i++)
        {
            yield return ShootAt(distances[i]);
            damage[i] = sink.Total;
            shooter.SetAmmo(shooter.Config.magazineSize, shooter.Config.maxReserveAmmo);
        }
    }

    private IEnumerator LongBarrelDamage(string weaponId, float[] fractions)
    {
        yield return SpawnShooter(weaponId, WeaponAttachment.None);
        WeaponConfig plainConfig = shooter.Config;
        float range = plainConfig.range;
        float baseDamage = plainConfig.damage;
        var distances = new float[fractions.Length];
        for (int i = 0; i < fractions.Length; i++)
            distances[i] = range * fractions[i];

        var plain = new float[distances.Length];
        var longBarrel = new float[distances.Length];
        yield return MeasureDamage(weaponId, WeaponAttachment.None, distances, plain);
        yield return MeasureDamage(weaponId, WeaponAttachment.LongBarrel, distances, longBarrel);
        float longRange = shooter.Config.range;

        string line = $"{weaponId} (range {range:0} m, long barrel {longRange:0} m, base damage {baseDamage:0.0}):";
        for (int i = 0; i < distances.Length; i++)
            line += $"  {distances[i]:0} m plain {plain[i]:0.0} / long {longBarrel[i]:0.0};";
        Report(line);

        Assert.AreEqual(range * WeaponAttachments.LongBarrelRange, longRange, 0.01f);
        for (int i = 0; i < distances.Length; i++)
        {
            Assert.That(longBarrel[i], Is.GreaterThan(0f), "the long barrel still hits at " + distances[i] + " m");
            Assert.That(longBarrel[i], Is.GreaterThanOrEqualTo(plain[i] - 0.01f), "never less damage at " + distances[i] + " m");
        }

        int mid = fractions.Length - 2;
        Assert.That(longBarrel[mid], Is.GreaterThan(plain[mid] * 1.05f), "a clear gain at mid range");
        Assert.That(longBarrel[0], Is.EqualTo(plain[0]).Within(0.01f), "up close the guns are the same");
        Assert.AreEqual(0f, plain[fractions.Length - 1], "beyond the plain range the bare gun does nothing");
    }

    [UnityTest]
    public IEnumerator LongBarrel_M4A1_DealsMoreDamageAtMidAndLongRange_AndReachesFurther()
    {
        yield return LongBarrelDamage("M4A1", new[] { 0.1f, 0.5f, 0.8f, 1.05f });
    }

    [UnityTest]
    public IEnumerator LongBarrel_Dmr_DealsMoreDamageAtMidAndLongRange_AndReachesFurther()
    {
        yield return LongBarrelDamage("DMRSniper", new[] { 0.1f, 0.5f, 0.8f, 1.05f });
    }

    // ------------------------------------------------------------ vertical grip

    private IEnumerator SprayAndRecordSpread(string weaponId, WeaponAttachment fit, List<float> spreads)
    {
        yield return SpawnShooter(weaponId, fit);
        shooter.SetAmmo(shooter.Config.magazineSize, shooter.Config.maxReserveAmmo);
        shooter.OnWeaponFired += () => spreads.Add(shooter.GetCurrentSpread());
        shooter.StartFiring();
        float start = Time.unscaledTime;
        while (spreads.Count < 10 && Time.unscaledTime - start < 4f)
        {
            shooter.UpdateFiring();
            yield return null;
        }

        shooter.StopFiring();
    }

    [UnityTest]
    public IEnumerator VerticalGrip_KeepsSpreadLowerWhileFiring()
    {
        var plain = new List<float>();
        var grip = new List<float>();
        yield return SprayAndRecordSpread("M4A1", WeaponAttachment.None, plain);
        float plainBase = shooter.Config.baseSpread;
        yield return SprayAndRecordSpread("M4A1", WeaponAttachment.VerticalGrip, grip);
        Assert.That(plain.Count, Is.GreaterThanOrEqualTo(6));
        Assert.That(grip.Count, Is.GreaterThanOrEqualTo(6));

        int n = Mathf.Min(plain.Count, grip.Count);
        string line = $"M4A1 spread added by firing (degrees over the {plainBase:0.0} hip spread), shot by shot:";
        for (int i = 0; i < n; i++)
            line += $" {i + 1}: plain {plain[i] - plainBase:0.00} / grip {grip[i] - plainBase:0.00};";
        Report(line);

        for (int i = 0; i < n; i++)
            Assert.That(grip[i], Is.LessThan(plain[i] - 0.001f), "shot " + (i + 1));
        Assert.That((grip[5] - plainBase) / (plain[5] - plainBase), Is.EqualTo(WeaponAttachments.VerticalGripSpreadGrowth).Within(0.05f), "spread growth cut by the grip");
    }

    // ------------------------------------------------------------ aim speed

    private IEnumerator TimeToAim(string weaponId, WeaponAttachment fit, float[] seconds)
    {
        yield return SpawnShooter(weaponId, fit);
        Time.timeScale = 0.25f;
        float start = Time.time;
        shooter.StartAiming();
        while (shooter.ADSProgress < 1f && Time.time - start < 2f)
            yield return null;
        seconds[0] = Time.time - start;
        shooter.StopAiming();
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator AimSpeed_AngledGripFaster_LongBarrelSlower()
    {
        var plain = new float[1];
        var angled = new float[1];
        var longBarrel = new float[1];
        var both = new float[1];
        yield return TimeToAim("M4A1", WeaponAttachment.None, plain);
        float baseSpeed = shooter.Config.adsSpeed;
        yield return TimeToAim("M4A1", WeaponAttachment.AngledGrip, angled);
        yield return TimeToAim("M4A1", WeaponAttachment.LongBarrel, longBarrel);
        yield return TimeToAim("M4A1", WeaponAttachment.AngledGrip | WeaponAttachment.LongBarrel, both);

        Report($"M4A1 time to aim: plain {plain[0]:0.000}s, angled grip {angled[0]:0.000}s, long barrel {longBarrel[0]:0.000}s, both {both[0]:0.000}s (base {baseSpeed:0.000}s)");
        Assert.That(plain[0], Is.EqualTo(baseSpeed).Within(0.02f));
        Assert.That(angled[0], Is.EqualTo(baseSpeed * WeaponAttachments.AngledGripAdsSpeed).Within(0.02f));
        Assert.That(longBarrel[0], Is.EqualTo(baseSpeed * WeaponAttachments.LongBarrelAdsSpeed).Within(0.02f));
        Assert.Less(angled[0], plain[0]);
        Assert.Greater(longBarrel[0], plain[0]);
        Assert.Less(both[0], longBarrel[0]);
    }

    // ------------------------------------------------------------ loadout service

    private IEnumerator LoadRange()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        SceneManager.LoadScene("TestRange", LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.6f);
        service = Object.FindAnyObjectByType<WeaponLoadoutService>();
        Assert.IsNotNull(service);
        while (Time.time < 2f)
            yield return null;
    }

    [UnityTest]
    public IEnumerator EquippedGun_ShowsTheHandlingPartsAndStats_AndTheStockCalmsTheWeapon()
    {
        yield return LoadRange();
        Assert.IsTrue(service.SelectPrimary(service.Catalog.FindWeapon("M4A1")));
        WeaponAttachment fit = WeaponAttachment.AngledGrip | WeaponAttachment.LongBarrel | WeaponAttachment.Stock;
        Assert.IsTrue(service.SelectAttachments("M4A1", fit));
        yield return null;

        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.IsNotNull(weapon);
        Assert.AreEqual(fit, weapon.Config.attachments);
        Assert.IsNotNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.AngledGripName));
        Assert.IsNotNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.LongBarrelName));
        Assert.IsNotNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.StockName));
        Assert.IsNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.VerticalGripName));

        WeaponConfig asset = weapon.Config.BaseConfig;
        Assert.Less(weapon.Config.swayAmount, asset.swayAmount);
        Assert.Less(weapon.Config.bobAmount, asset.bobAmount);

        Assert.IsTrue(service.SelectAttachments("M4A1", WeaponAttachment.None));
        yield return null;
        weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.IsNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.LongBarrelName));
        Assert.AreEqual(asset.swayAmount, weapon.Config.swayAmount);
    }

    [UnityTest]
    public IEnumerator Menu_Toggling_OneOfTheFourDisplacesTheOthers_AndOldConflictingSavesLoadAsOne()
    {
        yield return LoadRange();
        Assert.IsTrue(service.SelectPrimary(service.Catalog.FindWeapon("M4A1")));

        Assert.IsTrue(service.ToggleAttachment("M4A1", WeaponAttachment.FastMag));
        Assert.IsTrue(service.ToggleAttachment("M4A1", WeaponAttachment.ArmorPiercing));
        Assert.AreEqual(WeaponAttachment.ArmorPiercing, service.GetAttachments("M4A1"), "AP displaced the fast mag");
        Assert.IsTrue(service.ToggleAttachment("M4A1", WeaponAttachment.DrumMag));
        Assert.AreEqual(WeaponAttachment.DrumMag, service.GetAttachments("M4A1"), "the drum displaced AP");
        yield return null;
        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.AreEqual(70, weapon.Config.magazineSize);
        Assert.AreEqual(0f, weapon.Config.coverPierceDepth);

        Assert.IsTrue(service.SelectAttachments("M4A1", WeaponAttachment.FastMag | WeaponAttachment.ArmorPiercing | WeaponAttachment.Suppressor));
        Assert.AreEqual(WeaponAttachment.FastMag | WeaponAttachment.Suppressor, service.GetAttachments("M4A1"), "a conflicting fit resolves to the magazine");
    }
}
