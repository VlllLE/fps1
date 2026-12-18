using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The weapon selection screen inside <see cref="LoadoutPauseMenu"/>: class and primary on the left; on the right a live
/// preview plus weapon summary or a focused editor. In the pause hub, "Camo &amp; Attachments" still offers both panels.
/// In the desktop lobby, CLASS EDIT locks to attachments only and CAMO EDIT locks to camo only so the lists are not
/// duplicated across pages. A Primary / Karambit switch chooses the weapon for camo; the karambit never shows attachments.
/// Every click is queued and executed in Update, never inside OnGUI, so the IMGUI layout stays stable.
/// </summary>
[DisallowMultipleComponent]
public class WeaponSelectionPage : MonoBehaviour, ILoadoutMenuPage
{
    public enum PageTab
    {
        Weapon = 0,
        CamoAttachments = 1
    }

    /// <summary>Which weapon the Camo &amp; Attachments tab edits.</summary>
    public enum CamoTarget
    {
        Primary = 0,
        Karambit = 1
    }

    /// <summary>Which panel of the Camo &amp; Attachments tab is open (attachments only apply to the primary).</summary>
    public enum CamoSection
    {
        Camo = 0,
        Attachments = 1
    }

    /// <summary>Lobby lock so CLASS EDIT and CAMO EDIT each show one list, not both.</summary>
    public enum LobbyFocus
    {
        None = 0,
        /// <summary>Class / primary on the left; attachments only on the right.</summary>
        ClassAttachments = 1,
        /// <summary>Camo skins only (Primary / Karambit); no attachment list.</summary>
        CamoOnly = 2
    }

    public const string CamoTabLabel = "Camo & Attachments";
    public const string CamoSectionLabel = "Camo";
    public const string AttachmentsSectionLabel = "Attachments";
    private const float CamoRowHeight = 36f;
    private const float CamoTwoColumnWidth = 420f;
    private const float NarrowPageWidth = 640f;

    [SerializeField] private WeaponLoadoutService service;

    private readonly Queue<Action> pending = new Queue<Action>(4);
    private readonly List<KeyValuePair<Rect, WeaponSkinDefinition>> skinRects = new List<KeyValuePair<Rect, WeaponSkinDefinition>>(32);
    private WeaponPreviewRig rig;
    private bool shown;
    private PageTab tab = PageTab.Weapon;
    private CamoTarget camoTarget = CamoTarget.Primary;
    private CamoSection camoSection = CamoSection.Camo;
    private LobbyFocus lobbyFocus = LobbyFocus.None;
    private Vector2 leftScroll;
    private Vector2 skinScroll;
    private Vector2 attachmentScroll;
    private bool hasHover;
    private WeaponSkinDefinition hoveredSkin;
    private bool hoverFound;
    private WeaponSkinDefinition hoverCandidate;

    private GUIStyle headerStyle;
    private GUIStyle toggleStyle;
    private GUIStyle camoStyle;
    private GUIStyle attachStyle;
    private GUIStyle tabStyle;
    private GUIStyle labelStyle;
    private GUIStyle captionStyle;
    private GUIStyle captionSmallStyle;
    private bool stylesReady;

    public string PageTitle => "LOADOUT";
    public int SortOrder => 0;
    public bool IsShown => shown;
    public PageTab Tab => tab;
    public CamoTarget Target => camoTarget;
    public CamoSection Section => EffectiveSection;
    public LobbyFocus Focus => lobbyFocus;
    public WeaponPreviewRig PreviewRig => rig;

    public WeaponLoadoutService Service
    {
        get
        {
            if (service == null)
                service = GetComponent<WeaponLoadoutService>();
            if (service == null)
                service = FindAnyObjectByType<WeaponLoadoutService>();
            return service;
        }
    }

    private void OnEnable()
    {
        LoadoutMenuPages.Register(this);
    }

    private void OnDisable()
    {
        LoadoutMenuPages.Unregister(this);
        OnPageHidden();
    }

    private void OnDestroy()
    {
        rig?.Dispose();
        rig = null;
    }

    private void Update()
    {
        while (pending.Count > 0)
            pending.Dequeue().Invoke();

        if (shown)
            UpdatePreview();
    }

    public void OnPageShown()
    {
        shown = true;
        hasHover = false;
        EnsurePreviewRig();
        rig.SetActive(true);
    }

