using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Finger curl for the imported third-person hands. The looks ship straight, open hands that are rigidly skinned to the hand bone, so
/// a gripped rifle or knife sat on flat fingers. The curl is baked into one multi-frame blend shape per hand: the part of the hand below
/// the knuckles is bent about a knuckle, a middle and a tip joint (a small linear-blend skin along the finger) towards the palm side.
/// Everything is measured from the hand's own vertices because the three looks disagree on hand size and offset.
/// </summary>
public static class HandFingerCurl
{
    public const string LeftShape = "FingerCurlL";
    public const string RightShape = "FingerCurlR";
    public const string LeftHideShape = "HandHideL";
    public const string RightHideShape = "HandHideR";

    /// <summary>Knuckle, middle and tip joint positions as a fraction of the hand length below the wrist.</summary>
    public static readonly float[] JointFractions = { 0.50f, 0.70f, 0.86f };

    /// <summary>Bend of the three joints (degrees) at a full curl.</summary>
    public static readonly float[] FullCurlDegrees = { 72f, 68f, 34f };

    /// <summary>Weights of the blend shape frames; each frame stores the deformation at that fraction of a full curl.</summary>
    public static readonly float[] FrameFractions = { 0.25f, 0.5f, 0.75f, 1f };

    /// <summary>Hand-local measurements of one imported hand (unscaled metres, relative to the hand bone's rest position).</summary>
    public struct HandGeometry
    {
        public bool valid;
        public float length;
        public float fingerX;
        public float top;
    }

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

    /// <summary>Measures a hand from every mesh vertex dominantly skinned to <paramref name="hand"/>. Positions are body space, unscaled.</summary>
    public static HandGeometry Analyse(IList<Vector3[]> positions, IList<BoneWeight[]> weights, HumanoidBone hand, Vector3 handRest)
    {
        var g = new HandGeometry();
        float bottom = float.MaxValue;
        float top = float.MinValue;
        int count = 0;
        for (int m = 0; m < positions.Count; m++)
        {
            Vector3[] p = positions[m];
            BoneWeight[] w = weights[m];
            for (int i = 0; i < p.Length; i++)
            {
                if (w[i].boneIndex0 != (int)hand || w[i].weight0 <= 0.5f)
                    continue;
                float y = p[i].y - handRest.y;
                if (y < bottom)
                    bottom = y;
                if (y > top)
                    top = y;
                count++;
            }
        }

        if (count < 8 || bottom > -0.05f)
            return g;

        g.top = Mathf.Min(0f, top);
        g.length = -bottom;
        float tipLimit = bottom + g.length * 0.2f;
        float sum = 0f;
        int n = 0;
        for (int m = 0; m < positions.Count; m++)
        {
            Vector3[] p = positions[m];
            BoneWeight[] w = weights[m];
            for (int i = 0; i < p.Length; i++)
            {
                if (w[i].boneIndex0 != (int)hand || w[i].weight0 <= 0.5f)
                    continue;
                if (p[i].y - handRest.y > tipLimit)
                    continue;
                sum += p[i].x - handRest.x;
                n++;
            }
        }

        if (n == 0)
            return g;
        g.fingerX = sum / n;
        g.valid = true;
        return g;
    }

    /// <summary>
    /// Offsets that curl the fingers of one hand by <paramref name="fraction"/> of a full curl. <paramref name="local"/> are the vertices
    /// relative to the hand bone's rest position (unscaled) and <paramref name="mask"/> says which belong to the hand.
    /// The fingers bend towards the palm side: -X for the right hand, +X for the left hand.
    /// </summary>
    public static bool ComputeDeltas(HandGeometry g, bool right, float fraction, Vector3[] local, Vector3[] normals, bool[] mask, Vector3[] dv, Vector3[] dn)
    {
        bool any = false;
        float sign = right ? -1f : 1f;
        float j0y = -g.length * JointFractions[0];
        float j1y = -g.length * JointFractions[1];
        float j2y = -g.length * JointFractions[2];
        Vector2 j0 = new Vector2(g.fingerX, j0y);
        Vector2 j1 = new Vector2(g.fingerX, j1y);
        Vector2 j2 = new Vector2(g.fingerX, j2y);
        float a0 = sign * FullCurlDegrees[0] * fraction;
        float a1 = sign * FullCurlDegrees[1] * fraction;
        float a2 = sign * FullCurlDegrees[2] * fraction;
        float hw0 = 0.25f * (j0y - j1y);
        float hw1 = 0.25f * Mathf.Min(j0y - j1y, j1y - j2y);
        float hw2 = 0.25f * (j1y - j2y);

        for (int i = 0; i < local.Length; i++)
        {
            dv[i] = Vector3.zero;
            dn[i] = Vector3.zero;
            if (!mask[i])
                continue;

            Vector3 p = local[i];
            Vector2 xy = new Vector2(p.x, p.y);
            Vector2 nxy = new Vector2(normals[i].x, normals[i].y);

            float ws0 = Smooth(j0y + hw0, j0y - hw0, p.y);
            if (ws0 <= 0f)
                continue;
            float ws1 = Smooth(j1y + hw1, j1y - hw1, p.y);
            float ws2 = Smooth(j2y + hw2, j2y - hw2, p.y);
            float w1 = ws0 - ws1;
            float w2 = ws1 - ws2;
            float w3 = ws2;

            Vector2 t1 = Rotate(xy, j0, a0);
            Vector2 t2 = Rotate(Rotate(xy, j1, a1), j0, a0);
            Vector2 t3 = Rotate(Rotate(Rotate(xy, j2, a2), j1, a1), j0, a0);
            Vector2 blended = xy * (1f - ws0) + t1 * w1 + t2 * w2 + t3 * w3;

            Vector2 n1 = RotateVector(nxy, a0);
            Vector2 n2 = RotateVector(RotateVector(nxy, a1), a0);
            Vector2 n3 = RotateVector(RotateVector(RotateVector(nxy, a2), a1), a0);
            Vector2 blendedN = nxy * (1f - ws0) + n1 * w1 + n2 * w2 + n3 * w3;

            dv[i] = new Vector3(blended.x - p.x, blended.y - p.y, 0f);
            dn[i] = new Vector3(blendedN.x - normals[i].x, blendedN.y - normals[i].y, 0f);
            any = true;
        }

        return any;
    }

