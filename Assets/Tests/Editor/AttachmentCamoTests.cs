using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Attachment metal, tape and bands take the gun camo. Optical glass still stays clear; the old "...Accent" name
/// marker that opted attachment pieces out of skinning is gone.
/// </summary>
public class AttachmentCamoTests
{
    private readonly List<Object> created = new List<Object>();

    [SetUp]
    public void SetUp()
    {
        Assume.That(Shader.Find("Standard") != null && Shader.Find("Standard").isSupported,
            "Standard shader must be usable for skin material tests.");
    }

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

    [Test]
    public void GlassPredicate_NoLongerTreatsAccentNamesAsGlass()
    {
        Material metal = Track(new Material(Shader.Find("Standard")) { name = "Mat_GunMetal" });
        var accent = Track(new GameObject("Attachment_FastMagAccent", typeof(MeshRenderer)));
        var plain = Track(new GameObject("Attachment_FastMag", typeof(MeshRenderer)));
        var lens = Track(new GameObject("RedDotGlass", typeof(MeshRenderer)));

        Assert.That(WeaponGlass.IsGlassSlot(accent.GetComponent<Renderer>(), metal), Is.False,
            "Accent in the name must not keep attachments unskinned");
        Assert.That(WeaponGlass.IsGlassSlot(plain.GetComponent<Renderer>(), metal), Is.False);
        Assert.That(WeaponGlass.IsGlassSlot(lens.GetComponent<Renderer>(), metal), Is.True);
    }

    [Test]
    public void ApplySkin_TintsAttachmentParts_IncludingFormerAccentNames()
    {
        Material original = Track(new Material(Shader.Find("Standard")) { name = "AttachmentTape" });
        GameObject gun = Track(new GameObject("Gun"));
        MeshRenderer body = AddCube(gun, "Body", original);
        MeshRenderer tape = AddCube(gun, AttachmentVisuals.FastMagName, original);
        MeshRenderer band = AddCube(gun, AttachmentVisuals.ArmorPiercingName, original);
        MeshRenderer glass = AddCube(gun, AttachmentVisuals.RedDotGlassName, original);

        WeaponSkinApplier applier = gun.AddComponent<WeaponSkinApplier>();
        WeaponSkinDefinition skin = CreateSkin();
        applier.ApplySkin(skin);

        Assert.That(body.sharedMaterial, Is.SameAs(skin.material));
        Assert.That(tape.sharedMaterial, Is.SameAs(skin.material), "fast-mag tape takes the camo");
        Assert.That(band.sharedMaterial, Is.SameAs(skin.material), "AP band takes the camo");
        Assert.That(glass.sharedMaterial, Is.SameAs(original), "red-dot glass stays clear");
        Assert.That(applier.GlassSlotCount, Is.EqualTo(1));
    }

    [Test]
    public void ApplySkin_AfterBuildingAttachmentVisuals_CoversMetalAndMagParts()
    {
        GameObject gun = Track(new GameObject("Gun"));
        MeshRenderer body = AddCube(gun, "Body", Track(new Material(Shader.Find("Standard")) { name = "BodyMetal" }));
        body.transform.localScale = new Vector3(0.05f, 0.08f, 0.6f);
        GameObject magazine = GameObject.CreatePrimitive(PrimitiveType.Cube);
        magazine.name = "Magazine";
        magazine.transform.SetParent(gun.transform, false);
        magazine.transform.localScale = new Vector3(0.04f, 0.15f, 0.06f);
        magazine.transform.localPosition = new Vector3(0f, -0.1f, 0.05f);
        Object.DestroyImmediate(magazine.GetComponent<Collider>());
        created.Add(magazine);

        WeaponConfig rifle = ScriptableObject.CreateInstance<WeaponConfig>();
        rifle.weaponType = WeaponType.AssaultRifle;
        rifle.magazineSize = 30;
        rifle.fireRate = 700f;
        created.Add(rifle);

        AttachmentVisuals.Build(gun.transform, null, rifle,
            WeaponAttachment.Suppressor | WeaponAttachment.FastMag | WeaponAttachment.VerticalGrip);

        WeaponSkinApplier applier = gun.AddComponent<WeaponSkinApplier>();
        WeaponSkinDefinition skin = CreateSkin();
        applier.ApplySkin(skin);

        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.SuppressorName));
        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.FastMagName));
        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.VerticalGripName));
        Assert.That(CountUnskinnedAttachmentParts(gun.transform, skin.material), Is.EqualTo(0),
            "every attachment mesh that is not optical glass wears the camo");
    }

    [Test]
    public void MagAccentPartNames_NoLongerEndInAccent()
    {
        StringAssert.DoesNotContain("Accent", AttachmentVisuals.FastMagName);
        StringAssert.DoesNotContain("Accent", AttachmentVisuals.ArmorPiercingName);
        Assert.That(AttachmentVisuals.FastMagName, Does.StartWith(AttachmentVisuals.PartPrefix));
        Assert.That(AttachmentVisuals.ArmorPiercingName, Does.StartWith(AttachmentVisuals.PartPrefix));
    }

    private static int CountUnskinnedAttachmentParts(Transform gunRoot, Material skin)
    {
        int count = 0;
        Renderer[] renderers = gunRoot.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (!IsAttachmentPart(renderer.transform, gunRoot))
                continue;
            Material[] mats = renderer.sharedMaterials;
            for (int slot = 0; slot < mats.Length; slot++)
            {
                if (WeaponGlass.IsGlassSlot(renderer, mats[slot]))
                    continue;
                if (mats[slot] != skin)
                    count++;
            }
        }

        return count;
    }

    private static bool IsAttachmentPart(Transform t, Transform stop)
    {
        while (t != null && t != stop)
        {
            if (t.name.StartsWith(AttachmentVisuals.PartPrefix))
                return true;
            t = t.parent;
        }

        return false;
    }

    private MeshRenderer AddCube(GameObject parent, string name, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent.transform, false);
        Object.DestroyImmediate(part.GetComponent<Collider>());
        MeshRenderer renderer = part.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    private WeaponSkinDefinition CreateSkin()
    {
        var skin = ScriptableObject.CreateInstance<WeaponSkinDefinition>();
        skin.material = new Material(Shader.Find("Standard")) { name = "CamoSkin" };
        created.Add(skin.material);
        created.Add(skin);
        return skin;
    }

    private T Track<T>(T obj) where T : Object
    {
        created.Add(obj);
        return obj;
    }
}
