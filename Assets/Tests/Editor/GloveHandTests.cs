using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

public class GloveHandTests
{
    private const float KnifeHandleRadius = 0.0145f;
    private static readonly Vector2 KnifeHandleCentre = new Vector2(-0.0346f, -0.0769f);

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

    private Mesh Track(Mesh mesh)
    {
        created.Add(mesh);
        return mesh;
    }

    // --- Finger pose ---------------------------------------------------------------------

    [Test]
    public void OpenHand_FingersPointDownTheHandWithOnlyAShallowRestBend()
    {
        for (int f = 0; f < GloveHandPose.FingerCount; f++)
        {
            Vector3[] p = GloveHandPose.FingerPoints(f, 0f, true);
            Vector3 reach = p[3] - p[0];
            Assert.That(reach.y, Is.LessThan(-0.07f), "finger " + f + " extends away from the wrist");
            Assert.That(Mathf.Abs(reach.x), Is.LessThan(Mathf.Abs(reach.y) * 0.4f), "finger " + f + " is only slightly bent at rest");
            Assert.That(reach.x, Is.LessThan(0f), "the rest bend is towards the palm");
        }
    }

    [Test]
    public void Curl_ClosesEveryFingerMonotonicallyTowardsThePalm()
    {
        for (int f = 0; f < GloveHandPose.FingerCount; f++)
        {
            float previousBend = float.MinValue;
            for (int step = 0; step <= 10; step++)
            {
                float bend = 0f;
                for (int j = 0; j < GloveHandPose.PhalanxCount; j++)
                    bend += GloveHandPose.JointDegrees(f, j, step / 10f);
                Assert.That(bend, Is.GreaterThanOrEqualTo(previousBend - 1e-4f), "finger " + f + " keeps closing at step " + step);
                previousBend = bend;
            }

            Vector3[] closed = GloveHandPose.FingerPoints(f, 1f, true);
            Assert.That(closed[3].x, Is.LessThan(closed[0].x - 0.015f), "the closed fingertip is on the palm side of its knuckle");
            Assert.That(closed[3].y - closed[0].y, Is.GreaterThan(-0.06f), "a closed finger is short");
        }
    }

    [Test]
    public void Fingers_AreSeparateSmoothSegmentsOfDecreasingLength()
    {
        for (int f = 0; f < GloveHandPose.FingerCount; f++)
        {
            Assert.That(GloveHandPose.PhalanxLength(f, 0), Is.GreaterThan(GloveHandPose.PhalanxLength(f, 1)));
            Assert.That(GloveHandPose.PhalanxLength(f, 1), Is.GreaterThanOrEqualTo(GloveHandPose.PhalanxLength(f, 2)));
            for (int p = 0; p < GloveHandPose.PhalanxCount; p++)
                Assert.That(GloveHandPose.PhalanxRadiusAtEnd(f, p), Is.LessThanOrEqualTo(GloveHandPose.PhalanxRadiusAtStart(f, p)));
        }

        Assert.That(GloveHandPose.PhalanxLength(GloveHandPose.LittleFinger, 0), Is.LessThan(GloveHandPose.PhalanxLength(GloveHandPose.MiddleFinger, 0)));
    }

    [Test]
    public void LeftHand_IsTheMirrorImageOfTheRightHand()
    {
        for (int f = 0; f < GloveHandPose.FingerCount; f++)
        {
            Vector3[] r = GloveHandPose.FingerPoints(f, 0.8f, true);
            Vector3[] l = GloveHandPose.FingerPoints(f, 0.8f, false);
            for (int i = 0; i < r.Length; i++)
                Assert.That((l[i] - new Vector3(-r[i].x, r[i].y, r[i].z)).magnitude, Is.LessThan(1e-6f));
        }

        Vector3[] tr = GloveHandPose.ThumbPoints(1f, true);
        Vector3[] tl = GloveHandPose.ThumbPoints(1f, false);
        for (int i = 0; i < tr.Length; i++)
            Assert.That((tl[i] - new Vector3(-tr[i].x, tr[i].y, tr[i].z)).magnitude, Is.LessThan(1e-6f));
    }

