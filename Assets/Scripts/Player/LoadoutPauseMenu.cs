using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Escape / hotkey menu: a desktop main-menu hub (maps + loadout), a focused loadout page, and a full map picker.
/// Built with IMGUI so it works without UI prefab wiring. Esc toggles the hub, <see cref="loadoutHotkey"/> (L)
/// toggles straight onto the loadout tab. Closing always restores cursor lock and time scale.
/// </summary>
[DefaultExecutionOrder(-50)]
public class LoadoutPauseMenu : MonoBehaviour
{
    public enum MenuTab
    {
        Hub = 0,
        Loadout = 1,
        Map = 2
    }

    [SerializeField] private ClassLoadoutApplier loadoutApplier;
    [SerializeField] private TestRangeClassSelector classSelector;
    [SerializeField] private WeaponSwitcher weaponSwitcher;
    [SerializeField] private FirstPersonCamera firstPersonCamera;
    [SerializeField] private bool pauseTimeScale = false;
    [SerializeField] private KeyCode loadoutHotkey = KeyCode.L;
    private PlayerWeaponBridge weaponBridge;
    private bool open;
    private MenuTab tab = MenuTab.Hub;
    private float previousTimeScale = 1f;
    private int pendingTab = -1;
    private ILoadoutMenuPage shownPage;
    private GUIStyle titleStyle;
    private GUIStyle buttonStyle;
    private GUIStyle labelStyle;
    private GUIStyle sectionStyle;
    private bool stylesReady;
    private Vector2 mapScroll;
    private Vector2 hubMapScroll;

    private const float VolumeRowHeight = 46f;

    public bool IsOpen => open;

    /// <summary>
    /// Another full-screen menu (the tactical class select) needs the cursor free, so closing this menu must not lock it
    /// again. The owner sets it every frame while its screen is up.
    /// </summary>
    public static bool KeepCursorFree { get; set; }

    /// <summary>
    /// When set (the tactical class select is open) the menu shows a green button that runs it and closes the menu, so the
    /// round can be started from the Escape menu as well.
    /// </summary>
    public static System.Action ReadyAction { get; set; }

    public static string ReadyLabel { get; set; }

    /// <summary>True while an Escape menu is open (other overlays keep out of their way).</summary>
    public static bool AnyMenuOpen { get; private set; }

    public const string LobbySceneName = "Lobby";

    private static bool suppressOpenOnSpawn;

    /// <summary>Scene file name of the desktop lobby (<see cref="LobbySceneName"/>).</summary>
    public static string LobbyScene => LobbySceneName;

    /// <summary>Active modes register teardown here so returning to the lobby does not require menu code to reference them.</summary>
    public static Action BeforeReturnToLobby;

    /// <summary>Called by the lobby or hunt launcher so the in-match menu does not open when the map finishes loading.</summary>
    public static void NotifyMatchLaunchFromLobby()
    {
        suppressOpenOnSpawn = true;
    }

    /// <summary>True when a launch from the lobby asked menus to stay closed after the next scene load.</summary>
    public static bool ShouldSuppressOpenOnSpawn => suppressOpenOnSpawn;

    /// <summary>Clears one-shot suppress flag (tests and spawn hooks).</summary>
    public static void ClearSuppressOpenOnSpawn()
    {
        suppressOpenOnSpawn = false;
    }

