using UnityEngine;

/// <summary>
/// Shape and pose of the smooth gloved hand that replaces the blocky imported hands of the third-person body. All numbers are metres of an
/// unscaled body, in the hand bone's frame: fingers along -Y, the palm facing -X for the right hand (+X for the left, which is the mirror image),
/// the thumb on +Z. One curl value (0 = flat, 1 = closed around a grip) bends every joint towards the palm side; it is the same value that
/// drove the imported hand's curl blend shape (<see cref="HumanoidAnimator.GetFingerCurl"/>).
/// </summary>
public static class GloveHandPose
{
    public const int FingerCount = 4;
    public const int PhalanxCount = 3;
    public const int ThumbSegmentCount = 3;

    public const int IndexFinger = 0;
    public const int MiddleFinger = 1;
    public const int RingFinger = 2;
    public const int LittleFinger = 3;

    /// <summary>Offset of the whole hand rig from the hand bone: the imported palm sat a little behind the bone, and grips are aimed at the bone.</summary>
    public static readonly Vector3 RigShift = new Vector3(0f, 0f, 0f);

    /// <summary>Palm slab: centre, half extents and corner radius; the wrist end is narrower than the knuckle end.</summary>
    public static readonly Vector3 PalmCenter = new Vector3(0.008f, -0.041f, 0f);
    public static readonly Vector3 PalmHalfExtents = new Vector3(0.020f, 0.053f, 0.043f);
    public const float PalmCorner = 0.0175f;
    public const float PalmWristNarrowing = 0.74f;
    public const float CuffLength = 0.09f;
    public const float CuffRadius = 0.042f;

    /// <summary>Palm face in the right hand's frame (the front surface of the palm slab).</summary>
    public static float PalmFrontX => PalmCenter.x - PalmHalfExtents.x;

    private static readonly float[] KnuckleZ = { 0.031f, 0.0105f, -0.0105f, -0.030f };
    private static readonly float[] KnuckleY = { -0.092f, -0.094f, -0.092f, -0.088f };
    private const float KnuckleX = 0.003f;

    private static readonly float[][] Lengths =
    {
        new[] { 0.045f, 0.028f, 0.024f },
        new[] { 0.049f, 0.031f, 0.025f },
        new[] { 0.045f, 0.029f, 0.024f },
        new[] { 0.036f, 0.022f, 0.020f },
    };

    private static readonly float[] FingerRadius = { 1.0f, 1.04f, 1.0f, 0.88f };

    private static readonly float[] PhalanxRadiusStart = { 0.0115f, 0.0105f, 0.0098f };
    private static readonly float[] PhalanxRadiusEnd = { 0.0105f, 0.0098f, 0.0090f };

    /// <summary>Joint bend (degrees) of each finger at curl 1: knuckle, middle joint and tip joint. Solved so the fingertips wrap the karambit handle without sinking into it.</summary>
    private static readonly float[][] WrapDegrees =
    {
        new[] { 65f, 85f, 40f },
        new[] { 70f, 92f, 40f },
        new[] { 65f, 85f, 40f },
        new[] { 55f, 68f, 30f },
    };

    /// <summary>Natural bend of an open hand: fingers are never ruler-straight (knuckle, middle joint, tip joint).</summary>
    private static readonly float[] RestDegrees = { 8f, 14f, 8f };

    private static readonly float[] ThumbLengths = { 0.040f, 0.033f, 0.027f };
    private static readonly float[] ThumbRadiusStart = { 0.0135f, 0.0120f, 0.0110f };
    private static readonly float[] ThumbRadiusEnd = { 0.0120f, 0.0110f, 0.0100f };
    private static readonly Vector3 ThumbBase = new Vector3(-0.002f, -0.032f, 0.034f);

    private static readonly Vector3[] ThumbOpenDirections =
    {
        new Vector3(-0.15f, -0.70f, 0.70f),
        new Vector3(-0.10f, -0.75f, 0.65f),
        new Vector3(-0.05f, -0.80f, 0.60f),
    };

    private static readonly Vector3[] ThumbWrapDirections =
    {
        new Vector3(-0.62f, -0.55f, -0.30f),
        new Vector3(-0.20f, -0.02f, -0.98f),
        new Vector3(-0.25f, -0.02f, -0.97f),
    };

    /// <summary>Mirrors a right-hand rig-frame vector for the left hand.</summary>
    public static Vector3 Mirror(Vector3 v, bool right)
    {
        return right ? v : new Vector3(-v.x, v.y, v.z);
    }

    /// <summary>+1 / -1: sign of the hand-local X axis on the palm side (right hand -1).</summary>
    public static float PalmSide(bool right)
    {
        return right ? -1f : 1f;
    }

    public static float FingerRadiusScale(int finger) => FingerRadius[finger];

    public static float PhalanxRadiusAtStart(int finger, int phalanx) => PhalanxRadiusStart[phalanx] * FingerRadius[finger];

