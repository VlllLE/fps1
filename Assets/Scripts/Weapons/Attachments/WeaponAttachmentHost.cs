using UnityEngine;

/// <summary>
/// Sits on a spawned first-person weapon and carries its attachments: it swaps the weapon over to the fitted config
/// (see <see cref="WeaponAttachments.Apply"/>), keeps the attachment models on the gun and draws the red dot reticle
/// while aiming through a red dot sight.
/// </summary>
[DisallowMultipleComponent]
public sealed class WeaponAttachmentHost : MonoBehaviour
{
    private WeaponController weapon;
    private WeaponAttachment fitted;
    private GameObject visuals;
    private bool visualsBuilt;
    private bool visualsHadModel;
    private static Texture2D dotTexture;

    public WeaponAttachment Fitted => fitted;
    public GameObject Visuals => visuals;

    /// <summary>Red dot opacity for an ADS progress: nothing while hipfiring, fully lit once nearly aimed.</summary>
    public static float ReticleAlpha(float adsProgress)
    {
        return Mathf.Clamp01((adsProgress - 0.35f) / 0.5f);
    }

    public static WeaponAttachmentHost Get(WeaponController controller)
    {
        return controller != null ? controller.GetComponent<WeaponAttachmentHost>() : null;
    }

    /// <summary>Fits <paramref name="requested"/> (the weapon's invalid choices are dropped) to the spawned weapon. Returns the fit that applies.</summary>
    public static WeaponAttachment Apply(WeaponController controller, WeaponAttachment requested)
    {
        if (controller == null || controller.Config == null)
            return WeaponAttachment.None;

        WeaponAttachmentHost host = Get(controller);
        if (host == null)
        {
            if (requested == WeaponAttachment.None)
                return WeaponAttachment.None;
            host = controller.gameObject.AddComponent<WeaponAttachmentHost>();
        }

        return host.Fit(requested);
    }

    private WeaponAttachment Fit(WeaponAttachment requested)
    {
        weapon = GetComponent<WeaponController>();
        WeaponConfig current = weapon.Config;
        WeaponConfig target = WeaponAttachments.Apply(current, requested);
        WeaponAttachment sanitized = WeaponAttachments.Fitted(target);

        if (target != current)
            weapon.Initialize(target);

        if (sanitized != fitted || !visualsBuilt)
        {
            fitted = sanitized;
            RebuildVisuals();
        }

        return fitted;
    }

    private void OnEnable()
    {
        if (visualsBuilt && !visualsHadModel)
            RebuildVisuals();
    }

    private void RebuildVisuals()
    {
        if (weapon == null)
            weapon = GetComponent<WeaponController>();

        Transform muzzle = weapon != null ? weapon.MuzzleTransform : null;
        visuals = AttachmentVisuals.Build(transform, muzzle, weapon != null ? weapon.Config : null, fitted);
        visualsBuilt = true;
        visualsHadModel = fitted == WeaponAttachment.None || AttachmentVisuals.TryGetBounds(transform, transform, out _);

        if (fitted != WeaponAttachment.None)
            BroadcastMessage("RefreshRenderers", SendMessageOptions.DontRequireReceiver);
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || (fitted & WeaponAttachment.RedDot) == 0 || weapon == null || !weapon.IsEquipped)
            return;
        if (Time.timeScale <= 0f)
            return;

        float alpha = ReticleAlpha(weapon.ADSProgress);
        if (alpha <= 0f)
            return;

        Texture2D texture = DotTexture();
        float size = Mathf.Max(18f, Screen.height * 0.03f);
        var rect = new Rect(Screen.width * 0.5f - size * 0.5f, Screen.height * 0.5f - size * 0.5f, size, size);
        Color previous = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
        GUI.color = previous;
    }

    private static Texture2D DotTexture()
    {
        if (dotTexture != null)
            return dotTexture;

        const int size = 64;
        dotTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "RedDotReticle",
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp
        };

        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - half) * (x + 0.5f - half) + (y + 0.5f - half) * (y + 0.5f - half)) / half;
                float core = Mathf.Clamp01((0.16f - d) / 0.05f);
                float glow = Mathf.Pow(Mathf.Clamp01(1f - d), 3f) * 0.55f;
                float a = Mathf.Clamp01(core + glow);
                dotTexture.SetPixel(x, y, new Color(1f, core > 0.5f ? 0.25f : 0.08f, 0.06f, a));
            }
        }

        dotTexture.Apply(false, true);
        return dotTexture;
    }
}
