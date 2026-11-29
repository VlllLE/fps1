using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class ScopeOverlayPlayModeTests
{
    private const float BaseFov = 60f;

    private GameObject root;
    private GameObject crosshair;
    private Camera camera;
    private FirstPersonCamera look;
    private WeaponController weapon;
    private MeshRenderer gunMesh;
    private WeaponConfig config;

    [SetUp]
    public void SetUp()
    {
        if (ScopeOverlay.Instance != null)
            Object.Destroy(ScopeOverlay.Instance.gameObject);
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null)
            Object.Destroy(root);
        if (crosshair != null)
            Object.Destroy(crosshair);
        if (config != null)
            Object.Destroy(config);
        if (ScopeOverlay.Instance != null)
            Object.Destroy(ScopeOverlay.Instance.gameObject);
    }

    private void Build(float fireRate, WeaponType type, float[] magnifications = null)
    {
        root = new GameObject("ScopeTestRoot");
        root.AddComponent<HitDetection>();

        var cameraObject = new GameObject("Camera");
        cameraObject.transform.SetParent(root.transform, false);
        camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = BaseFov;
        look = cameraObject.AddComponent<FirstPersonCamera>();

        config = ScriptableObject.CreateInstance<WeaponConfig>();
        config.weaponType = type;
        config.fireRate = fireRate;
        config.adsFOV = 50f;
        config.adsSpeed = 0.1f;
        config.availableFireModes = new[] { FireMode.Semi };
        config.magazineSize = 5;
        config.scopeMagnifications = magnifications;

        var weaponObject = new GameObject("Rifle");
        weaponObject.transform.SetParent(cameraObject.transform, false);
        var gun = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(gun.GetComponent<Collider>());
        gun.transform.SetParent(weaponObject.transform, false);
        gunMesh = gun.GetComponent<MeshRenderer>();

        weapon = weaponObject.AddComponent<WeaponController>();
        weapon.SetPlayerCamera(camera);
        weapon.Initialize(config);
        weapon.Equip();
    }

    private IEnumerator Aim()
    {
        weapon.StartAiming();
        yield return new WaitForSeconds(0.6f);
    }

    [UnityTest]
    public IEnumerator BoltSniper_ScopesInWithMagnifiedFovOverlayAndHiddenGun()
    {
        Build(55f, WeaponType.Sniper);
        crosshair = new GameObject("Crosshair");

        yield return null;
        Assert.That(weapon.HasScope, Is.True);
        Assert.That(weapon.IsScoped, Is.False);
        Assert.That(gunMesh.enabled, Is.True);

        yield return Aim();

        Assert.That(weapon.IsScoped, Is.True);
        Assert.That(camera.fieldOfView, Is.EqualTo(ScopeProfile.FovFor(BaseFov, 4f)).Within(0.3f), "FOV should be the 4x field of view, not the old ADS FOV.");
        Assert.That(gunMesh.enabled, Is.False, "The gun model is hidden through the scope.");
        Assert.That(ScopeOverlay.Instance, Is.Not.Null);
        Assert.That(ScopeOverlay.Instance.Visible, Is.True);
        Assert.That(crosshair.activeSelf, Is.False, "The scope reticle replaces the HUD crosshair.");
        Assert.That(look.LookScale, Is.EqualTo(ScopeProfile.SensitivityScale(camera.fieldOfView, BaseFov)).Within(0.01f));
        Assert.That(look.LookScale, Is.LessThan(0.35f));
    }

    [UnityTest]
    public IEnumerator BoltSniper_ZoomStepsBetweenFourAndEight()
    {
        Build(55f, WeaponType.Sniper);
        int step = 0;
        weapon.ZoomStepInput = () => { int s = step; step = 0; return s; };

        yield return Aim();
        Assert.That(weapon.ScopeMagnification, Is.EqualTo(4f));
        Assert.That(weapon.ConsumesScroll, Is.True);

        step = 1;
        yield return new WaitForSeconds(0.6f);
        Assert.That(weapon.ScopeMagnification, Is.EqualTo(8f));
        Assert.That(camera.fieldOfView, Is.EqualTo(ScopeProfile.FovFor(BaseFov, 8f)).Within(0.3f));
        float eightPower = look.LookScale;

        step = 1;
        yield return null;
        Assert.That(weapon.ScopeMagnification, Is.EqualTo(8f), "Zoom is clamped at the top step.");

        step = -1;
        yield return new WaitForSeconds(0.6f);
        Assert.That(weapon.ScopeMagnification, Is.EqualTo(4f));
        Assert.That(look.LookScale, Is.GreaterThan(eightPower));
    }

    [UnityTest]
    public IEnumerator Dmr_HasFixedThreePowerScope()
    {
        Build(200f, WeaponType.Sniper);
        int attempts = 0;
        weapon.ZoomStepInput = () => ++attempts > 0 ? 1 : 0;

        yield return Aim();

        Assert.That(weapon.IsScoped, Is.True);
        Assert.That(weapon.ScopeMagnification, Is.EqualTo(3f));
        Assert.That(weapon.Scope.Variable, Is.False);
        Assert.That(weapon.ConsumesScroll, Is.False, "A fixed scope leaves the mouse wheel to weapon switching.");
        Assert.That(camera.fieldOfView, Is.EqualTo(ScopeProfile.FovFor(BaseFov, 3f)).Within(0.3f));
    }

    [UnityTest]
    public IEnumerator Rifle_KeepsPlainIronSightAds()
    {
        Build(600f, WeaponType.AssaultRifle);

        yield return Aim();

        Assert.That(weapon.HasScope, Is.False);
        Assert.That(weapon.IsScoped, Is.False);
        Assert.That(camera.fieldOfView, Is.EqualTo(50f).Within(0.3f));
        Assert.That(gunMesh.enabled, Is.True);
        Assert.That(ScopeOverlay.Instance, Is.Null);
        Assert.That(look.LookScale, Is.EqualTo(1f));
    }

    [UnityTest]
    public IEnumerator ReleasingAim_RestoresViewGunAndSensitivity()
    {
        Build(55f, WeaponType.Sniper);
        crosshair = new GameObject("Crosshair");
        yield return Aim();
        Assert.That(weapon.IsScoped, Is.True);

        weapon.StopAiming();
        yield return new WaitForSeconds(0.6f);

        Assert.That(weapon.IsScoped, Is.False);
        Assert.That(camera.fieldOfView, Is.EqualTo(BaseFov).Within(0.3f));
        Assert.That(gunMesh.enabled, Is.True);
        Assert.That(crosshair.activeSelf, Is.True);
        Assert.That(look.LookScale, Is.EqualTo(1f));
        Assert.That(look.AimOffset, Is.EqualTo(Vector2.zero));
    }

    [UnityTest]
    public IEnumerator Holster_WhileScoped_UnscopesAtOnce()
    {
        Build(55f, WeaponType.Sniper);
        yield return Aim();
        Assert.That(weapon.IsScoped, Is.True);

        weapon.Holster();

        Assert.That(weapon.IsScoped, Is.False);
        Assert.That(camera.fieldOfView, Is.EqualTo(BaseFov).Within(0.01f));
        Assert.That(gunMesh.enabled, Is.True);
        Assert.That(look.LookScale, Is.EqualTo(1f));
        Assert.That(ScopeOverlay.Instance.Visible, Is.False);
    }

    [UnityTest]
    public IEnumerator DisablingTheWeapon_WhileScoped_RestoresTheCamera()
    {
        Build(55f, WeaponType.Sniper);
        yield return Aim();

        weapon.gameObject.SetActive(false);

        Assert.That(camera.fieldOfView, Is.EqualTo(BaseFov).Within(0.01f));
        Assert.That(look.LookScale, Is.EqualTo(1f));
        Assert.That(ScopeOverlay.Instance.Visible, Is.False);
    }

    [UnityTest]
    public IEnumerator Reload_DropsTheScope()
    {
        Build(55f, WeaponType.Sniper);
        weapon.ResetWeapon();
        weapon.Equip();
        yield return Aim();
        Assert.That(weapon.IsScoped, Is.True);

        weapon.StartFiring();
        weapon.StopFiring();
        yield return new WaitForSeconds(0.05f);
        weapon.TryReload();
        yield return new WaitForSeconds(0.3f);

        Assert.That(weapon.IsReloading, Is.True);
        Assert.That(weapon.IsScoped, Is.False);
        Assert.That(gunMesh.enabled, Is.True);
        Assert.That(camera.fieldOfView, Is.GreaterThan(BaseFov * 0.8f));
    }

    [UnityTest]
    public IEnumerator Death_ReleasesTheScope()
    {
        Build(55f, WeaponType.Sniper);
        var health = root.AddComponent<PlayerHealth>();
        root.AddComponent<PlayerDeathPresentation>();
        health.AutoRespawn = false;
        yield return Aim();
        Assert.That(weapon.IsScoped, Is.True, "scoped before death");

        health.TakeDamage(10000f, root.transform.position + Vector3.forward * 5f);
        yield return null;

        Assert.That(health.IsDead, Is.True, "dead");
        Assert.That(weapon.IsScoped, Is.False);
        Assert.That(look.LookScale, Is.EqualTo(1f));
        Assert.That(look.AimOffset, Is.EqualTo(Vector2.zero));
        Assert.That(camera.fieldOfView, Is.EqualTo(BaseFov).Within(0.5f));
        Assert.That(ScopeOverlay.Instance.Visible, Is.False);
    }

    [UnityTest]
    public IEnumerator DestroyingTheScene_RemovesTheOverlayFromTheScope()
    {
        Build(55f, WeaponType.Sniper);
        crosshair = new GameObject("Crosshair");
        yield return Aim();
        ScopeOverlay overlay = ScopeOverlay.Instance;
        Assert.That(overlay.Visible, Is.True);

        Object.Destroy(root);
        yield return null;
        yield return null;

        Assert.That(overlay.Visible, Is.False);
        Assert.That(crosshair.activeSelf, Is.True, "The HUD crosshair comes back when the scoped weapon goes away.");
    }

    [UnityTest]
    public IEnumerator Scope_SwaysTheViewAndHoldingBreathSteadiesIt()
    {
        Build(55f, WeaponType.Sniper);
        bool hold = false;
        weapon.HoldBreathInput = () => hold;
        yield return Aim();

        float freePeak = 0f;
        for (int i = 0; i < 90; i++)
        {
            freePeak = Mathf.Max(freePeak, look.AimOffset.magnitude);
            yield return null;
        }
        Assert.That(freePeak, Is.GreaterThan(0.01f), "A scoped view drifts a little.");
        Assert.That(look.AimOffset, Is.EqualTo(weapon.ScopeSwayOffset));

        hold = true;
        yield return new WaitForSeconds(0.8f);
        float heldPeak = 0f;
        for (int i = 0; i < 60; i++)
        {
            heldPeak = Mathf.Max(heldPeak, look.AimOffset.magnitude);
            yield return null;
        }

        Assert.That(weapon.ScopeHoldingBreath, Is.True);
        Assert.That(heldPeak, Is.LessThan(freePeak));
        Assert.That(weapon.ScopeBreath, Is.LessThan(1f));
    }
}
