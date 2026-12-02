using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CamoAttachmentsTabPlayModeTests
{
    private WeaponLoadoutService service;
    private LoadoutPauseMenu menu;
    private WeaponSelectionPage page;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        SceneManager.LoadScene("TestRange", LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.5f);
        service = Object.FindAnyObjectByType<WeaponLoadoutService>();
        menu = Object.FindAnyObjectByType<LoadoutPauseMenu>();
        page = Object.FindAnyObjectByType<WeaponSelectionPage>();
    }

    [TearDown]
    public void TearDown()
    {
        if (menu != null && menu.IsOpen)
            menu.SetOpen(false);
        Time.timeScale = 1f;
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
    }

    [UnityTest]
    public IEnumerator Menu_HasThePrimaryAndCamoAttachmentsTabs_NoSecondaryTab()
    {
        Assert.IsNotNull(page);
        Assert.AreEqual("Camo & Attachments", WeaponSelectionPage.CamoTabLabel);
        Assert.AreEqual(2, System.Enum.GetValues(typeof(WeaponSelectionPage.PageTab)).Length);
        Assert.IsNull(typeof(WeaponSelectionPage).GetMethod("SetFocus"), "the secondary tab is gone");
        Assert.IsNull(typeof(WeaponLoadoutService).GetMethod("SelectSecondary"), "a secondary cannot be picked");
        Assert.IsNull(typeof(WeaponLoadoutCatalog).GetMethod("GetSecondaryOptions"), "there are no secondary options");

        page.SetTab(WeaponSelectionPage.PageTab.CamoAttachments);
        Assert.AreEqual(WeaponSelectionPage.PageTab.CamoAttachments, page.Tab);
        yield return null;
    }

    [UnityTest]
    public IEnumerator CamoTab_DrawsEveryCamoWithItsSwatch_AndTheAttachmentsOfThePrimary()
    {
        menu.SetOpen(true);
        page.SetTab(WeaponSelectionPage.PageTab.CamoAttachments);
        for (int i = 0; i < 5; i++)
            yield return null;

        Assert.IsTrue(menu.IsOpen);
        Assert.IsTrue(page.IsShown);
        Assert.AreEqual(WeaponSelectionPage.CamoSection.Camo, page.Section, "opens on the camo panel");

        foreach (WeaponSkinDefinition skin in service.Catalog.skins)
            Assert.IsNotNull(CamoSwatch.TileTexture(skin, out _), skin.name);
        Assert.IsNotNull(CamoSwatch.TileTexture(null, out _), "the Default entry has a tile too");

        LoadoutWeaponEntry primary = service.Catalog.FindWeapon(service.Selection.PrimaryId);
        Assert.IsTrue(WeaponAttachments.AllowedFor(primary.EffectiveConfig).Count > 0, "the equipped primary takes attachments");

        page.SetSection(WeaponSelectionPage.CamoSection.Attachments);
        Assert.AreEqual(WeaponSelectionPage.CamoSection.Attachments, page.Section);
        yield return null;
    }

    [UnityTest]
    public IEnumerator CamoTab_SplitsCamoAndAttachments_AndKarambitStaysOnCamoOnly()
    {
        menu.SetOpen(true);
        page.SetTab(WeaponSelectionPage.PageTab.CamoAttachments);
        page.SetTarget(WeaponSelectionPage.CamoTarget.Primary);
        page.SetSection(WeaponSelectionPage.CamoSection.Attachments);
        for (int i = 0; i < 4; i++)
            yield return null;

        Assert.AreEqual(WeaponSelectionPage.CamoSection.Attachments, page.Section);
        Assert.IsTrue(WeaponSelectionPage.ShowsAttachmentsFor(page.Target));

        page.SetTarget(WeaponSelectionPage.CamoTarget.Karambit);
        Assert.AreEqual(WeaponSelectionPage.CamoSection.Camo, page.Section, "karambit collapses to the camo panel");
        Assert.IsFalse(WeaponSelectionPage.ShowsAttachmentsFor(page.Target));

        page.SetSection(WeaponSelectionPage.CamoSection.Attachments);
        Assert.AreEqual(WeaponSelectionPage.CamoSection.Camo, page.Section, "attachments cannot open for the karambit");
        yield return null;
    }

    [UnityTest]
    public IEnumerator PickingACamoAndAttachment_StillWorks_ForThePrimary()
    {
        string primaryId = service.Selection.PrimaryId;
        WeaponSkinDefinition skin = service.Catalog.skins.First(s => s != null);

        Assert.IsTrue(service.SelectSkin(primaryId, skin));
        Assert.IsTrue(service.ToggleAttachment(primaryId, WeaponAttachment.ExtendedMag));
        yield return null;

        Assert.AreSame(skin, service.GetSelectedSkin(primaryId));
        Assert.AreEqual(WeaponAttachment.ExtendedMag, service.GetAttachments(primaryId) & WeaponAttachment.ExtendedMag);
        Assert.AreEqual("Karambit", service.Selection.SecondaryId);
    }
}
