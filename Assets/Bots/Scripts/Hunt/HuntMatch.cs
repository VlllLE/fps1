using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Timed Hunt: Solo free-for-all or Squad teams with respawns and score/time limits. No bomb logic.</summary>
[DefaultExecutionOrder(-5)]
public sealed class HuntMatch : MonoBehaviour
{
    private readonly HuntSpawns.Layout spawns = new HuntSpawns.Layout();
    private readonly BotController[] bots = new BotController[HuntMatchModel.BotCount];
    private readonly int[] slotOfBot = new int[HuntMatchModel.BotCount];

    private BotManager botManager;
    private PlayerHealth player;
    private InputHandler playerInput;
    private PlayerWeaponBridge playerWeapons;
    private WeaponLoadoutService playerLoadout;
    private CharacterController playerController;
    private HuntHud hud;
    private System.Random rng;
    private bool started;
    private bool postgame;

    public static HuntMatch Instance { get; private set; }

    public HuntMode Mode { get; private set; }
    public HuntMatchModel Model { get; private set; }
    public bool MatchLive => started && Model != null && !Model.Finished && !postgame;
    public bool PostgameOpen => postgame;
    public PlayerHealth Player => player;
    public string StartFailure { get; private set; }

    /// <summary>Bot occupying Hunt slot <paramref name="slot"/> (1..PlayerCount-1), or null.</summary>
    public BotController GetBotInSlot(int slot)
    {
        for (int i = 0; i < bots.Length; i++)
        {
            if (bots[i] != null && slotOfBot[i] == slot)
                return bots[i];
        }

        return null;
    }

    public bool AutoStart { get; set; } = true;
    public bool ManualClock { get; set; }

    public static HuntMatch Create(HuntMode mode)
    {
        var go = new GameObject("HuntMatch");
        var match = go.AddComponent<HuntMatch>();
        match.Mode = mode;
        return match;
    }

    public static void ShutdownActive()
    {
        if (Instance != null)
            Destroy(Instance.gameObject);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        rng = new System.Random(Environment.TickCount);
        HuntLaunch.BindRuntime(ShutdownActive, TryRestartInPlace);
        LoadoutPauseMenu.BeforeReturnToLobby -= HuntLaunch.PrepareForLobbyExit;
        LoadoutPauseMenu.BeforeReturnToLobby += HuntLaunch.PrepareForLobbyExit;
    }

    private void OnDestroy()
    {
        LoadoutPauseMenu.BeforeReturnToLobby -= HuntLaunch.PrepareForLobbyExit;
        HuntLaunch.BindRuntime(null, null);
        if (Instance == this)
            Instance = null;
        Shutdown();
    }

    private static bool TryRestartInPlace()
    {
        if (Instance == null)
            return false;
        Instance.Restart();
        return true;
    }

    private IEnumerator Start()
    {
        if (Instance != this || !AutoStart)
            yield break;

        float waited = 0f;
        while (waited < 20f)
        {
            BotManager manager = BotManager.Instance;
            if (manager != null && manager.IsReady && BotNavigation.IsReady)
                break;
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!started && !Begin())
            Debug.LogWarning("[HuntMatch] could not start: " + StartFailure);
    }

    private void Update()
    {
        if (!started || ManualClock || Model == null)
            return;
        Step(Time.deltaTime);
    }

    public bool Begin()
    {
        if (started)
            return true;

        if (Mode != HuntMode.Solo && Mode != HuntMode.Squad)
        {
            StartFailure = "invalid hunt mode";
            return false;
        }

        if (!HuntSpawns.TryCollect(spawns, out string spawnFailure))
        {
            StartFailure = spawnFailure;
            return false;
        }

        botManager = BotManager.Instance != null ? BotManager.Instance : BotManager.Create();
        botManager.KeysEnabled = false;
        botManager.AutoSpawnCount = 0;
        botManager.MaxConcurrentBots = HuntMatchModel.BotCount;
        botManager.ClearBots();
        botManager.ApplyMapBotLimits();

        ResolvePlayer();
        if (player == null)
        {
            StartFailure = "no player";
            return false;
        }

        Model = new HuntMatchModel(Mode);
        SpawnRoster();
        PlaceCombatantsAtStart();
        player.AutoRespawn = false;
        player.RegenEnabled = false;
        player.HuntSlot = 0;
        player.Team = Mode == HuntMode.Squad ? CombatTeam.Attackers : CombatTeam.None;
        ThermalOverlay.ViewerTeam = player.Team;
        player.OnDied += OnPlayerDied;

        if (playerLoadout != null)
            playerLoadout.ApplySelection();

        hud = gameObject.AddComponent<HuntHud>();
        hud.Bind(this);
        MapSelector.SuppressDebugLabel = true;
        started = true;
        postgame = false;
        StartFailure = null;
        return true;
    }