    private void EnsurePreviewRig()
    {
        bool wantLarge = lobbyFocus == LobbyFocus.ClassAttachments || lobbyFocus == LobbyFocus.CamoOnly;
        int w = wantLarge ? 960 : 640;
        int h = wantLarge ? 540 : 360;
        if (rig != null && (rig.Texture == null || rig.Texture.width != w || rig.Texture.height != h))
        {
            rig.Dispose();
            rig = null;
        }

        if (rig == null)
            rig = new WeaponPreviewRig(w, h);
        rig.FramePadding = wantLarge ? 0.74f : 1.12f;
    }

    public void OnPageHidden()
    {
        shown = false;
        hasHover = false;
        pending.Clear();
        rig?.SetActive(false);
    }

    public void SetTab(PageTab value)
    {
        if (lobbyFocus != LobbyFocus.None)
            return;
        tab = value;
    }

    /// <summary>
    /// Locks the page for a desktop-lobby section: CLASS EDIT → attachments only, CAMO EDIT → camo only.
    /// Pass <see cref="LobbyFocus.None"/> to restore the free pause-menu tab switcher.
    /// </summary>
    public void SetLobbyFocus(LobbyFocus focus)
    {
        lobbyFocus = focus;
        if (shown)
            EnsurePreviewRig();
        switch (focus)
        {
            case LobbyFocus.ClassAttachments:
                tab = PageTab.CamoAttachments;
                camoTarget = CamoTarget.Primary;
                camoSection = CamoSection.Attachments;
                break;
            case LobbyFocus.CamoOnly:
                tab = PageTab.CamoAttachments;
                camoSection = CamoSection.Camo;
                break;
            default:
                break;
        }
    }

    /// <summary>Chooses whether the camo list applies to the primary or the karambit.</summary>
    public void SetTarget(CamoTarget value)
    {
        if (lobbyFocus == LobbyFocus.ClassAttachments)
            value = CamoTarget.Primary;
        camoTarget = value;
        if (!ShowsAttachmentsFor(camoTarget))
            camoSection = CamoSection.Camo;
        else if (lobbyFocus == LobbyFocus.ClassAttachments)
            camoSection = CamoSection.Attachments;
        else if (lobbyFocus == LobbyFocus.CamoOnly)
            camoSection = CamoSection.Camo;
    }

    /// <summary>Opens the Camo or Attachments panel. Lobby focus and karambit targeting may ignore the request.</summary>
    public void SetSection(CamoSection value)
    {
        if (lobbyFocus == LobbyFocus.ClassAttachments)
        {
            camoSection = CamoSection.Attachments;
            return;
        }

        if (lobbyFocus == LobbyFocus.CamoOnly)
        {
            camoSection = CamoSection.Camo;
            return;
        }

        camoSection = ShowsAttachmentsFor(camoTarget) ? value : CamoSection.Camo;
    }

    /// <summary>The panel currently shown (attachments collapse to camo for the karambit; lobby focus wins).</summary>
    private CamoSection EffectiveSection
    {
        get
        {
            if (lobbyFocus == LobbyFocus.ClassAttachments)
                return CamoSection.Attachments;
            if (lobbyFocus == LobbyFocus.CamoOnly)
                return CamoSection.Camo;
            return ShowsAttachmentsFor(camoTarget) ? camoSection : CamoSection.Camo;
        }
    }

    /// <summary>The weapon the camo list currently edits: the karambit when it is switched to, else the primary.</summary>
    public LoadoutWeaponEntry TargetWeapon
    {
        get
        {
            WeaponLoadoutService svc = Service;
            if (svc == null)
                return null;
            return TargetWeaponOf(svc.Catalog, svc.Selection);
        }
    }

    /// <summary>The karambit takes a camo but no attachments, so the attachments section is hidden for it.</summary>
    public static bool ShowsAttachmentsFor(CamoTarget target)
    {
        return target == CamoTarget.Primary;
    }

    private LoadoutWeaponEntry TargetWeaponOf(WeaponLoadoutCatalog catalog, LoadoutSelection selection)
    {
        if (camoTarget == CamoTarget.Karambit)
        {
            LoadoutWeaponEntry sidearm = catalog.FindWeapon(selection.SecondaryId);
            if (sidearm != null)
                return sidearm;
        }

        return catalog.FindWeapon(selection.PrimaryId);
    }

