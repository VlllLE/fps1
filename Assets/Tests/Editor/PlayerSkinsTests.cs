using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class PlayerSkinsTests
{
    private const string PrefKey = "cod.player_skin_id";

    [SetUp]
    public void SetUp()
    {
        PlayerPrefs.DeleteKey(PrefKey);
        PlayerSkinCatalog.ClearCache();
    }

    [TearDown]
    public void TearDown()
    {
        PlayerPrefs.DeleteKey(PrefKey);
        PlayerSkinCatalog.ClearCache();
    }

    [Test]
    public void Ids_AreStableAndOrdered()
    {
        Assert.That(PlayerSkins.Ids, Is.EqualTo(new[] { "Luma", "Khepri", "Vesper", "Vesper-Fox" }));
    }

    [Test]
    public void DisplayName_ReturnsCatalogOrId()
    {
        Assert.That(PlayerSkins.DisplayName("Luma"), Is.EqualTo("Luma"));
        Assert.That(PlayerSkins.DisplayName("unknown"), Is.EqualTo("unknown"));
    }

    [Test]
    public void Select_RejectsUnknownIds()
    {
        Assert.That(PlayerSkins.Select("NotASkin"), Is.False);
        Assert.That(PlayerSkins.SelectedId, Is.EqualTo(PlayerSkins.DefaultId));
    }

    [Test]
    public void Select_PersistsKnownId()
    {
        Assert.That(PlayerSkins.Select("Vesper"), Is.True);
        Assert.That(PlayerPrefs.GetString(PrefKey), Is.EqualTo("Vesper"));
        Assert.That(PlayerSkins.SelectedId, Is.EqualTo("Vesper"));
    }

    [Test]
    public void SelectedId_Set_Persists()
    {
        PlayerSkins.SelectedId = "Khepri";
        Assert.That(PlayerSkins.SelectedId, Is.EqualTo("Khepri"));
    }

    [Test]
    public void ResolveGameplayLook_UsesSelectedSkinWhenImported()
    {
        WeaponConfig smg = ScriptableObject.CreateInstance<WeaponConfig>();
        smg.weaponType = WeaponType.SMG;
        try
        {
            if (!PlayerSkins.IsAvailable("Luma"))
            {
                Assert.That(PlayerSkins.ResolveGameplayLook(smg), Is.EqualTo(CharacterLooks.Operator));
                Assert.That(PlayerSkins.ResolveGameplayLook(null), Is.EqualTo(CharacterLooks.Soldier));
                return;
            }

            PlayerSkins.Select("Khepri");
            Assert.That(PlayerSkins.ResolveGameplayLook(smg), Is.EqualTo("Khepri"));
            Assert.That(PlayerSkins.ResolveGameplayLook(null), Is.EqualTo("Khepri"));
        }
        finally
        {
            Object.DestroyImmediate(smg);
        }
    }

    [Test]
    public void CreatePreview_ReturnsNullWhenUnavailable()
    {
        var parent = new GameObject("PreviewParent");
        try
        {
            Assert.That(PlayerSkins.CreatePreview("NotASkin", parent.transform), Is.Null);
            if (PlayerSkins.IsAvailable("Luma"))
            {
                GameObject preview = PlayerSkins.CreatePreview("Luma", parent.transform);
                Assert.That(preview, Is.Not.Null);
                Object.DestroyImmediate(preview);
            }
        }
        finally
        {
            Object.DestroyImmediate(parent);
        }
    }

    [Test]
    public void HumanoidBoneNaming_ParsesUploadedRigNames()
    {
        var expected = new Dictionary<string, HumanoidBone>
        {
            { "Hips", HumanoidBone.Hips },
            { "Shoulder.R", HumanoidBone.ShoulderR },
            { "LowerArm.L", HumanoidBone.ForearmL },
            { "Hand.R", HumanoidBone.HandR },
            { "UpperLeg.R", HumanoidBone.ThighR },
            { "Wing.R", HumanoidBone.Chest },
            { "Plume2", HumanoidBone.Head }
        };

        foreach (var pair in expected)
        {
            Assert.That(HumanoidBoneNaming.TryParse(pair.Key, out HumanoidBone bone), Is.True, pair.Key);
            Assert.That(bone, Is.EqualTo(pair.Value), pair.Key);
        }
    }
}