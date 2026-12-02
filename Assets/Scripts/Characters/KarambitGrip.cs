using UnityEngine;

/// <summary>
/// How the karambit sits in the right hand. Reverse / icepick grip: the handle lies across the curled fingers
/// (hand-local X, ring end toward the index finger / thumb side), the blade leaves the little-finger side of the fist
/// with the hooked tip sweeping outward to the right (away from the left fist), and the finger ring encircles the
/// index finger. Hand-local axes: -Y along the fingers, +Z out of the palm, +X to the thumb.
/// </summary>
public static class KarambitGrip
{
    /// <summary>Knife model orientation relative to the hand bone: model +Z (ring to blade) runs along hand -X, model +Y (spine) along hand +Y, model +X along hand +Z.</summary>
    public static readonly Quaternion ModelInHandRotation = Quaternion.LookRotation(Vector3.left, Vector3.up);

    /// <summary>Knife model origin (grip centre) in hand-local space for an arm built at <see cref="HandFistPose.DesignScale"/>.</summary>
    public static readonly Vector3 ModelInHandPosition = new Vector3(-0.03f, -0.10f, 0.045f);

    /// <summary>
    /// Camera-space offset of the first-person <c>WeaponHolder</c> (see PlayerCharacter). Held model locals are authored
    /// relative to this so the grip centre lands on <see cref="RestGripCenter"/>.
    /// </summary>
    public static readonly Vector3 WeaponHolderLocal = new Vector3(0.3f, -0.2f, 0.5f);

    /// <summary>
    /// Where the fist rests relative to the camera when the knife is idle (CS-style reverse ready): lower-right of frame,
    /// hooked tip leaving the pinky side outward to the right (and up), back of hand readable to camera.
    /// Kept high enough to stay inside a ~65° FP FOV.
    /// </summary>
    public static readonly Vector3 RestGripCenter = new Vector3(0.16f, -0.22f, 0.42f);
    /// <summary>Model +Z / blade spine in camera space (pinky-side exit).</summary>
    public static readonly Vector3 RestBladeDirection = new Vector3(0.62f, 0.42f, 0.55f).normalized;
    /// <summary>Palm normal in camera space. Mostly up so <see cref="RestTipDirection"/> (finger/hook axis) goes right+up.</summary>
    public static readonly Vector3 RestPalmNormal = new Vector3(-0.18f, 0.92f, 0.35f).normalized;

    /// <summary>
    /// Camera-space direction of the hooked tip (model -Y / along the fingers). This is what reads as "blade points
    /// outward" in the FP frame for a reverse-grip karambit.
    /// </summary>
    public static Vector3 RestTipDirection
    {
        get
        {
            Vector3 blade = RestBladeDirection;
            Vector3 palm = (RestPalmNormal - blade * Vector3.Dot(RestPalmNormal, blade)).normalized;
            return Vector3.Cross(palm, blade).normalized;
        }
    }

    /// <summary>Hand rotation in camera space that points the blade along <see cref="RestBladeDirection"/> with the palm facing <see cref="RestPalmNormal"/>.</summary>
    public static Quaternion RestHandRotation
    {
        get
        {
            Vector3 blade = RestBladeDirection;
            Vector3 palm = (RestPalmNormal - blade * Vector3.Dot(RestPalmNormal, blade)).normalized;
            Vector3 fingers = Vector3.Cross(palm, blade);
            return Quaternion.LookRotation(palm, -fingers);
        }
    }

    /// <summary>Knife pose in weapon space as authored on the prefab (the first-person arms and the third-person profile both derive the hand from it).</summary>
    public static Vector3 HeldModelPosition => RestGripCenter - WeaponHolderLocal;

    public static Quaternion HeldModelRotation => RestHandRotation * ModelInHandRotation;

    /// <summary>Hand bone pose that holds a knife whose model is at <paramref name="modelPosition"/>/<paramref name="modelRotation"/>.</summary>
    public static void GetHandPose(Vector3 modelPosition, Quaternion modelRotation, float armScale, out Vector3 wrist, out Quaternion hand)
    {
        hand = modelRotation * Quaternion.Inverse(ModelInHandRotation);
        wrist = modelPosition - hand * (ModelInHandPosition * (armScale / HandFistPose.DesignScale));
    }

    /// <summary>
    /// Third-person grip. The profile's weapon frame has its origin on the knife's grip centre and its axes aligned with the
    /// body, so the model turns inside it by <see cref="GunHoldProfile.modelRotation"/> and the hand takes the first-person rest orientation.
    /// </summary>
    public static void ApplyTo(GunHoldProfile profile)
    {
        Quaternion hand = RestHandRotation;
        Vector3 wrist = -(hand * (ModelInHandPosition / HandFistPose.DesignScale));
        Vector3 fingers = hand * Vector3.down;
        profile.modelRotation = hand * ModelInHandRotation;
        profile.rightFingers = fingers;
        profile.rightPalmNormal = hand * Vector3.forward;
        profile.rightGrip = wrist + fingers * HumanoidAnimator.PalmOffset;
    }

    /// <summary>Knife model pose that sits in a hand bone with the given pose.</summary>
    public static void GetModelPose(Vector3 wrist, Quaternion hand, float armScale, out Vector3 modelPosition, out Quaternion modelRotation)
    {
        modelRotation = hand * ModelInHandRotation;
        modelPosition = wrist + hand * (ModelInHandPosition * (armScale / HandFistPose.DesignScale));
    }
}
