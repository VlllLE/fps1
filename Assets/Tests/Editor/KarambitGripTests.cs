using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class KarambitGripTests
{
    private const string PrefabPath = "Assets/Weapons/Prefabs/Karambit.prefab";

    [Test]
    public void Prefab_ModelSitsAtTheGripPoseTheHandIsBuiltFor()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Assert.IsNotNull(prefab);
        Transform model = prefab.transform.Find("Model");
        Assert.IsNotNull(model);
        Assert.That(Vector3.Distance(model.localPosition, KarambitGrip.HeldModelPosition), Is.LessThan(0.0005f));
        Assert.That(Quaternion.Angle(model.localRotation, KarambitGrip.HeldModelRotation), Is.LessThan(0.1f));
    }

    [Test]
    public void HandAndModelPoses_AreInverseOfEachOther()
    {
        var position = new Vector3(0.2f, -0.1f, 0.4f);
        Quaternion rotation = Quaternion.Euler(20f, 130f, -50f);
        KarambitGrip.GetHandPose(position, rotation, 1.3f, out Vector3 wrist, out Quaternion hand);
        KarambitGrip.GetModelPose(wrist, hand, 1.3f, out Vector3 backPosition, out Quaternion backRotation);
        Assert.That(Vector3.Distance(position, backPosition), Is.LessThan(1e-5f));
        Assert.That(Quaternion.Angle(rotation, backRotation), Is.LessThan(0.01f));
    }

    [Test]
    public void RestHand_PointsTheBladeOutwardRightFromThePinkySide()
    {
        Quaternion hand = KarambitGrip.RestHandRotation;
        Vector3 blade = hand * KarambitGrip.ModelInHandRotation * Vector3.forward;
        Assert.That(Vector3.Angle(blade, KarambitGrip.RestBladeDirection), Is.LessThan(0.5f));
        Assert.That(blade.x, Is.GreaterThan(0.35f), "spine exits pinky side toward the right");
        Assert.That(blade.y, Is.GreaterThan(0.25f), "spine lifts out of the fist");
        Assert.That(blade.z, Is.GreaterThan(0.20f), "still readable past the fist");
    }

    [Test]
    public void RestTip_HooksOutwardRightAwayFromTheLeftFist()
    {
        Quaternion hand = KarambitGrip.RestHandRotation;
        Vector3 tip = hand * KarambitGrip.ModelInHandRotation * Vector3.down;
        Assert.That(Vector3.Angle(tip, KarambitGrip.RestTipDirection), Is.LessThan(0.5f));
        Assert.That(tip.x, Is.GreaterThan(0.25f), "hooked tip faces outward/right, not toward the left fist");
        Assert.That(tip.y, Is.GreaterThan(0.20f), "tip lifts into the frame");
    }

    [Test]
    public void HeldModel_PlacesTheGripCentreAtTheCameraRestPoint()
    {
        Assert.That(Vector3.Distance(
            KarambitGrip.WeaponHolderLocal + KarambitGrip.HeldModelPosition,
            KarambitGrip.RestGripCenter), Is.LessThan(1e-5f));
        Assert.That(Quaternion.Angle(
            KarambitGrip.HeldModelRotation,
            KarambitGrip.RestHandRotation * KarambitGrip.ModelInHandRotation), Is.LessThan(0.01f));
    }

    [Test]
    public void MeleeFreeHandRest_KeepsTheLeftFistInTheBottomLeftOfTheFrame()
    {
        Vector3 left = ProceduralFirstPersonArms.MeleeFreeHandRest;
        Assert.That(left.x, Is.LessThan(-0.2f), "bottom-left");
        Assert.That(left.y, Is.GreaterThan(-0.40f), "still in the view frustum (was -0.80 off-screen)");
        Assert.That(left.y, Is.LessThan(-0.15f), "ready stance stays low");
        Assert.That(left.z, Is.GreaterThan(0.25f), "same depth band as the knife");
    }

    [Test]
    public void RestHand_HasTheFingersAcrossTheHandleAndTheBladeOutOfTheFist()
    {
        Quaternion hand = KarambitGrip.RestHandRotation;
        Vector3 fingers = hand * Vector3.down;
        Vector3 blade = KarambitGrip.RestBladeDirection;
        Assert.That(Mathf.Abs(Vector3.Dot(fingers, blade)), Is.LessThan(0.01f), "fingers run across the handle, not along it");
        Vector3 ringAxis = hand * KarambitGrip.ModelInHandRotation * Vector3.right;
        Assert.That(Mathf.Abs(Vector3.Dot(ringAxis, hand * Vector3.forward)), Is.GreaterThan(0.99f), "the index fingertip curls through the ring along the palm normal");
    }

    [Test]
    public void ThirdPersonProfile_UsesTheSameGripAsFirstPerson()
    {
        GunHoldProfile profile = GunHoldCatalog.Build("Karambit");
        Quaternion hand = KarambitGrip.RestHandRotation;
        Assert.That(Quaternion.Angle(profile.modelRotation, hand * KarambitGrip.ModelInHandRotation), Is.LessThan(0.01f));
        Assert.That(Vector3.Angle(profile.rightFingers, hand * Vector3.down), Is.LessThan(0.01f));
        Assert.That(Vector3.Angle(profile.rightPalmNormal, hand * Vector3.forward), Is.LessThan(0.01f));
        Assert.That(Vector3.Angle(profile.modelRotation * Vector3.forward, KarambitGrip.RestBladeDirection), Is.LessThan(0.5f));
    }

    [Test]
    public void RestFist_IsWithinReachOfTheShoulder()
    {
        var shoulder = new Vector3(0.24f, -0.52f, -0.10f);
        float reach = (0.29f + 0.27f) * 1.3f * 0.97f;
        KarambitGrip.GetHandPose(KarambitGrip.RestGripCenter, KarambitGrip.RestHandRotation * KarambitGrip.ModelInHandRotation, 1.3f, out Vector3 wrist, out _);
        Assert.That(Vector3.Distance(wrist, shoulder), Is.LessThan(reach - 0.05f), "room left for the swings");
    }

    [Test]
    public void FistPose_CurlsTheFingersAndLeavesThePalmAlone()
    {
        var points = new[]
        {
            new Vector3(0f, -0.157f, 0.092f),
            new Vector3(-0.06f, -0.17f, 0.07f),
            new Vector3(0f, -0.02f, -0.03f),
            new Vector3(0.09f, -0.08f, 0.02f),
        };
        var normals = new[] { Vector3.forward, Vector3.forward, Vector3.back, Vector3.right };
        var mask = new[] { true, true, true, true };
        var deltas = new Vector3[points.Length];
        var normalDeltas = new Vector3[points.Length];
        HandFistPose.ComputeDeltas(points, normals, mask, deltas, normalDeltas);

        Assert.That(deltas[0].magnitude, Is.GreaterThan(0.04f), "fingertip");
        Assert.That(deltas[1].magnitude, Is.GreaterThan(0.04f), "little fingertip");
        Assert.That(deltas[2].magnitude, Is.LessThan(1e-4f), "palm");
        Assert.That(deltas[3].magnitude, Is.GreaterThan(0.005f), "thumb folds in");
        Assert.That(deltas[0].x, Is.EqualTo(0f).Within(1e-5f), "fingers curl in their own plane");
    }

    [Test]
    public void FistPose_IgnoresVerticesOutsideTheHand()
    {
        var points = new[] { new Vector3(0f, -0.157f, 0.092f) };
        var deltas = new Vector3[1];
        HandFistPose.ComputeDeltas(points, new[] { Vector3.forward }, new[] { false }, deltas, new Vector3[1]);
        Assert.That(deltas[0], Is.EqualTo(Vector3.zero));
    }
}
