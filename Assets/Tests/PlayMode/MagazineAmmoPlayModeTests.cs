using System.Collections;
using CodMovementShooter.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Fast mag, drum mag and armour-piercing rounds in the running game: reload and switch times, capacity, and shots through cover.</summary>
public class MagazineAmmoPlayModeTests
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
        Debug.Log("[MagAmmo] " + line);
        System.IO.File.AppendAllText(System.IO.Path.Combine(Application.dataPath, "..", "Temp", "magazine-ammo-numbers.txt"), line + "\n");
    }

    private WeaponLoadoutService service;
    private GameObject root;
    private WeaponController shooter;
    private GameObject wall;
    private GameObject target;
    private DamageSink sink;
    private static readonly Vector3 FarAway = new Vector3(2400f, 0f, 2400f);

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        if (root != null)
            Object.DestroyImmediate(root);
        if (wall != null)
            Object.DestroyImmediate(wall);
        if (target != null)
            Object.DestroyImmediate(target);
        root = wall = target = null;
    }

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

    private WeaponController Equip(string id, WeaponAttachment fit)
    {
        Assert.IsTrue(service.SelectPrimary(service.Catalog.FindWeapon(id)));
        Assert.IsTrue(service.SelectAttachments(id, fit));
        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.IsNotNull(weapon);
        return weapon;
    }

    private static IEnumerator TimeEmptyReload(WeaponController weapon, float[] seconds)
    {
        weapon.SetAmmo(0, weapon.Config.maxReserveAmmo);
        float start = Time.unscaledTime;
        weapon.TryReload();
        yield return null;
        Assert.IsTrue(weapon.IsReloading);
        while (weapon.IsReloading && Time.unscaledTime - start < 10f)
            yield return null;
        seconds[0] = Time.unscaledTime - start;
    }

    // ------------------------------------------------------------ magazines

    [UnityTest]
    public IEnumerator FastMag_ReloadsAboutAThirdFaster_AndRefillsTheSameCapacity()
    {
        yield return LoadRange();
        var plain = new float[1];
        var fast = new float[1];

        WeaponController weapon = Equip("M4A1", WeaponAttachment.None);
        yield return null;
        yield return TimeEmptyReload(weapon, plain);

        weapon = Equip("M4A1", WeaponAttachment.FastMag);
        yield return null;
        Assert.AreEqual(30, weapon.Config.magazineSize);
        yield return TimeEmptyReload(weapon, fast);

        Report($"M4A1 empty reload: plain {plain[0]:0.00}s, fast mag {fast[0]:0.00}s");
        Assert.AreEqual(30, weapon.CurrentAmmo, "same capacity");
        Assert.Greater(plain[0], 1.5f);
        Assert.That(fast[0] / plain[0], Is.InRange(0.6f, 0.8f), "about 30% faster: " + fast[0] + " vs " + plain[0]);
    }

    [UnityTest]
    public IEnumerator DrumMag_HoldsMoreThanAnExtendedMag_ReloadsSlower_AndTheHudShowsIt()
    {
        yield return LoadRange();
        var plain = new float[1];
        var drum = new float[1];

        WeaponController weapon = Equip("M4A1", WeaponAttachment.None);
        yield return null;
        yield return TimeEmptyReload(weapon, plain);

        weapon = Equip("M4A1", WeaponAttachment.DrumMag);
        yield return null;
        Assert.AreEqual(70, weapon.Config.magazineSize);
        Assert.AreEqual(70, weapon.CurrentAmmo, "spawns full");
        Assert.AreEqual("70 | " + weapon.ReserveAmmo, Object.FindAnyObjectByType<AmmoCounterView>().DisplayedText);
        yield return TimeEmptyReload(weapon, drum);

        Report($"M4A1 empty reload: plain {plain[0]:0.00}s, drum {drum[0]:0.00}s");
        Assert.AreEqual(70, weapon.CurrentAmmo);
        Assert.That(drum[0] / plain[0], Is.InRange(1.12f, 1.4f), "about 25% slower: " + drum[0] + " vs " + plain[0]);
    }

    [UnityTest]
    public IEnumerator DrumMag_SlowsSwitchingToAndFromTheWeapon()
    {
        yield return LoadRange();
        WeaponSwitcher switcher = Object.FindAnyObjectByType<WeaponSwitcher>();
        Assert.IsNotNull(switcher);

        float plain = 0f;
        float drum = 0f;
        for (int pass = 0; pass < 2; pass++)
        {
            Equip("M4A1", pass == 0 ? WeaponAttachment.None : WeaponAttachment.DrumMag);
            yield return new WaitForSeconds(1f);
            float total = 0f;
            for (int trip = 0; trip < 3; trip++)
            {
                foreach (SlotType slot in new[] { SlotType.Secondary, SlotType.Primary })
                {
                    float start = Time.unscaledTime;
                    switcher.SwitchToSlotType(slot);
                    yield return null;
                    while (switcher.IsSwitching && Time.unscaledTime - start < 5f)
                        yield return null;
                    total += Time.unscaledTime - start;
                    yield return new WaitForSeconds(0.1f);
                }
            }

            if (pass == 0)
                plain = total;
            else
                drum = total;
        }

        Report($"3 round trips primary<->sidearm: plain {plain:0.00}s, drum {drum:0.00}s");
        Assert.Greater(plain, 2.5f, "three round trips take real time");
        Assert.That(drum - plain, Is.GreaterThan(0.25f), "the drum slows the draw and the holster: " + drum + " vs " + plain);
        Assert.That(drum / plain, Is.InRange(1.08f, 1.4f));
    }

    // ------------------------------------------------------------ armour piercing

    private IEnumerator SpawnShooter(WeaponAttachment attachments)
    {
        root = new GameObject("PierceShooter");
        root.transform.position = FarAway;
        root.AddComponent<HitDetection>();
        var cameraObject = new GameObject("Camera");
        cameraObject.transform.SetParent(root.transform, false);
        Camera camera = cameraObject.AddComponent<Camera>();

        LoadoutWeaponEntry entry = WeaponLoadoutCatalog.LoadFromResources().FindWeapon("M4A1");
        Assert.That(entry, Is.Not.Null);
        shooter = Object.Instantiate(entry.prefab, root.transform).GetComponent<WeaponController>();
        shooter.SetPlayerCamera(camera);
        if (attachments != WeaponAttachment.None)
            WeaponAttachmentHost.Apply(shooter, attachments);
        yield return null;
        shooter.Equip();
        yield return new WaitForSeconds(1.0f);
    }

    private IEnumerator ShootThroughWall(float wallDistance, float wallThickness, float targetDistance)
    {
        if (wall != null)
            Object.DestroyImmediate(wall);
        if (target != null)
            Object.DestroyImmediate(target);

        wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "PierceWall";
        wall.transform.position = FarAway + new Vector3(0f, 0f, wallDistance);
        wall.transform.localScale = new Vector3(40f, 40f, wallThickness);

        target = new GameObject("PierceTarget");
        target.transform.position = FarAway + new Vector3(0f, 0f, targetDistance);
        target.AddComponent<BoxCollider>().size = new Vector3(40f, 40f, 0.5f);
        sink = target.AddComponent<DamageSink>();
        Physics.SyncTransforms();

        shooter.StartFiring();
        shooter.StopFiring();
        yield return new WaitForSeconds(0.4f);
    }

    [UnityTest]
    public IEnumerator ArmorPiercing_ShootsThroughThinCover_KeepingMostOfTheDamage()
    {
        yield return SpawnShooter(WeaponAttachment.ArmorPiercing);
        yield return ShootThroughWall(10f, 0.3f, 14f);

        float full = shooter.Config.damage * shooter.Config.FalloffAt(14f);
        Report($"AP through a 0.3 m wall: target took {sink.Total:0.00} (no cover would be {full:0.00})");
        Assert.AreEqual(1, sink.Hits, "the round reached the target");
        Assert.That(sink.Total, Is.EqualTo(full * WeaponAttachments.ArmorPiercingRetention).Within(0.6f));
    }

    [UnityTest]
    public IEnumerator PlainRounds_StopAtTheSameCover()
    {
        yield return SpawnShooter(WeaponAttachment.None);
        yield return ShootThroughWall(10f, 0.3f, 14f);

        Assert.AreEqual(0, sink.Hits);
        Assert.AreEqual(0f, sink.Total);
    }

    [UnityTest]
    public IEnumerator ArmorPiercing_IsStoppedByThickCover()
    {
        yield return SpawnShooter(WeaponAttachment.ArmorPiercing);
        yield return ShootThroughWall(10f, 1.5f, 14f);

        Assert.AreEqual(0, sink.Hits, "a 1.5 m wall is thicker than the 0.6 m the round passes");
    }

    [UnityTest]
    public IEnumerator ArmorPiercing_ReachesLessFar_ThanPlainRounds()
    {
        yield return SpawnShooter(WeaponAttachment.None);
        yield return ShootThroughWall(-5f, 0.01f, 110f);
        float plainRange = shooter.Config.range;
        int plainHits = sink.Hits;
        Object.DestroyImmediate(root);

        yield return SpawnShooter(WeaponAttachment.ArmorPiercing);
        yield return ShootThroughWall(-5f, 0.01f, 110f);

        Report($"M4A1 range {plainRange:0.0} m; AP range {shooter.Config.range:0.0} m. Target at 110 m: plain hits {plainHits}, AP hits {sink.Hits}");
        Assert.AreEqual(1, plainHits, "plain rounds reach 110 m");
        Assert.Less(shooter.Config.range, 110f);
        Assert.AreEqual(0, sink.Hits, "AP rounds fall short of 110 m");
    }
}