    [Test]
    public void JointRotations_BendBothHandsTowardsTheirPalms()
    {
        Quaternion right = GloveHandPose.JointRotation(GloveHandPose.IndexFinger, 0, 1f, true);
        Quaternion left = GloveHandPose.JointRotation(GloveHandPose.IndexFinger, 0, 1f, false);
        Assert.That(Vector3.Dot(right * Vector3.down, Vector3.left), Is.GreaterThan(0.5f), "right fingers swing to -X");
        Assert.That(Vector3.Dot(left * Vector3.down, Vector3.right), Is.GreaterThan(0.5f), "left fingers swing to +X");
        Assert.That(Quaternion.Angle(Quaternion.identity, right), Is.EqualTo(GloveHandPose.JointDegrees(GloveHandPose.IndexFinger, 0, 1f)).Within(0.01f));
        Assert.That(GloveHandPose.JointDegrees(GloveHandPose.IndexFinger, 0, 0f), Is.InRange(0f, 20f));
        Assert.That(GloveHandPose.JointDegrees(GloveHandPose.IndexFinger, 1, 1f), Is.EqualTo(GloveHandPose.WrapAngle(GloveHandPose.IndexFinger, 1)).Within(1e-4f));
    }

    [Test]
    public void Thumb_StaysOpenForARelaxedHandAndWrapsOnceTheFingersClose()
    {
        Assert.That(GloveHandPose.ThumbBlend(0f), Is.EqualTo(0f));
        Assert.That(GloveHandPose.ThumbBlend(HumanoidAnimator.RelaxedFingerCurl), Is.LessThan(0.2f));
        Assert.That(GloveHandPose.ThumbBlend(1f), Is.EqualTo(1f).Within(1e-4f));
        float previous = 0f;
        for (int i = 0; i <= 20; i++)
        {
            float blend = GloveHandPose.ThumbBlend(i / 20f);
            Assert.That(blend, Is.GreaterThanOrEqualTo(previous - 1e-6f));
            previous = blend;
        }

        Vector3[] open = GloveHandPose.ThumbPoints(0f, true);
        Vector3[] wrapped = GloveHandPose.ThumbPoints(1f, true);
        Assert.That(wrapped[3].z, Is.LessThan(open[3].z - 0.03f), "the wrapped thumb has swung across the palm towards the fingers");
        Assert.That(wrapped[3].x, Is.LessThan(open[3].x + 0.001f));
    }

    [Test]
    public void ThumbRotations_ReproduceTheSegmentDirections()
    {
        foreach (bool right in new[] { true, false })
        {
            Quaternion[] rotations = GloveHandPose.ThumbRotations(1f, right);
            Quaternion world = Quaternion.identity;
            for (int s = 0; s < GloveHandPose.ThumbSegmentCount; s++)
            {
                world *= rotations[s];
                Vector3 expected = GloveHandPose.Mirror(GloveHandPose.ThumbDirection(s, 1f), right);
                Assert.That(Vector3.Angle(world * Vector3.down, expected), Is.LessThan(0.1f), "segment " + s);
            }
        }
    }

    // --- Grip ---------------------------------------------------------------------------

    [Test]
    public void ClosedFist_WrapsTheKarambitHandleWithoutPassingThroughIt()
    {
        for (int f = 0; f < GloveHandPose.FingerCount; f++)
        {
            Vector3[] p = GloveHandPose.FingerPoints(f, 1f, true);
            for (int i = 0; i < 3; i++)
            {
                for (int step = 0; step <= 8; step++)
                {
                    Vector3 point = Vector3.Lerp(p[i], p[i + 1], step / 8f);
                    float distance = Vector2.Distance(new Vector2(point.x, point.y), KnifeHandleCentre);
                    float radius = Mathf.Lerp(GloveHandPose.PhalanxRadiusAtStart(f, i), GloveHandPose.PhalanxRadiusAtEnd(f, i), step / 8f);
                    Assert.That(distance, Is.GreaterThan(KnifeHandleRadius * 0.55f + radius * 0.35f),
                        "finger " + f + " phalanx " + i + " would bury itself in the handle (" + point.ToString("F3") + ")");
                }
            }
        }
    }

