using UnityEngine;

/// <summary>Placed forward-facing mine. Arms after a short delay, then detonates when an enemy enters the cone.</summary>
[DisallowMultipleComponent]
public sealed class ClaymoreMine : MonoBehaviour
{
    public const float ArmSeconds = 1.1f;
    public const float TriggerRange = 4.5f;
    public const float TriggerHalfAngle = 55f;
    public const float TriggerHeight = 1.6f;

    private int sourceId;
    private float armLeft = ArmSeconds;
    private bool armed;
    private bool spent;
    private LayerMask mask = ~0;

    public bool Armed => armed;
    public bool Spent => spent;
    public int SourceId => sourceId;

    public static ClaymoreMine Place(Vector3 position, float yaw, int sourceId)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Claymore";
        go.transform.position = position + Vector3.up * 0.12f;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = new Vector3(0.45f, 0.18f, 0.2f);

        var col = go.GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;

        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var mine = go.AddComponent<ClaymoreMine>();
        mine.sourceId = sourceId;

        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = new Material(Shader.Find("Standard") ?? renderer.sharedMaterial.shader)
            {
                color = new Color(0.18f, 0.2f, 0.16f)
            };
        }

        Object.Destroy(go, 90f);
        return mine;
    }

    private void Update()
    {
        if (spent)
            return;

        if (!armed)
        {
            armLeft -= Time.deltaTime;
            if (armLeft <= 0f)
                armed = true;
            return;
        }

        if (FindTargetInCone(out _))
            Detonate();
    }

    public bool FindTargetInCone(out Transform target)
    {
        target = null;
        Collider[] hits = Physics.OverlapSphere(transform.position, TriggerRange, mask, QueryTriggerInteraction.Collide);
        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.forward;
        forward.Normalize();

        float best = float.MaxValue;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i];
            if (col == null || col.transform.IsChildOf(transform))
                continue;

            var receiver = col.GetComponentInParent<IHitDamageReceiver>();
            var damageable = col.GetComponentInParent<IDamageable>();
            if (receiver == null && damageable == null)
                continue;
            if (damageable != null && damageable.IsDead())
                continue;

            Transform root = col.transform;
            Vector3 to = root.position - transform.position;
            if (Mathf.Abs(to.y) > TriggerHeight)
                continue;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist < 0.05f || dist > TriggerRange)
                continue;
            if (Vector3.Angle(forward, to / dist) > TriggerHalfAngle)
                continue;

            // Skip the planter when source is the local player standing on it.
            if (root.gameObject.GetHashCode() == sourceId)
                continue;
            var parent = root.GetComponentInParent<Transform>();
            if (parent != null && parent.gameObject.GetHashCode() == sourceId)
                continue;

            if (dist < best)
            {
                best = dist;
                target = root;
            }
        }

        return target != null;
    }

    private void Detonate()
    {
        if (spent)
            return;
        spent = true;
        LethalBlast.Apply(
            transform.position + transform.forward * 1.2f,
            LethalCatalog.BlastRadius(LethalKind.Claymore),
            LethalCatalog.BlastDamage(LethalKind.Claymore),
            sourceId,
            mask);
        Object.Destroy(gameObject);
    }
}
