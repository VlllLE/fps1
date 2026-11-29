using UnityEngine;

/// <summary>
/// Resolution scale shared by the IMGUI screens (tactical HUD, class select, Escape menu), so all of them stay readable on
/// large, high-DPI, tall and portrait windows instead of using fixed-pixel sizes.
/// </summary>
public static class GuiScale
{
    /// <summary>Virtual width a narrow portrait window must still offer.</summary>
    public const float MinUiWidth = 520f;

    /// <summary>Virtual height: the scale is 1 at 720p landscape.</summary>
    public const float BaseUiHeight = 720f;

    public const float MinScale = 0.5f;

    /// <summary>1 at 720p landscape, larger on taller or high-resolution screens, reduced on narrow portrait screens.</summary>
    public static float Resolve(float screenWidth, float screenHeight)
    {
        if (screenWidth <= 0f || screenHeight <= 0f)
            return 1f;
        return Mathf.Max(MinScale, Mathf.Min(screenHeight / BaseUiHeight, screenWidth / MinUiWidth));
    }

    /// <summary>The matrix that draws virtual (scaled) GUI coordinates at <paramref name="scale"/>.</summary>
    public static Matrix4x4 Matrix(float scale)
    {
        return Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
    }
}
