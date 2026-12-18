using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Full-screen desktop lobby before entering a map: player preview, skins, loadout, maps, modes and Play.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-60)]
public sealed class DesktopLobbyMenu : MonoBehaviour
{
    public enum LobbySection
    {
        Home = 0,
        PlayerSkins = 1,
        ClassEdit = 2,
        CamoEdit = 3,
        Maps = 4,
        Settings = 5
    }

    private static DesktopLobbyMenu instance;

    private readonly Queue<Action> pending = new Queue<Action>(8);

    private LobbyPlayerStage stage;
    private WeaponLoadoutService loadoutService;
    private WeaponSelectionPage loadoutPage;
    private ILoadoutMenuPage activePage;

    private LobbySection section = LobbySection.Home;
    private HuntMode huntMode = HuntMode.None;
    private int mapIndex = -1;
    private Vector2 skinScroll;
    private Vector2 mapScroll;
    private string statusMessage;
    private float statusUntil;

    private GUIStyle titleStyle;
    private GUIStyle brandTitleStyle;
    private GUIStyle subtitleStyle;
    private GUIStyle navStyle;
    private GUIStyle navActiveStyle;
    private GUIStyle labelStyle;
    private GUIStyle playStyle;
    private GUIStyle cardStyle;
    private bool stylesReady;

    public static DesktopLobbyMenu Instance => instance;
    public LobbySection Section => section;
    public HuntMode SelectedHuntMode => huntMode;
    public int SelectedMapIndex => mapIndex;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        stage = GetComponent<LobbyPlayerStage>() ?? gameObject.AddComponent<LobbyPlayerStage>();
        loadoutService = GetComponent<WeaponLoadoutService>() ?? gameObject.AddComponent<WeaponLoadoutService>();
        loadoutService.ApplyToPlayer = false;
        loadoutPage = GetComponent<WeaponSelectionPage>() ?? gameObject.AddComponent<WeaponSelectionPage>();