    public void Step(float deltaTime)
    {
        if (Model == null)
            return;

        if (!Model.Finished)
        {
            Model.Step(deltaTime);
            TickRespawns();
        }

        if (Model.Finished && !postgame)
            EnterPostgame();
    }

    public void Restart()
    {
        if (Mode == HuntMode.None)
            return;

        ShutdownRoster();
        Model = new HuntMatchModel(Mode);
        SpawnRoster();
        PlaceCombatantsAtStart();
        if (player != null)
        {
            player.HuntSlot = 0;
            player.Team = Mode == HuntMode.Squad ? CombatTeam.Attackers : CombatTeam.None;
            ThermalOverlay.ViewerTeam = player.Team;
            player.OnDied += OnPlayerDied;
        }

        if (playerLoadout != null)
            playerLoadout.ApplySelection();

        postgame = false;
        if (playerInput != null)
            playerInput.GameplayLocked = false;
        if (playerWeapons != null)
            playerWeapons.FireLocked = false;
        MapSelector.RestorePlayState();
    }

    public bool TryGetSlot(int sourceId, out int slot)
    {
        if (player != null && player.gameObject.GetHashCode() == sourceId)
        {
            slot = 0;
            return true;
        }

        if (BotController.TryGetBot(sourceId, out BotController bot))
            return TryGetSlot(bot, out slot);

        slot = -1;
        return false;
    }

    public bool TryGetSlot(BotController bot, out int slot)
    {
        for (int i = 0; i < bots.Length; i++)
        {
            if (bots[i] == bot)
            {
                slot = slotOfBot[i];
                return true;
            }
        }

        slot = -1;
        return false;
    }

    private void ResolvePlayer()
    {
        player = PlayerHealth.Local;
        if (player == null)
        {
            MovementController movement = FindFirstObjectByType<MovementController>();
            if (movement != null)
                player = movement.GetComponent<PlayerHealth>() ?? movement.gameObject.AddComponent<PlayerHealth>();
        }

        if (player == null)
            return;

        playerInput = player.GetComponent<InputHandler>();
        playerWeapons = player.GetComponent<PlayerWeaponBridge>();
        playerLoadout = player.GetComponent<WeaponLoadoutService>();
        playerController = player.GetComponent<CharacterController>();
    }

    private void SpawnRoster()
    {
        for (int i = 0; i < bots.Length; i++)
            bots[i] = null;

        for (int slot = 1; slot < HuntMatchModel.PlayerCount; slot++)
        {
            int botIndex = slot - 1;
            CombatTeam team = CombatTeam.None;
            if (Mode == HuntMode.Squad)
                team = slot < HuntMatchModel.SquadSize ? CombatTeam.Attackers : CombatTeam.Defenders;

            BotController bot = botManager.SpawnTeamBot(team, Vector3.zero, 0f);
            bot.AutoRespawn = false;
            bot.HuntSlot = slot;
            bot.DisplayName = Mode == HuntMode.Solo
                ? "Hunter " + slot
                : team == CombatTeam.Attackers
                    ? "Alpha " + slot
                    : "Bravo " + (slot - HuntMatchModel.SquadSize + 1);
            bot.Died += OnBotDied;
            bots[botIndex] = bot;
            slotOfBot[botIndex] = slot;
        }
    }

    private void PlaceCombatantsAtStart()
    {
        List<Transform> pool = BuildSpawnPool();
        Shuffle(pool);

        Transform playerSpawn = spawns.PlayerSpawn;
        TeleportPlayer(playerSpawn.position, playerSpawn.eulerAngles.y);

        int cursor = 0;
        for (int i = 0; i < bots.Length; i++)
        {
            BotController bot = bots[i];
            if (bot == null)
                continue;
            Transform point = pool[cursor % pool.Count];
            cursor++;
            bot.Respawn(point.position, point.eulerAngles.y);
        }
    }

