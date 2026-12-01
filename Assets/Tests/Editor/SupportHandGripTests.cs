using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Resting / ADS support-hand grip must stay on the handguard across guns and magazine sizes; inspect still clears large mags.
/// </summary>
public class SupportHandGripTests
{
    private static readonly string[] Weapons = { "M4A1", "SCAR", "UMP", "DMRSniper", "LMG" };
    private static readonly WeaponAttachment[] Mags =
    {
        WeaponAttachment.None, WeaponAttachment.ExtendedMag, WeaponAttachment.FastMag, WeaponAttachment.DrumMag
    };

    private readonly List<Object> created = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        for (int i = created.Count - 1; i >= 0; i--)
        {
            if (created[i] != null)
                Object.DestroyImmediate(created[i]);
        }
        created.Clear();
    }

    private GameObject Spawn(string weaponId, WeaponAttachment mag)
    {
        LoadoutWeaponEntry entry = WeaponLoadoutCatalog.LoadFromResources().FindWeapon(weaponId);
        Assert.That(entry, Is.Not.Null, weaponId);
        Assert.That(entry.prefab, Is.Not.Null, weaponId);
        if (mag != WeaponAttachment.None)
            Assert.That(WeaponAttachments.IsAllowed(entry.EffectiveConfig, mag), Is.True, weaponId + " + " + mag);

        var gun = (GameObject)PrefabUtility.InstantiatePrefab(entry.prefab);
        created.Add(gun);
        if (mag != WeaponAttachment.None)
            AttachmentVisuals.Build(gun.transform, null, entry.EffectiveConfig, mag);
        return gun;
    }

    private static Bounds MagazineBox(Transform gun)
    {
        var parts = new List<Renderer>();
        Transform magazine = Find(gun, "Magazine");
        if (magazine != null)
            magazine.GetComponentsInChildren(false, parts);
        foreach (Renderer renderer in gun.GetComponentsInChildren<Renderer>(false))
        {
            string n = renderer.name;
            if ((n.StartsWith(AttachmentVisuals.DrumMagName) || n.StartsWith(AttachmentVisuals.MagExtensionName)
                 || n.StartsWith(AttachmentVisuals.FastMagName) || n.StartsWith(AttachmentVisuals.ArmorPiercingName))
                && !parts.Contains(renderer))
                parts.Add(renderer);
        }

        Assert.That(parts.Count, Is.GreaterThan(0), gun.name + " has no magazine parts");
        bool any = false;
        Bounds box = default;
        Matrix4x4 toWeapon = gun.worldToLocalMatrix;
        foreach (Renderer part in parts)
        {
            Bounds local = part is MeshRenderer mr ? mr.localBounds : ((SkinnedMeshRenderer)part).localBounds;
            Matrix4x4 m = toWeapon * part.transform.localToWorldMatrix;
            Vector3 c = local.center;
            Vector3 e = local.extents;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 p = m.MultiplyPoint3x4(c + new Vector3(
                    (corner & 1) == 0 ? -e.x : e.x,
                    (corner & 2) == 0 ? -e.y : e.y,
                    (corner & 4) == 0 ? -e.z : e.z));
                if (!any)
                {
                    box = new Bounds(p, Vector3.zero);
                    any = true;
                }
                else
                {
                    box.Encapsulate(p);
                }
            }
        }

        return box;
    }

    private static Transform Find(Transform parent, string name)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == name)
                return child;
            Transform nested = Find(child, name);
            if (nested != null)
                return nested;
        }

        return null;
    }

    [Test]
    public void RestingGrip_StaysOnTheHandguard_AcrossGunsAndMagazines()
    {
        var failures = new List<string>();
        foreach (string weaponId in Weapons)
        {
            foreach (WeaponAttachment mag in Mags)
            {
                LoadoutWeaponEntry entry = WeaponLoadoutCatalog.LoadFromResources().FindWeapon(weaponId);
                if (mag != WeaponAttachment.None && !WeaponAttachments.IsAllowed(entry.EffectiveConfig, mag))
                    continue;

                GameObject gun = Spawn(weaponId, mag);
                GunHoldProfile profile = GunHoldCatalog.Get(entry.EffectiveConfig, gun);
                Assert.That(profile, Is.Not.Null, weaponId);
                if (profile.category == HoldCategory.Melee)
                    continue;

                Bounds box = MagazineBox(gun.transform);
                Vector3 grip = profile.leftGrip;
                Vector3 shoulder = grip + new Vector3(-0.12f, -0.35f, -0.35f);
                float reach = 0.85f;

                Vector3 rest = SupportArmClearance.PushWristClear(
                    box, grip, SupportArmClearance.WristMargin, SupportArmClearance.OutwardMargin,
                    shoulder, reach, preferForward: true);
                Vector3 inspect = SupportArmClearance.PushWristClear(
                    box, grip, SupportArmClearance.WristMargin, SupportArmClearance.OutwardMargin,
                    shoulder, reach, preferForward: false);

                float restLeft = grip.x - rest.x;
                float inspectLeft = grip.x - inspect.x;

                // Resting must not float far left of the authored grip (the bug: outward slide of ~OutwardMargin).
                if (restLeft > 0.045f)
                    failures.Add($"{weaponId}+{mag}: rest floated left by {restLeft * 100f:0.0} cm (grip {grip}, rest {rest})");

                // When rest does move, it should prefer forward along the handguard.
                if ((rest - grip).sqrMagnitude > 1e-8f && rest.z + 1e-4f < grip.z)
                    failures.Add($"{weaponId}+{mag}: rest slid backward instead of along the handguard");

                Assert.AreEqual(0f, SupportArmClearance.Depth(box, rest, SupportArmClearance.WristMargin), 1e-4f,
                    $"{weaponId}+{mag} rest still inside mag");
                Assert.AreEqual(0f, SupportArmClearance.Depth(box, inspect, SupportArmClearance.WristMargin), 1e-4f,
                    $"{weaponId}+{mag} inspect still inside mag");

                // Inspect is allowed to clear more aggressively (often farther left) than rest.
                Assert.That(inspectLeft + 0.001f, Is.GreaterThanOrEqualTo(restLeft - 0.001f).Or.GreaterThanOrEqualTo(0f));
            }
        }

        Assert.That(failures, Is.Empty, "resting support hand floated off the gun:\n" + string.Join("\n", failures));
    }
}