    private void UpdatePreview()
    {
        WeaponLoadoutService svc = Service;
        if (svc == null || rig == null)
            return;

        LoadoutWeaponEntry entry = tab == PageTab.CamoAttachments
            ? TargetWeaponOf(svc.Catalog, svc.Selection)
            : svc.Catalog.FindWeapon(svc.Selection.PrimaryId);
        rig.SetPrefab(entry != null ? entry.prefab : null);
        if (entry != null)
        {
            rig.SetSkin(hasHover ? hoveredSkin : svc.GetSelectedSkin(entry.Id));
            // Class Edit: fitted + red empty ghosts. Camo Edit: fitted hardware only (camo-only UI).
            bool ghosts = lobbyFocus != LobbyFocus.CamoOnly;
            rig.SetAttachments(svc.GetAttachments(entry.Id), ghosts);
        }
        rig.Tick(Time.unscaledDeltaTime);
    }

    public void DrawPage(float width, float height)
    {
        WeaponLoadoutService svc = Service;
        if (svc == null || svc.Catalog == null)
        {
            GUILayout.Label("Weapon loadout is unavailable in this scene (no player loadout found).");
            return;
        }

        EnsureStyles();

        WeaponLoadoutCatalog catalog = svc.Catalog;
        LoadoutSelection selection = svc.Selection;
        bool repaint = Event.current.type == EventType.Repaint;
        if (repaint)
        {
            hoverFound = false;
            hoverCandidate = null;
            skinRects.Clear();
        }

        // Desktop lobby Class/Camo pages: large gun preview, no class/primary/lethal columns.
        if (lobbyFocus == LobbyFocus.ClassAttachments)
        {
            DrawClassAttachmentsOnly(svc, catalog, selection, width, height);
        }
        else if (lobbyFocus == LobbyFocus.CamoOnly)
        {
            DrawCamoOnly(svc, catalog, selection, width, height);
        }
        else
        {
            float leftWidth = width < NarrowPageWidth ? width * 0.36f : Mathf.Min(340f, width * 0.4f);
            float rightWidth = Mathf.Max(200f, width - leftWidth - 16f);

            GUILayout.BeginHorizontal(GUILayout.Height(height));

            GUILayout.BeginVertical(GUILayout.Width(leftWidth), GUILayout.Height(height));
            leftScroll = GUILayout.BeginScrollView(leftScroll, false, false, GUILayout.Width(leftWidth), GUILayout.Height(height));
            DrawClassSection(svc, catalog, selection);
            DrawPrimarySection(svc, catalog, selection);
            DrawSidearmSection(svc, catalog, selection);
            DrawLethalSection(svc);
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.BeginVertical(GUILayout.Width(rightWidth), GUILayout.Height(height));
            DrawPreviewSection(svc, catalog, selection, rightWidth, height);
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();
        }

        if (repaint)
        {
            hasHover = hoverFound;
            hoveredSkin = hoverCandidate;
        }
    }

    private void DrawClassAttachmentsOnly(
        WeaponLoadoutService svc, WeaponLoadoutCatalog catalog, LoadoutSelection selection, float width, float height)
    {
        LoadoutWeaponEntry primary = catalog.FindWeapon(selection.PrimaryId);
        string title = primary != null ? primary.DisplayName + " — attachments" : "ATTACHMENTS";
        GUILayout.Label(title, headerStyle);
        DrawLargePreview(width, height);
        GUILayout.Label("Green = fitted · Red ghost = empty slot", captionSmallStyle);
        GUILayout.Space(8f);
        if (primary != null)
        {
            attachStyle.fontSize = 16;
            captionSmallStyle.fontSize = 14;
            DrawAttachmentSection(svc, primary, false);
        }
    }

    private void DrawCamoOnly(
        WeaponLoadoutService svc, WeaponLoadoutCatalog catalog, LoadoutSelection selection, float width, float height)
    {
        LoadoutWeaponEntry primary = catalog.FindWeapon(selection.PrimaryId);
        LoadoutWeaponEntry sidearm = catalog.FindWeapon(selection.SecondaryId);
        if (sidearm == null && camoTarget == CamoTarget.Karambit)
            camoTarget = CamoTarget.Primary;

        if (sidearm != null)
            DrawTargetSwitch(primary, sidearm);

        LoadoutWeaponEntry weapon = camoTarget == CamoTarget.Karambit && sidearm != null ? sidearm : primary;
        if (weapon == null)
        {
            GUILayout.Label("No weapon selected.", labelStyle);
            return;
        }

        WeaponSkinDefinition chosen = svc.GetSelectedSkin(weapon.Id);
        WeaponSkinDefinition displayed = hasHover ? hoveredSkin : chosen;
        string camoName = WeaponLoadoutCatalog.SkinDisplayName(displayed)
            + (displayed != null ? $" ({displayed.rarity})" : string.Empty);
        string owner = camoTarget == CamoTarget.Karambit ? "Karambit" : weapon.DisplayName;
        GUILayout.Label((hasHover ? "CAMO — previewing " : "CAMO — ") + owner + " · " + camoName, headerStyle);
        DrawLargePreview(width, height);
        GUILayout.Space(8f);
        DrawCamoList(svc, catalog, weapon, chosen, width);
    }

