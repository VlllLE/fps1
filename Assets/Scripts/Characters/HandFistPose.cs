using UnityEngine;

/// <summary>
/// Closed-fist pose for the imported hands. The Blender hand is one rigid skinned piece (open fingers, palm toward local +Z, fingers along -Y),
/// so the pose is baked into a blend shape: every finger is bent about its knuckle, middle and tip joints with a small linear-blend skin on
/// the vertices, and the thumb folds across. Positions are in hand-local space at <see cref="DesignScale"/>.
/// </summary>
public static class HandFistPose
{
    public const string ShapeName = "KnifeFist";
    /// <summary>Arm scale the joint positions below were measured at.</summary>
    public const float DesignScale = 1.3f;

    public sealed class FingerCurl
    {
        public float xMin, xMax;
        public float mcp, pip, dip;

        public FingerCurl(float xMin, float xMax, float mcp, float pip, float dip)
        {
            this.xMin = xMin;
            this.xMax = xMax;
            this.mcp = mcp;
            this.pip = pip;
            this.dip = dip;
        }
    }

    /// <summary>Joint chain (z, y) shared by the four fingers: knuckle, first and second finger joint, tip.</summary>
    public static Vector2[] Joints = { new Vector2(0.010f, -0.125f), new Vector2(0.040f, -0.165f), new Vector2(0.065f, -0.180f), new Vector2(0.092f, -0.157f) };

    public static FingerCurl[] Fingers =
    {
        new FingerCurl(-0.080f, -0.040f, 55f, 60f, 10f),
        new FingerCurl(-0.040f, -0.010f, 55f, 60f, 10f),
        new FingerCurl(-0.010f, 0.026f, 55f, 60f, 10f),
        new FingerCurl(0.026f, 0.066f, 70f, 40f, 10f),
    };

    public static float ThumbMinX = 0.066f;
    public static Vector2 ThumbPivot = new Vector2(0.03f, -0.09f);
    public static float ThumbCurl = 35f;