    /// <summary>
    /// Adds the curl blend shape of one hand to <paramref name="mesh"/>. <paramref name="handBoneSkinIndex"/> is the hand's index in the
    /// mesh's own bone list, <paramref name="handRest"/> its rest position in mesh space and <paramref name="scale"/> the body scale the
    /// geometry in <paramref name="g"/> was measured without. Returns the shape index or -1 when the mesh has no finger vertices.
    /// </summary>
    public static int AddBlendShape(Mesh mesh, int handBoneSkinIndex, Vector3 handRest, float scale, HandGeometry g, bool right)
    {
        if (mesh == null || !g.valid || scale <= 1e-4f)
            return -1;

        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = mesh.normals;
        BoneWeight[] weights = mesh.boneWeights;
        if (normals.Length != vertices.Length || weights.Length != vertices.Length)
            return -1;

        var local = new Vector3[vertices.Length];
        var mask = new bool[vertices.Length];
        bool anyMasked = false;
        for (int i = 0; i < vertices.Length; i++)
        {
            local[i] = (vertices[i] - handRest) / scale;
            mask[i] = weights[i].boneIndex0 == handBoneSkinIndex && weights[i].weight0 > 0.5f;
            anyMasked |= mask[i];
        }

        if (!anyMasked)
            return -1;

        string shape = right ? RightShape : LeftShape;
        var dv = new Vector3[vertices.Length];
        var dn = new Vector3[vertices.Length];
        var tangents = new Vector3[vertices.Length];
        for (int f = 0; f < FrameFractions.Length; f++)
        {
            if (!ComputeDeltas(g, right, FrameFractions[f], local, normals, mask, dv, dn))
                return -1;
            var scaled = new Vector3[dv.Length];
            for (int i = 0; i < dv.Length; i++)
                scaled[i] = dv[i] * scale;
            mesh.AddBlendShapeFrame(shape, FrameFractions[f] * 100f, scaled, dn, tangents);
        }

        return mesh.GetBlendShapeIndex(shape);
    }

    /// <summary>
    /// A vertex skinned only to the hand and forearm bones lands on the wrist wherever the elbow is bent when it is collapsed to the wrist's rest
    /// position; a vertex that also follows another bone would be dragged away from it.
    /// </summary>
    private static bool OnlyHandOrForearm(BoneWeight w, int hand, int forearm)
    {
        return Allowed(w.boneIndex0, w.weight0, hand, forearm)
            && Allowed(w.boneIndex1, w.weight1, hand, forearm)
            && Allowed(w.boneIndex2, w.weight2, hand, forearm)
            && Allowed(w.boneIndex3, w.weight3, hand, forearm);
    }

    private static bool Allowed(int bone, float weight, int hand, int forearm)
    {
        return weight <= 1e-4f || bone == hand || bone == forearm;
    }

    /// <summary>
    /// Adds a one-frame blend shape that collapses every vertex of the imported hand to the hand bone's origin, so a replacement hand can take
    /// its place (full weight hides the hand). Returns the shape index or -1 when the mesh has no vertices of that hand.
    /// </summary>
    public static int AddHideShape(Mesh mesh, int handBoneSkinIndex, int forearmBoneSkinIndex, Vector3 handRest, bool right)
    {
        if (mesh == null)
            return -1;

        Vector3[] vertices = mesh.vertices;
        BoneWeight[] weights = mesh.boneWeights;
        if (weights.Length != vertices.Length)
            return -1;

        var dv = new Vector3[vertices.Length];
        bool any = false;
        for (int i = 0; i < vertices.Length; i++)
        {
            BoneWeight w = weights[i];
            float handWeight = (w.boneIndex0 == handBoneSkinIndex ? w.weight0 : 0f) + (w.boneIndex1 == handBoneSkinIndex ? w.weight1 : 0f)
                + (w.boneIndex2 == handBoneSkinIndex ? w.weight2 : 0f) + (w.boneIndex3 == handBoneSkinIndex ? w.weight3 : 0f);
            if (handWeight < 0.5f - 1e-3f)
                continue;
            if (!OnlyHandOrForearm(w, handBoneSkinIndex, forearmBoneSkinIndex))
                continue;
            dv[i] = handRest - vertices[i];
            any = true;
        }

        if (!any)
            return -1;

        string shape = right ? RightHideShape : LeftHideShape;
        mesh.AddBlendShapeFrame(shape, 100f, dv, new Vector3[vertices.Length], new Vector3[vertices.Length]);
        return mesh.GetBlendShapeIndex(shape);
    }
}
