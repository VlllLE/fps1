using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class KarambitHoldPlayModeTests
{
    private WeaponLoadoutService service;
    private ProceduralFirstPersonArms arms;
    private WeaponSwitcher switcher;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        SceneManager.LoadScene("TestRange", LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.6f);
        service = Object.FindAnyObjectByType<WeaponLoadoutService>();
        arms = Object.FindAnyObjectByType<ProceduralFirstPersonArms>();
        switcher = Object.FindAnyObjectByType<WeaponSwitcher>();
        Assert.IsNotNull(service);
        Assert.IsNotNull(arms);
        Assert.IsNotNull(switcher);
        service.SelectClass(service.Catalog.FindClass("Sniper"));
        service.ApplySelection();
        yield return null;
    }

    [TearDown]
    public void TearDown()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
    }

    [UnityTest]
    public IEnumerator FirstPerson_KnifeIsHeldInTheRightHandOnly()
    {
        switcher.SwitchToSlotType(SlotType.Secondary);
        yield return new WaitForSeconds(1.2f);

        WeaponController knife = switcher.CurrentWeapon;
        Assert.IsTrue(knife.IsMelee);
        Assert.IsTrue(arms.HoldsMelee);
        Assert.That(arms.MeleeBlend, Is.GreaterThan(0.95f));

        Transform model = knife.GetComponentInChildren<MeleeSlashAnimator>().Model;
        float right = Vector3.Distance(arms.RightHand.position, model.position);
        float left = Vector3.Distance(arms.LeftHand.position, model.position);
        Assert.That(right, Is.LessThan(0.3f), "the knife sits in the right hand");
        Assert.That(left, Is.GreaterThan(right + 0.2f), "the left hand is away from the knife");

        Vector3 leftLocal = arms.ArmsRoot.InverseTransformPoint(arms.LeftHand.position);
        Vector3 rightLocal = arms.ArmsRoot.InverseTransformPoint(arms.RightHand.position);
        Assert.That(Vector3.Distance(leftLocal, rightLocal), Is.GreaterThan(0.25f));
        Assert.That(leftLocal.x, Is.LessThan(-0.15f), "left fist stays on the bottom-left");
        Assert.That(leftLocal.y, Is.GreaterThan(-0.40f), "left fist stays in frame");
        Assert.That(arms.GetFingerCurl(false), Is.GreaterThan(0.85f), "left ready fist is closed");

        Transform knifeModel = knife.GetComponentInChildren<MeleeSlashAnimator>().Model;
        Camera cam = Camera.main;
        Assert.IsNotNull(cam);
        // Karambit tip is model -Y (hook); spine is model +Z.
        Vector3 tipCam = cam.transform.InverseTransformDirection(knifeModel.TransformDirection(Vector3.down));
        Assert.That(tipCam.x, Is.GreaterThan(0.20f), "hooked tip faces outward/right in camera space, not toward the left fist");
    }

    [UnityTest]
    public IEnumerator FirstPerson_SwitchingBackToARifleBringsTheSecondHandBack()
    {
        switcher.SwitchToSlotType(SlotType.Secondary);
        yield return new WaitForSeconds(1.0f);
        Assert.That(arms.MeleeBlend, Is.GreaterThan(0.95f));

        switcher.SwitchToSlotType(SlotType.Primary);
        yield return new WaitForSeconds(1.0f);

        Assert.IsFalse(arms.HoldsMelee);
        Assert.That(arms.MeleeBlend, Is.LessThan(0.05f));
    }

    [UnityTest]
    public IEnumerator Knife_CyclesSwingStylesAndKeepsSwinging()
    {
        switcher.SwitchToSlotType(SlotType.Secondary);
        yield return new WaitForSeconds(1.2f);
        WeaponController knife = switcher.CurrentWeapon;
        var styles = new System.Collections.Generic.List<MeleeStyle>();
        int swings = 0;
        knife.OnMeleeSwing += () =>
        {
            swings++;
            styles.Add(knife.LastMeleeStyle);
        };

        for (int i = 0; i < 5; i++)
        {
            knife.StartFiring();
            yield return null;
            knife.StopFiring();
            yield return new WaitForSeconds(0.5f);
        }

        Assert.That(swings, Is.EqualTo(5));
        Assert.That(new System.Collections.Generic.HashSet<MeleeStyle>(styles).Count, Is.GreaterThanOrEqualTo(4));
        Assert.That(styles[0], Is.EqualTo(MeleeStyle.Forehand));
    }

    [UnityTest]
    public IEnumerator Knife_InspectKeyPlaysAFlourishAndDrawPlaysOnEquip()
    {
        WeaponController knife = service.GetEquippedWeapon(SlotType.Secondary);
        Assert.IsNotNull(knife);
        Assert.IsTrue(knife.IsMelee);
        switcher.SwitchToSlotType(SlotType.Primary);
        yield return new WaitForSeconds(1.0f);
        MeleeFlourish drawSeen = MeleeFlourish.None;
        knife.OnMeleeFlourish += k =>
        {
            if (drawSeen == MeleeFlourish.None)
                drawSeen = k;
        };
        switcher.SwitchToSlotType(SlotType.Secondary);
        float waited = 0f;
        while (drawSeen == MeleeFlourish.None && waited < 2f)
        {
            waited += Time.deltaTime;
            yield return null;
        }

        Assert.That(drawSeen, Is.EqualTo(MeleeFlourish.Draw));
        yield return new WaitForSeconds(MeleeCombo.FlourishDuration(MeleeFlourish.Draw) + 0.3f);
        Assert.IsTrue(knife.TryPlayFlourish(MeleeFlourish.Inspect));
        yield return null;
        Assert.That(knife.ActiveFlourish, Is.EqualTo(MeleeFlourish.Inspect));
        yield return new WaitForSeconds(MeleeCombo.FlourishDuration(MeleeFlourish.Inspect) + 0.3f);
        Assert.That(knife.ActiveFlourish, Is.EqualTo(MeleeFlourish.None));
    }

    [UnityTest]
    public IEnumerator Knife_StillHitsTargetsWhileFlourishingBetweenSwings()
    {
        switcher.SwitchToSlotType(SlotType.Secondary);
        yield return new WaitForSeconds(1.2f);
        WeaponController knife = switcher.CurrentWeapon;
        knife.TryPlayFlourish(MeleeFlourish.Inspect);
        yield return new WaitForSeconds(MeleeCombo.FlourishDuration(MeleeFlourish.Inspect) + 0.3f);

        Camera cam = Camera.main;
        var target = new GameObject("KnifeTarget");
        target.transform.position = cam.transform.position + cam.transform.forward * 1.2f;
        target.AddComponent<BoxCollider>().size = Vector3.one * 1.5f;
        var receiver = target.AddComponent<MeleeTestReceiver>();
        Physics.SyncTransforms();

        knife.StartFiring();
        yield return null;
        knife.StopFiring();
        yield return new WaitForSeconds(0.5f);

        Assert.That(receiver.HitCount, Is.GreaterThanOrEqualTo(1));
        Object.Destroy(target);
    }
}
