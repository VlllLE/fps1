using System.Collections;
using System.IO;
using FpsMaps.CityBlock;
using FpsTactical;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Combined City Block + centred-ADS verify: boot the city map, aim red-dot and holo, assert centreline
/// offsets, and write in-game captures for the agent store.
/// </summary>
public class CityCentredAdsVerifyPlayTests
{
    private const string OutDir =
        @"C:\Users\Oldst\AppData\Local\Cursor\AgentStores\cursor_agent_stores\bc-01a1fe41-b815-7474-ade5-6e56d6e6663b\files\media\verify\centred-ads";

    private WeaponLoadoutService service;
    private TacticalMatch match;

    [SetUp]
    public void SetUp()
    {
        CentredOpticAds.Enabled = true;
        Directory.CreateDirectory(OutDir);
    }

    [TearDown]
    public void TearDown()
    {
        CentredOpticAds.Enabled = true;
        Time.timeScale = 1f;
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        if (match != null)
            Object.DestroyImmediate(match.gameObject);
        if (BotManager.Instance != null)
            Object.DestroyImmediate(BotManager.Instance.gameObject);
        BotNavigation.Reset();
        match = null;
    }

    private IEnumerator BootCity()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
#if UNITY_EDITOR
        var loading = EditorSceneManager.LoadSceneAsyncInPlayMode(
            CityBlockLayout.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (!loading.isDone)
            yield return null;
#else
        SceneManager.LoadScene(CityBlockLayout.SceneName, LoadSceneMode.Single);
        yield return null;
#endif
        yield return null;

        BotManager manager = BotManager.Create();
        manager.AutoSpawnCount = 0;
        manager.KeysEnabled = false;
        float wait = 30f;
        while ((!manager.IsReady || !BotNavigation.IsReady) && wait > 0f)
        {
            wait -= Time.deltaTime;
            yield return null;
        }

        Assert.IsTrue(manager.IsReady, "bot manager ready on City Block");

        match = TacticalMatch.Create(new TacticalRules { roundSeconds = 900f });
        match.AutoStart = false;
        match.AutoRestart = false;
        match.ManualClock = true;
        match.ActionInput = () => false;
        match.Seed(7);
        Assert.IsTrue(match.Begin(), "City Block match begins");
        yield return null;

        // Skip freeze / class select so the player is live with a loadout.
        match.Model.SkipFreeze();
        yield return new WaitForSeconds(1.5f);

        service = Object.FindAnyObjectByType<WeaponLoadoutService>();
        Assert.IsNotNull(service, "City Block player has a loadout service");
    }

    private IEnumerator Equip(string weaponId, WeaponAttachment optic)
    {
        Assert.IsTrue(service.SelectPrimary(service.Catalog.FindWeapon(weaponId)));
        Assert.IsTrue(service.SelectAttachments(weaponId, optic));
        yield return new WaitForSeconds(1.2f);
    }

    private static IEnumerator AimFully(WeaponController weapon)
    {
        weapon.SprintingInput = () => false;
        weapon.StartAiming();
        float timeout = Time.time + 3f;
        while (weapon.ADSProgress < 0.97f && Time.time < timeout)
            yield return null;
        Assert.Greater(weapon.ADSProgress, 0.95f);
        // Let arms settle one more frame before capture.
        yield return null;
        yield return null;
    }

    private static void CapturePlayerView(Camera cam, string fileName)
    {
        Assert.IsNotNull(cam);
        int w = 1920;
        int h = 1080;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        RenderTexture prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = prev;
        RenderTexture.active = null;
        byte[] png = tex.EncodeToPNG();
        string path = Path.Combine(OutDir, fileName);
        File.WriteAllBytes(path, png);
        Object.Destroy(tex);
        Object.Destroy(rt);
        Debug.Log("[CityCentredAdsVerify] wrote " + path + " bytes=" + png.Length);
        Assert.Greater(png.Length, 50_000, fileName + " should be a real capture");
    }

    private static void AssertCentred(WeaponController weapon, WeaponAttachment optic)
    {
        Transform glass = CentredOpticAds.FindAimGlass(weapon.transform, optic);
        Assert.IsNotNull(glass, optic + " glass");
        Camera cam = weapon.PlayerCamera;
        Assert.IsNotNull(cam);
        Vector2 offset = CentredOpticAds.CameraAxisOffset(cam.transform, glass.position);
        Assert.That(offset.magnitude, Is.LessThan(0.03f), optic + " glass on camera axis");
        Assert.That(Vector3.Angle(weapon.transform.forward, cam.transform.forward), Is.LessThan(2.5f));
        Assert.IsFalse(glass.GetComponent<Renderer>().enabled, optic + " aperture open air");
    }

    [UnityTest]
    public IEnumerator CityBlock_RedDotAndHolo_CentreAndCapture()
    {
        yield return BootCity();

        yield return Equip("M4A1", WeaponAttachment.RedDot);
        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.IsNotNull(weapon);
        Vector3 hip = weapon.transform.localPosition;
        yield return AimFully(weapon);
        AssertCentred(weapon, WeaponAttachment.RedDot);
        CapturePlayerView(weapon.PlayerCamera, "city-red-dot.png");

        weapon.StopAiming();
        float timeout = Time.time + 3f;
        while (weapon.ADSProgress > 0.02f && Time.time < timeout)
            yield return null;
        Assert.That((weapon.transform.localPosition - hip).magnitude, Is.LessThan(0.04f), "hip restored after red-dot release");

        yield return Equip("SCAR", WeaponAttachment.Holographic);
        weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.IsNotNull(weapon);
        hip = weapon.transform.localPosition;
        yield return AimFully(weapon);
        AssertCentred(weapon, WeaponAttachment.Holographic);
        CapturePlayerView(weapon.PlayerCamera, "city-holo.png");

        weapon.StopAiming();
        timeout = Time.time + 3f;
        while (weapon.ADSProgress > 0.02f && Time.time < timeout)
            yield return null;
        Assert.That((weapon.transform.localPosition - hip).magnitude, Is.LessThan(0.04f), "hip restored after holo release");
    }
}
