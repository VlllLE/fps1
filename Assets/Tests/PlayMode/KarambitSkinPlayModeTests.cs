using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// The karambit takes a camo: selection, the Primary / Karambit switch on the Camo &amp; Attachments tab, persistence, old
/// saves, and the material the first-person knife (draw, swing, inspect) and the third-person held knife actually wear.
/// </summary>
public class KarambitSkinPlayModeTests
{
    private WeaponLoadoutService service;
    private LoadoutPauseMenu menu;
    private WeaponSelectionPage page;
    private WeaponSwitcher switcher;

    private IEnumerator LoadTestRange()
    {
        SceneManager.LoadScene("TestRange", LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.6f);
        service = Object.FindAnyObjectByType<WeaponLoadoutService>();
        menu = Object.FindAnyObjectByType<LoadoutPauseMenu>();
        page = Object.FindAnyObjectByType<WeaponSelectionPage>();
        switcher = Object.FindAnyObjectByType<WeaponSwitcher>();
        Assert.IsNotNull(service);
        Assert.IsNotNull(page);
        Assert.IsNotNull(switcher);
    }

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        yield return LoadTestRange();
    }

    [TearDown]
    public void TearDown()
    {
        if (menu != null && menu.IsOpen)
            menu.SetOpen(false);
        Time.timeScale = 1f;
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
    }

    private WeaponSkinDefinition PickSkin(int index)
    {
        return service.Catalog.skins.Where(s => s != null).ElementAt(index);
    }

    private static bool WearsSkin(Material material, WeaponSkinDefinition skin)
    {
        return material != null && (material == skin.material || material.name == skin.material.name + "_Fallback");
    }

    private static int CountUnskinned(GameObject root, WeaponSkinDefinition skin)
    {
        int unskinned = 0;
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer)
                continue;
            foreach (Material material in renderer.sharedMaterials)
            {
                if (WeaponGlass.IsGlassSlot(renderer, material))
                    continue;
                if (!WearsSkin(material, skin))
                    unskinned++;
            }
        }

        return unskinned;
    }

    private static int CountRenderers(GameObject root)
    {
        return root.GetComponentsInChildren<Renderer>(true)
            .Count(r => !(r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer));
    }

    [UnityTest]
    public IEnumerator SelectingAKarambitSkin_StoresIt_WithoutTouchingThePrimaryOrTheKnifeSlot()
    {
        string primaryId = service.Selection.PrimaryId;
        WeaponSkinDefinition primarySkin = PickSkin(0);
        WeaponSkinDefinition knifeSkin = PickSkin(2);
        Assert.IsTrue(service.SelectSkin(primaryId, primarySkin));

        Assert.IsTrue(service.SelectSidearmSkin(knifeSkin));
        yield return null;

        Assert.AreEqual("Karambit", service.Selection.SecondaryId, "the karambit is still the mandatory secondary");
        Assert.AreSame(knifeSkin, service.GetSidearmSkin());
        Assert.AreSame(knifeSkin, service.GetSelectedSkin("Karambit"));
        Assert.AreSame(primarySkin, service.GetSelectedSkin(primaryId), "the primary camo is unchanged");
        Assert.IsTrue(service.GetEquippedWeapon(SlotType.Secondary).IsMelee);

        Assert.IsTrue(service.SelectSidearmSkin(null));
        Assert.IsNull(service.GetSidearmSkin(), "null restores the default skin");
    }

    [UnityTest]
    public IEnumerator FirstPersonKarambit_WearsTheChosenMaterial_OnEveryRenderer()
    {
        WeaponSkinDefinition skin = PickSkin(1);
        Assert.IsTrue(service.SelectSidearmSkin(skin));
        yield return null;

        WeaponController knife = service.GetEquippedWeapon(SlotType.Secondary);
        Assert.IsNotNull(knife);
        WeaponSkinApplier applier = knife.GetComponentInChildren<WeaponSkinApplier>(true);
        Assert.AreSame(skin, applier.CurrentSkin);
        Assert.Greater(CountRenderers(knife.gameObject), 0);
        Assert.AreEqual(0, CountUnskinned(knife.gameObject, skin), "every knife material wears the camo");
    }

    [UnityTest]
    public IEnumerator FirstPersonKarambit_KeepsItsCamo_ThroughDrawSwingAndInspect()
    {
        WeaponSkinDefinition skin = PickSkin(3);
        service.SelectSidearmSkin(skin);
        switcher.SwitchToSlotType(SlotType.Secondary);
        yield return new WaitForSeconds(1.2f);

        WeaponController knife = switcher.CurrentWeapon;
        Assert.IsTrue(knife.IsMelee);
        Assert.AreEqual(0, CountUnskinned(knife.gameObject, skin), "after the draw");

        knife.StartFiring();
        yield return null;
        knife.StopFiring();
        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual(0, CountUnskinned(knife.gameObject, skin), "after a swing");

        Assert.IsTrue(knife.TryPlayFlourish(MeleeFlourish.Inspect));
        yield return new WaitForSeconds(MeleeCombo.FlourishDuration(MeleeFlourish.Inspect) * 0.5f);
        Assert.AreEqual(0, CountUnskinned(knife.gameObject, skin), "during the inspect flourish");
        yield return new WaitForSeconds(MeleeCombo.FlourishDuration(MeleeFlourish.Inspect));

        switcher.SwitchToSlotType(SlotType.Primary);
        yield return new WaitForSeconds(0.8f);
        switcher.SwitchToSlotType(SlotType.Secondary);
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual(0, CountUnskinned(knife.gameObject, skin), "after holstering and drawing again");
    }

    [UnityTest]
    public IEnumerator ThirdPersonHeldKnife_FollowsTheKarambitCamo_AndKeepsItWhenDropped()
    {
        WeaponSkinDefinition first = PickSkin(1);
        WeaponSkinDefinition second = PickSkin(4);
        service.SelectSidearmSkin(first);
        switcher.SwitchToSlotType(SlotType.Secondary);
        yield return new WaitForSeconds(1.2f);

        PlayerBodyWeaponSync sync = Object.FindAnyObjectByType<PlayerBodyWeaponSync>();
        HumanoidBody body = sync != null ? sync.GetComponent<HumanoidBody>() : null;
        Assert.IsNotNull(body, "the player has a third-person body that mirrors the held weapon");
        Assert.IsNotNull(body.Gun, "the body holds the knife");
        Assert.IsTrue(body.Gun.UsesImportedModel);
        Assert.AreSame(first, body.Gun.AppliedSkin);
        HeldGunSkinPlayModeTests.AssertOuterPartsWearSkin(body.Gun, first, "held knife");

        service.SelectSidearmSkin(second);
        yield return null;
        Assert.AreSame(second, body.Gun.AppliedSkin, "re-picking the camo repaints the held knife");
        HeldGunSkinPlayModeTests.AssertOuterPartsWearSkin(body.Gun, second, "repainted held knife");

        body.Gun.BeginDrop(Vector3.forward, new Vector3(90f, 0f, 0f), p => 0f);
        body.Gun.TickDrop(0.05f);
        Assert.IsTrue(body.Gun.IsDropped);
        Assert.AreSame(second, body.Gun.AppliedSkin);
        HeldGunSkinPlayModeTests.AssertOuterPartsWearSkin(body.Gun, second, "dropped knife");
    }

    [UnityTest]
    public IEnumerator KarambitCamo_SurvivesChangingClassAndPrimary()
    {
        WeaponSkinDefinition skin = PickSkin(2);
        service.SelectSidearmSkin(skin);

        service.SelectClass(service.Catalog.FindClass("Sniper"));
        yield return null;
        Assert.AreSame(skin, service.GetSidearmSkin());
        Assert.AreSame(skin, service.GetEquippedWeapon(SlotType.Secondary).GetComponentInChildren<WeaponSkinApplier>(true).CurrentSkin);

        LoadoutWeaponEntry other = service.Catalog.GetPrimaryOptions().First(e => e.Id != service.Selection.PrimaryId);
        service.SelectPrimary(other);
        yield return null;
        Assert.AreSame(skin, service.GetSidearmSkin());
        Assert.AreEqual(0, CountUnskinned(service.GetEquippedWeapon(SlotType.Secondary).gameObject, skin));
    }

    [UnityTest]
    public IEnumerator KarambitCamo_PersistsAcrossSceneReload()
    {
        WeaponSkinDefinition skin = PickSkin(3);
        service.SelectSidearmSkin(skin);
        yield return null;
        string skinId = skin.name;

        yield return LoadTestRange();

        Assert.IsNotNull(service.GetSidearmSkin(), "the karambit camo is restored");
        Assert.AreEqual(skinId, service.GetSidearmSkin().name);
        WeaponController knife = service.GetEquippedWeapon(SlotType.Secondary);
        Assert.AreSame(service.GetSidearmSkin(), knife.GetComponentInChildren<WeaponSkinApplier>(true).CurrentSkin);
        Assert.AreEqual(0, CountUnskinned(knife.gameObject, service.GetSidearmSkin()));
    }

    [UnityTest]
    public IEnumerator OldSave_WithoutAKarambitSkin_LoadsWithTheDefaultKarambit()
    {
        string camo = PickSkin(1).name;
        PlayerPrefs.SetString(PlayerPrefsLoadoutStore.DefaultKey,
            "{\"classId\":\"Assault\",\"primaryId\":\"M4A1\",\"secondaryId\":\"Karambit\",\"skins\":[{\"weaponId\":\"M4A1\",\"skinId\":\"" + camo + "\"}]}");
        yield return LoadTestRange();

        Assert.AreEqual("Karambit", service.Selection.SecondaryId);
        Assert.IsNull(service.GetSidearmSkin(), "no karambit pick means the default skin");
        Assert.AreEqual(camo, service.GetSelectedSkin("M4A1").name, "the old primary camo is kept");

        WeaponController knife = service.GetEquippedWeapon(SlotType.Secondary);
        WeaponSkinApplier applier = knife.GetComponentInChildren<WeaponSkinApplier>(true);
        Assert.AreSame(applier.DefaultSkin, applier.CurrentSkin, "the knife wears its authored default");
        Assert.IsTrue(service.SelectSidearmSkin(PickSkin(2)), "and can be re-skinned afterwards");
    }

    [UnityTest]
    public IEnumerator CamoTab_SwitchTargetsTheKarambit_PreviewsIt_AndHidesAttachments()
    {
        menu.SetOpen(true);
        page.SetTab(WeaponSelectionPage.PageTab.CamoAttachments);
        for (int i = 0; i < 5; i++)
            yield return null;

        Assert.AreEqual(WeaponSelectionPage.CamoTarget.Primary, page.Target, "the tab opens on the primary");
        Assert.AreEqual(service.Selection.PrimaryId, page.TargetWeapon.Id);
        Assert.IsTrue(WeaponSelectionPage.ShowsAttachmentsFor(page.Target));
        Assert.AreEqual(service.Catalog.FindWeapon(service.Selection.PrimaryId).prefab, page.PreviewRig.CurrentPrefab);

        page.SetTarget(WeaponSelectionPage.CamoTarget.Karambit);
        WeaponSkinDefinition skin = PickSkin(2);
        service.SelectSidearmSkin(skin);
        for (int i = 0; i < 5; i++)
            yield return null;

        Assert.AreEqual("Karambit", page.TargetWeapon.Id);
        Assert.IsFalse(WeaponSelectionPage.ShowsAttachmentsFor(page.Target), "the karambit has no attachments section");
        Assert.AreSame(service.Catalog.FindWeapon("Karambit").prefab, page.PreviewRig.CurrentPrefab, "the preview shows the knife");
        Assert.AreSame(skin, page.PreviewRig.ShownSkin, "wearing the chosen camo");
        Assert.Greater(page.PreviewRig.PartCount, 0);

        page.SetTarget(WeaponSelectionPage.CamoTarget.Primary);
        for (int i = 0; i < 5; i++)
            yield return null;
        Assert.AreEqual(service.Catalog.FindWeapon(service.Selection.PrimaryId).prefab, page.PreviewRig.CurrentPrefab, "back to the primary");
    }

    [UnityTest]
    public IEnumerator CamoTab_PreviewOfTheKarambit_UsesTheSkinMaterialOnItsParts()
    {
        menu.SetOpen(true);
        page.SetTab(WeaponSelectionPage.PageTab.CamoAttachments);
        page.SetTarget(WeaponSelectionPage.CamoTarget.Karambit);
        WeaponSkinDefinition skin = PickSkin(1);
        service.SelectSidearmSkin(skin);
        for (int i = 0; i < 6; i++)
            yield return null;

        Material shown = page.PreviewRig.FirstPartMaterial;
        Assert.IsNotNull(shown);
        Assert.IsTrue(WearsSkin(shown, skin), "preview material: " + shown.name);
    }

    [UnityTest]
    public IEnumerator SwitchingTheWeaponTab_ShowsThePrimaryAgain_EvenWhileTheKarambitIsTargeted()
    {
        menu.SetOpen(true);
        page.SetTab(WeaponSelectionPage.PageTab.CamoAttachments);
        page.SetTarget(WeaponSelectionPage.CamoTarget.Karambit);
        for (int i = 0; i < 4; i++)
            yield return null;
        Assert.AreSame(service.Catalog.FindWeapon("Karambit").prefab, page.PreviewRig.CurrentPrefab);

        page.SetTab(WeaponSelectionPage.PageTab.Weapon);
        for (int i = 0; i < 4; i++)
            yield return null;
        Assert.AreSame(service.Catalog.FindWeapon(service.Selection.PrimaryId).prefab, page.PreviewRig.CurrentPrefab);
    }
}
