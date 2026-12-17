using UnityEngine;

/// <summary>Thrown frag, Semtex, or knife. Frags bounce and fuse; Semtex sticks; knives damage on hit.</summary>
[DisallowMultipleComponent]
public sealed class LethalProjectile : MonoBehaviour
{
    private LethalKind kind;
    private int sourceId;
    private float fuseLeft;
    private bool stuck;
    private bool spent;
    private Rigidbody body;
    private Collider solid;

    public LethalKind Kind => kind;
    public int SourceId => sourceId;
    public bool Spent => spent;

    public static LethalProjectile Spawn(LethalKind kind, Vector3 origin, Vector3 velocity, int sourceId)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Lethal_" + LethalCatalog.Id(kind);
        go.transform.position = origin;
        go.transform.localScale = kind == LethalKind.ThrowingKnife
            ? new Vector3(0.08f, 0.08f, 0.35f)
            : Vector3.one * 0.18f;

        var col = go.GetComponent<Collider>();
        col.isTrigger = false;
        if (col is SphereCollider sphere)
            sphere.radius = 0.5f;

        var rb = go.AddComponent<Rigidbody>();
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.mass = kind == LethalKind.ThrowingKnife ? 0.4f : 0.55f;
        if (kind == LethalKind.ThrowingKnife)
            rb.useGravity = true;
        rb.linearVelocity = velocity;

        var proj = go.AddComponent<LethalProjectile>();
        proj.kind = kind;
        proj.sourceId = sourceId;
        proj.fuseLeft = LethalCatalog.FuseSeconds(kind);
        proj.body = rb;
        proj.solid = col;

        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = new Material(Shader.Find("Standard") ?? renderer.sharedMaterial.shader)
            {
                color = kind == LethalKind.Semtex ? new Color(0.75f, 0.2f, 0.15f) : new Color(0.25f, 0.35f, 0.2f)
            };
        }

        Object.Destroy(go, 12f);
        return proj;
    }

    private void Update()
    {
        if (spent)
            return;

        if (kind == LethalKind.ThrowingKnife)
            return;

        if (fuseLeft > 0f)
        {
            fuseLeft -= Time.deltaTime;
            if (fuseLeft <= 0f)
                Detonate();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (spent)
            return;

        if (kind == LethalKind.ThrowingKnife)
        {
            ApplyKnife(collision);
            return;
        }

        if (LethalCatalog.SticksOnImpact(kind) && !stuck)
        {
            Stick(collision);
            if (fuseLeft <= 0.05f)
                fuseLeft = 0.05f;
        }
    }

    private void Stick(Collision collision)
    {
        stuck = true;
        if (body != null)
        {
            body.isKinematic = true;
            body.detectCollisions = true;
        }

        ContactPoint contact = collision.GetContact(0);
        transform.position = contact.point + contact.normal * 0.05f;
        if (collision.collider != null)
            transform.SetParent(collision.collider.transform, true);
    }

    private void ApplyKnife(Collision collision)
    {
        spent = true;
        Vector3 point = collision.GetContact(0).point;
        var info = new HitDamageInfo(
            1,
            sourceId,
            LethalCatalog.BlastDamage(LethalKind.ThrowingKnife),
            point,
            Vector3.up,
            transform.forward,
            HitZoneType.Body,
            null);

        var receiver = collision.collider != null
            ? collision.collider.GetComponentInParent<IHitDamageReceiver>()
            : null;
        if (receiver != null)
            receiver.ApplyHitDamage(info);
        else
        {
            var damageable = collision.collider != null
                ? collision.collider.GetComponentInParent<IDamageable>()
                : null;
            if (damageable != null && !damageable.IsDead())
            {
                damageable.TakeDamage(new DamageInfo
                {
                    damage = LethalCatalog.BlastDamage(LethalKind.ThrowingKnife),
                    hitPoint = point,
                    hitDirection = transform.forward,
                    attackerID = sourceId
                });
            }
        }

        if (body != null)
        {
            body.isKinematic = true;
            body.detectCollisions = false;
        }

        Object.Destroy(gameObject, 0.35f);
    }

    private void Detonate()
    {
        if (spent)
            return;
        spent = true;
        LethalBlast.Apply(
            transform.position,
            LethalCatalog.BlastRadius(kind),
            LethalCatalog.BlastDamage(kind),
            sourceId,
            ~0);
        Object.Destroy(gameObject);
    }
}
