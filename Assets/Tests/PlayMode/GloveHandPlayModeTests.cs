using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class GloveHandPlayModeTests
{
    private WeaponLoadoutCatalog catalog;
    private GameObject soldier;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        SceneManager.LoadScene("TestRange", LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.6f);
        catalog = Object.FindAnyObjectByType<WeaponLoadoutService>().Catalog;
        Assert.IsNotNull(catalog);
    }

    [TearDown]
    public void TearDown()
    {
        if (soldier != null)
            Object.Destroy(soldier);
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
    }

    private HumanoidBody Spawn(string look, string weapon)
    {
        soldier = new GameObject("GloveSoldier");
        var controller = soldier.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.4f;
        controller.center = new Vector3(0f, 1f, 0f);
        soldier.transform.position = new Vector3(0f, 0.05f, 30f);
        HumanoidBodySettings settings = HumanoidBodySettings.Player();
        settings.look = look;
        HumanoidBody body = HumanoidBody.AddTo(soldier, settings);
        body.Build();
        if (weapon != null)
        {
            LoadoutWeaponEntry entry = catalog.FindWeapon(weapon);
            Assert.IsNotNull(entry, weapon);
            body.EquipWeapon(entry.config, entry.prefab);
        }

        return body;
    }

    [UnityTest]
    public IEnumerator EveryImportedLook_WearsOneGlovedHandPerArmAndHidesTheImportedHand(
        [ValueSource(nameof(Looks))] string look)
    {
        HumanoidBody body = Spawn(look, "Karambit");
        yield return new WaitForSeconds(0.6f);

        Assert.IsTrue(body.UsesImportedModel, look);
        Assert.IsNotNull(body.RightGlove, look + " right glove");
        Assert.IsNotNull(body.LeftGlove, look + " left glove");
        Assert.AreSame(body.GetBone(HumanoidBone.HandR), body.RightGlove.Root.parent, "glove follows the hand bone");
        Assert.AreSame(body.GetBone(HumanoidBone.HandL), body.LeftGlove.Root.parent, "glove follows the hand bone");
        Assert.IsNotNull(body.RightGlove.Cuff, "the sleeve opening is closed by a cuff");
        Assert.IsTrue(body.RightGlove.Renderer.enabled);
        Assert.IsTrue(body.RightGlove.Root.IsChildOf(body.BodyRoot), "hidden from the local camera with the rest of the body");

        foreach (SkinnedMeshRenderer smr in body.SoldierRenderers)
        {
            int hide = smr.sharedMesh.GetBlendShapeIndex(HandFingerCurl.RightHideShape);
            if (hide < 0)
                continue;
            Assert.That(smr.GetBlendShapeWeight(hide), Is.GreaterThan(50f), look + ": imported right hand collapsed under the glove");
            int curl = smr.sharedMesh.GetBlendShapeIndex(HandFingerCurl.RightShape);
            if (curl >= 0)
                Assert.That(smr.GetBlendShapeWeight(curl), Is.EqualTo(0f).Within(0.01f), look + ": curl shape is not stacked on the hidden hand");
        }
    }

    [UnityTest]
    public IEnumerator HoldsDriveTheGloveCurl_KnifeFistRifleGripAndLooseIdle()
    {
        HumanoidBody knife = Spawn(CharacterLooks.Soldier, "Karambit");
        yield return new WaitForSeconds(1.0f);
        Assert.That(knife.RightGlove.Curl, Is.GreaterThan(0.95f), "closed fist round the karambit");
        Assert.That(knife.LeftGlove.Curl, Is.LessThan(0.5f), "the free hand stays loose");
        Object.Destroy(soldier);
        yield return null;

        HumanoidBody rifle = Spawn(CharacterLooks.Soldier, "M4A1");
        yield return new WaitForSeconds(1.0f);
        Assert.That(rifle.RightGlove.Curl, Is.InRange(0.8f, 0.95f), "firm rifle grip");
        Assert.That(rifle.LeftGlove.Curl, Is.GreaterThan(0.5f), "supporting hand cupped under the handguard");
        Object.Destroy(soldier);
        yield return null;

        HumanoidBody idle = Spawn(CharacterLooks.Soldier, null);
        yield return new WaitForSeconds(1.0f);
        Assert.That(idle.RightGlove.Curl, Is.InRange(0.2f, 0.5f), "relaxed hand");
        Assert.That(idle.LeftGlove.Curl, Is.InRange(0.2f, 0.5f), "relaxed hand");
    }

    [UnityTest]
    public IEnumerator HeldKnife_SitsInThePalmAndKeepsItsOwnCamoWhileTheGloveStaysBlack()
    {
        HumanoidBody body = Spawn(CharacterLooks.Soldier, "Karambit");
        yield return new WaitForSeconds(1.0f);

        Transform hand = body.GetBone(HumanoidBone.HandR);
        Vector3 inHand = hand.InverseTransformPoint(body.Gun.Root.position);
        Vector3 palm = GloveHandPose.PalmCenter;
        Assert.That(Vector3.Distance(inHand, palm), Is.LessThan(0.09f), "the knife grip sits in the palm, not floating off the hand");

        Material glove = body.RightGlove.Renderer.sharedMaterial;
        Assert.IsNotNull(glove);
        Color before = glove.color;
        Assert.That(before.maxColorComponent, Is.LessThan(0.2f), "gloves are dark");

        Object skin = body.Gun.AppliedSkin;
        yield return null;
        Assert.AreEqual(before, body.RightGlove.Renderer.sharedMaterial.color, "the knife's camo does not recolour the glove");
        Assert.AreEqual(skin, body.Gun.AppliedSkin);
    }

    private static readonly string[] Looks = { CharacterLooks.Soldier, CharacterLooks.Operator, CharacterLooks.Ghillie };
}
