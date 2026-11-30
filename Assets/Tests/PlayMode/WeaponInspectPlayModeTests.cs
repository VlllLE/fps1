using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>F inspect on every firearm: it starts, moves the gun, plays out, and is cancelled by fire, aim, reload, sprint and weapon switch.</summary>
public class WeaponInspectPlayModeTests
{
    private static readonly Vector3 FarAway = new Vector3(3200f, 0f, 3200f);

    private GameObject root;
    private WeaponController weapon;

    public static IEnumerable<string> FirearmIds()
    {
        WeaponLoadoutCatalog catalog = WeaponLoadoutCatalog.LoadFromResources();
        foreach (LoadoutWeaponEntry entry in catalog.weapons)
        {
            if (entry == null || entry.prefab == null)
                continue;
            WeaponController prefabController = entry.prefab.GetComponent<WeaponController>();
            if (prefabController != null && prefabController.Config != null && !prefabController.Config.IsMelee)
                yield return entry.Id;
        }
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null)
            Object.DestroyImmediate(root);
        root = null;
        weapon = null;
        Time.timeScale = 1f;
    }

    private WeaponController Spawn(string id)
    {
        root = new GameObject("InspectRoot");
        root.transform.position = FarAway;
        root.AddComponent<HitDetection>();

        var cameraObject = new GameObject("Camera");
        cameraObject.transform.SetParent(root.transform, false);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.enabled = false;

        WeaponLoadoutCatalog catalog = WeaponLoadoutCatalog.LoadFromResources();
        LoadoutWeaponEntry entry = catalog.FindWeapon(id);
        Assert.That(entry, Is.Not.Null, id);
        weapon = Object.Instantiate(entry.prefab, root.transform).GetComponent<WeaponController>();
        weapon.SetPlayerCamera(camera);
        weapon.SprintingInput = () => false;
        return weapon;
    }

    private IEnumerator Ready(WeaponController w)
    {
        yield return null;
        w.Equip();
        yield return new WaitForSeconds(1.0f);
    }

    [Test]
    public void TheCatalogHasSeveralFirearmsToInspect()
    {
        var ids = new List<string>(FirearmIds());
        Assert.That(ids.Count, Is.GreaterThanOrEqualTo(7), string.Join(",", ids));
    }

    [UnityTest]
    public IEnumerator EveryFirearm_Inspects_MovesTheGun_AndReturnsToReady()
    {
        foreach (string id in new List<string>(FirearmIds()))
        {
            if (root != null)
                Object.DestroyImmediate(root);
            Spawn(id);
            yield return Ready(weapon);

            Vector3 rest = weapon.transform.localPosition;
            Quaternion restRot = weapon.transform.localRotation;
            int started = 0;
            bool completed = false;
            weapon.OnInspectStarted += d => started++;
            weapon.OnInspectEnded += c => completed = c;

            Assert.IsTrue(weapon.TryInspect(), id + " starts an inspect");
            Assert.IsTrue(weapon.IsInspecting, id);
            Assert.AreEqual(1, started, id);
            Assert.IsFalse(weapon.TryInspect(), id + " cannot inspect twice at once");

            float duration = weapon.InspectDuration;
            Time.timeScale = 4f;
            yield return new WaitForSeconds(duration * 0.5f);
            Assert.IsTrue(weapon.IsInspecting, id + " still inspecting at the midpoint");
            Assert.Greater(Quaternion.Angle(restRot, weapon.transform.localRotation), 10f, id + " rolled into view");

            yield return new WaitForSeconds(duration * 0.5f + 0.2f);
            Time.timeScale = 1f;
            yield return null;
            Assert.IsFalse(weapon.IsInspecting, id + " finished");
            Assert.IsTrue(completed, id + " reports a completed inspect");
            Assert.Less(Vector3.Distance(rest, weapon.transform.localPosition), 0.01f, id + " back at the ready position");
            Assert.Less(Quaternion.Angle(restRot, weapon.transform.localRotation), 3f, id + " back at the ready rotation");
        }
    }

    [UnityTest]
    public IEnumerator Firing_CancelsTheInspect()
    {
        Spawn("M4A1");
        yield return Ready(weapon);
        bool cancelled = false;
        weapon.OnInspectEnded += c => cancelled = !c;

        Assert.IsTrue(weapon.TryInspect());
        yield return null;
        weapon.StartFiring();
        weapon.StopFiring();

        Assert.IsFalse(weapon.IsInspecting);
        Assert.IsTrue(cancelled);
    }

    [UnityTest]
    public IEnumerator Aiming_CancelsTheInspect_AndAimingBlocksIt()
    {
        Spawn("M4A1");
        yield return Ready(weapon);

        Assert.IsTrue(weapon.TryInspect());
        yield return null;
        weapon.StartAiming();
        Assert.IsFalse(weapon.IsInspecting, "aim cancels the inspect");

        Assert.IsFalse(weapon.TryInspect(), "no inspect while aiming");
        weapon.StopAiming();
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(weapon.TryInspect(), "inspect works again once the sights are down");
    }

    [UnityTest]
    public IEnumerator Reloading_CancelsTheInspect_AndBlocksIt()
    {
        Spawn("M4A1");
        yield return Ready(weapon);
        weapon.SetAmmo(5, 90);

        Assert.IsTrue(weapon.TryInspect());
        yield return null;
        weapon.TryReload();
        Assert.IsTrue(weapon.IsReloading);
        Assert.IsFalse(weapon.IsInspecting, "reload cancels the inspect");

        yield return null;
        Assert.IsFalse(weapon.TryInspect(), "no inspect during a reload");
    }

    [UnityTest]
    public IEnumerator Sprinting_CancelsTheInspect_AndBlocksIt()
    {
        Spawn("SCAR");
        yield return Ready(weapon);
        bool sprinting = false;
        weapon.SprintingInput = () => sprinting;

        Assert.IsTrue(weapon.TryInspect());
        yield return null;
        sprinting = true;
        yield return null;
        yield return null;
        Assert.IsFalse(weapon.IsInspecting, "sprint cancels the inspect");
        Assert.IsFalse(weapon.TryInspect(), "no inspect while sprinting");
    }

    [UnityTest]
    public IEnumerator SwitchingAway_CancelsTheInspect()
    {
        Spawn("UMP");
        yield return Ready(weapon);
        bool cancelled = false;
        weapon.OnInspectEnded += c => cancelled = !c;

        Assert.IsTrue(weapon.TryInspect());
        yield return null;
        weapon.Holster();

        Assert.IsFalse(weapon.IsInspecting);
        Assert.IsTrue(cancelled);
        Assert.IsFalse(weapon.TryInspect(), "a holstered gun cannot be inspected");
    }

    [UnityTest]
    public IEnumerator CancelInspect_RestoresTheMagazineAndBolt()
    {
        Spawn("M4A1");
        yield return Ready(weapon);
        Transform magazine = FindDeep(weapon.transform, "Magazine");
        Assume.That(magazine, Is.Not.Null, "the M4A1 model has a Magazine part");
        Vector3 magRest = magazine.localPosition;

        Assert.IsTrue(weapon.TryInspect());
        Time.timeScale = 4f;
        yield return new WaitForSeconds(weapon.InspectDuration * 0.4f);
        Time.timeScale = 1f;
        Assert.Greater(Vector3.Distance(magRest, magazine.localPosition), 0.005f, "the magazine slides out for the check");

        weapon.CancelInspect();
        Assert.Less(Vector3.Distance(magRest, magazine.localPosition), 1e-4f, "cancel puts the magazine back");
    }

    [UnityTest]
    public IEnumerator Knife_StillPlaysItsFlourishOnInspect()
    {
        Spawn("Karambit");
        yield return Ready(weapon);

        Assert.IsTrue(weapon.TryInspect());
        Assert.AreEqual(MeleeFlourish.Inspect, weapon.ActiveFlourish);
        Assert.IsFalse(weapon.IsInspecting, "the knife uses its flourish, not the gun inspect");
    }

    [UnityTest]
    public IEnumerator FireCancelsInspect_EvenForTheBoltAction_AndTheSlowShotIsNotBlocked()
    {
        Spawn("BoltActionSniper");
        yield return Ready(weapon);
        Assert.IsTrue(weapon.TryInspect());
        yield return null;
        weapon.StartFiring();
        weapon.StopFiring();
        Assert.IsFalse(weapon.IsInspecting);
        yield return null;
        Assert.IsFalse(weapon.TryInspect(), "no inspect right after a bolt-action shot");
    }

    private static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name)
                return child;
            Transform nested = FindDeep(child, name);
            if (nested != null)
                return nested;
        }

        return null;
    }
}