    private List<Transform> BuildSpawnPool()
    {
        if (Mode == HuntMode.Solo && spawns.FreeForAll.Count >= HuntMatchModel.PlayerCount)
            return new List<Transform>(spawns.FreeForAll);

        if (Mode == HuntMode.Squad)
        {
            var list = new List<Transform>(HuntMatchModel.PlayerCount);
            list.AddRange(spawns.Attackers);
            list.AddRange(spawns.Defenders);
            if (list.Count >= HuntMatchModel.PlayerCount)
                return list;
        }

        var merged = new List<Transform>();
        merged.AddRange(spawns.FreeForAll);
        merged.AddRange(spawns.Attackers);
        merged.AddRange(spawns.Defenders);
        return merged;
    }

    private void TeleportPlayer(Vector3 position, float yaw)
    {
        if (player == null)
            return;

        if (playerController != null)
            playerController.enabled = false;
        player.SetSpawnPosition(position);
        player.SetSpawnFacing(yaw, 0f);
        if (player.IsDead)
            player.Respawn();
        else
        {
            player.transform.position = position;
            player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        if (playerController != null)
            playerController.enabled = true;
    }

    private void TickRespawns()
    {
        if (player != null && player.IsDead && Model.TakeRespawn(0))
            RespawnSlot(0);

        for (int i = 0; i < bots.Length; i++)
        {
            BotController bot = bots[i];
            if (bot == null || !bot.IsDead)
                continue;
            if (!Model.TakeRespawn(slotOfBot[i]))
                continue;
            RespawnSlot(slotOfBot[i]);
        }
    }

    private void RespawnSlot(int slot)
    {
        List<Transform> pool = BuildSpawnPool();
        Transform point = pool[rng.Next(pool.Count)];
        if (slot == 0)
        {
            TeleportPlayer(point.position, point.eulerAngles.y);
            return;
        }

        for (int i = 0; i < bots.Length; i++)
        {
            if (bots[i] != null && slotOfBot[i] == slot)
            {
                bots[i].Respawn(point.position, point.eulerAngles.y);
                return;
            }
        }
    }

    private void OnPlayerDied()
    {
        int killer = ResolveKiller(player.LastAttackerId);
        Model.RecordDeath(0, killer);
    }

    private void OnBotDied(BotController bot)
    {
        if (!TryGetSlot(bot, out int slot))
            return;
        int killer = ResolveKiller(bot.LastAttackerId);
        Model.RecordDeath(slot, killer);
    }

    private int ResolveKiller(int attackerId)
    {
        return TryGetSlot(attackerId, out int slot) ? slot : -1;
    }

    private void EnterPostgame()
    {
        postgame = true;
        if (playerInput != null)
            playerInput.GameplayLocked = true;
        if (playerWeapons != null)
            playerWeapons.FireLocked = true;

        var cam = player != null ? player.GetComponentInChildren<FirstPersonCamera>(true) : null;
        if (cam != null)
            cam.SetCursorLock(false);
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void ShutdownRoster()
    {
        if (player != null)
            player.OnDied -= OnPlayerDied;

        for (int i = 0; i < bots.Length; i++)
        {
            if (bots[i] == null)
                continue;
            bots[i].Died -= OnBotDied;
            botManager?.RemoveBot(bots[i]);
            bots[i] = null;
        }
    }

    private void Shutdown()
    {
        ShutdownRoster();
        started = false;
        postgame = false;
        if (player != null)
        {
            player.AutoRespawn = true;
            player.RegenEnabled = true;
            player.HuntSlot = -1;
            player.Team = CombatTeam.None;
            ThermalOverlay.ViewerTeam = CombatTeam.None;
        }

        if (playerInput != null)
            playerInput.GameplayLocked = false;
        if (playerWeapons != null)
            playerWeapons.FireLocked = false;
        if (hud != null)
            Destroy(hud);
        hud = null;
        Model = null;
        MapSelector.SuppressDebugLabel = false;
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}