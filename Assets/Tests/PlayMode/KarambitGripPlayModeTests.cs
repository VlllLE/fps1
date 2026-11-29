using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Utils;

public class KarambitGripPlayModeTests
{
    private const float BladeStartsAtModelZ = 0.06f;
    private const float HandRegionRadius = 0.3f;
    private const float MinimumBladeClearance = 0.02f;

    private WeaponLoadoutService service;
    private ProceduralFirstPersonArms arms;
    private WeaponSwitcher switcher;
    private MeleeSlashAnimator slash;
    private Transform model;
    private Vector3 restPosition;
    private Quaternion restRotation;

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
        service.SelectClass(service.Catalog.FindClass("Sniper"));
        service.ApplySelection();
        yield return null;
        switcher.SwitchToSlotType(SlotType.Secondary);
        yield return new WaitForSeconds(1.4f);
        slash = switcher.CurrentWeapon.GetComponentInChildren<MeleeSlashAnimator>();
        slash.enabled = false;
        model = slash.Model;
        restPosition = model.localPosition;
        restRotation = model.localRotation;
    }

    [TearDown]
    public void TearDown()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
    }

    [UnityTest]
    public IEnumerator Idle_TheKnifeIsRigidlyInTheFistAndTheFistIsClosed()
    {
        yield return null;
        Assert.That(arms.FistWeight, Is.GreaterThan(0.95f), "the hand closes around the handle");
        AssertHandFollowsKnife("idle");
        Assert.That(model.localPosition, Is.EqualTo(KarambitGrip.HeldModelPosition).Using(new Vector3EqualityComparer(0.001f)));
    }

    [UnityTest]
    public IEnumerator Idle_TheBladeLeavesTheFistClearOfTheHand()
    {
        yield return null;
        List<Vector3> hand = HandTriangles();
        Assert.That(hand.Count, Is.GreaterThan(30));
        Assert.That(MinBladeDistance(hand, Vector3.zero), Is.GreaterThan(MinimumBladeClearance));
    }

    [UnityTest]
    public IEnumerator Guard_TheSeparationCheckDetectsABladeShovedIntoThePalm()
    {
        yield return null;
        List<Vector3> hand = HandTriangles();
        float closest = float.MaxValue;
        foreach (Vector3 handLocalShove in new[] { new Vector3(0.08f, -0.08f, 0f), new Vector3(0.12f, -0.06f, -0.02f), new Vector3(0.06f, -0.1f, 0.02f), new Vector3(0.1f, 0f, 0f) })
            closest = Mathf.Min(closest, MinBladeDistance(hand, arms.RightHand.rotation * handLocalShove));
        Assert.That(closest, Is.LessThan(MinimumBladeClearance), "a blade dragged back over the fist registers as clipping");
    }

    [UnityTest]
    public IEnumerator Slashes_KeepTheBladeClearOfTheHandAndTheHandOnTheKnife()
    {
        foreach (MeleeStyle style in System.Enum.GetValues(typeof(MeleeStyle)))
        {
            foreach (float t in new[] { 0.2f, 0.45f, 0.7f, 0.95f })
            {
                slash.Evaluate(style, t, out Vector3 position, out Quaternion rotation);
                yield return PoseKnife(position, rotation);
                string label = "slash " + style + " t=" + t;
                AssertHandFollowsKnife(label);
                Assert.That(MinBladeDistance(HandTriangles(), Vector3.zero), Is.GreaterThan(MinimumBladeClearance), label);
            }
        }
    }

    [UnityTest]
    public IEnumerator Flourishes_DrawInspectAndIdleKeepTheBladeClearOfTheHand()
    {
        foreach (MeleeFlourish flourish in System.Enum.GetValues(typeof(MeleeFlourish)))
        {
            if (flourish == MeleeFlourish.None)
                continue;
            foreach (float t in new[] { 0.15f, 0.4f, 0.65f, 0.9f })
            {
                slash.EvaluateFlourish(flourish, t, out Vector3 position, out Quaternion rotation);
                yield return PoseKnife(position, rotation);
                string label = "flourish " + flourish + " t=" + t;
                AssertHandFollowsKnife(label);
                Assert.That(MinBladeDistance(HandTriangles(), Vector3.zero), Is.GreaterThan(MinimumBladeClearance), label);
            }
        }
    }

    [UnityTest]
    public IEnumerator SwitchingToARifle_OpensTheFistAgain()
    {
        switcher.SwitchToSlotType(SlotType.Primary);
        yield return new WaitForSeconds(1.2f);
        Assert.That(arms.FistWeight, Is.LessThan(0.05f));
    }


    private IEnumerator PoseKnife(Vector3 positionOffset, Quaternion rotationOffset)
    {
        model.localPosition = restPosition + positionOffset;
        model.localRotation = restRotation * rotationOffset;
        yield return new WaitForSeconds(0.06f);
    }

    private void AssertHandFollowsKnife(string label)
    {
        KarambitGrip.GetHandPose(model.position, model.rotation, 1.3f, out Vector3 wrist, out Quaternion hand);
        Assert.That(Vector3.Distance(arms.RightHand.position, wrist), Is.LessThan(0.01f), label + ": wrist stays on the knife (arm reach respected)");
        Assert.That(Quaternion.Angle(arms.RightHand.rotation, hand), Is.LessThan(1f), label + ": hand turns with the knife");
    }

    private List<Vector3> HandTriangles()
    {
        var result = new List<Vector3>();
        var baked = new Mesh();
        Vector3 wrist = arms.RightHand.position;
        foreach (SkinnedMeshRenderer smr in arms.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            smr.BakeMesh(baked, true);
            Vector3[] vertices = baked.vertices;
            int[] triangles = baked.triangles;
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                Vector3 a = smr.transform.TransformPoint(vertices[triangles[i]]);
                Vector3 b = smr.transform.TransformPoint(vertices[triangles[i + 1]]);
                Vector3 c = smr.transform.TransformPoint(vertices[triangles[i + 2]]);
                if ((a - wrist).sqrMagnitude > HandRegionRadius * HandRegionRadius)
                    continue;
                result.Add(a);
                result.Add(b);
                result.Add(c);
            }
        }

        Object.Destroy(baked);
        return result;
    }

    private float MinBladeDistance(List<Vector3> handTriangles, Vector3 worldOffset)
    {
        float best = float.MaxValue;
        foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.sharedMesh == null || !filter.sharedMesh.isReadable)
                continue;
            Vector3[] vertices = filter.sharedMesh.vertices;
            Matrix4x4 toModel = model.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            for (int i = 0; i < vertices.Length; i += 6)
            {
                if (toModel.MultiplyPoint3x4(vertices[i]).z < BladeStartsAtModelZ)
                    continue;
                Vector3 point = filter.transform.TransformPoint(vertices[i]) + worldOffset;
                for (int k = 0; k + 2 < handTriangles.Count; k += 3)
                {
                    float d = (ClosestPointOnTriangle(point, handTriangles[k], handTriangles[k + 1], handTriangles[k + 2]) - point).sqrMagnitude;
                    if (d < best)
                        best = d;
                }
            }
        }

        return Mathf.Sqrt(best);
    }

    private static Vector3 ClosestPointOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a;
        Vector3 ac = c - a;
        Vector3 ap = p - a;
        float d1 = Vector3.Dot(ab, ap);
        float d2 = Vector3.Dot(ac, ap);
        if (d1 <= 0f && d2 <= 0f)
            return a;
        Vector3 bp = p - b;
        float d3 = Vector3.Dot(ab, bp);
        float d4 = Vector3.Dot(ac, bp);
        if (d3 >= 0f && d4 <= d3)
            return b;
        float vc = d1 * d4 - d3 * d2;
        if (vc <= 0f && d1 >= 0f && d3 <= 0f)
            return a + ab * (d1 / (d1 - d3));
        Vector3 cp = p - c;
        float d5 = Vector3.Dot(ab, cp);
        float d6 = Vector3.Dot(ac, cp);
        if (d6 >= 0f && d5 <= d6)
            return c;
        float vb = d5 * d2 - d1 * d6;
        if (vb <= 0f && d2 >= 0f && d6 <= 0f)
            return a + ac * (d2 / (d2 - d6));
        float va = d3 * d6 - d5 * d4;
        if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f)
            return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
        float denom = 1f / (va + vb + vc);
        return a + ab * (vb * denom) + ac * (vc * denom);
    }
}