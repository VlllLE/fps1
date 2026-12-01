using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

public class HandFingerCurlTests
{
    private readonly List<Object> created = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (Object o in created)
        {
            if (o != null)
                Object.DestroyImmediate(o);
        }

        created.Clear();
    }

    // --- Geometry --------------------------------------------------------------------------

    private static Vector3[] SyntheticHand(bool right, out BoneWeight[] weights)
    {
        float sign = right ? -1f : 1f;
        var points = new List<Vector3>();
        for (int row = 0; row <= 10; row++)
        {
            for (int col = 0; col < 4; col++)
                points.Add(new Vector3(sign * (0.01f + 0.02f * col), -0.02f * row, 0.01f * col));
        }

        weights = new BoneWeight[points.Count];
        int bone = (int)(right ? HumanoidBone.HandR : HumanoidBone.HandL);
        for (int i = 0; i < weights.Length; i++)
            weights[i] = new BoneWeight { boneIndex0 = bone, weight0 = 1f };
        return points.ToArray();
    }

    private static HandFingerCurl.HandGeometry Measure(Vector3[] points, BoneWeight[] weights, bool right)
    {
        return HandFingerCurl.Analyse(
            new List<Vector3[]> { points },
            new List<BoneWeight[]> { weights },
            right ? HumanoidBone.HandR : HumanoidBone.HandL,
            Vector3.zero);
    }

    [Test]
    public void Analyse_MeasuresHandLengthAndFingerColumn()
    {
        Vector3[] points = SyntheticHand(true, out BoneWeight[] weights);
        HandFingerCurl.HandGeometry g = Measure(points, weights, true);

        Assert.That(g.valid, Is.True);
        Assert.That(g.length, Is.EqualTo(0.2f).Within(1e-4f));
        Assert.That(g.fingerX, Is.LessThan(0f), "the right hand sits on the -X side");
    }

    [Test]
    public void Analyse_IgnoresVerticesOfOtherBonesAndTinyHands()
    {
        Vector3[] points = SyntheticHand(true, out BoneWeight[] weights);
        for (int i = 0; i < weights.Length; i++)
            weights[i].boneIndex0 = (int)HumanoidBone.Chest;
        Assert.That(Measure(points, weights, true).valid, Is.False);

        var few = new[] { Vector3.zero, Vector3.down * 0.3f };
        var fewWeights = new[]
        {
            new BoneWeight { boneIndex0 = (int)HumanoidBone.HandR, weight0 = 1f },
            new BoneWeight { boneIndex0 = (int)HumanoidBone.HandR, weight0 = 1f }
        };
        Assert.That(Measure(few, fewWeights, true).valid, Is.False, "too few vertices to be a hand");
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ComputeDeltas_KeepsTheWristAndCurlsTheFingertipsTowardsThePalm(bool right)
    {
        Vector3[] points = SyntheticHand(right, out BoneWeight[] weights);
        HandFingerCurl.HandGeometry g = Measure(points, weights, right);
        var normals = new Vector3[points.Length];
        var mask = new bool[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            normals[i] = right ? Vector3.left : Vector3.right;
            mask[i] = true;
        }

        var dv = new Vector3[points.Length];
        var dn = new Vector3[points.Length];
        Assert.That(HandFingerCurl.ComputeDeltas(g, right, 1f, points, normals, mask, dv, dn), Is.True);

        float palmSign = right ? -1f : 1f;
        for (int i = 0; i < points.Length; i++)
        {
            if (points[i].y > -0.05f)
                Assert.That(dv[i].magnitude, Is.EqualTo(0f).Within(1e-6f), "palm and wrist stay put");
        }

        int tip = points.Length - 1;
        Vector3 curled = points[tip] + dv[tip];
        Assert.That(curled.y, Is.GreaterThan(points[tip].y + 0.08f), "the fingertip comes back up towards the knuckles");
        float towardsPalm = 0f;
        for (int i = 0; i < points.Length; i++)
            towardsPalm = Mathf.Max(towardsPalm, dv[i].x * palmSign);
        Assert.That(towardsPalm, Is.GreaterThan(0.04f), "the fingers fold towards the palm side");
        Assert.That(dv[tip].z, Is.EqualTo(0f), "curl is planar");
    }

    [Test]
    public void ComputeDeltas_ScalesWithTheCurlFraction()
    {
        Vector3[] points = SyntheticHand(true, out BoneWeight[] weights);
        HandFingerCurl.HandGeometry g = Measure(points, weights, true);
        var normals = new Vector3[points.Length];
        var mask = new bool[points.Length];
        for (int i = 0; i < points.Length; i++)
            mask[i] = true;

        var half = new Vector3[points.Length];
        var full = new Vector3[points.Length];
        var dn = new Vector3[points.Length];
        HandFingerCurl.ComputeDeltas(g, true, 0.5f, points, normals, mask, half, dn);
        HandFingerCurl.ComputeDeltas(g, true, 1f, points, normals, mask, full, dn);

        int tip = points.Length - 1;
        Assert.That(half[tip].magnitude, Is.GreaterThan(0.02f));
        Assert.That(half[tip].magnitude, Is.LessThan(full[tip].magnitude));
    }

    [Test]
    public void ComputeDeltas_OnlyMovesMaskedVertices()
    {
        Vector3[] points = SyntheticHand(true, out BoneWeight[] weights);
        HandFingerCurl.HandGeometry g = Measure(points, weights, true);
        var normals = new Vector3[points.Length];
        var mask = new bool[points.Length];
        mask[points.Length - 1] = true;

        var dv = new Vector3[points.Length];
        var dn = new Vector3[points.Length];
        HandFingerCurl.ComputeDeltas(g, true, 1f, points, normals, mask, dv, dn);
        for (int i = 0; i < points.Length - 1; i++)
            Assert.That(dv[i], Is.EqualTo(Vector3.zero), "vertex " + i);
        Assert.That(dv[points.Length - 1].magnitude, Is.GreaterThan(0.05f));
    }

    [Test]
    public void AddBlendShape_AddsFramesOnTheHandVerticesOnly()
    {
        Vector3[] points = SyntheticHand(false, out BoneWeight[] weights);
        var mesh = new Mesh();
        created.Add(mesh);
        var vertices = new List<Vector3>(points);
        var normals = new List<Vector3>();
        for (int i = 0; i < points.Length; i++)
            normals.Add(Vector3.right);
        vertices.Add(new Vector3(0f, -0.3f, 0f));
        normals.Add(Vector3.forward);
        var allWeights = new List<BoneWeight>(weights) { new BoneWeight { boneIndex0 = 0, weight0 = 1f } };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.boneWeights = allWeights.ToArray();

        HandFingerCurl.HandGeometry g = Measure(points, weights, false);
        int shape = HandFingerCurl.AddBlendShape(mesh, (int)HumanoidBone.HandL, Vector3.zero, 1f, g, false);

        Assert.That(shape, Is.GreaterThanOrEqualTo(0));
        Assert.That(mesh.GetBlendShapeName(shape), Is.EqualTo(HandFingerCurl.LeftShape));
        Assert.That(mesh.GetBlendShapeFrameCount(shape), Is.EqualTo(HandFingerCurl.FrameFractions.Length));

        var dv = new Vector3[vertices.Count];
        var dn = new Vector3[vertices.Count];
        var dt = new Vector3[vertices.Count];
        mesh.GetBlendShapeFrameVertices(shape, HandFingerCurl.FrameFractions.Length - 1, dv, dn, dt);
        Assert.That(dv[vertices.Count - 1], Is.EqualTo(Vector3.zero), "a vertex of another bone is untouched");
        Assert.That(dv[points.Length - 1].magnitude, Is.GreaterThan(0.05f));
    }

    [Test]
    public void AddBlendShape_SkipsMeshesWithoutThatHand()
    {
        var mesh = new Mesh();
        created.Add(mesh);
        mesh.vertices = new[] { Vector3.zero, Vector3.up, Vector3.right };
        mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back };
        mesh.boneWeights = new BoneWeight[3];

        Assert.That(HandFingerCurl.AddBlendShape(mesh, (int)HumanoidBone.HandR, Vector3.zero, 1f, default, true), Is.EqualTo(-1));
    }

    // --- Animator --------------------------------------------------------------------------

    private static HumanoidAnimator Settle(string gun, HoldStance stance, bool holding, bool reloading = false, float seconds = 2f)
    {
        var animator = new HumanoidAnimator();
        var input = new HumanoidAnimationInput
        {
            holdProfile = holding ? GunHoldCatalog.Build(gun) : null,
            holdStance = stance,
            armPose = holding ? HumanoidArmPose.WeaponReady : HumanoidArmPose.Relaxed,
            reloading = reloading,
            reloadProgress = 0.4f
        };
        for (float t = 0f; t < seconds; t += 0.016f)
            animator.Tick(0.016f, input);
        return animator;
    }

    [Test]
    public void Fingers_HangLooselyWhenNothingIsHeld()
    {
        HumanoidAnimator a = Settle("M4A1", HoldStance.Ready, false);
        Assert.That(a.GetFingerCurl(true), Is.EqualTo(HumanoidAnimator.RelaxedFingerCurl).Within(0.02f));
        Assert.That(a.GetFingerCurl(false), Is.EqualTo(HumanoidAnimator.RelaxedFingerCurl).Within(0.02f));
    }

    [TestCase("M4A1")]
    [TestCase("UMP")]
    [TestCase("LMG")]
    [TestCase("Shotgun")]
    [TestCase("BoltActionSniper")]
    public void Fingers_WrapTheGripOfATwoHandedGunAndCupTheHandguard(string gun)
    {
        HumanoidAnimator a = Settle(gun, HoldStance.Ready, true);
        Assert.That(a.GetFingerCurl(true), Is.GreaterThan(0.8f), gun + " grip hand");
        Assert.That(a.GetFingerCurl(false), Is.InRange(0.55f, 0.8f), gun + " support hand");
        Assert.That(a.GetFingerCurl(true), Is.GreaterThan(a.GetFingerCurl(false)));
    }

    [Test]
    public void Fingers_ClosedFistOnTheKnifeHandle()
    {
        HumanoidAnimator a = Settle("Karambit", HoldStance.Ready, true);
        Assert.That(a.GetFingerCurl(true), Is.GreaterThan(0.95f));
        Assert.That(a.GetFingerCurl(false), Is.LessThan(0.5f), "the free hand stays loose");
    }

    [Test]
    public void Fingers_SupportHandLoosensWhileReloading()
    {
        HumanoidAnimator holding = Settle("M4A1", HoldStance.Ready, true);
        HumanoidAnimator reloading = Settle("M4A1", HoldStance.Ready, true, true);
        Assert.That(reloading.GetFingerCurl(false), Is.LessThan(holding.GetFingerCurl(false)));
    }

    [Test]
    public void Fingers_ChangeSmoothlyWhenTheWeaponIsDrawn()
    {
        var animator = new HumanoidAnimator();
        var relaxed = new HumanoidAnimationInput { armPose = HumanoidArmPose.Relaxed };
        for (int i = 0; i < 60; i++)
            animator.Tick(0.016f, relaxed);
        float before = animator.GetFingerCurl(true);

        var drawn = new HumanoidAnimationInput { holdProfile = GunHoldCatalog.Build("M4A1"), armPose = HumanoidArmPose.WeaponReady };
        animator.Tick(0.016f, drawn);
        float after = animator.GetFingerCurl(true);

        Assert.That(after - before, Is.InRange(0f, 0.2f), "no pop in a single frame");
    }

    [TestCase("M4A1", HoldStance.Ready)]
    [TestCase("M4A1", HoldStance.Aim)]
    [TestCase("UMP", HoldStance.Aim)]
    [TestCase("Pistol", HoldStance.Aim)]
    [TestCase("Karambit", HoldStance.Ready)]
    public void ForearmTwist_KeepsTheForearmPointingAtTheWrist(string gun, HoldStance stance)
    {
        HumanoidAnimator a = Settle(gun, stance, true);
        foreach (bool right in new[] { true, false })
        {
            HumanoidBone lower = right ? HumanoidBone.ForearmR : HumanoidBone.ForearmL;
            HumanoidBone hand = right ? HumanoidBone.HandR : HumanoidBone.HandL;
            Vector3 axis = (a.GetWorldPosition(hand) - a.GetWorldPosition(lower)).normalized;
            Vector3 boneDown = a.GetWorldRotation(lower) * Vector3.down;
            Assert.That(Vector3.Angle(axis, boneDown), Is.LessThan(0.5f), gun + (right ? " right" : " left"));
        }
    }

    [Test]
    public void ForearmTwist_TakesOverAShareOfTheWristRoll()
    {
        HumanoidAnimator a = Settle("M4A1", HoldStance.Ready, true);
        HumanoidBone lower = HumanoidBone.ForearmL;
        Quaternion relative = Quaternion.Inverse(a.GetWorldRotation(lower)) * a.GetWorldRotation(HumanoidBone.HandL);
        float wristTwist = Mathf.Abs(Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(relative.y, relative.w) * Mathf.Rad2Deg));
        Quaternion forearmLocal = a.GetLocalRotation(lower);
        Assert.That(HumanoidAnimator.ForearmTwistShare, Is.InRange(0.3f, 0.7f));
        Assert.That(wristTwist, Is.LessThan(90f), "a gun hold never leaves the hand rolled more than a quarter turn from the forearm");
        Assert.That(Quaternion.Angle(Quaternion.identity, forearmLocal), Is.GreaterThan(0f));
    }

    [Test]
    public void IdleAndRun_AnimateTheWeaponAndTheStance()
    {
        var animator = new HumanoidAnimator();
        var idle = new HumanoidAnimationInput { holdProfile = GunHoldCatalog.Build("M4A1"), armPose = HumanoidArmPose.WeaponReady, holdStance = HoldStance.Ready };
        float minY = float.MaxValue;
        float maxY = float.MinValue;
        for (float t = 0f; t < 8f; t += 0.016f)
        {
            animator.Tick(0.016f, idle);
            if (t < 2.5f)
                continue;
            float y = animator.GetPalmPosition(true).y;
            minY = Mathf.Min(minY, y);
            maxY = Mathf.Max(maxY, y);
        }

        Assert.That(maxY - minY, Is.GreaterThan(0.002f), "the weapon breathes at idle");
        Assert.That(maxY - minY, Is.LessThan(0.03f), "but only subtly");

        float footForward = animator.GetWorldPosition(HumanoidBone.FootL).z - animator.GetWorldPosition(HumanoidBone.FootR).z;
        Assert.That(footForward, Is.GreaterThan(0.08f), "the support foot is staggered forward in the ready stance");

        var run = new HumanoidAnimationInput
        {
            holdProfile = GunHoldCatalog.Build("M4A1"),
            armPose = HumanoidArmPose.WeaponReady,
            holdStance = HoldStance.Ready,
            forwardSpeed = 7f
        };
        minY = float.MaxValue;
        maxY = float.MinValue;
        for (float t = 0f; t < 3f; t += 0.016f)
        {
            animator.Tick(0.016f, run);
            if (t < 1f)
                continue;
            float y = animator.GetPalmPosition(true).y;
            minY = Mathf.Min(minY, y);
            maxY = Mathf.Max(maxY, y);
        }

        Assert.That(maxY - minY, Is.GreaterThan(0.02f), "the weapon bobs with the stride while sprinting");
    }
}

