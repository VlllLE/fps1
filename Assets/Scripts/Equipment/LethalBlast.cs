using UnityEngine;

/// <summary>Applies radial lethal damage through <see cref="IHitDamageReceiver"/> / <see cref="IDamageable"/>.</summary>
public static class LethalBlast
{
    private static readonly Collider[] Hits = new Collider[48];

    public static int Apply(Vector3 origin, float radius, float damage, int sourceId, LayerMask mask)
    {
        if (radius <= 0f || damage <= 0f)
            return 0;

        int count = Physics.OverlapSphereNonAlloc(origin, radius, Hits, mask, QueryTriggerInteraction.Collide);
        int applied = 0;
        float radiusSq = radius * radius;
        for (int i = 0; i < count; i++)
        {
            Collider col = Hits[i];
            if (col == null)
                continue;

            Vector3 point = col.ClosestPoint(origin);
            float distSq = (point - origin).sqrMagnitude;
            if (distSq > radiusSq)
                continue;

            float t = 1f - Mathf.Clamp01(Mathf.Sqrt(distSq) / radius);
            float amount = damage * Mathf.Lerp(0.35f, 1f, t);
            Vector3 dir = (point - origin).sqrMagnitude > 0.0001f ? (point - origin).normalized : Vector3.up;
            var info = new HitDamageInfo(1, sourceId, amount, point, Vector3.up, dir, HitZoneType.Body, null);

            var receiver = col.GetComponentInParent<IHitDamageReceiver>();
            if (receiver != null)
            {
                receiver.ApplyHitDamage(info);
                applied++;
                continue;
            }

            var damageable = col.GetComponentInParent<IDamageable>();
            if (damageable != null && !damageable.IsDead())
            {
                damageable.TakeDamage(new DamageInfo
                {
                    damage = amount,
                    hitPoint = point,
                    hitDirection = dir,
                    attackerID = sourceId
                });
                applied++;
            }
        }

        return applied;
    }
}
