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
    private HuntStim stim;
    private readonly HuntKillFeed killFeed = new HuntKillFeed();
    private System.Random rng;
    private bool started;
    private bool postgame;
    private List<HuntSpawnSpread.Point> soloSpawns;

    public static HuntMatch Instance { get; private set; }

    public HuntMode Mode { get; private set; }
    public HuntMatchModel Model { get; private set; }
    public HuntKillFeed KillFeed => killFeed;
    public HuntStim Stim => stim;
    public bool MatchLive => started && Model != null && !Model.Finished && !postgame;
    public bool PostgameOpen => postgame;
    public PlayerHealth Player => player;
    public string StartFailure { get; private set; }
    public IReadOnlyList<HuntSpawnSpread.Point> SoloSpawnPoints => soloSpawns;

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

        EnsureStim();
        EnsureEquipment();
        SetLastWeaponKeyEnabled(false);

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

        EnsureStim();
        EnsureEquipment();
        SetLastWeaponKeyEnabled(false);
        killFeed.Clear();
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

        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        usedNames.Add("You");

        for (int slot = 1; slot < HuntMatchModel.PlayerCount; slot++)
        {
            int botIndex = slot - 1;
            CombatTeam team = CombatTeam.None;
            if (Mode == HuntMode.Squad)
                team = slot < HuntMatchModel.SquadSize ? CombatTeam.Attackers : CombatTeam.Defenders;

            BotController bot = botManager.SpawnTeamBot(team, Vector3.zero, 0f);
            bot.AutoRespawn = false;
            bot.HuntSlot = slot;
            bot.DisplayName = HuntGamertags.Pick(rng, usedNames);
            bot.Died += OnBotDied;
            bots[botIndex] = bot;
            slotOfBot[botIndex] = slot;
        }
    }

    private void PlaceCombatantsAtStart()
    {
        if (Mode == HuntMode.Solo)
        {
            soloSpawns = HuntSpawnSpread.BuildSoloPoints(spawns);
            ShufflePoints(soloSpawns);
            MaterializeSoloSpawnMarkers(soloSpawns);
            HuntSpawnSpread.Point playerPoint = soloSpawns.Count > 0
                ? soloSpawns[0]
                : new HuntSpawnSpread.Point(spawns.PlayerSpawn.position, spawns.PlayerSpawn.eulerAngles.y);
            TeleportPlayer(playerPoint.Position, playerPoint.Yaw);

            var occupied = new List<Vector3> { playerPoint.Position };
            for (int i = 0; i < bots.Length; i++)
            {
                BotController bot = bots[i];
                if (bot == null)
                    continue;
                int index = HuntSpawnSpread.PickFarthest(soloSpawns, occupied, rng);
                HuntSpawnSpread.Point point = index >= 0 ? soloSpawns[index] : playerPoint;
                occupied.Add(point.Position);
                bot.Respawn(point.Position, point.Yaw);
            }

            return;
        }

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
        if (Mode == HuntMode.Solo && soloSpawns != null && soloSpawns.Count > 0)
        {
            var occupied = CollectLivingPositions(slot);
            int index = HuntSpawnSpread.PickFarthest(soloSpawns, occupied, rng);
            HuntSpawnSpread.Point point = soloSpawns[Mathf.Clamp(index, 0, soloSpawns.Count - 1)];
            if (slot == 0)
            {
                TeleportPlayer(point.Position, point.Yaw);
                return;
            }

            for (int i = 0; i < bots.Length; i++)
            {
                if (bots[i] != null && slotOfBot[i] == slot)
                {
                    bots[i].Respawn(point.Position, point.Yaw);
                    return;
                }
            }

            return;
        }

        List<Transform> pool = BuildSpawnPool();
        Transform pointT = pool[rng.Next(pool.Count)];
        if (slot == 0)
        {
            TeleportPlayer(pointT.position, pointT.eulerAngles.y);
            return;
        }

        for (int i = 0; i < bots.Length; i++)
        {
            if (bots[i] != null && slotOfBot[i] == slot)
            {
                bots[i].Respawn(pointT.position, pointT.eulerAngles.y);
                return;
            }
        }
    }

    private List<Vector3> CollectLivingPositions(int excludeSlot)
    {
        var list = new List<Vector3>();
        if (excludeSlot != 0 && player != null && !player.IsDead)
            list.Add(player.transform.position);
        for (int i = 0; i < bots.Length; i++)
        {
            BotController bot = bots[i];
            if (bot == null || bot.IsDead || slotOfBot[i] == excludeSlot)
                continue;
            list.Add(bot.transform.position);
        }

        return list;
    }

    private void OnPlayerDied()
    {
        int killer = ResolveKiller(player.LastAttackerId);
        Model.RecordDeath(0, killer);
        RefillPlayerCombatLoad();
        PushKillFeed(killer, 0);
    }

    private void OnBotDied(BotController bot)
    {
        if (!TryGetSlot(bot, out int slot))
            return;
        int killer = ResolveKiller(bot.LastAttackerId);
        Model.RecordDeath(slot, killer);
        PushKillFeed(killer, slot);
    }

    private void RefillPlayerCombatLoad()
    {
        if (player == null)
            return;

        WeaponSwitcher switcher = player.GetComponentInChildren<WeaponSwitcher>(true);
        if (switcher != null && switcher.Slots != null)
        {
            for (int i = 0; i < switcher.Slots.Length; i++)
            {
                WeaponController weapon = switcher.Slots[i] != null ? switcher.Slots[i].weapon : null;
                if (weapon != null)
                    weapon.ResetWeapon();
            }
        }

        var equipment = player.GetComponent<PlayerEquipment>();
        if (equipment != null)
            equipment.Refill();
    }

    private void PushKillFeed(int killerSlot, int victimSlot)
    {
        string killerName = SlotDisplayName(killerSlot);
        string victimName = SlotDisplayName(victimSlot);
        bool friendlyKiller = Mode == HuntMode.Squad && killerSlot >= 0 && Model.Side(killerSlot) == 0;
        bool friendlyVictim = Mode == HuntMode.Squad && victimSlot >= 0 && Model.Side(victimSlot) == 0;
        killFeed.Record(killerName, victimName, Time.unscaledTime, friendlyKiller, friendlyVictim);
    }

    private string SlotDisplayName(int slot)
    {
        if (slot == 0)
            return "You";
        if (slot < 0)
            return "World";
        BotController bot = GetBotInSlot(slot);
        return bot != null && !string.IsNullOrEmpty(bot.DisplayName) ? bot.DisplayName : ("Operative " + slot);
    }

    private int ResolveKiller(int attackerId)
    {
        return TryGetSlot(attackerId, out int slot) ? slot : -1;
    }

    private void EnsureStim()
    {
        if (player == null)
            return;
        stim = player.GetComponent<HuntStim>();
        if (stim == null)
            stim = player.gameObject.AddComponent<HuntStim>();
        stim.Bind(player);
        stim.SetActive(Mode == HuntMode.Solo || Mode == HuntMode.Squad);
    }

    private void EnsureEquipment()
    {
        if (player == null)
            return;
        var equipment = player.GetComponent<PlayerEquipment>();
        if (equipment == null)
            equipment = player.gameObject.AddComponent<PlayerEquipment>();
        if (playerLoadout != null)
            equipment.Configure(playerLoadout.GetLethal(), LethalCatalog.StartingCount);
        else
            equipment.Configure(LethalKind.FragGrenade, LethalCatalog.StartingCount);
        equipment.Locked = false;
    }

    private void SetLastWeaponKeyEnabled(bool enabled)
    {
        if (player == null)
            return;
        WeaponSwitcher switcher = player.GetComponentInChildren<WeaponSwitcher>(true);
        if (switcher != null)
            switcher.LastWeaponKeyEnabled = enabled;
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

        if (stim != null)
            stim.SetActive(false);
        SetLastWeaponKeyEnabled(true);

        if (playerInput != null)
            playerInput.GameplayLocked = false;
        if (playerWeapons != null)
            playerWeapons.FireLocked = false;
        if (hud != null)
            Destroy(hud);
        hud = null;
        Model = null;
        soloSpawns = null;
        killFeed.Clear();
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

    private void ShufflePoints(List<HuntSpawnSpread.Point> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void MaterializeSoloSpawnMarkers(List<HuntSpawnSpread.Point> points)
    {
        Transform old = transform.Find("HuntSoloSpawns");
        if (old != null)
            Destroy(old.gameObject);

        var holder = new GameObject("HuntSoloSpawns");
        holder.transform.SetParent(transform, false);
        for (int i = 0; i < points.Count; i++)
        {
            var marker = new GameObject("Spawn_FFA" + (i + 1).ToString("00"));
            marker.transform.SetParent(holder.transform, false);
            marker.transform.position = points[i].Position;
            marker.transform.rotation = Quaternion.Euler(0f, points[i].Yaw, 0f);
        }
    }
}