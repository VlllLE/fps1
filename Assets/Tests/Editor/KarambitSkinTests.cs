using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The karambit stays the mandatory sidearm but takes a camo like any other weapon: the choice is stored per weapon id
/// with the loadout, survives normalisation, and old saves (which never held a karambit pick) load with the default skin.
/// </summary>
public class KarambitSkinTests
{
    private const string KarambitPrefab = "Assets/Weapons/Prefabs/Karambit.prefab";

    private WeaponLoadoutCatalog catalog;
    private readonly List<Object> created = new List<Object>();

    [SetUp]
    public void SetUp()
    {
        catalog = WeaponLoadoutCatalog.LoadFromResources();
        Assert.That(catalog, Is.Not.Null);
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

    private WeaponSkinDefinition Skin(int index)
    {
        Assert.That(catalog.skins.Length, Is.GreaterThan(index));
        return catalog.skins[index];
    }

    private LoadoutSelection Fresh()
    {
        var selection = new LoadoutSelection { ClassId = "Assault", PrimaryId = "M4A1", SecondaryId = "Karambit" };
        catalog.Normalize(selection);
        return selection;
    }

    [Test]
    public void KarambitSkin_IsStoredSeparately_FromThePrimarySkin()
    {
        LoadoutSelection selection = Fresh();
        string primary = selection.PrimaryId;
        selection.SetSkinId(primary, WeaponLoadoutCatalog.SkinIdOf(Skin(0)));
        selection.SetSkinId(selection.SecondaryId, WeaponLoadoutCatalog.SkinIdOf(Skin(2)));

        Assert.That(selection.SecondaryId, Is.EqualTo("Karambit"));
        Assert.That(selection.GetSkinId(primary), Is.EqualTo(Skin(0).name));
        Assert.That(selection.GetSkinId("Karambit"), Is.EqualTo(Skin(2).name));

        selection.SetSkinId("Karambit", null);
        Assert.That(selection.GetSkinId("Karambit"), Is.Empty, "clearing the karambit camo restores its default skin");
        Assert.That(selection.GetSkinId(primary), Is.EqualTo(Skin(0).name), "the primary camo is untouched");
    }

    [Test]
    public void KarambitSkin_SurvivesNormalize_AndAJsonRoundTrip()
    {
        LoadoutSelection selection = Fresh();
        selection.SetSkinId("Karambit", WeaponLoadoutCatalog.SkinIdOf(Skin(3)));
        catalog.Normalize(selection);
        Assert.That(selection.GetSkinId("Karambit"), Is.EqualTo(Skin(3).name));

        Assert.That(LoadoutSelection.TryFromJson(selection.ToJson(), out LoadoutSelection loaded), Is.True);
        catalog.Normalize(loaded);
        Assert.That(loaded.SecondaryId, Is.EqualTo("Karambit"));
        Assert.That(loaded.GetSkinId("Karambit"), Is.EqualTo(Skin(3).name));

        LoadoutSelection clone = loaded.Clone();
        Assert.That(clone.GetSkinId("Karambit"), Is.EqualTo(Skin(3).name));
    }

    [Test]
    public void KarambitSkin_PersistsThroughTheLoadoutStore()
    {
        var store = new MemoryLoadoutStore();
        LoadoutSelection selection = Fresh();
        selection.SetSkinId("Karambit", WeaponLoadoutCatalog.SkinIdOf(Skin(4)));
        selection.Save(store);

        Assert.That(LoadoutSelection.TryLoad(store, out LoadoutSelection loaded), Is.True);
        catalog.Normalize(loaded);
        Assert.That(loaded.GetSkinId("Karambit"), Is.EqualTo(Skin(4).name));
    }

    [Test]
    public void OldSave_WithoutAKarambitPick_LoadsWithTheDefaultKarambitSkin_AndKeepsThePrimaryCamo()
    {
        string camo = Skin(1).name;
        string oldJson = "{\"classId\":\"Assault\",\"primaryId\":\"M4A1\",\"secondaryId\":\"Karambit\",\"skins\":[{\"weaponId\":\"M4A1\",\"skinId\":\""
                         + camo + "\"}]}";

        Assert.That(LoadoutSelection.TryFromJson(oldJson, out LoadoutSelection loaded), Is.True);
        catalog.Normalize(loaded);

        Assert.That(loaded.GetSkinId("Karambit"), Is.Empty, "no karambit pick: it wears its default skin");
        Assert.That(catalog.FindSkin(loaded.GetSkinId("Karambit")), Is.Null);
        Assert.That(loaded.GetSkinId("M4A1"), Is.EqualTo(camo), "the old primary camo is migrated untouched");
        Assert.That(loaded.SecondaryId, Is.EqualTo("Karambit"));
    }

    [Test]
    public void OldSave_WithNoSkinsAtAll_AndWithAGunSecondary_LoadsAsPlainKarambit()
    {
        string oldJson = "{\"classId\":\"Assault\",\"primaryId\":\"M4A1\",\"secondaryId\":\"UMP\"}";
        Assert.That(LoadoutSelection.TryFromJson(oldJson, out LoadoutSelection loaded), Is.True);
        catalog.Normalize(loaded);

        Assert.That(loaded.SecondaryId, Is.EqualTo("Karambit"));
        Assert.That(loaded.GetSkinId("Karambit"), Is.Empty);
        Assert.That(loaded.SkinCount, Is.EqualTo(0));
    }

    [Test]
    public void KarambitPick_OfAnUnknownSkin_IsDropped_ByNormalize()
    {
        var selection = Fresh();
        selection.SetSkinId("Karambit", "Skin_ThatNoLongerExists");
        catalog.Normalize(selection);

        Assert.That(selection.GetSkinId("Karambit"), Is.Empty);
    }

    [Test]
    public void Attachments_NeverApplyToTheKarambit()
    {
        LoadoutSelection selection = Fresh();
        selection.SetAttachments("Karambit", WeaponAttachment.ExtendedMag | WeaponAttachment.Suppressor);
        catalog.Normalize(selection);

        Assert.That(selection.GetAttachments("Karambit"), Is.EqualTo(WeaponAttachment.None));

        LoadoutWeaponEntry karambit = catalog.FindWeapon("Karambit");
        Assert.That(WeaponAttachments.AllowedFor(karambit.EffectiveConfig).Count, Is.EqualTo(0));
    }

    [Test]
    public void CamoPage_ShowsAttachments_OnlyForThePrimary()
    {
        Assert.That(WeaponSelectionPage.ShowsAttachmentsFor(WeaponSelectionPage.CamoTarget.Primary), Is.True);
        Assert.That(WeaponSelectionPage.ShowsAttachmentsFor(WeaponSelectionPage.CamoTarget.Karambit), Is.False);
        Assert.That(System.Enum.GetValues(typeof(WeaponSelectionPage.CamoTarget)).Length, Is.EqualTo(2));
        Assert.That(System.Enum.GetValues(typeof(WeaponSelectionPage.CamoSection)).Length, Is.EqualTo(2));
        Assert.AreEqual("Camo", WeaponSelectionPage.CamoSectionLabel);
        Assert.AreEqual("Attachments", WeaponSelectionPage.AttachmentsSectionLabel);
    }

    [Test]
    public void SkinApplier_PaintsTheKarambitPrefab_AndRestoresItsOwnMaterials()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KarambitPrefab);
        GameObject instance = Object.Instantiate(prefab);
        created.Add(instance);
        WeaponSkinApplier applier = instance.GetComponentInChildren<WeaponSkinApplier>(true);
        Assert.That(applier, Is.Not.Null);

        var before = new List<Material>();
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            before.AddRange(renderer.sharedMaterials);

        WeaponSkinDefinition skin = Skin(1);
        applier.ApplySkin(skin);
        Assert.That(applier.CurrentSkin, Is.SameAs(skin));
        int painted = 0;
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer)
                continue;
            foreach (Material material in renderer.sharedMaterials)
            {
                Assert.That(material == skin.material || material.name == skin.material.name + "_Fallback", Is.True, renderer.name);
                painted++;
            }
        }

        Assert.That(painted, Is.GreaterThan(0));

        applier.ApplySkin(null);
        var after = new List<Material>();
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            after.AddRange(renderer.sharedMaterials);
        Assert.That(after, Is.EqualTo(before), "default skin restores the knife's own materials");
    }

    private sealed class MemoryLoadoutStore : ILoadoutStore
    {
        private string json;

        public bool TryRead(out string value)
        {
            value = json;
            return !string.IsNullOrEmpty(json);
        }

        public void Write(string value)
        {
            json = value;
        }

        public void Clear()
        {
            json = null;
        }
    }
}