    private void DrawLargePreview(float width, float height)
    {
        float previewHeight = Mathf.Clamp(height * 0.68f, 320f, 620f);
        Rect previewRect = GUILayoutUtility.GetRect(width, previewHeight, GUILayout.ExpandWidth(true));
        GUI.Box(previewRect, GUIContent.none);
        if (Event.current.type == EventType.Repaint && rig != null && rig.Texture != null && rig.PartCount > 0)
            GUI.DrawTexture(previewRect, rig.Texture, ScaleMode.ScaleAndCrop, false);
    }

    /// <summary>Refresh the preview RT outside OnGUI (capture harness).</summary>
    public void ForcePreviewRender()
    {
        EnsurePreviewRig();
        if (rig == null)
            return;
        rig.SetActive(true);
        UpdatePreview();
        for (int i = 0; i < 4; i++)
        {
            rig.Tick(0.04f);
            if (rig.PreviewCamera != null)
                rig.PreviewCamera.Render();
        }
    }

    private void DrawClassSection(WeaponLoadoutService svc, WeaponLoadoutCatalog catalog, LoadoutSelection selection)
    {
        GUILayout.Label("CLASS", headerStyle);
        ClassDefinition[] classes = catalog.classes;
        if (classes == null || classes.Length == 0)
        {
            GUILayout.Label("No classes in catalog.", labelStyle);
            return;
        }

        int perRow = 2;
        int index = 0;
        while (index < classes.Length)
        {
            GUILayout.BeginHorizontal();
            for (int column = 0; column < perRow; column++, index++)
            {
                if (index >= classes.Length)
                {
                    GUILayout.FlexibleSpace();
                    continue;
                }

                ClassDefinition definition = classes[index];
                if (definition == null)
                {
                    GUILayout.FlexibleSpace();
                    continue;
                }

                bool selected = selection.ClassId == WeaponLoadoutCatalog.ClassIdOf(definition);
                if (SelectButton(definition.className, selected, 32f))
                {
                    ClassDefinition captured = definition;
                    pending.Enqueue(() => svc.SelectClass(captured));
                }
            }
            GUILayout.EndHorizontal();
        }

        ClassDefinition current = catalog.FindClass(selection.ClassId);
        if (current != null && !string.IsNullOrEmpty(current.description))
            GUILayout.Label(current.description, labelStyle);
        GUILayout.Space(8f);
    }

    private void DrawPrimarySection(WeaponLoadoutService svc, WeaponLoadoutCatalog catalog, LoadoutSelection selection)
    {
        GUILayout.Label("PRIMARY", headerStyle);
        List<LoadoutWeaponEntry> options = catalog.GetPrimaryOptions();
        for (int i = 0; i < options.Count; i++)
        {
            LoadoutWeaponEntry entry = options[i];
            bool selected = selection.PrimaryId == entry.Id;
            if (SelectButton(WeaponLabel(entry), selected, 30f))
            {
                LoadoutWeaponEntry captured = entry;
                pending.Enqueue(() => svc.SelectPrimary(captured));
            }
        }
        GUILayout.Space(8f);
    }

    private void DrawSidearmSection(WeaponLoadoutService svc, WeaponLoadoutCatalog catalog, LoadoutSelection selection)
    {
        GUILayout.Label("SIDEARM", headerStyle);
        LoadoutWeaponEntry sidearm = catalog.FindWeapon(selection.SecondaryId);
        GUILayout.Label((sidearm != null ? sidearm.DisplayName : "Karambit") + "  (always equipped)", labelStyle);
        if (sidearm != null && lobbyFocus != LobbyFocus.ClassAttachments)
            GUILayout.Label("Camo: " + WeaponLoadoutCatalog.SkinDisplayName(svc.GetSelectedSkin(sidearm.Id)), captionSmallStyle);
        GUILayout.Space(8f);
    }

