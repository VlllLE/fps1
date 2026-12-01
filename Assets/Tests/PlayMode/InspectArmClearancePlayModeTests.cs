using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>F to inspect a gun: the left (support) arm must stay clear of the magazine, whatever magazine is fitted.</summary>
public class InspectArmClearancePlayModeTests
{
    private const float MaxPenetration = 0.005f;

    private static void Report(string line)
    {
        Debug.Log("[InspectArm] " + line);
        System.IO.File.AppendAllText(System.IO.Path.Combine(Application.dataPath, "..", "Temp", "inspect-arm-numbers.txt"), line + "\n");
    }

    private WeaponLoadoutService service;

    [TearDown]
    public void TearDown()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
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

    private static List<Renderer> MagazineRenderers(Transform gun)
    {
        var found = new List<Renderer>();
        Transform magazine = Find(gun, "Magazine");
        if (magazine != null)
            found.AddRange(magazine.GetComponentsInChildren<Renderer>(false));
        foreach (Renderer renderer in gun.GetComponentsInChildren<Renderer>(false))
        {
            string n = renderer.name;
            if ((n.StartsWith("Attachment_DrumMag") || n.StartsWith("Attachment_MagExtension") || n.StartsWith("Attachment_FastMag") || n.StartsWith("Attachment_APBand")) && !found.Contains(renderer))
                found.Add(renderer);
        }

        return found;
    }

    private static Transform Find(Transform parent, string name)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == name)
                return child;
            Transform nested = Find(child, name);
            if (nested != null)
                return nested;
        }

        return null;
    }

    /// <summary>The support arm's real mesh: the vertices bound to the left forearm and hand, in world space.</summary>
    private static void SupportArmVertices(ProceduralFirstPersonArms arms, List<Vector3> into)
    {
        into.Clear();
        Transform forearm = arms.LeftForearm;
        Transform hand = arms.LeftHand;
        foreach (SkinnedMeshRenderer renderer in arms.SoldierRenderers)
        {
            if (renderer == null || !renderer.gameObject.activeInHierarchy)
                continue;

            var baked = new Mesh();
            renderer.BakeMesh(baked, true);
            Vector3[] vertices = baked.vertices;
            BoneWeight[] weights = renderer.sharedMesh.boneWeights;
            Transform[] bones = renderer.bones;
            Transform t = renderer.transform;
            for (int i = 0; i < vertices.Length && i < weights.Length; i++)
            {
                BoneWeight w = weights[i];
                int bone = w.boneIndex0;
                if (bone < 0 || bone >= bones.Length)
                    continue;
                if (bones[bone] != forearm && bones[bone] != hand)
                    continue;
                into.Add(t.position + t.rotation * vertices[i]);
            }

            Object.Destroy(baked);
        }
    }

    /// <summary>How deep (metres, world) a world point sits inside the magazine's parts, each part's bounding box shrunk to 85% so curved edges don't count. 0 = outside.</summary>
    private static float DepthInsideMagazine(List<Renderer> parts, Vector3 world)
    {
        float deepest = 0f;
        foreach (Renderer part in parts)
        {
            Bounds local = part.localBounds;
            Vector3 d = part.transform.InverseTransformPoint(world) - local.center;
            Vector3 scale = part.transform.lossyScale;
            float depth = float.PositiveInfinity;
            for (int axis = 0; axis < 3; axis++)
            {
                float inside = (local.extents[axis] * 0.85f - Mathf.Abs(d[axis])) * Mathf.Abs(scale[axis]);
                depth = Mathf.Min(depth, inside);
            }

            deepest = Mathf.Max(deepest, depth);
        }

        return deepest;
    }

    /// <summary>The deepest any vertex of the support forearm or hand sits inside the magazine, in metres (0 = clear).</summary>
    public static float SupportArmPenetration(ProceduralFirstPersonArms arms, Transform gun, List<Vector3> scratch)
    {
        List<Renderer> parts = MagazineRenderers(gun);
        if (parts.Count == 0)
            return 0f;
        SupportArmVertices(arms, scratch);
        float deepest = 0f;
        for (int i = 0; i < scratch.Count; i++)
            deepest = Mathf.Max(deepest, DepthInsideMagazine(parts, scratch[i]));
        return deepest;
    }
    private struct Sample
    {
        public float t;
        public float penetration;
    }

    private IEnumerator InspectAndMeasure(string weaponId, WeaponAttachment mag, List<Sample> samples)
    {
        Assert.IsTrue(service.SelectPrimary(service.Catalog.FindWeapon(weaponId)));
        Assert.IsTrue(service.SelectAttachments(weaponId, mag));
        yield return new WaitForSeconds(1.2f);
        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        var arms = Object.FindAnyObjectByType<ProceduralFirstPersonArms>();
        Assert.IsNotNull(weapon);
        Assert.IsNotNull(arms);
        weapon.SprintingInput = () => false;
        yield return new WaitForEndOfFrame();
        samples.Add(new Sample { t = -1f, penetration = SupportArmPenetration(arms, weapon.transform, new List<Vector3>()) });
        yield return null;
        Assert.IsTrue(weapon.TryInspect(), "the inspect starts");

        var scratch = new List<Vector3>();
        Assert.That(arms.UsesImportedModel, "the imported arm mesh is in use");
        while (weapon.IsInspecting)
        {
            yield return new WaitForEndOfFrame();
            samples.Add(new Sample { t = weapon.InspectProgress, penetration = SupportArmPenetration(arms, weapon.transform, scratch) });
            yield return null;
        }
    }

    private static readonly string[] Weapons = { "M4A1", "SCAR", "UMP", "DMRSniper", "LMG" };

    private static readonly WeaponAttachment[] Mags =
    {
        WeaponAttachment.None, WeaponAttachment.ExtendedMag, WeaponAttachment.FastMag, WeaponAttachment.DrumMag
    };

    [UnityTest]
    public IEnumerator SupportArm_StaysClearOfTheMagazine_ForEveryWeaponAndMagazine_DuringTheInspect()
    {
        yield return LoadRange();
        var failures = new List<string>();
        foreach (string weaponId in Weapons)
        {
            foreach (WeaponAttachment mag in Mags)
            {
                LoadoutWeaponEntry entry = service.Catalog.FindWeapon(weaponId);
                if (!WeaponAttachments.IsAllowed(entry.EffectiveConfig, mag) && mag != WeaponAttachment.None)
                    continue;

                var samples = new List<Sample>();
                yield return InspectAndMeasure(weaponId, mag, samples);
                Assert.That(samples.Count, Is.GreaterThan(20), weaponId);

                float deepest = 0f;
                float at = 0f;
                float rest = samples[0].penetration;
                foreach (Sample s in samples)
                {
                    if (s.t >= 0f && s.penetration > deepest)
                    {
                        deepest = s.penetration;
                        at = s.t;
                    }
                }

                string line = $"{weaponId} + {(mag == WeaponAttachment.None ? "standard mag" : mag.ToString())}: support arm inside the magazine by {rest * 100f:0.0} cm at rest, up to {deepest * 100f:0.0} cm during the inspect (worst at {at:0.00})";
                Report(line);
                if (deepest > MaxPenetration)
                    failures.Add(line);
            }
        }

        Assert.That(failures, Is.Empty, "the support arm passes through the magazine:\n" + string.Join("\n", failures));
    }
}
