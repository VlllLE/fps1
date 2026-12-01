using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the single skinned mesh of a gloved hand: a rounded palm and cuff, four fingers of three smooth tapered capsules and a thumb of three,
/// every vertex rigidly weighted to the joint that carries its segment. Rounded ends overlap at the joints, so a bent finger stays one smooth
/// shape. Bone order: 0 hand, then index/middle/ring/little with three phalanges each (1-12), then the thumb (13-15).
/// </summary>
public static class GloveHandMesh
{
    public const int BoneCount = 1 + GloveHandPose.FingerCount * GloveHandPose.PhalanxCount + GloveHandPose.ThumbSegmentCount;
    public const int ThumbFirstBone = 1 + GloveHandPose.FingerCount * GloveHandPose.PhalanxCount;
    public const int RingSides = 12;
    public const int CapRings = 4;
    private const int PalmGrid = 7;

    public static int FingerBone(int finger, int phalanx) => 1 + finger * GloveHandPose.PhalanxCount + phalanx;

    public static int ThumbBone(int segment) => ThumbFirstBone + segment;

    private sealed class Builder
    {
        public readonly List<Vector3> vertices = new List<Vector3>();
        public readonly List<Vector3> normals = new List<Vector3>();
        public readonly List<BoneWeight> weights = new List<BoneWeight>();
        public readonly List<int> triangles = new List<int>();
        public bool flip;

        public void AddTriangle(int a, int b, int c)
        {
            triangles.Add(a);
            if (flip)
            {
                triangles.Add(c);
                triangles.Add(b);
            }
            else
            {
                triangles.Add(b);
                triangles.Add(c);
            }
        }