    public static float PhalanxRadiusAtEnd(int finger, int phalanx) => PhalanxRadiusEnd[phalanx] * FingerRadius[finger];

    public static float PhalanxLength(int finger, int phalanx) => Lengths[finger][phalanx];

    /// <summary>Knuckle joint of a finger in the right-hand rig frame (before <see cref="RigShift"/>).</summary>
    public static Vector3 Knuckle(int finger)
    {
        return new Vector3(KnuckleX, KnuckleY[finger], KnuckleZ[finger]);
    }

    /// <summary>Bend (degrees) of one finger joint at <paramref name="curl"/> (0 to 1); joints bend by the same fraction of their wrap angle.</summary>
    public static float JointDegrees(int finger, int joint, float curl)
    {
        return Mathf.Lerp(RestDegrees[joint], WrapDegrees[finger][joint], Mathf.Clamp01(curl));
    }

    /// <summary>Wrap angle of a joint at a full curl.</summary>
    public static float WrapAngle(int finger, int joint) => WrapDegrees[finger][joint];

    /// <summary>
    /// Joint positions of a finger (knuckle, middle joint, tip joint, fingertip) in the hand bone's frame for the given hand,
    /// bent by <paramref name="curl"/> and with the rig shift applied. <paramref name="scale"/> is the body scale.
    /// </summary>
    public static Vector3[] FingerPoints(int finger, float curl, bool right, float scale = 1f)
    {
        var points = new Vector3[PhalanxCount + 1];
        Vector3 p = Knuckle(finger);
        points[0] = p;
        float cumulative = 0f;
        for (int i = 0; i < PhalanxCount; i++)
        {
            cumulative += JointDegrees(finger, i, curl) * Mathf.Deg2Rad;
            var direction = new Vector3(-Mathf.Sin(cumulative), -Mathf.Cos(cumulative), 0f);
            p += direction * Lengths[finger][i];
            points[i + 1] = p;
        }

        for (int i = 0; i < points.Length; i++)
            points[i] = (Mirror(points[i], right) + Mirror(RigShift, right)) * scale;
        return points;
    }

    /// <summary>Thumb joints (base, two joints, tip) in the hand bone's frame, blended between the open and the wrapped pose.</summary>
    public static Vector3[] ThumbPoints(float curl, bool right, float scale = 1f)
    {
        float t = ThumbBlend(curl);
        var points = new Vector3[ThumbSegmentCount + 1];
        Vector3 p = ThumbBase;
        points[0] = p;
        for (int i = 0; i < ThumbSegmentCount; i++)
        {
            p += ThumbDirection(i, t) * ThumbLengths[i];
            points[i + 1] = p;
        }

        for (int i = 0; i < points.Length; i++)
            points[i] = (Mirror(points[i], right) + Mirror(RigShift, right)) * scale;
        return points;
    }

    /// <summary>The thumb only starts to close once the fingers are mostly closed.</summary>
    public static float ThumbBlend(float curl)
    {
        float t = Mathf.Clamp01((curl - 0.2f) / 0.7f);
        return t * t * (3f - 2f * t);
    }

    /// <summary>Right-hand rig-frame direction of a thumb segment at blend <paramref name="t"/> (0 = open, 1 = wrapped).</summary>
    public static Vector3 ThumbDirection(int segment, float t)
    {
        Vector3 open = ThumbOpenDirections[segment].normalized;
        Vector3 wrap = ThumbWrapDirections[segment].normalized;
        return Vector3.Slerp(open, wrap, Mathf.Clamp01(t)).normalized;
    }

    public static float ThumbSegmentLength(int segment) => ThumbLengths[segment];

    public static float ThumbRadiusAtStart(int segment) => ThumbRadiusStart[segment];

    public static float ThumbRadiusAtEnd(int segment) => ThumbRadiusEnd[segment];

    public static Vector3 ThumbBasePoint => ThumbBase;

    /// <summary>Local rotation of a finger joint (about the hand's Z axis, towards the palm side).</summary>
    public static Quaternion JointRotation(int finger, int joint, float curl, bool right)
    {
        return Quaternion.Euler(0f, 0f, PalmSide(right) * JointDegrees(finger, joint, curl));
    }

    /// <summary>
    /// Local rotations of the three thumb joints at <paramref name="curl"/>, given the segment directions in the hand's frame:
    /// each joint's rotation is the turn from the parent segment's direction to its own.
    /// </summary>
    public static Quaternion[] ThumbRotations(float curl, bool right)
    {
        float t = ThumbBlend(curl);
        var result = new Quaternion[ThumbSegmentCount];
        Quaternion parentWorld = Quaternion.identity;
        for (int i = 0; i < ThumbSegmentCount; i++)
        {
            Vector3 dir = Mirror(ThumbDirection(i, t), right);
            Quaternion world = Quaternion.FromToRotation(Vector3.down, dir);
            result[i] = Quaternion.Inverse(parentWorld) * world;
            parentWorld = world;
        }

        return result;
    }
}
