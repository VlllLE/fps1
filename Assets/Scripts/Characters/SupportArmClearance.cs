using UnityEngine;

/// <summary>
/// Keeps the first-person support (left) arm out of the magazine. The magazine is treated as one weapon-local box (magazine
/// well, extended/fast/drum parts and the animated pull of the inspect all included); the wrist is slid forward along the
/// handguard until it clears it and the elbow is swung around the shoulder-to-wrist axis to the angle where the forearm and
/// upper arm clear it best. Pure math over weapon-local points so it is unit-testable.
/// </summary>
public static class SupportArmClearance
{
    public const float WristMargin = 0.075f;
    public const float ForearmRadius = 0.075f;
    public const float UpperArmRadius = 0.065f;
    /// <summary>The glove reaches this far from the wrist towards the gun, so a wrist slid out to the side clears the box by this much.</summary>
    public const float OutwardMargin = 0.14f;
    public const float HandLength = 0.1f;
    public const float HandRadius = 0.06f;
    public const float MaxElbowSwing = 150f;
    const float AngleStep = 15f;
    const int SamplesPerBone = 8;

    /// <summary>How far (metres) <paramref name="point"/> is inside <paramref name="box"/> grown by <paramref name="margin"/>; 0 when outside.</summary>
    public static float Depth(Bounds box, Vector3 point, float margin)
    {
        Vector3 d = point - box.center;
        float depth = float.PositiveInfinity;
        for (int axis = 0; axis < 3; axis++)
            depth = Mathf.Min(depth, box.extents[axis] + margin - Mathf.Abs(d[axis]));
        return Mathf.Max(0f, depth);
    }

    /// <summary>The wrist moved out of the magazine box by the shorter of two slides, forward along the handguard (weapon +Z) or out to the left (weapon -X); a slide the arm cannot reach from <paramref name="shoulder"/> is skipped. Unchanged when it is already clear.</summary>
    public static Vector3 PushWristClear(Bounds box, Vector3 wrist, float margin, Vector3 shoulder, float reach)
    {
        if (Depth(box, wrist, margin) <= 0f)
            return wrist;
        float forward = box.max.z + margin - wrist.z;
        float outward = wrist.x - (box.min.x - Mathf.Max(margin, OutwardMargin));
        Vector3 slidForward = wrist + new Vector3(0f, 0f, forward);
        Vector3 slidOutward = wrist + new Vector3(-outward, 0f, 0f);
        bool forwardReachable = (slidForward - shoulder).sqrMagnitude <= reach * reach;
        bool outwardReachable = (slidOutward - shoulder).sqrMagnitude <= reach * reach;
        if (forwardReachable && (forward <= outward || !outwardReachable))
            return slidForward;
        return slidOutward;
    }

    /// <summary>Total depth of the arm (both bones sampled along their length, as capsules) inside the grown box.</summary>
    public static float ArmPenetration(Bounds box, Vector3 shoulder, Vector3 elbow, Vector3 wrist)
    {
        float total = 0f;
        for (int i = 1; i <= SamplesPerBone; i++)
        {
            float f = i / (float)SamplesPerBone;
            total += Depth(box, Vector3.Lerp(shoulder, elbow, f), UpperArmRadius);
            total += Depth(box, Vector3.Lerp(elbow, wrist, f), ForearmRadius);
        }

        Vector3 handTip = wrist + (wrist - elbow).normalized * HandLength;
        for (int i = 1; i <= 4; i++)
            total += Depth(box, Vector3.Lerp(wrist, handTip, i / 4f), HandRadius);

        return total;
    }

    /// <summary>Swings <paramref name="elbow"/> around the shoulder-to-wrist axis (bone lengths stay exact) to the angle with the least arm penetration; the smallest swing wins ties.</summary>
    public static Vector3 SwingElbowClear(Bounds box, Vector3 shoulder, Vector3 elbow, Vector3 wrist, out float angle)
    {
        angle = 0f;
        Vector3 axis = wrist - shoulder;
        if (axis.sqrMagnitude < 1e-8f)
            return elbow;
        axis.Normalize();

        float bestCost = ArmPenetration(box, shoulder, elbow, wrist);
        if (bestCost <= 0f)
            return elbow;

        Vector3 bestElbow = elbow;
        for (float a = AngleStep; a <= MaxElbowSwing + 0.01f; a += AngleStep)
        {
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float candidate = a * sign;
                Vector3 swung = shoulder + Quaternion.AngleAxis(candidate, axis) * (elbow - shoulder);
                float cost = ArmPenetration(box, shoulder, swung, wrist);
                if (cost < bestCost - 1e-5f)
                {
                    bestCost = cost;
                    bestElbow = swung;
                    angle = candidate;
                }
            }
        }

        return bestElbow;
    }
}