        EnsureMapIndex();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
        ReleasePage();
    }

    private void Update()
    {
        while (pending.Count > 0)
            pending.Dequeue().Invoke();

        if (stage != null)
            stage.RefreshPreview(PlayerSkins.SelectedId);

        HandleKeyboardShortcuts();
    }

    private void OnGUI()
    {
        float scale = GuiScale.Resolve(Screen.width, Screen.height);
        Matrix4x4 previous = GUI.matrix;
        try
        {
            GUI.matrix = GuiScale.Matrix(scale);
            DrawLobby(Screen.width / scale, Screen.height / scale);
        }
        finally
        {
            GUI.matrix = previous;
        }
    }

    public void SetSection(LobbySection value)
    {
        if (section == value)
            return;
        ReleasePage();
        section = value;
        AcquirePage();
        if (loadoutPage == null)
            return;
        if (section == LobbySection.ClassEdit)
            loadoutPage.SetLobbyFocus(WeaponSelectionPage.LobbyFocus.ClassAttachments);
        else if (section == LobbySection.CamoEdit)
            loadoutPage.SetLobbyFocus(WeaponSelectionPage.LobbyFocus.CamoOnly);
        else
            loadoutPage.SetLobbyFocus(WeaponSelectionPage.LobbyFocus.None);
    }

    public void SetHuntMode(HuntMode mode)
    {
        huntMode = mode;
        EnsureMapIndex();
    }

    public void SetMapIndex(int index)
    {
        if (index < 0 || index >= MapCatalog.Count)
            return;
        mapIndex = index;
    }

    public bool TryPlay()
    {
        EnsureMapIndex();
        if (mapIndex < 0)
        {
            SetStatus("Choose a map first.");
            return false;
        }

        string sceneName = MapCatalog.Maps[mapIndex].SceneName;
        if (huntMode != HuntMode.None)
        {
            if (!HuntLaunch.TryLaunch(huntMode, sceneName))
            {
                SetStatus("Hunt cannot start on this map right now.");
                return false;
            }

            SetStatus("Deploying...");
            enabled = false;
            return true;
        }

        if (!MapCatalog.IsInBuild(sceneName))
        {
            SetStatus(MapCatalog.Maps[mapIndex].DisplayName + " is not in Build Settings.");
            return false;
        }

        HuntLaunch.NotifyOrdinaryMapLoadStarted();
        SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        SetStatus("Loading " + MapCatalog.Maps[mapIndex].DisplayName + "...");
        enabled = false;
        return true;
    }

    private const float HeaderHeight = 100f;

    private void DrawLobby(float vw, float vh)
    {
        EnsureStyles();
        Rect full = new Rect(0f, 0f, vw, vh);
        GUI.DrawTexture(full, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
            new Color(0.03f, 0.05f, 0.09f), 0f, 0f);
        DrawBackdrop(full);

        const float pad = 20f;
        const float navW = 196f;
        // Class/Camo Edit: drop the hero column so the large weapon preview fills the page.
        bool loadoutFocus = section == LobbySection.ClassEdit || section == LobbySection.CamoEdit;
        float heroW = loadoutFocus ? 0f : Mathf.Min(380f, vw * 0.34f);
        float contentW = Mathf.Max(320f, vw - navW - heroW - pad * (loadoutFocus ? 3f : 4f));
        // Columns sit below the brand header so nav/hero/content cannot cover title + subtitle.
        float top = HeaderHeight + 8f;
        float rowH = Mathf.Max(120f, vh - top - pad - 56f);

        GUILayout.BeginArea(new Rect(pad, top, navW, rowH));
        DrawNavigation(navW);
        GUILayout.EndArea();

        if (!loadoutFocus)
        {
            GUILayout.BeginArea(new Rect(pad + navW + pad, top, heroW, rowH));
            DrawHero(heroW, rowH);
            GUILayout.EndArea();
        }

        float contentX = pad + navW + pad + (loadoutFocus ? 0f : heroW + pad);
        GUILayout.BeginArea(new Rect(contentX, top, contentW, rowH));
        DrawContent(contentW, rowH);
        GUILayout.EndArea();

        DrawFooter(vw, vh);
    }

    private void DrawBackdrop(Rect full)
    {
        if (Event.current.type != EventType.Repaint)
            return;

        Rect band = new Rect(full.x, full.y, full.width, HeaderHeight);
        GUI.DrawTexture(band, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
            new Color(0.06f, 0.08f, 0.14f, 0.95f), 0f, 0f);

        const string brand = "OPERATIONS";
        const string tagline = "Configure your operator · Select a theater · Deploy";
        float textW = full.width - 48f;
        float titleH = brandTitleStyle.CalcHeight(new GUIContent(brand), textW);
        float subH = subtitleStyle.CalcHeight(new GUIContent(tagline), textW);
        float titleY = full.y + 14f;
        float subY = titleY + titleH + 10f;

        GUI.Label(new Rect(full.x + 24f, titleY, textW, titleH), brand, brandTitleStyle);
        GUI.Label(new Rect(full.x + 24f, subY, textW, subH), tagline, subtitleStyle);
    }

    private void DrawNavigation(float width)
    {
        GUILayout.Space(8f);
        DrawNavButton("HOME", LobbySection.Home, width);
        DrawNavButton("PLAYER SKINS", LobbySection.PlayerSkins, width);
        DrawNavButton("CLASS EDIT", LobbySection.ClassEdit, width);
        DrawNavButton("CAMO EDIT", LobbySection.CamoEdit, width);
        DrawNavButton("MAPS", LobbySection.Maps, width);
        DrawNavButton("SETTINGS", LobbySection.Settings, width);
        GUILayout.FlexibleSpace();
        GUILayout.Label("Esc in-match opens loadout\nL = quick loadout tab", labelStyle);
    }

    private void DrawNavButton(string label, LobbySection target, float width)
    {
        bool active = section == target;
        if (GUILayout.Button(label, active ? navActiveStyle : navStyle, GUILayout.Width(width), GUILayout.Height(42f))
            && !active)
            pending.Enqueue(() => SetSection(target));
    }

    private void DrawHero(float width, float height)
    {
        float previewH = Mathf.Clamp(height * 0.62f, 280f, 520f);
        Rect frame = GUILayoutUtility.GetRect(width, previewH, GUILayout.ExpandWidth(true));
        GUI.Box(frame, GUIContent.none);
        if (Event.current.type == EventType.Repaint && stage != null && stage.Texture != null)
            GUI.DrawTexture(frame, stage.Texture, ScaleMode.ScaleToFit, false);

        GUILayout.Space(10f);
        GUILayout.Label(PlayerSkins.DisplayName(PlayerSkins.SelectedId), titleStyle);
        GUILayout.Label(loadoutSummary(), labelStyle);
        GUILayout.Space(8f);
        DrawModePicker(width);
    }

    private string loadoutSummary()
    {
        if (loadoutService == null || loadoutService.Catalog == null)
            return "Loadout catalog unavailable.";
        var selection = loadoutService.Selection;
        var cls = loadoutService.Catalog.FindClass(selection.ClassId);
        var primary = loadoutService.Catalog.FindWeapon(selection.PrimaryId);
        string primaryName = primary != null ? primary.DisplayName : "—";
        return (cls != null ? cls.className : "Class") + " · " + primaryName;
    }

    private void DrawModePicker(float width)
    {
        GUILayout.Label("MODE", subtitleStyle);
        string[] labels = { "FREE PLAY", "SOLO HUNT", "SQUAD HUNT" };
        int picked = GUILayout.Toolbar(HuntModeToIndex(huntMode), labels, navStyle, GUILayout.Height(32f));
        HuntMode wanted = IndexToHuntMode(picked);
        if (wanted != huntMode)
            pending.Enqueue(() => SetHuntMode(wanted));
    }

    private void DrawContent(float width, float height)
    {
        float bodyH = height - 72f;
        GUILayout.BeginVertical(GUILayout.Height(height));
        string heading = SectionHeading(section);
        GUILayout.Label(heading, titleStyle);
        GUILayout.Space(6f);

        GUILayout.BeginVertical(GUILayout.Height(bodyH));
        switch (section)
        {
            case LobbySection.Home:
                DrawHome(width, bodyH);
                break;
            case LobbySection.PlayerSkins:
                DrawSkins(width, bodyH);
                break;
            case LobbySection.ClassEdit:
            case LobbySection.CamoEdit:
                if (loadoutPage != null)
                    loadoutPage.DrawPage(width, bodyH);
                break;
            case LobbySection.Maps:
                DrawMaps(width, bodyH);
                break;
            case LobbySection.Settings:
                DrawSettings(width);
                break;
        }

        GUILayout.EndVertical();
        GUILayout.EndVertical();
    }

    private void DrawHome(float width, float height)
    {
        GUILayout.Label("Ready up from here or use the left rail for details.", labelStyle);
        GUILayout.Space(12f);
        GUILayout.Label("Current map: " + MapLabel(mapIndex), subtitleStyle);
        GUILayout.Label("Mode: " + HuntModeLabel(huntMode), labelStyle);
        GUILayout.Space(8f);
        GUILayout.Label("Class edit: class, primary, and attachments. Camo edit: weapon and karambit skins only.", labelStyle);
        GUILayout.FlexibleSpace();
    }

    private void DrawSkins(float width, float height)
    {
        skinScroll = GUILayout.BeginScrollView(skinScroll, GUILayout.Width(width), GUILayout.Height(height));
        IReadOnlyList<string> ids = PlayerSkins.Ids;
        string selected = PlayerSkins.SelectedId;
        for (int i = 0; i < ids.Count; i++)
        {
            string id = ids[i];
            bool on = selected == id;
            bool picked = GUILayout.Toggle(on, PlayerSkins.DisplayName(id), cardStyle, GUILayout.Height(40f));
            if (picked && !on)
            {
                string captured = id;
                pending.Enqueue(() =>
                {
                    PlayerSkins.Select(captured);
                    stage?.RefreshPreview(captured);
                });
            }
        }

        GUILayout.EndScrollView();
    }

    private void DrawMaps(float width, float height)
    {
        MapSelector selector = MapSelector.EnsureInstance();
        float listH = Mathf.Max(160f, height - 56f);
        int clicked = MapCardsView.Draw(width, listH, ref mapScroll, mapIndex, selector);
        if (clicked >= 0)
            pending.Enqueue(() => SetMapIndex(clicked));
        GUILayout.Label("PgUp / PgDn still cycle maps in-game. Hunt modes require supported theaters (not Test Range).", labelStyle);
    }

    private void DrawSettings(float width)
    {
        GUILayout.Label("Gun volume", subtitleStyle);
        GUILayout.BeginHorizontal();
        float current = GunSounds.MasterVolume;
        float next = GUILayout.HorizontalSlider(current, 0f, 1f, GUILayout.Width(width - 80f));
        GUILayout.Label(Mathf.RoundToInt(next * 100f) + "%", labelStyle, GUILayout.Width(48f));
        GUILayout.EndHorizontal();
        if (!Mathf.Approximately(next, current))
            GunSounds.MasterVolume = next;

        GUILayout.Space(16f);
        GUILayout.Label("Movement · Shift+W then C slide · hold Space bhop · hold C crouch", labelStyle);
        GUILayout.Space(8f);
        GUILayout.Label("In any match, Esc → Return to Lobby brings you back here.", labelStyle);
    }

    private void DrawFooter(float vw, float vh)
    {
        const float h = 56f;
        Rect bar = new Rect(0f, vh - h, vw, h);
        if (Event.current.type == EventType.Repaint)
            GUI.DrawTexture(bar, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.05f, 0.07f, 0.12f, 0.92f), 0f, 0f);

        float playW = 220f;
        Rect playRect = new Rect(vw - playW - 24f, vh - h + 8f, playW, 40f);
        Color prev = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.25f, 0.82f, 0.42f);
        if (GUI.Button(playRect, "PLAY", playStyle))
            pending.Enqueue(() => { TryPlay(); });
        GUI.backgroundColor = prev;

        string status = Time.unscaledTime < statusUntil ? statusMessage : string.Empty;
        if (!string.IsNullOrEmpty(status))
            GUI.Label(new Rect(24f, vh - h + 14f, vw - playW - 60f, 28f), status, labelStyle);
        else
            GUI.Label(new Rect(24f, vh - h + 14f, vw - playW - 60f, 28f),
                MapLabel(mapIndex) + " · " + HuntModeLabel(huntMode), labelStyle);
    }

    private void HandleKeyboardShortcuts()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) SetSection(LobbySection.Home);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SetSection(LobbySection.PlayerSkins);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SetSection(LobbySection.ClassEdit);
        if (Input.GetKeyDown(KeyCode.Alpha4)) SetSection(LobbySection.CamoEdit);
        if (Input.GetKeyDown(KeyCode.Alpha5)) SetSection(LobbySection.Maps);
        if (Input.GetKeyDown(KeyCode.Alpha6)) SetSection(LobbySection.Settings);
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            TryPlay();
    }

    private void AcquirePage()
    {
        if (section != LobbySection.ClassEdit && section != LobbySection.CamoEdit)
            return;
        activePage = loadoutPage;
        if (activePage != null)
            LoadoutMenuPages.AcquireView(activePage);
    }

    private void ReleasePage()
    {
        if (activePage != null)
        {
            LoadoutMenuPages.ReleaseView(activePage);
            activePage = null;
        }

        if (loadoutPage != null && section != LobbySection.ClassEdit && section != LobbySection.CamoEdit)
            loadoutPage.SetLobbyFocus(WeaponSelectionPage.LobbyFocus.None);
    }

    private void EnsureMapIndex()
    {
        MapSelector selector = MapSelector.EnsureInstance();
        if (mapIndex >= 0 && mapIndex < MapCatalog.Count)
        {
            if (huntMode == HuntMode.None || HuntLaunch.Supports(MapCatalog.Maps[mapIndex].SceneName))
                return;
        }

        for (int i = 0; i < MapCatalog.Count; i++)
        {
            if (!selector.IsMapAvailable(i))
                continue;
            string scene = MapCatalog.Maps[i].SceneName;
            if (huntMode != HuntMode.None && !HuntLaunch.Supports(scene))
                continue;
            mapIndex = i;
            return;
        }

        mapIndex = MapCatalog.IndexOfScene("TestRange");
        if (mapIndex < 0)
            mapIndex = 0;
    }

    private void SetStatus(string message)
    {
        statusMessage = message;
        statusUntil = Time.unscaledTime + 4f;
    }

    private static int HuntModeToIndex(HuntMode mode)
    {
        switch (mode)
        {
            case HuntMode.Solo: return 1;
            case HuntMode.Squad: return 2;
            default: return 0;
        }
    }

    private static HuntMode IndexToHuntMode(int index)
    {
        switch (index)
        {
            case 1: return HuntMode.Solo;
            case 2: return HuntMode.Squad;
            default: return HuntMode.None;
        }
    }

    private static string SectionHeading(LobbySection value)
    {
        switch (value)
        {
            case LobbySection.PlayerSkins: return "PLAYER SKINS";
            case LobbySection.ClassEdit: return "CLASS & ATTACHMENTS";
            case LobbySection.CamoEdit: return "CAMO";
            case LobbySection.Maps: return "THEATER SELECT";
            case LobbySection.Settings: return "SETTINGS";
            default: return "COMMAND";
        }
    }

    private static string HuntModeLabel(HuntMode mode)
    {
        switch (mode)
        {
            case HuntMode.Solo: return "Solo Hunt";
            case HuntMode.Squad: return "Squad Hunt";
            default: return "Free Play";
        }
    }

    private static string MapLabel(int index)
    {
        if (index < 0 || index >= MapCatalog.Count)
            return "No map";
        return MapCatalog.Maps[index].DisplayName;
    }

    private void EnsureStyles()
    {
        if (stylesReady)
            return;

        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
        titleStyle.normal.textColor = Color.white;
        brandTitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 28,
            fontStyle = FontStyle.Bold,
            clipping = TextClipping.Overflow,
            wordWrap = false
        };
        brandTitleStyle.normal.textColor = Color.white;
        subtitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            clipping = TextClipping.Overflow,
            wordWrap = false
        };
        subtitleStyle.normal.textColor = new Color(0.55f, 0.75f, 1f);
        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
        labelStyle.normal.textColor = new Color(0.82f, 0.86f, 0.92f);
        navStyle = new GUIStyle(GUI.skin.button) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
        navStyle.padding = new RectOffset(14, 8, 6, 6);
        navActiveStyle = new GUIStyle(navStyle);
        navActiveStyle.normal.textColor = new Color(0.35f, 0.95f, 0.55f);
        playStyle = new GUIStyle(GUI.skin.button) { fontSize = 18, fontStyle = FontStyle.Bold };
        cardStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, alignment = TextAnchor.MiddleLeft };
        cardStyle.padding = new RectOffset(12, 6, 4, 4);
        stylesReady = true;
    }
}