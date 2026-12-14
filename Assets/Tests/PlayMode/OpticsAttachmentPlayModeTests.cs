using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Fitted optics in the running game: magnified scopes raise the sniper scope picture, thermal runs its burst.</summary>
public class OpticsAttachmentPlayModeTests
{
    private WeaponLoadoutService service;

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        if (ThermalOverlay.Instance != null)
            Object.Destroy(ThermalOverlay.Instance.gameObject);
    }

    private IEnumerator LoadRange()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        SceneManager.LoadScene("TestRange", LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.6f);
        service = Object.FindAnyObjectByType<WeaponLoadoutService>();
        Assert.IsNotNull(service);
        while (Time.time < 2f)
            yield return null;
    }

    private IEnumerator Equip(string weaponId, WeaponAttachment optic)
    {
        Assert.IsTrue(service.SelectPrimary(service.Catalog.FindWeapon(weaponId)));
        Assert.IsTrue(service.SelectAttachments(weaponId, optic));
        yield return new WaitForSeconds(1.2f);
    }

    [UnityTest]
    public IEnumerator Scope2xOnARifle_RaisesTheScopeOverlayAndZooms()
    {
        yield return LoadRange();
        yield return Equip("M4A1", WeaponAttachment.Scope2x);
        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.IsNotNull(weapon);
        Assert.AreEqual(WeaponAttachment.Scope2x, weapon.Config.attachments);
        Assert.IsNotNull(weapon.Scope);
        Assert.That(weapon.Scope.Magnifications, Is.EqualTo(new[] { 2f }));
        Assert.IsNotNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.Scope2xName));

        Camera cam = weapon.PlayerCamera;
        Assert.IsNotNull(cam);
        float hip = cam.fieldOfView;
        weapon.SprintingInput = () => false;
        weapon.StartAiming();
        float timeout = Time.time + 3f;
        while (weapon.ADSProgress < ScopeProfile.OverlayThreshold && Time.time < timeout)
            yield return null;

        Assert.GreaterOrEqual(weapon.ADSProgress, ScopeProfile.OverlayThreshold);
        Assert.IsTrue(weapon.IsScoped, "the fitted 2x uses the same scope picture as a sniper");
        Assert.Less(cam.fieldOfView, hip * 0.75f, "FOV shrinks for 2x");
        Assert.AreEqual(2f, weapon.ScopeMagnification, 0.001f);
        weapon.StopAiming();
        yield return new WaitForSeconds(0.4f);
        Assert.IsFalse(weapon.IsScoped);
    }

    [UnityTest]
    public IEnumerator Scope4xOnAnLmg_UsesFourPower()
    {
        yield return LoadRange();
        yield return Equip("LMG", WeaponAttachment.Scope4x);
        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.That(weapon.Scope.Magnifications, Is.EqualTo(new[] { 4f }));
        weapon.SprintingInput = () => false;
        weapon.StartAiming();
        float timeout = Time.time + 4f;
        while (!weapon.IsScoped && Time.time < timeout)
            yield return null;
        Assert.IsTrue(weapon.IsScoped);
        Assert.AreEqual(4f, weapon.ScopeMagnification, 0.001f);
        weapon.StopAiming();
    }

    [UnityTest]
    public IEnumerator Holographic_BuildsTheSightAndUsesCentredAdsNotScopeOverlay()
    {
        yield return LoadRange();
        yield return Equip("M4A1", WeaponAttachment.Holographic);
        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.AreEqual(WeaponAttachment.Holographic, weapon.Config.attachments);
        Assert.IsNull(weapon.Scope, "holo is a reticle, not a magnified scope");
        Assert.IsNotNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.HoloName));
        Vector3 hipLocal = weapon.transform.localPosition;
        weapon.SprintingInput = () => false;
        weapon.StartAiming();
        yield return new WaitForSeconds(0.5f);
        Assert.IsFalse(weapon.IsScoped);
        Assert.Greater(weapon.ADSProgress, 0.5f);
        Assert.That((weapon.transform.localPosition - hipLocal).sqrMagnitude, Is.GreaterThan(0.0005f),
            "holo ADS pulls the whole viewmodel, not iron-sight FOV-only");
        weapon.StopAiming();
    }

    [UnityTest]
    public IEnumerator Thermal_ActivatesABurstThenCoolsDown()
    {
        yield return LoadRange();
        yield return Equip("SCAR", WeaponAttachment.Thermal);
        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.AreEqual(WeaponAttachment.Thermal, weapon.Config.attachments);
        Assert.IsNotNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.ThermalName));

        ThermalOverlay overlay = ThermalOverlay.Attach(weapon);
        Assert.IsNotNull(overlay);
        overlay.Sight.Reset();
        weapon.SprintingInput = () => false;
        weapon.StartAiming();
        float timeout = Time.time + 2f;
        while (weapon.ADSProgress < 0.4f && Time.time < timeout)
            yield return null;
        yield return null;
        yield return null;
        Assert.IsTrue(overlay.Sight.IsActive, "aiming through a ready thermal starts the burst");
        Assert.IsTrue(overlay.Visible);

        Time.timeScale = 8f;
        float end = Time.unscaledTime + 2f;
        while (overlay.Sight.IsActive && Time.unscaledTime < end)
            yield return null;
        Assert.IsFalse(overlay.Sight.IsActive);
        Assert.Greater(overlay.Sight.CooldownRemaining, 0f);
        Assert.IsFalse(overlay.Visible, "cooldown hides the wash even while still aiming");

        weapon.StopAiming();
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator Dmr_StillRejectsFittedOptics()
    {
        yield return LoadRange();
        Assert.IsTrue(service.SelectPrimary(service.Catalog.FindWeapon("DMRSniper")));
        Assert.IsTrue(service.SelectAttachments("DMRSniper", WeaponAttachment.Scope2x | WeaponAttachment.Holographic | WeaponAttachment.Thermal));
        yield return new WaitForSeconds(1.0f);
        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.AreEqual(WeaponAttachment.None, weapon.Config.attachments & WeaponAttachments.SlotMask(AttachmentSlot.Optic));
        Assert.IsNotNull(weapon.Scope, "its built-in 3x stays");
    }

    [UnityTest]
    public IEnumerator ToggleInTheLoadout_DisplacesThePreviousOptic()
    {
        yield return LoadRange();
        Assert.IsTrue(service.SelectPrimary(service.Catalog.FindWeapon("M4A1")));
        Assert.IsTrue(service.SelectAttachments("M4A1", WeaponAttachment.RedDot));
        yield return null;
        Assert.AreEqual(WeaponAttachment.RedDot, service.GetAttachments("M4A1"));
        service.ToggleAttachment("M4A1", WeaponAttachment.Scope4x);
        Assert.AreEqual(WeaponAttachment.Scope4x, service.GetAttachments("M4A1"));
        service.ToggleAttachment("M4A1", WeaponAttachment.Thermal);
        Assert.AreEqual(WeaponAttachment.Thermal, service.GetAttachments("M4A1"));
    }
}
