using NUnit.Framework;
using UnityEngine;

public class MainMenuHubTests
{
    [Test]
    public void MenuTabs_StartWithHub_ThenLoadoutAndMap()
    {
        string[] names = System.Enum.GetNames(typeof(LoadoutPauseMenu.MenuTab));
        Assert.AreEqual(new[] { "Hub", "Loadout", "Map" }, names);
        Assert.AreEqual(0, (int)LoadoutPauseMenu.MenuTab.Hub);
    }

    [Test]
    public void NewMenu_DefaultsToHubTab()
    {
        var go = new GameObject("HubMenuTest");
        try
        {
            var menu = go.AddComponent<LoadoutPauseMenu>();
            Assert.AreEqual(LoadoutPauseMenu.MenuTab.Hub, menu.CurrentTab);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void Gangway_IsPractice1v1_WithShipmentSceneId()
    {
        int index = MapCatalog.IndexOfScene("Shipment");
        Assert.GreaterOrEqual(index, 0);
        Assert.AreEqual("Gangway", MapCatalog.Maps[index].DisplayName);
        Assert.AreEqual("Shipment", MapCatalog.Maps[index].SceneName);
        Assert.AreEqual(MapKind.Practice1v1, MapCatalog.Maps[index].Kind);
        StringAssert.Contains("Gangway", MapCatalog.HotKeySummary());
        StringAssert.DoesNotContain("Shipment", MapCatalog.HotKeySummary());
    }
}