    private void DrawLethalSection(WeaponLoadoutService svc)
    {
        GUILayout.Label("LETHAL", headerStyle);
        LethalKind current = svc.GetLethal();
        LethalKind[] kinds =
        {
            LethalKind.FragGrenade,
            LethalKind.Semtex,
            LethalKind.ThrowingKnife,
            LethalKind.Claymore
        };
        for (int i = 0; i < kinds.Length; i++)
        {
            LethalKind kind = kinds[i];
            bool selected = current == kind;
            if (SelectButton(LethalCatalog.DisplayName(kind), selected, 28f))
            {
                LethalKind captured = kind;
                pending.Enqueue(() => svc.SelectLethal(captured));
            }
        }

        GUILayout.Label(current == LethalKind.Claymore ? "G places mine" : "G throws", captionSmallStyle);
        GUILayout.Space(8f);
    }

    private void DrawPreviewSection(WeaponLoadoutService svc, WeaponLoadoutCatalog catalog, LoadoutSelection selection, float rightWidth, float height)
    {
        LoadoutWeaponEntry primary = catalog.FindWeapon(selection.PrimaryId);

        if (lobbyFocus == LobbyFocus.None)
        {
            string[] tabs =
            {
                "Primary: " + (primary != null ? primary.DisplayName : "-"),
                CamoTabLabel
            };
            int pickedTab = GUILayout.Toolbar((int)tab, tabs, tabStyle, GUILayout.Height(28f));
            if (pickedTab != (int)tab)
            {
                PageTab newTab = (PageTab)pickedTab;
                pending.Enqueue(() => tab = newTab);
            }
        }
        else if (lobbyFocus == LobbyFocus.ClassAttachments)
        {
            GUILayout.Label("ATTACHMENTS", headerStyle);
        }
        else if (lobbyFocus == LobbyFocus.CamoOnly)
        {
            GUILayout.Label("CAMO", headerStyle);
        }

        bool camoTab = tab == PageTab.CamoAttachments || lobbyFocus != LobbyFocus.None;
        bool bigGun = lobbyFocus == LobbyFocus.ClassAttachments;
        float previewHeight = bigGun
            ? Mathf.Clamp(height * 0.62f, 280f, 560f)
            : camoTab
                ? Mathf.Clamp(height * 0.22f, 64f, 200f)
                : Mathf.Clamp(height * 0.34f, 90f, 280f);
        Rect previewRect = GUILayoutUtility.GetRect(rightWidth, previewHeight, GUILayout.ExpandWidth(true));
        GUI.Box(previewRect, GUIContent.none);
        if (Event.current.type == EventType.Repaint && rig != null && rig.Texture != null && rig.PartCount > 0)
            GUI.DrawTexture(previewRect, rig.Texture, bigGun ? ScaleMode.ScaleAndCrop : ScaleMode.ScaleToFit, false);
        if (bigGun)
            GUILayout.Label("Green = fitted · Red ghost = empty slot", captionSmallStyle);

        if (primary == null)
        {
            GUILayout.Label("No weapon selected.", labelStyle);
            return;
        }

        if (camoTab)
        {
            DrawCamoAttachmentsTab(svc, catalog, selection, primary, rightWidth);
            return;
        }

        DrawWeaponTab(svc, catalog, primary);
        GUILayout.Space(4f);
        if (GUILayout.Button("Reset loadout to defaults", toggleStyle, GUILayout.Height(28f)))
            pending.Enqueue(() => svc.ResetToDefaults());
    }

    private void DrawWeaponTab(WeaponLoadoutService svc, WeaponLoadoutCatalog catalog, LoadoutWeaponEntry primary)
    {
        WeaponSkinDefinition chosen = svc.GetSelectedSkin(primary.Id);
        WeaponAttachment fitted = svc.GetAttachments(primary.Id);
        WeaponConfig config = WeaponAttachments.Apply(primary.EffectiveConfig, fitted);

        GUILayout.Label($"{primary.DisplayName}  ·  {primary.WeaponType}", captionStyle);
        if (config != null)
            GUILayout.Label($"Magazine {config.magazineSize}  ·  Reload {config.reloadTime:0.0}s", labelStyle);
        GUILayout.Label("Camo: " + WeaponLoadoutCatalog.SkinDisplayName(chosen) + (chosen != null ? $"  ({chosen.rarity})" : string.Empty), labelStyle);
        GUILayout.Label("Attachments: " + FittedNames(fitted), labelStyle);
        LoadoutWeaponEntry sidearm = catalog.FindWeapon(svc.Selection.SecondaryId);
        if (sidearm != null)
            GUILayout.Label(sidearm.DisplayName + " camo: " + WeaponLoadoutCatalog.SkinDisplayName(svc.GetSelectedSkin(sidearm.Id)), labelStyle);
        GUILayout.Space(6f);
        GUILayout.Label("Open " + CamoTabLabel + " — Camo and Attachments are separate panels; switch Primary / Karambit for skins. The sidearm is always the karambit.", captionSmallStyle);
        GUILayout.FlexibleSpace();
    }