    [Test]
    public void ClosedFist_FingertipsReachRoundTheHandle()
    {
        int wrapping = 0;
        for (int f = 0; f < GloveHandPose.FingerCount; f++)
        {
            Vector3[] p = GloveHandPose.FingerPoints(f, 1f, true);
            float reachToHandle = Vector2.Distance(new Vector2(p[3].x, p[3].y), KnifeHandleCentre);
            if (reachToHandle < 0.04f)
                wrapping++;
        }

        Assert.That(wrapping, Is.GreaterThanOrEqualTo(3), "the fingers curl in to the handle rather than hanging open");
    }

    // --- Mesh ---------------------------------------------------------------------------

    [TestCase(true)]
    [TestCase(false)]
    public void Mesh_IsOneClosedOutwardFacingSkinnedShape(bool right)
    {
        Mesh mesh = Track(GloveHandMesh.Build(right, 1f));

        Assert.That(mesh.vertexCount, Is.GreaterThan(500));
        Assert.That(mesh.vertexCount, Is.LessThan(8000));
        Assert.That(GloveHandMesh.SignedVolume(mesh), Is.GreaterThan(1e-4f), "triangles face outwards");
        Assert.That(mesh.subMeshCount, Is.EqualTo(1), "one material for the whole hand");
        Assert.That(mesh.normals.Length, Is.EqualTo(mesh.vertexCount));
    }

    [Test]
    public void Mesh_WeightsEveryVertexRigidlyToOneOfTheSixteenJoints()
    {
        Mesh mesh = Track(GloveHandMesh.Build(true, 1f));
        BoneWeight[] weights = mesh.boneWeights;
        var used = new HashSet<int>();
        foreach (BoneWeight w in weights)
        {
            Assert.That(w.weight0, Is.EqualTo(1f));
            Assert.That(w.boneIndex0, Is.InRange(0, GloveHandMesh.BoneCount - 1));
            used.Add(w.boneIndex0);
        }

        Assert.That(GloveHandMesh.BoneCount, Is.EqualTo(16));
        Assert.That(used.Count, Is.EqualTo(GloveHandMesh.BoneCount), "the palm, 12 finger segments and 3 thumb segments each own vertices");
    }

    [Test]
    public void Mesh_ScalesWithTheBody()
    {
        Mesh one = Track(GloveHandMesh.Build(true, 1f));
        Mesh two = Track(GloveHandMesh.Build(true, 2f));
        Assert.That(two.bounds.size.y, Is.EqualTo(one.bounds.size.y * 2f).Within(1e-4f));
        Assert.That(two.vertexCount, Is.EqualTo(one.vertexCount));
    }

    [Test]
    public void Mesh_RightAndLeftHandsAreMirrorImages()
    {
        Mesh r = Track(GloveHandMesh.Build(true, 1f));
        Mesh l = Track(GloveHandMesh.Build(false, 1f));
        Assert.That(l.vertexCount, Is.EqualTo(r.vertexCount));
        Assert.That(l.bounds.center.x, Is.EqualTo(-r.bounds.center.x).Within(1e-4f));
        Assert.That(l.bounds.size.x, Is.EqualTo(r.bounds.size.x).Within(1e-4f));
    }

