using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class CamoSwatchTests
{
    [Test]
    public void DefaultCamo_GetsANeutralTile()
    {
        Texture tile = CamoSwatch.TileTexture(null, out Rect uv);
        Assert.IsNotNull(tile);
        Assert.AreEqual(new Rect(0f, 0f, 1f, 1f), uv);
        Assert.IsFalse(CamoSwatch.HasPatternTexture(null));
    }

    [Test]
    public void EveryShippedCamo_HasAPreviewTile()
    {
        WeaponLoadoutCatalog catalog = WeaponLoadoutCatalog.LoadFromResources();
        Assume.That(catalog, Is.Not.Null);
        Assert.GreaterOrEqual(catalog.skins.Length, 20);

        foreach (WeaponSkinDefinition skin in catalog.skins)
        {
            Texture tile = CamoSwatch.TileTexture(skin, out Rect uv);
            Assert.IsNotNull(tile, skin.name);
            Assert.Greater(uv.width, 0f, skin.name);
            Assert.Greater(uv.height, 0f, skin.name);
        }
    }

    [Test]
    public void StaticCamos_ShowTheirOwnTexture_AnimatedOnesAGradient()
    {
        int staticCount = 0, animatedCount = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:WeaponSkinDefinition", new[] { "Assets/Skins/Definitions" }))
        {
            var skin = AssetDatabase.LoadAssetAtPath<WeaponSkinDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            bool isStatic = skin.material != null && skin.material.shader.name == CamoSwatch.StaticShaderName;
            if (isStatic)
            {
                staticCount++;
                Assert.IsTrue(CamoSwatch.HasPatternTexture(skin), skin.name + " shows its camo texture");
                Assert.AreSame(skin.material.mainTexture, CamoSwatch.TileTexture(skin, out _), skin.name);
            }
            else
            {
                animatedCount++;
                Assert.IsFalse(CamoSwatch.HasPatternTexture(skin), skin.name + " is procedural, so it gets a colour gradient");
                Assert.IsNotNull(CamoSwatch.TileTexture(skin, out _), skin.name);
            }
        }

        Assert.GreaterOrEqual(staticCount, 12);
        Assert.GreaterOrEqual(animatedCount, 8);
    }

    [Test]
    public void AnIconSprite_WinsOverTheMaterialTexture()
    {
        var texture = new Texture2D(8, 8);
        var skin = ScriptableObject.CreateInstance<WeaponSkinDefinition>();
        try
        {
            skin.icon = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), Vector2.zero);
            Texture tile = CamoSwatch.TileTexture(skin, out Rect uv);
            Assert.AreSame(texture, tile);
            Assert.AreEqual(0.5f, uv.width, 1e-4f);
            Assert.AreEqual(0.5f, uv.height, 1e-4f);
        }
        finally
        {
            Object.DestroyImmediate(skin.icon);
            Object.DestroyImmediate(skin);
            Object.DestroyImmediate(texture);
        }
    }
}
