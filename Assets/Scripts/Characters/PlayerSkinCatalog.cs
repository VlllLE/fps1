using UnityEngine;

/// <summary>
/// High-poly lobby player skins (Luma, Khepri, Vesper, Vesper-Fox). Populated by
/// <c>Tools/Characters/Import Player Skins (High)</c>; low-poly uploads are catalogued but not wired.
/// </summary>
[CreateAssetMenu(fileName = "PlayerSkinCatalog", menuName = "Characters/Player Skin Catalog")]
public sealed class PlayerSkinCatalog : ScriptableObject
{
    public const string ResourcePath = "Characters/PlayerSkinCatalog";

    [Tooltip("Imported *-High.fbx models retargeted or aliased to the 19 humanoid bones.")]
    public CharacterLookEntry[] skins = new CharacterLookEntry[0];

    private static PlayerSkinCatalog cached;

    public static PlayerSkinCatalog Load()
    {
        if (cached == null)
            cached = Resources.Load<PlayerSkinCatalog>(ResourcePath);
        return cached;
    }

    /// <summary>Clears the Resources cache (tests).</summary>
    public static void ClearCache()
    {
        cached = null;
    }

    public CharacterLookEntry Get(string id)
    {
        if (string.IsNullOrEmpty(id) || skins == null)
            return null;
        for (int i = 0; i < skins.Length; i++)
        {
            if (skins[i] != null && skins[i].id == id)
                return skins[i];
        }

        return null;
    }

    /// <summary>Resolves a look id for <see cref="HumanoidBody"/> (player skins first, then classic looks).</summary>
    public static CharacterLookEntry ResolveLook(string id)
    {
        if (string.IsNullOrEmpty(id))
            return null;

        PlayerSkinCatalog player = Load();
        CharacterLookEntry entry = player != null ? player.Get(id) : null;
        if (entry != null && entry.model != null)
            return entry;

        SoldierModelSet set = SoldierModelSet.Load();
        return set != null ? set.GetLook(id) : null;
    }
}