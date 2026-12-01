using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// A smooth gloved hand riding on a hand bone of the third-person body. It owns a joint hierarchy (knuckle, middle and tip joint per finger and
/// three thumb joints) and one skinned mesh, and bends them from a single curl value, so the hand reads as one palm with fingers and a thumb
/// wrapped around whatever is held. Joint poses come from <see cref="GloveHandPose"/>, the geometry from <see cref="GloveHandMesh"/>.
/// </summary>
public sealed class GloveHandRig
{
    public const string RootName = "GloveHand";

    private readonly Transform handBone;
    private readonly bool right;
    private readonly float scale;
    private readonly Transform root;
    private readonly Transform[][] fingerJoints = new Transform[GloveHandPose.FingerCount][];
    private readonly Transform[] thumbJoints = new Transform[GloveHandPose.ThumbSegmentCount];
    private readonly SkinnedMeshRenderer skin;
    private readonly Mesh mesh;
    private Transform cuff;
    private Mesh cuffMesh;
    private float curl = -1f;

    public const string CuffName = "GloveCuff";

    public Transform Cuff => cuff;
    public bool IsRight => right;
    public float Curl => curl;
    public Transform Root => root;
    public SkinnedMeshRenderer Renderer => skin;
    public Mesh Mesh => mesh;

    public Transform FingerJoint(int finger, int joint) => fingerJoints[finger][joint];

    public Transform ThumbJoint(int segment) => thumbJoints[segment];

    private GloveHandRig(Transform hand, bool rightHand, float bodyScale, Material material, int layer)
    {
        handBone = hand;
        right = rightHand;
        scale = bodyScale;

        var rootObject = new GameObject(RootName + (right ? "R" : "L"));
        rootObject.layer = layer;
        root = rootObject.transform;
        root.SetParent(hand, false);

        var bones = new Transform[GloveHandMesh.BoneCount];
        bones[0] = hand;

        for (int f = 0; f < GloveHandPose.FingerCount; f++)
        {
            fingerJoints[f] = new Transform[GloveHandPose.PhalanxCount];
            Transform parent = hand;
            Vector3[] points = GloveHandPose.FingerPoints(f, 0f, right, scale);
            for (int p = 0; p < GloveHandPose.PhalanxCount; p++)
            {
                var joint = new GameObject("Glove" + FingerName(f) + (p + 1));
                joint.layer = layer;
                joint.transform.SetParent(parent, false);
                joint.transform.localPosition = p == 0 ? points[0] : new Vector3(0f, -GloveHandPose.PhalanxLength(f, p - 1) * scale, 0f);
                fingerJoints[f][p] = joint.transform;
                bones[GloveHandMesh.FingerBone(f, p)] = joint.transform;
                parent = joint.transform;
            }
        }

        Vector3[] thumbPoints = GloveHandPose.ThumbPoints(0f, right, scale);
        Transform thumbParent = hand;
        for (int s = 0; s < GloveHandPose.ThumbSegmentCount; s++)
        {
            var joint = new GameObject("GloveThumb" + (s + 1));
            joint.layer = layer;
            joint.transform.SetParent(thumbParent, false);
            joint.transform.localPosition = s == 0 ? thumbPoints[0] : new Vector3(0f, -GloveHandPose.ThumbSegmentLength(s - 1) * scale, 0f);
            thumbJoints[s] = joint.transform;
            bones[GloveHandMesh.ThumbBone(s)] = joint.transform;
            thumbParent = joint.transform;
        }

        SetCurl(0f);

        mesh = GloveHandMesh.Build(right, scale);
        var bindPoses = new Matrix4x4[bones.Length];
        for (int i = 0; i < bones.Length; i++)
            bindPoses[i] = bones[i].worldToLocalMatrix * hand.localToWorldMatrix;
        mesh.bindposes = bindPoses;

        skin = rootObject.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh = mesh;
        skin.bones = bones;
        skin.rootBone = hand;
        skin.quality = SkinQuality.Bone1;
        skin.sharedMaterial = material;
        skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        skin.receiveShadows = true;
        skin.updateWhenOffscreen = false;
        skin.localBounds = new Bounds(new Vector3(0f, -0.07f, 0f) * scale, new Vector3(0.22f, 0.32f, 0.22f) * scale);

        if (hand.parent != null)
            CreateCuff(hand, material, layer);
    }

    private void CreateCuff(Transform hand, Material material, int layer)
    {
        Transform forearm = hand.parent;
        Vector3 toForearm = forearm.position - hand.position;
        if (toForearm.sqrMagnitude < 1e-8f)
            return;

        var cuffObject = new GameObject(CuffName + (right ? "R" : "L"));
        cuffObject.layer = layer;
        Transform t = cuffObject.transform;
        t.SetPositionAndRotation(hand.position, Quaternion.FromToRotation(Vector3.up, toForearm.normalized));
        t.SetParent(forearm, true);
        cuffMesh = GloveHandMesh.BuildCuff(scale);
        cuffObject.AddComponent<MeshFilter>().sharedMesh = cuffMesh;
        var renderer = cuffObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        cuff = t;
    }

    /// <summary>Creates a glove on <paramref name="hand"/> (a body's hand bone) for a body of scale <paramref name="scale"/>.</summary>
    public static GloveHandRig Create(Transform hand, bool right, float scale, Material material, int layer)
    {
        if (hand == null)
            return null;
        return new GloveHandRig(hand, right, Mathf.Max(scale, 0.01f), material, layer);
    }

    public static string FingerName(int finger)
    {
        switch (finger)
        {
            case GloveHandPose.IndexFinger:
                return "Index";
            case GloveHandPose.MiddleFinger:
                return "Middle";
            case GloveHandPose.RingFinger:
                return "Ring";
            default:
                return "Little";
        }
    }

    /// <summary>Colour of the glove for a character look (the downloaded looks all wear dark gloves).</summary>
    public static Color GloveColor(string lookId)
    {
        if (lookId == CharacterLooks.Ghillie)
            return new Color(0.10f, 0.09f, 0.07f);
        return new Color(0.045f, 0.045f, 0.05f);
    }

    /// <summary>Creates the glove material (a plain lit colour, so it never inherits a weapon or suit texture).</summary>
    public static Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Diffuse");
        var material = new Material(shader) { name = "GloveMaterial", color = color };
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", 0.12f);
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", 0f);
        return material;
    }

    /// <summary>Bends the hand: 0 is an open hand, 1 a hand closed around a grip.</summary>
    public void SetCurl(float value)
    {
        value = Mathf.Clamp01(value);
        if (Mathf.Approximately(value, curl))
            return;
        curl = value;
        for (int f = 0; f < GloveHandPose.FingerCount; f++)
        {
            for (int p = 0; p < GloveHandPose.PhalanxCount; p++)
                fingerJoints[f][p].localRotation = GloveHandPose.JointRotation(f, p, value, right);
        }

        Quaternion[] thumb = GloveHandPose.ThumbRotations(value, right);
        for (int s = 0; s < GloveHandPose.ThumbSegmentCount; s++)
            thumbJoints[s].localRotation = thumb[s];
    }

    public void Destroy()
    {
        if (root != null)
            DestroyObject(root.gameObject);
        if (mesh != null)
            DestroyObject(mesh);
        if (cuff != null)
            DestroyObject(cuff.gameObject);
        if (cuffMesh != null)
            DestroyObject(cuffMesh);
    }

    private static void DestroyObject(Object obj)
    {
        if (Application.isPlaying)
            Object.Destroy(obj);
        else
            Object.DestroyImmediate(obj);
    }
}