public class HandFingerCurlBodyTests
{
    private readonly List<GameObject> created = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in created)
        {
            if (go != null)
                Object.DestroyImmediate(go);
        }

        created.Clear();
    }

    private HumanoidBody Build(string look)
    {
        var player = new GameObject("CurlBodyTest");
        created.Add(player);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 1f, 0f);
        HumanoidBody body = HumanoidBody.AddTo(player, new HumanoidBodySettings
        {
            palette = HumanoidPalette.Player,
            armPose = HumanoidArmPose.WeaponReady,
            look = look
        });
        body.Build();
        return body;
    }

    private static float HandCurlWeight(HumanoidBody body, bool right)
    {
        GloveHandRig glove = right ? body.RightGlove : body.LeftGlove;
        if (glove != null)
            return glove.Curl * 100f;
        return Weight(body, right ? HandFingerCurl.RightShape : HandFingerCurl.LeftShape);
    }

    private static float Weight(HumanoidBody body, string shape)
    {
        float result = 0f;
        foreach (SkinnedMeshRenderer smr in body.SoldierRenderers)
        {
            int index = smr.sharedMesh.GetBlendShapeIndex(shape);
            if (index >= 0)
                result = Mathf.Max(result, smr.GetBlendShapeWeight(index));
        }

        return result;
    }

    [TestCase("Soldier")]
    [TestCase("Operator")]
    [TestCase("Ghillie")]
    public void EveryLookCarriesACurlShapeForBothHands(string look)
    {
        HumanoidBody body = Build(look);
        bool left = false;
        bool right = false;
        foreach (SkinnedMeshRenderer smr in body.SoldierRenderers)
        {
            left |= smr.sharedMesh.GetBlendShapeIndex(HandFingerCurl.LeftShape) >= 0;
            right |= smr.sharedMesh.GetBlendShapeIndex(HandFingerCurl.RightShape) >= 0;
        }

        Assert.That(left, Is.True, look + " left hand");
        Assert.That(right, Is.True, look + " right hand");
    }

    [TestCase("Soldier")]
    [TestCase("Operator")]
    [TestCase("Ghillie")]
    public void StepDrivesTheCurlWeightsFromTheAnimator(string look)
    {
        HumanoidBody body = Build(look);
        var relaxed = new HumanoidAnimationInput { armPose = HumanoidArmPose.Relaxed };
        for (int i = 0; i < 120; i++)
            body.Step(0.016f, relaxed);
        float relaxedRight = HandCurlWeight(body, true);
        Assert.That(relaxedRight, Is.InRange(15f, 45f), look + ": loose hand");

        var knife = new HumanoidAnimationInput
        {
            holdProfile = GunHoldCatalog.Build("Karambit"),
            armPose = HumanoidArmPose.WeaponReady
        };
        for (int i = 0; i < 120; i++)
            body.Step(0.016f, knife);
        Assert.That(HandCurlWeight(body, true), Is.GreaterThan(90f), look + ": closed fist on the knife");
        Assert.That(HandCurlWeight(body, false), Is.LessThan(50f), look + ": free hand stays open");

        var rifle = new HumanoidAnimationInput
        {
            holdProfile = GunHoldCatalog.Build("M4A1"),
            armPose = HumanoidArmPose.WeaponReady
        };
        for (int i = 0; i < 120; i++)
            body.Step(0.016f, rifle);
        Assert.That(HandCurlWeight(body, true), Is.GreaterThan(80f), look + ": wrapped round the grip");
        Assert.That(HandCurlWeight(body, false), Is.InRange(55f, 80f), look + ": cupped under the handguard");
    }

    [TestCase("Soldier")]
    [TestCase("Operator")]
    [TestCase("Ghillie")]
    public void CurledFingertipsStayCloseToTheHandBone(string look)
    {
        HumanoidBody body = Build(look);
        var rifle = new HumanoidAnimationInput
        {
            holdProfile = GunHoldCatalog.Build("M4A1"),
            armPose = HumanoidArmPose.WeaponReady
        };
        for (int i = 0; i < 120; i++)
            body.Step(0.016f, rifle);

        Vector3 hand = body.GetBone(HumanoidBone.HandR).position;
        float far = 0f;
        var baked = new Mesh();
        try
        {
            foreach (SkinnedMeshRenderer smr in body.SoldierRenderers)
            {
                if (smr.sharedMesh.GetBlendShapeIndex(HandFingerCurl.RightShape) < 0)
                    continue;
                smr.BakeMesh(baked);
                BoneWeight[] weights = smr.sharedMesh.boneWeights;
                Vector3[] vertices = baked.vertices;
                for (int i = 0; i < vertices.Length; i++)
                {
                    if (weights[i].boneIndex0 != (int)HumanoidBone.HandR || weights[i].weight0 <= 0.5f)
                        continue;
                    Vector3 world = smr.transform.TransformPoint(vertices[i]);
                    far = Mathf.Max(far, Vector3.Distance(world, hand));
                }
            }
        }
        finally
        {
            Object.DestroyImmediate(baked);
        }

        Assert.That(far, Is.LessThan(0.3f), look + ": a closed hand is no longer than the open one");
    }
}
