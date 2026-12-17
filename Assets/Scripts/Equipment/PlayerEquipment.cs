using UnityEngine;

/// <summary>
/// Throws or places the loadout lethal (G). Works in Hunt and ordinary play; count refills on death.
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerEquipment : MonoBehaviour
{
    public const KeyCode UseKey = KeyCode.G;

    [SerializeField] private LethalKind lethal = LethalKind.FragGrenade;
    [SerializeField] private int remaining = LethalCatalog.StartingCount;

    private Camera lookCamera;
    private bool locked;

    public LethalKind Lethal
    {
        get => lethal;
        set => lethal = value;
    }

    public int Remaining => remaining;
    public bool Locked { get => locked; set => locked = value; }

    public void Configure(LethalKind kind, int count = LethalCatalog.StartingCount)
    {
        lethal = kind;
        remaining = Mathf.Max(0, count);
    }

    public void Refill()
    {
        remaining = LethalCatalog.StartingCount;
    }

    private void Awake()
    {
        lookCamera = GetComponentInChildren<Camera>();
    }

    private void Update()
    {
        if (locked || remaining <= 0)
            return;
        if (!Input.GetKeyDown(UseKey))
            return;
        if (LoadoutPauseMenu.AnyMenuOpen)
            return;

        var damageable = GetComponent<IDamageable>();
        if (damageable != null && damageable.IsDead())
            return;

        if (TryUse())
            remaining--;
    }

    public bool TryUse()
    {
        Transform eyes = lookCamera != null ? lookCamera.transform : transform;
        int sourceId = gameObject.GetHashCode();
        Vector3 origin = eyes.position + eyes.forward * 0.45f + eyes.up * -0.1f;

        if (lethal == LethalKind.Claymore)
        {
            Vector3 flatForward = eyes.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.0001f)
                flatForward = transform.forward;
            flatForward.Normalize();
            Vector3 place = transform.position + flatForward * 1.1f;
            if (Physics.Raycast(place + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 3f))
                place = hit.point;
            ClaymoreMine.Place(place, Quaternion.LookRotation(flatForward).eulerAngles.y, sourceId);
            return true;
        }

        Vector3 velocity = eyes.forward * LethalCatalog.ThrowSpeed(lethal)
            + Vector3.up * (lethal == LethalKind.ThrowingKnife ? 1.5f : 3.2f);
        LethalProjectile.Spawn(lethal, origin, velocity, sourceId);
        return true;
    }
}