    private void DrawCamoAttachmentsTab(WeaponLoadoutService svc, WeaponLoadoutCatalog catalog, LoadoutSelection selection, LoadoutWeaponEntry primary, float rightWidth)
    {
        LoadoutWeaponEntry sidearm = catalog.FindWeapon(selection.SecondaryId);
        if (sidearm == null && camoTarget == CamoTarget.Karambit)
            camoTarget = CamoTarget.Primary;

        if (lobbyFocus != LobbyFocus.ClassAttachments && sidearm != null)
            DrawTargetSwitch(primary, sidearm);

        if (lobbyFocus == LobbyFocus.None)
        {
            if (ShowsAttachmentsFor(camoTarget))
                DrawSectionSwitch();
            else
                GUILayout.Label("Karambit camo — no attachments on the sidearm.", captionSmallStyle);
        }
        else if (lobbyFocus == LobbyFocus.CamoOnly && camoTarget == CamoTarget.Karambit)
        {
            GUILayout.Label("Karambit camo — no attachments on the sidearm.", captionSmallStyle);
        }

        LoadoutWeaponEntry weapon = camoTarget == CamoTarget.Karambit && sidearm != null ? sidearm : primary;
        CamoSection section = EffectiveSection;
        if (section == CamoSection.Attachments)
        {
            DrawAttachmentSection(svc, primary, rightWidth < CamoTwoColumnWidth - 20f);
            return;
        }

        WeaponSkinDefinition chosen = svc.GetSelectedSkin(weapon.Id);
        WeaponSkinDefinition displayed = hasHover ? hoveredSkin : chosen;
        string camoName = WeaponLoadoutCatalog.SkinDisplayName(displayed) + (displayed != null ? $" ({displayed.rarity})" : string.Empty);
        string owner = camoTarget == CamoTarget.Karambit ? "Karambit" : weapon.DisplayName;
        GUILayout.Label((hasHover ? "CAMO — previewing " : "CAMO — ") + owner + " · " + camoName, headerStyle);
        DrawCamoList(svc, catalog, weapon, chosen, rightWidth);
    }

    private void DrawTargetSwitch(LoadoutWeaponEntry primary, LoadoutWeaponEntry sidearm)
    {
        string[] labels = { "Primary: " + primary.DisplayName, sidearm.DisplayName };
        int picked = GUILayout.Toolbar((int)camoTarget, labels, tabStyle, GUILayout.Height(26f));
        if (picked != (int)camoTarget)
        {
            CamoTarget wanted = (CamoTarget)picked;
            pending.Enqueue(() =>
            {
                camoTarget = wanted;
                if (!ShowsAttachmentsFor(wanted))
                    camoSection = CamoSection.Camo;
                skinScroll = Vector2.zero;
                attachmentScroll = Vector2.zero;
            });
        }
    }

    private void DrawSectionSwitch()
    {
        string[] labels = { CamoSectionLabel, AttachmentsSectionLabel };
        int picked = GUILayout.Toolbar((int)camoSection, labels, tabStyle, GUILayout.Height(26f));
        if (picked != (int)camoSection)
        {
            CamoSection wanted = (CamoSection)picked;
            pending.Enqueue(() =>
            {
                camoSection = wanted;
                if (wanted == CamoSection.Camo)
                    skinScroll = Vector2.zero;
                else
                    attachmentScroll = Vector2.zero;
            });
        }
    }

    private string attachmentCaption = string.Empty;

