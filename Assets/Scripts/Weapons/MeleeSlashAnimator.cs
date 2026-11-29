using UnityEngine;

/// <summary>
/// Procedural first-person slash for melee weapons. Listens to <see cref="WeaponController.OnMeleeSwing"/>
/// and moves a model child through wind-up, strike and recovery. Successive swings alternate
/// sides (forehand / backhand). Poses are offsets from the model's rest transform.
/// </summary>
[DisallowMultipleComponent]
public class MeleeSlashAnimator : MonoBehaviour
{
    [SerializeField] private WeaponController weapon;
    [SerializeField] private Transform model;
    [SerializeField] private float duration = 0.32f;

    [Header("Wind-up pose")]
    [SerializeField] private Vector3 windupPosition = new Vector3(0.06f, 0.04f, -0.04f);
    [SerializeField] private Vector3 windupEuler = new Vector3(-15f, 30f, -40f);

    [Header("Strike pose")]
    [SerializeField] private Vector3 strikePosition = new Vector3(-0.14f, -0.06f, 0.15f);
    [SerializeField] private Vector3 strikeEuler = new Vector3(25f, -55f, 50f);

    [SerializeField, Range(0.05f, 0.5f)] private float windupEnd = 0.2f;
    [SerializeField, Range(0.2f, 0.8f)] private float strikeEnd = 0.5f;

    [Header("Flourish")]
    [Tooltip("Local axis the knife spins about during flips (through the finger ring, across the blade).")]
    [SerializeField] private Vector3 spinAxis = Vector3.right;

    private Vector3 restPosition;
    private Quaternion restRotation = Quaternion.identity;
    private bool restCaptured;
    private bool swinging;
    private bool flourishing;
    private MeleeStyle style;
    private MeleeFlourish flourish;
    private float elapsed;
    private float flourishDuration;
    private bool lastMirror;

    public bool IsSwinging => swinging;
    public bool IsFlourishing => flourishing;
    public float Duration => duration;
    public MeleeStyle CurrentStyle => style;
    public MeleeFlourish CurrentFlourish => flourishing ? flourish : MeleeFlourish.None;

    /// <summary>The visual child that animates (the slash and flips move this, never the weapon root).</summary>
    public Transform Model => model;

    private void Awake()
    {
        ResolveReferences();
        CaptureRest();
    }

    private void OnEnable()
    {
        ResolveReferences();
        CaptureRest();
        if (weapon != null)
        {
            weapon.OnMeleeSwing += HandleSwing;
            weapon.OnMeleeFlourish += HandleFlourish;
        }
    }

    private void OnDisable()
    {
        if (weapon != null)
        {
            weapon.OnMeleeSwing -= HandleSwing;
            weapon.OnMeleeFlourish -= HandleFlourish;
        }
        swinging = false;
        flourishing = false;
        ApplyRest();
    }

    private void Update()
    {
        if (model == null || (!swinging && !flourishing))
            return;

        elapsed += Time.deltaTime;
        float length = swinging ? duration : flourishDuration;
        float t = length > 0f ? Mathf.Clamp01(elapsed / length) : 1f;
        Vector3 pos;
        Quaternion rot;
        if (swinging)
            Evaluate(style, t, out pos, out rot);
        else
            EvaluateFlourish(flourish, t, out pos, out rot);
        model.localPosition = restPosition + pos;
        model.localRotation = restRotation * rot;

        if (t >= 1f)
        {
            swinging = false;
            flourishing = false;
            ApplyRest();
        }
    }

    /// <summary>Starts a slash. Alternates sides each call.</summary>
    public void Play()
    {
        lastMirror = !lastMirror;
        StartSwing(lastMirror ? MeleeStyle.Backhand : MeleeStyle.Forehand);
    }

    /// <summary>
    /// Samples a forehand (or its mirror, the backhand) at normalised time <paramref name="t"/>. Returns zero offsets at t = 0 and t = 1.
    /// </summary>
    public void Evaluate(float t, bool mirrored, out Vector3 positionOffset, out Quaternion rotationOffset)
    {
        SampleSideSlash(t, mirrored ? -1f : 1f, out positionOffset, out rotationOffset);
    }

