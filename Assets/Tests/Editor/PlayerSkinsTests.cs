using NUnit.Framework;
using UnityEngine;

public class PlayerSkinsTests
{
    [SetUp]
    public void SetUp()
    {
        PlayerPrefs.DeleteKey("FPS.PlayerSkin.v1");
    }

    [Test]
    public void Ids_AreOrderedLumaThroughVesperFox()
    {
        var ids = PlayerSkins.Ids;
        Assert.AreEqual(4, ids.Count);
        Assert.AreEqual(new[] { "Luma", "Khepri", "Vesper", "Vesper-Fox" }, new[] { ids[0], ids[1], ids[2], ids[3] });
        Assert.AreEqual("Luma", PlayerSkins.SelectedId);
    }

    [Test]
    public void Select_PersistsChoice()
    {
        Assert.IsTrue(PlayerSkins.Select("Vesper"));
        Assert.AreEqual("Vesper", PlayerSkins.SelectedId);
        Assert.AreEqual("Vesper", PlayerSkins.DisplayName(PlayerSkins.SelectedId));
    }

    [Test]
    public void CreatePreview_ParentsUnderTransform()
    {
        var parent = new GameObject("Parent");
        try
        {
            GameObject preview = PlayerSkins.CreatePreview("Luma", parent.transform);
            Assert.IsNotNull(preview);
            Assert.AreEqual(parent.transform, preview.transform.parent);
        }
        finally
        {
            Object.DestroyImmediate(parent);
        }
    }
}