    private void DrawAttachmentSection(WeaponLoadoutService svc, LoadoutWeaponEntry weapon, bool compact)
    {
        WeaponConfig config = weapon.EffectiveConfig;
        bool classEdit = lobbyFocus == LobbyFocus.ClassAttachments;
        if (!classEdit)
            GUILayout.Label(weapon.DisplayName, captionSmallStyle);
        if (config == null || config.IsMelee || WeaponAttachments.AllowedFor(config).Count == 0)
        {
            GUILayout.Label("No attachments.", labelStyle);
            return;
        }

        attachmentScroll = GUILayout.BeginScrollView(attachmentScroll, false, false, GUILayout.ExpandHeight(true));

        WeaponAttachment fitted = svc.GetAttachments(weapon.Id);
        IReadOnlyList<AttachmentRow> rows = WeaponAttachments.Rows;
        float labelW = classEdit ? 128f : (compact ? 72f : 84f);
        float btnH = classEdit ? 44f : 26f;
        for (int s = 0; s < rows.Count; s++)
        {
            List<WeaponAttachment> kinds = WeaponAttachments.KindsInRow(rows[s]);
            if (kinds.Count == 0)
                continue;

            GUILayout.BeginHorizontal();
            GUILayout.Label(rows[s].Label, captionSmallStyle, GUILayout.Width(labelW), GUILayout.Height(btnH));
            for (int i = 0; i < kinds.Count; i++)
            {
                WeaponAttachment kind = kinds[i];
                bool allowed = WeaponAttachments.IsAllowed(config, kind);
                bool on = (fitted & kind) != 0;
                // Class Edit keeps short labels so the row stays attachments-only and readable.
                string label = WeaponAttachments.ShortName(kind);

                GUI.enabled = allowed;
                Color prev = GUI.backgroundColor;
                if (allowed)
                    GUI.backgroundColor = on ? new Color(0.35f, 0.9f, 0.55f) : new Color(0.55f, 0.28f, 0.22f);
                Rect rect = GUILayoutUtility.GetRect(
                    new GUIContent(label),
                    attachStyle,
                    GUILayout.Height(btnH),
                    GUILayout.MinWidth(classEdit ? 140f : 72f),
                    GUILayout.ExpandWidth(true));
                bool toggled = GUI.Toggle(rect, on, label, attachStyle);
                GUI.backgroundColor = prev;
                GUI.enabled = true;
                if (allowed && toggled != on)
                {
                    string weaponId = weapon.Id;
                    WeaponAttachment captured = kind;
                    pending.Enqueue(() => svc.ToggleAttachment(weaponId, captured));
                }
            }

            GUILayout.EndHorizontal();
        }

        GUILayout.EndScrollView();
        attachmentCaption = string.Empty;
    }

    private static string FittedNames(WeaponAttachment fitted)
    {
        string names = string.Empty;
        IReadOnlyList<WeaponAttachment> kinds = WeaponAttachments.Kinds;
        for (int i = 0; i < kinds.Count; i++)
        {
            if ((fitted & kinds[i]) != 0)
                names += (names.Length > 0 ? ", " : string.Empty) + WeaponAttachments.DisplayName(kinds[i]);
        }

        return names.Length > 0 ? names : "none";
    }

    private static string UnavailableReason(WeaponConfig config, WeaponAttachment kind)
    {
        if ((kind == WeaponAttachment.RedDot || kind == WeaponAttachment.Holographic || kind == WeaponAttachment.Thermal
            || kind == WeaponAttachment.Scope2x || kind == WeaponAttachment.Scope4x) && ScopeProfile.BuiltIn(config) != null)
            return "Not available: this weapon already has a scope.";
        if ((kind == WeaponAttachment.Scope2x || kind == WeaponAttachment.Scope4x)
            && config.weaponType != WeaponType.AssaultRifle && config.weaponType != WeaponType.LMG)
            return "Not available: magnified scopes fit assault rifles and LMGs.";
        if ((kind == WeaponAttachment.ExtendedMag || kind == WeaponAttachment.DrumMag) && config.perShellReload)
            return "Not available: tube magazine.";
        if (kind == WeaponAttachment.ArmorPiercing && config.weaponType == WeaponType.Shotgun)
            return "Not available: shotguns fire pellets.";
        return "Not available on this weapon.";
    }