    [Test]
    public void Cuff_IsAnOutwardFacingTubeAlongTheForearm()
    {
        Mesh cuff = Track(GloveHandMesh.BuildCuff(1f));
        Vector3[] v = cuff.vertices;
        int[] t = cuff.triangles;
        Assert.That(cuff.bounds.size.y, Is.EqualTo(GloveHandPose.CuffLength + 0.01f).Within(1e-4f));
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector3 normal = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
            Vector3 centre = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
            Assert.That(Vector3.Dot(normal, new Vector3(centre.x, 0f, centre.z)), Is.GreaterThan(0f), "triangle " + i / 3 + " faces outwards");
        }
    }

    // --- Imported hand hiding -------------------------------------------------------------

    [Test]
    public void HideShape_CollapsesOnlyVerticesOfTheHandAndItsOwnForearm()
    {
        int hand = (int)HumanoidBone.HandR;
        int forearm = (int)HumanoidBone.ForearmR;
        var mesh = new Mesh();
        created.Add(mesh);
        mesh.vertices = new[]
        {
            new Vector3(0f, -0.10f, 0f),
            new Vector3(0f, -0.20f, 0f),
            new Vector3(0f, 0.20f, 0f),
            new Vector3(0f, -0.05f, 0f),
            new Vector3(0f, 0.10f, 0f),
            new Vector3(0f, 0.12f, 0f)
        };
        mesh.boneWeights = new[]
        {
            new BoneWeight { boneIndex0 = hand, weight0 = 1f },
            new BoneWeight { boneIndex0 = hand, weight0 = 0.7f, boneIndex1 = forearm, weight1 = 0.3f },
            new BoneWeight { boneIndex0 = forearm, weight0 = 0.9f, boneIndex1 = hand, weight1 = 0.1f },
            new BoneWeight { boneIndex0 = hand, weight0 = 0.6f, boneIndex1 = (int)HumanoidBone.Chest, weight1 = 0.4f },
            new BoneWeight { boneIndex0 = forearm, weight0 = 0.5f, boneIndex1 = hand, weight1 = 0.5f },
            new BoneWeight { boneIndex0 = (int)HumanoidBone.HandL, weight0 = 1f }
        };
        mesh.triangles = new[] { 0, 1, 2, 3, 4, 5 };

        int shape = HandFingerCurl.AddHideShape(mesh, hand, forearm, Vector3.zero, true);

        Assert.That(shape, Is.GreaterThanOrEqualTo(0));
        Assert.That(mesh.GetBlendShapeName(shape), Is.EqualTo(HandFingerCurl.RightHideShape));
        var dv = new Vector3[6];
        mesh.GetBlendShapeFrameVertices(shape, 0, dv, null, null);
        Assert.That(dv[0].y, Is.EqualTo(0.10f).Within(1e-5f), "a pure hand vertex moves to the wrist");
        Assert.That(dv[1].y, Is.EqualTo(0.20f).Within(1e-5f), "hand-dominant wrist vertices follow");
        Assert.That(dv[2], Is.EqualTo(Vector3.zero), "forearm-dominant sleeve vertices stay");
        Assert.That(dv[3], Is.EqualTo(Vector3.zero), "a vertex shared with the chest would be dragged away, so it stays");
        Assert.That(dv[4].y, Is.EqualTo(-0.10f).Within(1e-5f), "an even wrist vertex collapses so no stub is left behind");
        Assert.That(dv[5], Is.EqualTo(Vector3.zero), "the other hand is untouched");
    }

    [Test]
    public void HideShape_ReturnsNoShapeWhenTheMeshHasNoHand()
    {
        var mesh = new Mesh();
        created.Add(mesh);
        mesh.vertices = new[] { Vector3.zero, Vector3.up, Vector3.right };
        mesh.boneWeights = new[]
        {
            new BoneWeight { boneIndex0 = (int)HumanoidBone.Chest, weight0 = 1f },
            new BoneWeight { boneIndex0 = (int)HumanoidBone.Chest, weight0 = 1f },
            new BoneWeight { boneIndex0 = (int)HumanoidBone.Chest, weight0 = 1f }
        };
        mesh.triangles = new[] { 0, 1, 2 };

        Assert.That(HandFingerCurl.AddHideShape(mesh, (int)HumanoidBone.HandR, (int)HumanoidBone.ForearmR, Vector3.zero, true), Is.EqualTo(-1));
    }
}