    /// <summary>Samples any attack style at normalised time <paramref name="t"/>; the pose is rest (zero offsets) at both ends.</summary>
    public void Evaluate(MeleeStyle attack, float t, out Vector3 positionOffset, out Quaternion rotationOffset)
    {
        t = Mathf.Clamp01(t);
        switch (attack)
        {
            case MeleeStyle.Backhand:
                SampleSideSlash(t, -1f, out positionOffset, out rotationOffset);
                break;
            case MeleeStyle.Overhead:
                SampleKeyed(t, new Vector3(0.02f, 0.13f, -0.05f), new Vector3(-65f, 8f, -10f),
                    new Vector3(-0.03f, -0.12f, 0.17f), new Vector3(60f, -6f, 10f), out positionOffset, out rotationOffset);
                break;
            case MeleeStyle.Thrust:
                SampleKeyed(t, new Vector3(0.05f, -0.01f, -0.13f), new Vector3(-6f, 14f, -18f),
                    new Vector3(-0.02f, -0.03f, 0.30f), new Vector3(10f, -8f, 6f), out positionOffset, out rotationOffset);
                break;
            case MeleeStyle.FlipSlash:
                SampleSideSlash(t, 1f, out positionOffset, out rotationOffset);
                float spin = 360f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(windupEnd * 0.6f, strikeEnd + 0.1f, t));
                rotationOffset = rotationOffset * Quaternion.AngleAxis(spin, spinAxis.normalized);
                break;
            default:
                SampleSideSlash(t, 1f, out positionOffset, out rotationOffset);
                break;
        }
    }

    /// <summary>Samples a draw, inspect or idle flourish at normalised time <paramref name="t"/>. Zero offsets at both ends.</summary>
    public void EvaluateFlourish(MeleeFlourish kind, float t, out Vector3 positionOffset, out Quaternion rotationOffset)
    {
        t = Mathf.Clamp01(t);
        float lift = MeleeCombo.FlourishLift(kind, t);
        float spin = MeleeCombo.FlourishSpin(kind, t);
        Vector3 pos = new Vector3(0f, lift, lift * 0.5f);
        Quaternion rot = Quaternion.AngleAxis(spin, spinAxis.normalized);

        if (kind == MeleeFlourish.Draw)
        {
            float rise = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.45f, t));
            pos += new Vector3(0.04f, -0.24f, -0.06f) * rise;
            rot = Quaternion.Euler(-40f * rise, 0f, 25f * rise) * rot;
        }
        else if (kind == MeleeFlourish.Inspect)
        {
            float present = Mathf.Sin(Mathf.Clamp01(Mathf.InverseLerp(0.05f, 0.95f, t)) * Mathf.PI);
            pos += new Vector3(-0.07f, 0.03f, 0.05f) * present;
            rot = Quaternion.Euler(8f * present, -28f * present, -18f * present) * rot;
        }

        positionOffset = pos;
        rotationOffset = rot;
    }

    private void SampleSideSlash(float t, float sign, out Vector3 positionOffset, out Quaternion rotationOffset)
    {
        t = Mathf.Clamp01(t);
        Vector3 wp = MirrorPosition(windupPosition, sign);
        Vector3 sp = MirrorPosition(strikePosition, sign);
        Quaternion wr = Quaternion.Euler(MirrorEuler(windupEuler, sign));
        Quaternion sr = Quaternion.Euler(MirrorEuler(strikeEuler, sign));
        SampleKeyed(t, wp, wr, sp, sr, out positionOffset, out rotationOffset);
    }

    private void SampleKeyed(float t, Vector3 wp, Vector3 windupEulerAngles, Vector3 sp, Vector3 strikeEulerAngles, out Vector3 positionOffset, out Quaternion rotationOffset)
    {
        SampleKeyed(t, wp, Quaternion.Euler(windupEulerAngles), sp, Quaternion.Euler(strikeEulerAngles), out positionOffset, out rotationOffset);
    }

    private void SampleKeyed(float t, Vector3 wp, Quaternion wr, Vector3 sp, Quaternion sr, out Vector3 positionOffset, out Quaternion rotationOffset)
    {
        float wEnd = Mathf.Clamp(windupEnd, 0.01f, 0.95f);
        float sEnd = Mathf.Clamp(strikeEnd, wEnd + 0.01f, 0.99f);

        if (t < wEnd)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / wEnd);
            positionOffset = Vector3.Lerp(Vector3.zero, wp, k);
            rotationOffset = Quaternion.Slerp(Quaternion.identity, wr, k);
        }
        else if (t < sEnd)
        {
            float u = (t - wEnd) / (sEnd - wEnd);
            float k = 1f - (1f - u) * (1f - u) * (1f - u);
            positionOffset = Vector3.Lerp(wp, sp, k);
            rotationOffset = Quaternion.Slerp(wr, sr, k);
        }
        else
        {
            float k = Mathf.SmoothStep(0f, 1f, (t - sEnd) / (1f - sEnd));
            positionOffset = Vector3.Lerp(sp, Vector3.zero, k);
            rotationOffset = Quaternion.Slerp(sr, Quaternion.identity, k);
        }
    }

    private static Vector3 MirrorPosition(Vector3 p, float sign)
    {
        return new Vector3(p.x * sign, p.y, p.z);
    }

    private static Vector3 MirrorEuler(Vector3 e, float sign)
    {
        return new Vector3(e.x, e.y * sign, e.z * sign);
    }

    private void HandleSwing()
    {
        StartSwing(weapon != null ? weapon.LastMeleeStyle : MeleeStyle.Forehand);
    }

    private void StartSwing(MeleeStyle attack)
    {
        if (weapon != null && weapon.Config != null && weapon.Config.meleeSwingDuration > 0f)
            duration = weapon.Config.meleeSwingDuration;

        CaptureRest();
        style = attack;
        elapsed = 0f;
        flourishing = false;
        swinging = true;
    }

    private void HandleFlourish(MeleeFlourish kind)
    {
        CaptureRest();
        flourish = kind;
        flourishDuration = MeleeCombo.FlourishDuration(kind);
        elapsed = 0f;
        swinging = false;
        flourishing = true;
    }

    private void ResolveReferences()
    {
        if (weapon == null)
            weapon = GetComponentInParent<WeaponController>();
        if (model == null)
        {
            Transform child = transform.Find("Model");
            model = child != null ? child : null;
        }
    }

    private void CaptureRest()
    {
        if (model == null || (restCaptured && (swinging || flourishing)))
            return;

        restPosition = model.localPosition;
        restRotation = model.localRotation;
        restCaptured = true;
    }

    private void ApplyRest()
    {
        if (model == null || !restCaptured)
            return;

        model.localPosition = restPosition;
        model.localRotation = restRotation;
    }
}