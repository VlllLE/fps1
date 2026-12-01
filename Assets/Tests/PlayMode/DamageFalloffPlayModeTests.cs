using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class DamageFalloffPlayModeTests
{
    private GameObject root;
    private GameObject target;
    private WeaponController weapon;
    private HitResult lastResult;
    private static readonly Vector3 FarAway = new Vector3(2400f, 0f, 2400f);

    [TearDown]
    public void TearDown()
    {
        if (root != null)
            Object.DestroyImmediate(root);
        if (target != null)
            Object.DestroyImmediate(target);
        root = target = null;
    }

    private IEnumerator Spawn(string id, WeaponAttachment attachments = WeaponAttachment.None)
    {
        root = new GameObject("FalloffShooter");
        root.transform.position = FarAway;
        root.AddComponent<HitDetection>();
        var cameraObject = new GameObject("Camera");
        cameraObject.transform.SetParent(root.transform, false);
        Camera camera = cameraObject.AddComponent<Camera>();

        WeaponLoadoutCatalog catalog = WeaponLoadoutCatalog.LoadFromResources();
        LoadoutWeaponEntry entry = catalog.FindWeapon(id);
        Assert.That(entry, Is.Not.Null, id);
        GameObject instance = Object.Instantiate(entry.prefab, root.transform);
        weapon = instance.GetComponent<WeaponController>();
        weapon.SetPlayerCamera(camera);
        if (attachments != WeaponAttachment.None)
            WeaponAttachmentHost.Apply(weapon, attachments);
        weapon.OnHitResolved += r => lastResult = r;
        yield return null;
        weapon.Equip();
        yield return new WaitForSeconds(1.0f);
    }

    private IEnumerator ShootAt(float distance)
    {
        if (target != null)
            Object.DestroyImmediate(target);
        target = new GameObject("FalloffTarget");
        target.transform.position = FarAway + new Vector3(0f, 0f, distance);
        target.AddComponent<BoxCollider>().size = new Vector3(40f, 40f, 0.5f);
        Physics.SyncTransforms();
        lastResult = null;
        weapon.StartFiring();
        weapon.StopFiring();
        yield return new WaitForSeconds(0.4f);
    }

    private float Damage()
    {
        return lastResult != null && lastResult.Impacts.Count > 0 ? lastResult.Impacts[0].ComputedDamage : 0f;
    }

    public static IEnumerable<object[]> Ranges()
    {
        yield return new object[] { "M4A1", new float[] { 5f, 40f, 80f, 115f } };
        yield return new object[] { "DMRSniper", new float[] { 5f, 60f, 120f, 180f } };
    }

    private IEnumerator Measure(string id, float[] distances, float[] result, WeaponAttachment attachments = WeaponAttachment.None)
    {
        yield return Spawn(id, attachments);
        for (int i = 0; i < distances.Length; i++)
        {
            yield return ShootAt(distances[i]);
            result[i] = Damage();
        }

        Object.DestroyImmediate(root);
    }

    [UnityTest]
    public IEnumerator M4A1_DamageFallsOffClearlyByMidRangeAndKeepsFallingToTheMaxRange()
    {
        float[] distances = { 5f, 40f, 80f, 115f };
        var damage = new float[distances.Length];
        yield return Measure("M4A1", distances, damage);
        WriteReport("M4A1", distances, damage);

        Assert.That(damage[0], Is.EqualTo(28f).Within(0.05f), "full damage up close");
        Assert.That(damage[1], Is.LessThan(27f), "mid range is already weaker: " + damage[1]);
        Assert.That(damage[1], Is.GreaterThan(23f));
        Assert.That(damage[2], Is.InRange(19f, 22f), "long range hits for about three quarters: " + damage[2]);
        Assert.That(damage[3], Is.LessThan(17f), "at the edge of the range it hits for about half: " + damage[3]);
        for (int i = 1; i < damage.Length; i++)
            Assert.That(damage[i], Is.LessThan(damage[i - 1]), "damage keeps falling at " + distances[i] + " m");

        Assert.That(Mathf.CeilToInt(100f / damage[0]), Is.EqualTo(4), "four body shots up close");
        Assert.That(Mathf.CeilToInt(100f / damage[2]), Is.EqualTo(5), "five body shots at long range");
    }

    [UnityTest]
    public IEnumerator Dmr_KeepsFullDamageFurtherOutThenLosesItAtLongRange()
    {
        float[] distances = { 5f, 60f, 120f, 180f };
        var damage = new float[distances.Length];
        yield return Measure("DMRSniper", distances, damage);
        WriteReport("DMRSniper", distances, damage);

        Assert.That(damage[0], Is.EqualTo(55f).Within(0.05f));
        Assert.That(damage[1], Is.EqualTo(55f).Within(0.5f), "a marksman rifle holds full damage to mid range");
        Assert.That(damage[2], Is.LessThan(54f), "and starts to lose it at long range: " + damage[2]);
        Assert.That(damage[3], Is.LessThan(46f), "to roughly four fifths at the edge: " + damage[3]);
        Assert.That(Mathf.CeilToInt(100f / damage[1]), Is.EqualTo(2), "two body shots to mid range");
        Assert.That(Mathf.CeilToInt(100f / damage[3]), Is.EqualTo(3), "three body shots at the edge of the range");
    }

    [UnityTest]
    public IEnumerator Suppressor_ShortensTheRangeSoTheSameDistanceHitsHarder()
    {
        float[] distances = { 40f, 100f };
        var plain = new float[2];
        var suppressed = new float[2];
        yield return Measure("M4A1", distances, plain);
        yield return Measure("M4A1", distances, suppressed, WeaponAttachment.Suppressor);

        Assert.That(suppressed[0], Is.LessThan(plain[0]), "lower damage and shorter falloff at 40 m");
        Assert.That(suppressed[1], Is.LessThan(plain[1] * WeaponAttachments.SuppressorDamage), "falls off over a shorter range");
    }

    private static void WriteReport(string id, float[] distances, float[] damage)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < distances.Length; i++)
            sb.AppendLine(id + " " + distances[i] + " m: " + damage[i].ToString("F2"));
        Directory.CreateDirectory("Temp");
        File.AppendAllText("Temp/falloff.txt", sb.ToString());
    }
}
