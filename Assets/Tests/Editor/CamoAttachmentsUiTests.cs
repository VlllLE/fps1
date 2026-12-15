using NUnit.Framework;
using UnityEngine;

/// <summary>Camo and Attachments are separate panels; the karambit stays on camo only.</summary>
public class CamoAttachmentsUiTests
{
    [Test]
    public void CamoSections_AreCamoAndAttachments()
    {
        Assert.AreEqual(2, System.Enum.GetValues(typeof(WeaponSelectionPage.CamoSection)).Length);
        Assert.AreEqual("Camo", WeaponSelectionPage.CamoSectionLabel);
        Assert.AreEqual("Attachments", WeaponSelectionPage.AttachmentsSectionLabel);
    }

    [Test]
    public void SetSection_IgnoresAttachmentsWhileKarambitIsTargeted()
    {
        var go = new GameObject("CamoUiPage");
        try
        {
            var page = go.AddComponent<WeaponSelectionPage>();
            page.SetTarget(WeaponSelectionPage.CamoTarget.Primary);
            page.SetSection(WeaponSelectionPage.CamoSection.Attachments);
            Assert.AreEqual(WeaponSelectionPage.CamoSection.Attachments, page.Section);

            page.SetTarget(WeaponSelectionPage.CamoTarget.Karambit);
            Assert.AreEqual(WeaponSelectionPage.CamoSection.Camo, page.Section);

            page.SetSection(WeaponSelectionPage.CamoSection.Attachments);
            Assert.AreEqual(WeaponSelectionPage.CamoSection.Camo, page.Section);
            Assert.IsFalse(WeaponSelectionPage.ShowsAttachmentsFor(page.Target));
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void LobbyFocus_ClassLocksAttachments_CamoLocksSkins()
    {
        var go = new GameObject("LobbyFocusPage");
        try
        {
            var page = go.AddComponent<WeaponSelectionPage>();
            page.SetLobbyFocus(WeaponSelectionPage.LobbyFocus.ClassAttachments);
            Assert.AreEqual(WeaponSelectionPage.LobbyFocus.ClassAttachments, page.Focus);
            Assert.AreEqual(WeaponSelectionPage.CamoSection.Attachments, page.Section);
            page.SetSection(WeaponSelectionPage.CamoSection.Camo);
            Assert.AreEqual(WeaponSelectionPage.CamoSection.Attachments, page.Section, "class edit ignores camo panel");
            page.SetTarget(WeaponSelectionPage.CamoTarget.Karambit);
            Assert.AreEqual(WeaponSelectionPage.CamoTarget.Primary, page.Target, "class edit stays on primary attachments");

            page.SetLobbyFocus(WeaponSelectionPage.LobbyFocus.CamoOnly);
            Assert.AreEqual(WeaponSelectionPage.CamoSection.Camo, page.Section);
            page.SetSection(WeaponSelectionPage.CamoSection.Attachments);
            Assert.AreEqual(WeaponSelectionPage.CamoSection.Camo, page.Section, "camo edit ignores attachments panel");
            page.SetTarget(WeaponSelectionPage.CamoTarget.Karambit);
            Assert.AreEqual(WeaponSelectionPage.CamoTarget.Karambit, page.Target);

            page.SetLobbyFocus(WeaponSelectionPage.LobbyFocus.None);
            Assert.AreEqual(WeaponSelectionPage.LobbyFocus.None, page.Focus);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }
}