        public int AddVertex(Vector3 position, Vector3 normal, int bone)
        {
            vertices.Add(position);
            normals.Add(normal.normalized);
            weights.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1f });
            return vertices.Count - 1;
        }
    }

    /// <summary>Builds the hand mesh in the hand bone's frame, open pose, for a body of scale <paramref name="scale"/>.</summary>
    public static Mesh Build(bool right, float scale)
    {
        var b = new Builder { flip = !right };

        AddPalm(b, right, scale);
        b.flip = false;

        for (int f = 0; f < GloveHandPose.FingerCount; f++)
        {
            Vector3[] pts = GloveHandPose.FingerPoints(f, 0f, right, scale);
            for (int p = 0; p < GloveHandPose.PhalanxCount; p++)
            {
                AddCapsule(b, pts[p], GloveHandPose.PhalanxRadiusAtStart(f, p) * scale, pts[p + 1], GloveHandPose.PhalanxRadiusAtEnd(f, p) * scale, FingerBone(f, p));
            }
        }

        Vector3[] thumb = GloveHandPose.ThumbPoints(0f, right, scale);
        for (int s = 0; s < GloveHandPose.ThumbSegmentCount; s++)
        {
            AddCapsule(b, thumb[s], GloveHandPose.ThumbRadiusAtStart(s) * scale, thumb[s + 1], GloveHandPose.ThumbRadiusAtEnd(s) * scale, ThumbBone(s));
        }

        var mesh = new Mesh { name = right ? "GloveHandR" : "GloveHandL" };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(b.vertices);
        mesh.SetNormals(b.normals);
        mesh.SetTriangles(b.triangles, 0);
        mesh.boneWeights = b.weights.ToArray();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>Signed volume of a closed mesh (positive when its triangles face outwards).</summary>
    public static float SignedVolume(Mesh mesh)
    {
        Vector3[] v = mesh.vertices;
        int[] t = mesh.triangles;
        float volume = 0f;
        for (int i = 0; i < t.Length; i += 3)
            volume += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]])) / 6f;
        return volume;
    }

    private static void AddPalm(Builder b, bool right, float scale)
    {
        Vector3 half = GloveHandPose.PalmHalfExtents;
        float corner = GloveHandPose.PalmCorner;
        Vector3 inner = half - Vector3.one * corner;
        float top = GloveHandPose.PalmCenter.y + half.y;
        float bottom = GloveHandPose.PalmCenter.y - half.y;

        for (int face = 0; face < 6; face++)
        {
            int axis = face / 2;
            float sign = (face % 2 == 0) ? 1f : -1f;
            int ua = (axis + 1) % 3;
            int va = (axis + 2) % 3;
            int start = b.vertices.Count;
            for (int i = 0; i <= PalmGrid; i++)
            {
                for (int j = 0; j <= PalmGrid; j++)
                {
                    Vector3 q = Vector3.zero;
                    q[axis] = sign * half[axis];
                    q[ua] = Mathf.Lerp(-half[ua], half[ua], i / (float)PalmGrid);
                    q[va] = Mathf.Lerp(-half[va], half[va], j / (float)PalmGrid);
                    Vector3 clamped = new Vector3(Mathf.Clamp(q.x, -inner.x, inner.x), Mathf.Clamp(q.y, -inner.y, inner.y), Mathf.Clamp(q.z, -inner.z, inner.z));
                    Vector3 n = (q - clamped).normalized;
                    Vector3 p = clamped + n * corner;
                    float along = Mathf.InverseLerp(bottom, top, GloveHandPose.PalmCenter.y + p.y);
                    p.z *= Mathf.Lerp(1f, GloveHandPose.PalmWristNarrowing, along);
                    p += GloveHandPose.PalmCenter;
                    Vector3 position = (GloveHandPose.Mirror(p, right) + GloveHandPose.Mirror(GloveHandPose.RigShift, right)) * scale;
                    b.AddVertex(position, GloveHandPose.Mirror(n, right), 0);
                }
            }

            bool reverse = sign > 0f;
            for (int i = 0; i < PalmGrid; i++)
            {
                for (int j = 0; j < PalmGrid; j++)
                {
                    int a = start + i * (PalmGrid + 1) + j;
                    int bb = start + i * (PalmGrid + 1) + j + 1;
                    int c = start + (i + 1) * (PalmGrid + 1) + j;
                    int d = start + (i + 1) * (PalmGrid + 1) + j + 1;
                    if (reverse)
                    {
                        b.AddTriangle(a, c, bb);
                        b.AddTriangle(bb, c, d);
                    }
                    else
                    {
                        b.AddTriangle(a, bb, c);
                        b.AddTriangle(bb, d, c);
                    }
                }
            }
        }
    }

    /// <summary>
    /// A short wrist tube along +Y that runs back up into the sleeve, rigid on the forearm. The sleeve cuff is open now the imported hand is
    /// collapsed, and without this the bare skin inside it shows as a pale patch next to the glove.
    /// </summary>
    public static Mesh BuildCuff(float scale)
    {
        var b = new Builder();
        const int rings = 4;
        float[] heights = { -0.01f, 0.004f, 0.04f, GloveHandPose.CuffLength };
        float[] widen = { 0.82f, 1f, 1f, 1f };
        int first = 0;
        for (int i = 0; i < rings; i++)
        {
            for (int s = 0; s < RingSides; s++)
            {
                float theta = s * Mathf.PI * 2f / RingSides;
                float cos = Mathf.Cos(theta);
                float sin = Mathf.Sin(theta);
                Vector3 p = new Vector3(cos * GloveHandPose.CuffRadius * widen[i], heights[i], sin * GloveHandPose.CuffRadius * widen[i]);
                b.AddVertex(p * scale, new Vector3(cos, 0f, sin), 0);
            }
        }

        for (int i = 0; i < rings - 1; i++)
        {
            for (int s = 0; s < RingSides; s++)
            {
                int s1 = (s + 1) % RingSides;
                int a = first + i * RingSides + s;
                int bb = first + i * RingSides + s1;
                int c = first + (i + 1) * RingSides + s;
                int d = first + (i + 1) * RingSides + s1;
                AddOutwardTriangle(b, a, bb, c);
                AddOutwardTriangle(b, bb, d, c);
            }
        }

        var mesh = new Mesh { name = "GloveCuff" };
        mesh.SetVertices(b.vertices);
        mesh.SetNormals(b.normals);
        mesh.SetTriangles(b.triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddOutwardTriangle(Builder b, int a, int bb, int c)
    {
        Vector3 geometric = Vector3.Cross(b.vertices[bb] - b.vertices[a], b.vertices[c] - b.vertices[a]);
        Vector3 outward = b.normals[a] + b.normals[bb] + b.normals[c];
        if (Vector3.Dot(geometric, outward) >= 0f)
        {
            b.triangles.Add(a);
            b.triangles.Add(bb);
            b.triangles.Add(c);
        }
        else
        {
            b.triangles.Add(a);
            b.triangles.Add(c);
            b.triangles.Add(bb);
        }
    }

    /// <summary>A tapered capsule from <paramref name="start"/> (radius r0) to <paramref name="end"/> (radius r1) with round ends.</summary>
    private static void AddCapsule(Builder b, Vector3 start, float r0, Vector3 end, float r1, int bone)
    {
        Vector3 axis = end - start;
        float length = axis.magnitude;
        axis /= length;
        Vector3 reference = Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up;
        Vector3 u = Vector3.Cross(reference, axis).normalized;
        Vector3 v = Vector3.Cross(axis, u);
        // (u, v, axis) is right-handed only when u x v == axis; Cross(axis, u) = v gives u x v = axis.
        float slope = (r0 - r1) / Mathf.Max(length, 1e-5f);

        var ringCenters = new List<Vector3>();
        var ringRadii = new List<float>();
        var ringNormalAxis = new List<float>();
        var ringNormalRadial = new List<float>();

        for (int i = 0; i <= CapRings; i++)
        {
            float phi = i * 90f / CapRings * Mathf.Deg2Rad;
            ringCenters.Add(start - axis * (r0 * Mathf.Cos(phi)));
            ringRadii.Add(r0 * Mathf.Sin(phi));
            ringNormalAxis.Add(-Mathf.Cos(phi));
            ringNormalRadial.Add(Mathf.Sin(phi));
        }

        ringCenters.Add(end);
        ringRadii.Add(r1);
        ringNormalAxis.Add(slope);
        ringNormalRadial.Add(1f);

        for (int i = 1; i <= CapRings; i++)
        {
            float psi = i * 90f / CapRings * Mathf.Deg2Rad;
            ringCenters.Add(end + axis * (r1 * Mathf.Sin(psi)));
            ringRadii.Add(r1 * Mathf.Cos(psi));
            ringNormalAxis.Add(Mathf.Sin(psi));
            ringNormalRadial.Add(Mathf.Cos(psi));
        }

        int first = b.vertices.Count;
        int rings = ringCenters.Count;
        for (int i = 0; i < rings; i++)
        {
            for (int s = 0; s < RingSides; s++)
            {
                float theta = s * Mathf.PI * 2f / RingSides;
                Vector3 radial = u * Mathf.Cos(theta) + v * Mathf.Sin(theta);
                Vector3 position = ringCenters[i] + radial * ringRadii[i];
                Vector3 normal = radial * ringNormalRadial[i] + axis * ringNormalAxis[i];
                b.AddVertex(position, normal, bone);
            }
        }

        for (int i = 0; i < rings - 1; i++)
        {
            for (int s = 0; s < RingSides; s++)
            {
                int s1 = (s + 1) % RingSides;
                int a = first + i * RingSides + s;
                int bb = first + i * RingSides + s1;
                int c = first + (i + 1) * RingSides + s;
                int d = first + (i + 1) * RingSides + s1;
                b.AddTriangle(a, bb, c);
                b.AddTriangle(bb, d, c);
            }
        }
    }
}
