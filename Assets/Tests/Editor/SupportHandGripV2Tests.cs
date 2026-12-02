using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Resting support wrist stays on the handguard (preferForward alone was not enough), and FP finger curl wraps the grip.
/// </summary>
public class SupportHandGripV2Tests
{
    private readonly List<Object> created = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        for (int i = created.Count - 1; i >= 0; i--)
        {
            if (created[i] != null)
                Object.DestroyImmediate(created[i]);
        }
        created.Clear();
    }

    [Test]
    public void KeepSupportWristOnHandguard_ReseatsALeftFloatOntoTheRail()
    {
        Vector3 front = new Vector3(0f, 0f, 0.30f);
        Vector3 rear = new Vector3(0f, -0.01f, 0.16f);
        Vector3 floated = new Vector3(-0.18f, 0.05f, 0.24f);
        Vector3 palmOut = new Vector3(0f, 1f, 0f);
        Vector3 kept = ProceduralFirstPersonArms.KeepSupportWristOnHandguard(floated, front, rear, palmOut, 0.07f);

        Assert.AreEqual(0f, kept.x, 0.025f, "seated on the rail laterally");
        Assert.Greater(kept.y, 0.05f, "palm separation along the out axis");
        Assert.Greater(kept.x, floated.x);
    }

    [Test]
    public void KeepSupportWristOnHandguard_ProjectsAlongTheSegment()
    {
        Vector3 front = new Vector3(0f, 0f, 0.30f);
        Vector3 rear = new Vector3(0f, 0f, 0.16f);
        Vector3 past = new Vector3(0.02f, 0.1f, 0.40f);
        Vector3 kept = ProceduralFirstPersonArms.KeepSupportWristOnHandguard(past, front, rear, Vector3.up, 0.05f);
        Assert.AreEqual(front.z, kept.z, 0.001f);
        Assert.AreEqual(0.05f, kept.y, 0.001f);
    }

    [Test]
    public void ShoulderBackoff_WithoutKeepOnRail_FloatsLeft_AndReseatFixesIt()
    {
        Vector3 front = new Vector3(0.10f, -0.18f, 0.42f);
        Vector3 rear = front + new Vector3(0f, 0f, -0.14f);
        Vector3 shoulder = new Vector3(-0.12f, -0.55f, 0.02f);
        float backOff = HumanoidAnimator.PalmOffset * 1.3f;
        Vector3 wrist = front + (shoulder - front).normalized * backOff;
        Assert.Less(wrist.x, front.x - 0.02f, "shoulder backoff alone pulls the wrist left of the rail");

        var mag = new Bounds(new Vector3(0.08f, -0.28f, 0.22f), new Vector3(0.06f, 0.18f, 0.10f));
        Assert.AreEqual(0f, SupportArmClearance.Depth(mag, wrist, SupportArmClearance.WristMargin),
            "clear of the mag box, so preferForward never runs");

        Vector3 kept = ProceduralFirstPersonArms.KeepSupportWristOnHandguard(wrist, front, rear, Vector3.up, backOff);
        Assert.AreEqual(front.x, kept.x, 0.001f);
        Assert.AreEqual(front.y + backOff, kept.y, 0.001f);
    }

    [Test]
    public void FpGripCurl_WrapsTheRightHandTighterThanTheSupportHand()
    {
        Assert.Greater(ProceduralFirstPersonArms.FpGripCurl(true, HoldCategory.Rifle), 0.55f);
        Assert.Less(ProceduralFirstPersonArms.FpGripCurl(true, HoldCategory.Rifle), 0.75f, "shy of a full wrap so fingers clear the grip mesh");
        Assert.Greater(ProceduralFirstPersonArms.FpGripCurl(false, HoldCategory.Rifle), 0.50f);
        Assert.Less(ProceduralFirstPersonArms.FpGripCurl(false, HoldCategory.Rifle),
            ProceduralFirstPersonArms.FpGripCurl(true, HoldCategory.Rifle));
    }

    [Test]
    public void RestingM4SupportWrist_StaysNearTheHandguard_NotFloatedLeft()
    {
        LoadoutWeaponEntry entry = WeaponLoadoutCatalog.LoadFromResources().FindWeapon("M4A1");
        Assert.That(entry, Is.Not.Null);
        var gun = (GameObject)PrefabUtility.InstantiatePrefab(entry.prefab);
        created.Add(gun);

        var root = new GameObject("GripV2Root");
        created.Add(root);
        var armsGo = new GameObject("ArmsCaptureHost");
        armsGo.transform.SetParent(root.transform, false);
        var arms = armsGo.AddComponent<ProceduralFirstPersonArms>();
        arms.ForceProcedural = true;
        arms.Build();

        Transform holder = armsGo.transform.Find(ProceduralFirstPersonArms.WeaponHolderName);
        if (holder == null)
        {
            holder = new GameObject(ProceduralFirstPersonArms.WeaponHolderName).transform;
            holder.SetParent(armsGo.transform, false);
        }

        gun.transform.SetParent(holder, false);
        gun.transform.localPosition = new Vector3(0.12f, -0.16f, 0.38f);
        gun.transform.localRotation = Quaternion.Euler(2f, 2f, 0f);
        var weapon = gun.GetComponent<WeaponController>();
        Assert.That(weapon, Is.Not.Null);
        Assert.That(weapon.Config, Is.Not.Null);
        weapon.Initialize(entry.EffectiveConfig);
        weapon.Equip();

        for (int i = 0; i < 16; i++)
            arms.Solve();

        GunHoldProfile profile = GunHoldCatalog.Get(entry.EffectiveConfig, gun);
        Vector3 targetCam = arms.GetGripTargetLocal(false);
        Vector3 targetWeapon = gun.transform.InverseTransformPoint(armsGo.transform.TransformPoint(targetCam));
        Assert.Less(Mathf.Abs(targetWeapon.x - profile.leftGrip.x), 0.06f,
            "support grip TARGET on handguard; weapon-local x was ~0.14 floated before. target=" + targetWeapon);

        Assert.That(arms.LeftHand, Is.Not.Null);
        Vector3 handWeapon = gun.transform.InverseTransformPoint(arms.LeftHand.position);
        Assert.Less(Mathf.Abs(handWeapon.x - profile.leftGrip.x), 0.10f,
            "solved left hand near handguard; hand=" + handWeapon);

        Assert.That(arms.GetFingerCurl(true), Is.GreaterThanOrEqualTo(0.60f), "right fingers curl around the grip");
        Assert.That(arms.GetFingerCurl(false), Is.GreaterThanOrEqualTo(0.50f), "support fingers cup the handguard");

        Vector3 rightTargetWeapon = gun.transform.InverseTransformPoint(armsGo.transform.TransformPoint(arms.GetGripTargetLocal(true)));
        Assert.Greater(rightTargetWeapon.x - profile.rightGrip.x, 0.02f,
            "right wrist sits outside the grip so fingers wrap instead of breaching");
    }
}
