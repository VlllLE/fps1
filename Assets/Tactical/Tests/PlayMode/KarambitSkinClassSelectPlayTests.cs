using System.Collections;
using System.Linq;
using FpsMaps.Bazaar;
using FpsTactical;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// The tactical class select shows the same Primary page as the Escape menu, so the Camo &amp; Attachments tab's
/// Primary / Karambit switch, the karambit camo and its preview work there too.
/// </summary>
public class KarambitSkinClassSelectPlayTests
{
    private TacticalMatch match;
    private WeaponLoadoutService service;

    private IEnumerator Boot()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
#if UNITY_EDITOR
        var sceneAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(BazaarLayout.ScenePath);
        if (sceneAsset == null)
            Assert.Ignore("Bazaar scene not generated yet.");
        var loading = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
            BazaarLayout.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (!loading.isDone)
            yield return null;
#else
        SceneManager.LoadScene(BazaarLayout.SceneName, LoadSceneMode.Single);
        yield return null;
#endif
        yield return null;

        BotManager manager = BotManager.Create();
        manager.AutoSpawnCount = 0;
        manager.KeysEnabled = false;
        float wait = 20f;
        while ((!manager.IsReady || !BotNavigation.IsReady) && wait > 0f)
        {
            wait -= Time.deltaTime;
            yield return null;
        }

        match = TacticalMatch.Create(new TacticalRules());
        match.AutoStart = false;
        match.AutoRestart = false;
        match.ManualClock = true;
        match.ActionInput = () => false;
        match.Seed(7);
        Assert.IsTrue(match.Begin());
        yield return null;
        yield return null;

        service = Object.FindAnyObjectByType<WeaponLoadoutService>();
        Assert.IsNotNull(service);
        Assert.IsTrue(match.Hud.IsClassSelectOpen);
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        LoadoutPauseMenu.KeepCursorFree = false;
        if (match != null)
            Object.DestroyImmediate(match.gameObject);
        if (BotManager.Instance != null)
            Object.DestroyImmediate(BotManager.Instance.gameObject);
        BotNavigation.Reset();
        match = null;
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
    }

    [UnityTest]
    public IEnumerator ClassSelect_UsesTheSamePage_AndPreviewsTheKarambitCamo()
    {
        yield return Boot();

        var page = LoadoutMenuPages.Primary as WeaponSelectionPage;
        Assert.IsNotNull(page, "class select shows the shared weapon page");
        Assert.AreEqual(1, LoadoutMenuPages.ViewerCount(page));

        page.SetTab(WeaponSelectionPage.PageTab.CamoAttachments);
        page.SetTarget(WeaponSelectionPage.CamoTarget.Karambit);
        WeaponSkinDefinition skin = service.Catalog.skins.Where(s => s != null).ElementAt(2);
        Assert.IsTrue(service.SelectSidearmSkin(skin));
        for (int i = 0; i < 6; i++)
            yield return null;

        Assert.AreEqual("Karambit", page.TargetWeapon.Id);
        Assert.IsFalse(WeaponSelectionPage.ShowsAttachmentsFor(page.Target));
        Assert.AreSame(service.Catalog.FindWeapon("Karambit").prefab, page.PreviewRig.CurrentPrefab);
        Assert.AreSame(skin, page.PreviewRig.ShownSkin);
        Assert.AreSame(skin, service.GetSidearmSkin());

        WeaponController knife = service.GetEquippedWeapon(SlotType.Secondary);
        Assert.IsNotNull(knife);
        Assert.AreSame(skin, knife.GetComponentInChildren<WeaponSkinApplier>(true).CurrentSkin, "the class-select pick reaches the knife");
        Assert.IsTrue(match.Hud.IsClassSelectOpen, "choosing a camo does not leave the class select");
    }
}