    private void DrawCamoList(WeaponLoadoutService svc, WeaponLoadoutCatalog catalog, LoadoutWeaponEntry weapon, WeaponSkinDefinition chosen, float rightWidth)
    {
        bool repaint = Event.current.type == EventType.Repaint;
        Vector2 mouseOuter = Event.current.mousePosition;

        skinScroll = GUILayout.BeginScrollView(skinScroll, false, false, GUILayout.ExpandHeight(true));

        int count = (catalog.skins != null ? catalog.skins.Length : 0) + 1;
        int perRow = rightWidth >= CamoTwoColumnWidth ? 2 : 1;
        for (int index = 0; index < count;)
        {
            GUILayout.BeginHorizontal();
            for (int column = 0; column < perRow; column++, index++)
            {
                if (index >= count)
                {
                    GUILayout.FlexibleSpace();
                    continue;
                }

                WeaponSkinDefinition skin = index == 0 ? null : catalog.skins[index - 1];
                if (index != 0 && skin == null)
                {
                    GUILayout.FlexibleSpace();
                    continue;
                }

                bool selected = skin == chosen;
                Rect rect = GUILayoutUtility.GetRect(GUIContent.none, camoStyle, GUILayout.Height(CamoRowHeight), GUILayout.ExpandWidth(true));
                Color previous = GUI.contentColor;
                GUI.contentColor = RarityColor(skin);
                bool now = GUI.Toggle(rect, selected, WeaponLoadoutCatalog.SkinDisplayName(skin), camoStyle);
                GUI.contentColor = previous;

                if (repaint)
                {
                    DrawSwatch(rect, skin);
                    skinRects.Add(new KeyValuePair<Rect, WeaponSkinDefinition>(rect, skin));
                }

                if (now && !selected)
                {
                    WeaponSkinDefinition captured = skin;
                    string weaponId = weapon.Id;
                    pending.Enqueue(() => svc.SelectSkin(weaponId, captured));
                }
            }
            GUILayout.EndHorizontal();
        }

        GUILayout.EndScrollView();

        if (repaint)
        {
            Rect viewRect = GUILayoutUtility.GetLastRect();
            if (viewRect.Contains(mouseOuter))
            {
                Vector2 inner = mouseOuter - viewRect.position + skinScroll;
                for (int i = 0; i < skinRects.Count; i++)
                {
                    if (skinRects[i].Key.Contains(inner))
                    {
                        hoverFound = true;
                        hoverCandidate = skinRects[i].Value;
                        break;
                    }
                }
            }
        }
    }

    private static void DrawSwatch(Rect row, WeaponSkinDefinition skin)
    {
        float size = row.height - 8f;
        Rect tile = new Rect(row.x + 6f, row.y + 4f, size, size);
        Texture texture = CamoSwatch.TileTexture(skin, out Rect uv);
        GUI.DrawTextureWithTexCoords(tile, texture, uv, false);

        Color previous = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.85f);
        GUI.DrawTexture(new Rect(tile.x - 1f, tile.y - 1f, tile.width + 2f, 1f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(tile.x - 1f, tile.yMax, tile.width + 2f, 1f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(tile.x - 1f, tile.y, 1f, tile.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(tile.xMax, tile.y, 1f, tile.height), Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private bool SelectButton(string label, bool selected, float height)
    {
        bool now = GUILayout.Toggle(selected, label, toggleStyle, GUILayout.Height(height));
        return now && !selected;
    }

    private static string WeaponLabel(LoadoutWeaponEntry entry)
    {
        return entry.IsMelee ? $"{entry.DisplayName}  (melee)" : $"{entry.DisplayName}  ({entry.WeaponType})";
    }

    private static Color RarityColor(WeaponSkinDefinition skin)
    {
        if (skin == null)
            return Color.white;

        switch (skin.rarity)
        {
            case WeaponSkinDefinition.SkinRarity.Uncommon:
                return new Color(0.55f, 1f, 0.55f);
            case WeaponSkinDefinition.SkinRarity.Rare:
                return new Color(0.5f, 0.75f, 1f);
            case WeaponSkinDefinition.SkinRarity.Epic:
                return new Color(0.85f, 0.6f, 1f);
            case WeaponSkinDefinition.SkinRarity.Legendary:
                return new Color(1f, 0.75f, 0.3f);
            default:
                return Color.white;
        }
    }

    private void EnsureStyles()
    {
        if (stylesReady)
            return;

        headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
        headerStyle.normal.textColor = new Color(1f, 0.85f, 0.4f);
        toggleStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, alignment = TextAnchor.MiddleLeft };
        toggleStyle.padding = new RectOffset(10, 6, 2, 2);
        toggleStyle.clipping = TextClipping.Clip;
        tabStyle = new GUIStyle(toggleStyle) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
        tabStyle.padding = new RectOffset(4, 4, 2, 2);
        attachStyle = new GUIStyle(toggleStyle)
        {
            fontSize = 15,
            clipping = TextClipping.Overflow,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false
        };
        attachStyle.padding = new RectOffset(10, 10, 4, 4);
        camoStyle = new GUIStyle(toggleStyle) { fontSize = 13 };
        camoStyle.padding = new RectOffset((int)(CamoRowHeight + 6f), 4, 2, 2);
        camoStyle.clipping = TextClipping.Clip;
        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
        labelStyle.normal.textColor = new Color(0.9f, 0.9f, 0.9f);
        captionSmallStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true };
        captionSmallStyle.normal.textColor = new Color(0.68f, 0.72f, 0.78f);
        captionSmallStyle.padding = new RectOffset(10, 4, 0, 2);
        captionStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
        captionStyle.normal.textColor = Color.white;
        stylesReady = true;
    }
}