    /// <summary>True when the active scene is already the desktop lobby.</summary>
    public static bool IsInLobbyScene()
    {
        return string.Equals(SceneManager.GetActiveScene().name, LobbySceneName, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>True when leaving the current map for the lobby is available (not already there, lobby in build).</summary>
    public static bool CanReturnToLobby()
    {
        if (IsInLobbyScene())
            return false;
        return MapCatalog.IsInBuild(LobbySceneName) || Application.CanStreamedLevelBeLoaded(LobbySceneName);
    }

    /// <summary>Leaves the match map, runs <see cref="BeforeReturnToLobby"/> (Hunt teardown), and loads the lobby.</summary>
    public static bool ReturnToLobby()
    {
        if (IsInLobbyScene())
            return false;

        Time.timeScale = 1f;
        KeepCursorFree = false;
        AnyMenuOpen = false;
        suppressOpenOnSpawn = false;

        var menu = FindAnyObjectByType<LoadoutPauseMenu>();
        if (menu != null && menu.open)
            menu.SetOpen(false);

        var camera = FindAnyObjectByType<FirstPersonCamera>();
        if (camera != null)
            camera.SetCursorLock(false);
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        BeforeReturnToLobby?.Invoke();

        if (!MapCatalog.IsInBuild(LobbySceneName) && !Application.CanStreamedLevelBeLoaded(LobbySceneName))
        {
            Debug.LogWarning("[LoadoutPauseMenu] " + LobbySceneName + " is not in Build Settings.");
            return false;
        }

        SceneManager.LoadSceneAsync(LobbySceneName, LoadSceneMode.Single);
        return true;
    }

    /// <summary>The panel rectangle in virtual (scaled) GUI units for a virtual screen of <paramref name="vw"/> by <paramref name="vh"/>.</summary>
    public static Rect PanelRect(float vw, float vh, bool wide)
    {
        float w = wide ? Mathf.Min(1180f, vw - 24f) : Mathf.Min(460f, vw - 20f);
        float h = Mathf.Min(wide ? 740f : 560f, vh - 16f);
        return new Rect((vw - w) * 0.5f, (vh - h) * 0.5f, w, h);
    }

    /// <summary>The GUI scale the menu is drawn with at the current window size.</summary>
    public static float CurrentScale => GuiScale.Resolve(Screen.width, Screen.height);
    public MenuTab CurrentTab => tab;
    public KeyCode LoadoutHotkey => loadoutHotkey;

    private void Start()
    {
        if (suppressOpenOnSpawn && open)
            SetOpen(false);
        suppressOpenOnSpawn = false;
    }

    private void Awake()
    {
        if (suppressOpenOnSpawn)
            open = false;

        if (loadoutApplier == null)
            loadoutApplier = GetComponent<ClassLoadoutApplier>() ?? FindAnyObjectByType<ClassLoadoutApplier>();
        if (classSelector == null)
            classSelector = GetComponent<TestRangeClassSelector>() ?? FindAnyObjectByType<TestRangeClassSelector>();
        if (weaponSwitcher == null)
            weaponSwitcher = GetComponentInChildren<WeaponSwitcher>(true) ?? FindAnyObjectByType<WeaponSwitcher>();
        if (firstPersonCamera == null)
            firstPersonCamera = GetComponentInChildren<FirstPersonCamera>(true) ?? FindAnyObjectByType<FirstPersonCamera>();
        if (weaponBridge == null)
            weaponBridge = GetComponent<PlayerWeaponBridge>() ?? FindAnyObjectByType<PlayerWeaponBridge>();
    }

    private void Update()
    {
        if (pendingTab >= 0)
        {
            SetTab((MenuTab)pendingTab);
            pendingTab = -1;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (!open)
                OpenTab(MenuTab.Hub);
            else
                SetOpen(false);
        }
        else if (Input.GetKeyDown(loadoutHotkey))
            ToggleTab(MenuTab.Loadout);
    }

    /// <summary>
    /// Opens the menu on <paramref name="target"/>, or closes it when it is already open on that tab.
    /// </summary>
    public void ToggleTab(MenuTab target)
    {
        if (open && tab == target)
        {
            SetOpen(false);
            return;
        }

        OpenTab(target);
    }

    public void OpenTab(MenuTab target)
    {
        SetTab(target);
        SetOpen(true);
    }

    /// <summary>Runs <see cref="ReadyAction"/> (if any) after closing the menu: what the green READY button does.</summary>
    public void PressReady()
    {
        System.Action ready = ReadyAction;
        SetOpen(false);
        ready?.Invoke();
    }

    public void SetOpen(bool value)
    {
        bool wasOpen = open;
        open = value;
        AnyMenuOpen = value;

        bool free = open || KeepCursorFree;
        if (firstPersonCamera != null)
            firstPersonCamera.SetCursorLock(!free);
        else
        {
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }

        if (pauseTimeScale)
        {
            if (open && !wasOpen)
                previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = open ? 0f : previousTimeScale;
        }

        SetGameplayInputSuppressed(open);
        RefreshShownPage();
    }

    private void SetTab(MenuTab target)
    {
        tab = target;
        RefreshShownPage();
    }

    private void RefreshShownPage()
    {
        ILoadoutMenuPage wanted = null;
        if (open && (tab == MenuTab.Loadout || tab == MenuTab.Hub))
            wanted = LoadoutMenuPages.Primary;
        if (ReferenceEquals(wanted, shownPage))
            return;

        if (IsAlive(shownPage))
            LoadoutMenuPages.ReleaseView(shownPage);
        shownPage = wanted;
        if (IsAlive(shownPage))
            LoadoutMenuPages.AcquireView(shownPage);
    }

    private static bool IsAlive(ILoadoutMenuPage page)
    {
        if (page == null)
            return false;
        return !(page is UnityEngine.Object unityObject) || unityObject != null;
    }

    // Clicking menu buttons must not fire the weapon, and the scroll wheel must not cycle weapons.
    private void SetGameplayInputSuppressed(bool suppressed)
    {
        if (weaponSwitcher == null)
            weaponSwitcher = GetComponentInChildren<WeaponSwitcher>(true);

        if (weaponBridge != null)
        {
            if (suppressed && weaponSwitcher != null && weaponSwitcher.CurrentWeapon != null)
            {
                weaponSwitcher.CurrentWeapon.StopFiring();
                weaponSwitcher.CurrentWeapon.StopAiming();
            }

            weaponBridge.enabled = !suppressed;
        }

        if (weaponSwitcher != null)
            weaponSwitcher.SetSwitchingEnabled(!suppressed);
    }

    private void OnGUI()
    {
        if (!open)
            return;

        float scale = CurrentScale;
        Matrix4x4 previousMatrix = GUI.matrix;
        int previousDepth = GUI.depth;
        GUI.matrix = GuiScale.Matrix(scale);
        try
        {
            DrawMenu(Screen.width / scale, Screen.height / scale);
        }
        finally
        {
            GUI.matrix = previousMatrix;
            GUI.depth = previousDepth;
        }
    }

    private void DrawMenu(float vw, float vh)
    {
        EnsureStyles();

        ILoadoutMenuPage page = LoadoutMenuPages.Primary;
        bool wide = page != null || tab == MenuTab.Map || tab == MenuTab.Hub;

        Rect panel = PanelRect(vw, vh, wide);
        float w = panel.width;
        float h = panel.height;
        GUI.Box(panel, GUIContent.none);

        float innerW = w - 40f;
        float innerH = h - 32f;
        GUILayout.BeginArea(new Rect(panel.x + 20f, panel.y + 16f, innerW, innerH));
        GUILayout.Label(tab == MenuTab.Hub ? "MAIN MENU" : "LOADOUT / OPTIONS", titleStyle);
        GUILayout.Space(6f);

        string loadoutLabel = $"LOADOUT ({loadoutHotkey})";
        int shownIndex = (int)tab;
        int picked = GUILayout.Toolbar(shownIndex, new[] { "HUB", loadoutLabel, "MAP" }, buttonStyle, GUILayout.Height(30f));
        if (picked != shownIndex && picked >= 0)
            pendingTab = picked;
        GUILayout.Space(8f);

        bool showLobbyReturn = CanReturnToLobby();
        float footerH = (ReadyAction != null ? 120f : 74f) + VolumeRowHeight + (showLobbyReturn ? 40f : 0f);
        float contentH = Mathf.Max(120f, innerH - footerH - 60f);
        if (tab == MenuTab.Hub)
        {
            DrawHub(page, innerW, contentH, vw, vh);
        }
        else if (tab == MenuTab.Map)
        {
            DrawMapSection(MapViewSize(vw, vh, ReadyAction != null, showLobbyReturn), ref mapScroll);
        }
        else if (page != null)
        {
            GUILayout.BeginVertical(GUILayout.Height(contentH));
            page.DrawPage(innerW, contentH);
            GUILayout.EndVertical();
        }
        else
        {
            DrawLegacyLoadout();
        }

        GUILayout.FlexibleSpace();
        GUILayout.Label($"Movement: Shift+W then C = slide · hold Space = bhop · hold C = crouch · {loadoutHotkey} = loadout", labelStyle);
        DrawVolumeRow();
        if (ReadyAction != null)
        {
            Color previousBackground = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.35f, 0.95f, 0.45f);
            if (GUILayout.Button(string.IsNullOrEmpty(ReadyLabel) ? "READY - START ROUND" : ReadyLabel, buttonStyle, GUILayout.Height(40f)))
                PressReady();

            GUI.backgroundColor = previousBackground;
        }

        if (showLobbyReturn && GUILayout.Button("Return to Lobby", buttonStyle, GUILayout.Height(34f)))
            ReturnToLobby();

        if (GUILayout.Button(tab == MenuTab.Hub ? "Play / Resume (Esc)" : "Resume (Esc)", buttonStyle, GUILayout.Height(34f)))
            SetOpen(false);
        GUILayout.EndArea();
    }

    /// <summary>
    /// Desktop hub: loadout (Primary / Camo &amp; Attachments / Karambit) above a map card strip so you set gear
    /// then pick a map before dropping into the match.
    /// </summary>
    private void DrawHub(ILoadoutMenuPage page, float innerW, float contentH, float vw, float vh)
    {
        float mapH = Mathf.Clamp(contentH * 0.38f, 170f, 260f);
        float loadoutH = Mathf.Max(160f, contentH - mapH - 28f);

        GUILayout.Label("Loadout — Primary, Camo & Attachments, Karambit", sectionStyle);
        if (page != null)
        {
            GUILayout.BeginVertical(GUILayout.Height(loadoutH));
            page.DrawPage(innerW, loadoutH);
            GUILayout.EndVertical();
        }
        else
        {
            DrawLegacyLoadout();
        }

        GUILayout.Space(6f);
        GUILayout.Label("Maps — click a card to enter", sectionStyle);
        DrawMapSection(new Vector2(innerW, mapH), ref hubMapScroll, compact: true);
    }

    private void DrawVolumeRow()
    {
        GUILayout.BeginHorizontal(GUILayout.Height(22f));
        GUILayout.Label("Gun volume", labelStyle, GUILayout.Width(96f));
        float current = GunSounds.MasterVolume;
        float next = GUILayout.HorizontalSlider(current, 0f, 1f, GUILayout.ExpandWidth(true));
        GUILayout.Label(Mathf.RoundToInt(next * 100f) + "%", labelStyle, GUILayout.Width(44f));
        GUILayout.EndHorizontal();
        if (!Mathf.Approximately(next, current))
            GunSounds.MasterVolume = next;
    }

    private void DrawLegacyLoadout()
    {
        var applied = loadoutApplier != null ? loadoutApplier.AppliedClass : null;
        string className = applied != null ? applied.className : "(none)";
        GUILayout.Label($"Current class: {className}", labelStyle);
        GUILayout.Space(6f);

        GUILayout.Label("Select class", labelStyle);
        DrawClassButton("Assault (F1)", classSelector != null ? classSelector.AssaultClass : null);
        DrawClassButton("SMG (F2)", classSelector != null ? classSelector.SmgClass : null);
        DrawClassButton("Sniper (F3)", classSelector != null ? classSelector.SniperClass : null);
        DrawClassButton("Hybrid (F4)", classSelector != null ? classSelector.HybridClass : null);

        GUILayout.Space(12f);
        GUILayout.Label("Weapons", labelStyle);
        var slots = weaponSwitcher != null ? weaponSwitcher.Slots : null;
        if (slots != null && slots.Length > 0)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var weapon = weaponSwitcher.GetWeaponInSlot(i);
                string label = weapon != null
                    ? $"{i + 1}. {weapon.name}"
                    : $"{i + 1}. (empty)";
                if (GUILayout.Button(label, buttonStyle, GUILayout.Height(32f)))
                    weaponSwitcher.SwitchToSlot(i);
            }
        }
        else
        {
            GUILayout.Label("No weapon slots yet — choose a class above or press F1–F4.", labelStyle);
        }
    }

    /// <summary>
    /// Size (virtual GUI units) of the map card scroll view for a virtual screen of <paramref name="vw"/> by <paramref name="vh"/>:
    /// the panel's inner area minus the toolbar, the heading and status lines and the footer buttons.
    /// </summary>
    public static Vector2 MapViewSize(float vw, float vh, bool readyButton, bool lobbyReturnButton = false)
    {
        Rect panel = PanelRect(vw, vh, true);
        float innerW = panel.width - 40f;
        float innerH = panel.height - 32f;
        float footerH = (readyButton ? 120f : 74f) + VolumeRowHeight + (lobbyReturnButton ? 40f : 0f);
        if (innerW < 600f)
            footerH += 40f;
        return new Vector2(innerW, Mathf.Max(120f, innerH - footerH - 60f - 46f));
    }

    /// <summary>What clicking a map card does: loads the map and closes the menu when the load starts.</summary>
    public bool ActivateMapCard(int index)
    {
        var selector = MapSelector.EnsureInstance();
        if (!selector.TryLoadMap(index))
            return false;
        SetOpen(false);
        return true;
    }

    private void DrawMapSection(Vector2 viewSize, ref Vector2 scroll, bool compact = false)
    {
        var selector = MapSelector.EnsureInstance();
        int current = MapSelector.CurrentMapIndex;
        string currentName = current >= 0 ? MapCatalog.Maps[current].DisplayName : MapSelector.CurrentSceneName;
        if (!compact)
            GUILayout.Label($"Map: {currentName}  ·  click a map or use its hotkey  ·  PgUp/PgDn cycles", labelStyle);
        else
            GUILayout.Label($"Current: {currentName}  ·  hotkeys / PgUp·PgDn also work", labelStyle);

        int clicked = MapCardsView.Draw(viewSize.x, viewSize.y, ref scroll, current, selector);
        if (clicked >= 0)
            ActivateMapCard(clicked);

        string status = selector.StatusMessage;
        if (!string.IsNullOrEmpty(status))
            GUILayout.Label(status, labelStyle);
    }

    private void DrawClassButton(string label, ClassDefinition definition)
    {
        if (!GUILayout.Button(label, buttonStyle, GUILayout.Height(34f)))
            return;

        if (classSelector != null)
        {
            if (classSelector.ApplyClass(definition))
                weaponSwitcher = GetComponentInChildren<WeaponSwitcher>(true);
            return;
        }

        if (definition == null || loadoutApplier == null)
            return;

        if (loadoutApplier.ApplyLoadout(definition))
        {
            var bridge = GetComponent<PlayerWeaponBridge>() ?? FindAnyObjectByType<PlayerWeaponBridge>();
            bridge?.RefreshWeaponBindings();
            weaponSwitcher = GetComponentInChildren<WeaponSwitcher>(true);
        }
    }

    private void EnsureStyles()
    {
        if (stylesReady)
            return;
        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        titleStyle.normal.textColor = Color.white;
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 15 };
        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
        labelStyle.normal.textColor = new Color(0.9f, 0.9f, 0.9f);
        sectionStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            wordWrap = true
        };
        sectionStyle.normal.textColor = new Color(0.95f, 0.85f, 0.45f);
        stylesReady = true;
    }

    private void OnDisable()
    {
        if (open)
            SetOpen(false);
    }

    private void OnDestroy()
    {
        AnyMenuOpen = false;
        if (pauseTimeScale && Time.timeScale == 0f)
            Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
    }
}