    private static float Smooth(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    private static Vector2 Rotate(Vector2 point, Vector2 pivot, float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(a);
        float s = Mathf.Sin(a);
        Vector2 d = point - pivot;
        return pivot + new Vector2(d.x * c - d.y * s, d.x * s + d.y * c);
    }

    private static Vector2 RotateVector(Vector2 v, float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(a);
        float s = Mathf.Sin(a);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }

    /// <summary>Position along the finger chain: 0 at the knuckle, 1 at the first joint, 2 at the second, 3 at the tip (negative above the knuckle).</summary>
    private static float ChainParameter(Vector2 p)
    {
        float best = float.MaxValue;
        float bestS = 0f;
        for (int i = 0; i < Joints.Length - 1; i++)
        {
            Vector2 a = Joints[i];
            Vector2 b = Joints[i + 1];
            Vector2 ab = b - a;
            float t = Vector2.Dot(p - a, ab) / ab.sqrMagnitude;
            float clamped = i == 0 ? Mathf.Min(t, 1f) : Mathf.Clamp01(t);
            if (i == Joints.Length - 2)
                clamped = Mathf.Max(clamped, 0f);
            float d = (a + ab * clamped - p).sqrMagnitude;
            if (d < best)
            {
                best = d;
                bestS = i + clamped;
            }
        }

        return bestS;
    }

    /// <summary>
    /// Offsets (in hand-local units at <see cref="DesignScale"/>) that bend the fingers of one hand. <paramref name="handLocal"/> are the rest vertices
    /// relative to the hand bone and <paramref name="mask"/> says which belong to the hand. Fingers curl toward +Z.
    /// </summary>
    public static void ComputeDeltas(Vector3[] handLocal, Vector3[] normals, bool[] mask, Vector3[] deltaVertices, Vector3[] deltaNormals)
    {
        for (int i = 0; i < handLocal.Length; i++)
        {
            deltaVertices[i] = Vector3.zero;
            deltaNormals[i] = Vector3.zero;
            if (!mask[i])
                continue;

            Vector3 p = handLocal[i];
            Vector3 n = normals[i];
            Vector2 yz = new Vector2(p.z, p.y);
            Vector2 nyz = new Vector2(n.z, n.y);

            if (p.x >= ThumbMinX)
            {
                if (Mathf.Abs(ThumbCurl) < 1e-3f)
                    continue;
                Vector2 moved = Rotate(yz, ThumbPivot, ThumbCurl);
                Vector2 movedN = RotateVector(nyz, ThumbCurl);
                deltaVertices[i] = new Vector3(0f, moved.y - p.y, moved.x - p.z);
                deltaNormals[i] = new Vector3(0f, movedN.y - n.y, movedN.x - n.z);
                continue;
            }

            FingerCurl finger = null;
            for (int f = 0; f < Fingers.Length; f++)
            {
                if (p.x >= Fingers[f].xMin && p.x < Fingers[f].xMax)
                {
                    finger = Fingers[f];
                    break;
                }
            }

            if (finger == null)
                continue;

            float s = ChainParameter(yz);
            float ws0 = Smooth(-0.2f, 0.2f, s);
            float ws1 = Smooth(0.8f, 1.2f, s);
            float ws2 = Smooth(1.8f, 2.2f, s);
            float w1 = ws0 - ws1;
            float w2 = ws1 - ws2;
            float w3 = ws2;
            if (ws0 <= 0f)
                continue;

            Vector2 j0 = Joints[0];
            Vector2 j1 = Joints[1];
            Vector2 j2 = Joints[2];

            Vector2 t1 = Rotate(yz, j0, finger.mcp);
            Vector2 t2 = Rotate(Rotate(yz, j1, finger.pip), j0, finger.mcp);
            Vector2 t3 = Rotate(Rotate(Rotate(yz, j2, finger.dip), j1, finger.pip), j0, finger.mcp);
            Vector2 blended = yz * (1f - ws0) + t1 * w1 + t2 * w2 + t3 * w3;

            Vector2 n1 = RotateVector(nyz, finger.mcp);
            Vector2 n2 = RotateVector(RotateVector(nyz, finger.pip), finger.mcp);
            Vector2 n3 = RotateVector(RotateVector(RotateVector(nyz, finger.dip), finger.pip), finger.mcp);
            Vector2 blendedN = nyz * (1f - ws0) + n1 * w1 + n2 * w2 + n3 * w3;

            deltaVertices[i] = new Vector3(0f, blended.y - p.y, blended.x - p.z);
            deltaNormals[i] = new Vector3(0f, blendedN.y - n.y, blendedN.x - n.z);
        }
    }

    /// <summary>Adds (or replaces) the <see cref="ShapeName"/> blend shape on <paramref name="mesh"/> for the vertices dominantly skinned to <paramref name="handBoneIndex"/>.</summary>
    public static bool AddBlendShape(Mesh mesh, int handBoneIndex, Vector3 handRestPosition, float scale)
    {
        if (mesh == null)
            return false;

        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = mesh.normals;
        BoneWeight[] weights = mesh.boneWeights;
        if (normals.Length != vertices.Length || weights.Length != vertices.Length)
            return false;

        int shape = mesh.GetBlendShapeIndex(ShapeName);
        if (shape >= 0)
            mesh.ClearBlendShapes();

        float inverse = DesignScale / Mathf.Max(0.01f, scale);
        var local = new Vector3[vertices.Length];
        var mask = new bool[vertices.Length];
        bool any = false;
        for (int i = 0; i < vertices.Length; i++)
        {
            local[i] = (vertices[i] - handRestPosition) * inverse;
            mask[i] = weights[i].boneIndex0 == handBoneIndex && weights[i].weight0 > 0.5f;
            any |= mask[i];
        }

        if (!any)
            return false;

        var dv = new Vector3[vertices.Length];
        var dn = new Vector3[vertices.Length];
        ComputeDeltas(local, normals, mask, dv, dn);
        float back = 1f / inverse;
        for (int i = 0; i < dv.Length; i++)
            dv[i] *= back;

        mesh.AddBlendShapeFrame(ShapeName, 100f, dv, dn, new Vector3[vertices.Length]);
        return true;
    }
}
