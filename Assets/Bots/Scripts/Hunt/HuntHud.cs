using System.Collections.Generic;
using UnityEngine;

/// <summary>Timer, scores, stim recharge, killfeed, direction arrow, and post-game panel for Hunt.</summary>
public sealed class HuntHud : MonoBehaviour
{
    private HuntMatch match;
    private GUIStyle titleStyle;
    private GUIStyle labelStyle;
    private GUIStyle buttonStyle;
    private GUIStyle feedStyle;
    private Texture2D white;

    public void Bind(HuntMatch owner)
    {
        match = owner;
    }

    private void OnGUI()
    {
        if (match == null || match.Model == null)
            return;
        if (Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout)
            return;

        float scale = GuiScale.Resolve(Screen.width, Screen.height);
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix = GuiScale.Matrix(scale);
        try
        {
            EnsureStyles();
            float vw = Screen.width / scale;
            float vh = Screen.height / scale;

            DrawTopBar(vw);
            DrawStim(vw, vh);
            DrawKillFeed(vw);
            DrawDirectionArrow(vw, vh);
            if (match.PostgameOpen)
                DrawPostgame(vw, vh);
        }
        finally
        {
            GUI.matrix = previous;
        }
    }

    private void DrawTopBar(float vw)
    {
        HuntMatchModel model = match.Model;
        string mode = match.Mode == HuntMode.Solo ? "SOLO HUNT" : "SQUAD HUNT";
        int limit = model.Limit;
        string score;
        if (match.Mode == HuntMode.Solo)
            score = "You " + model.Kills(0) + " · Best foe " + (model.Score(model.BestOpponent));
        else
            score = "Friendly " + model.Score(0) + " · Enemy " + model.Score(1);

        int minutes = Mathf.FloorToInt(model.Remaining / 60f);
        int seconds = Mathf.FloorToInt(model.Remaining % 60f);
        string line = mode + "  ·  " + score + " / " + limit + "  ·  " + minutes + ":" + seconds.ToString("00");

        var rect = new Rect(vw * 0.5f - 260f, 8f, 520f, 28f);
        GUI.color = new Color(0.03f, 0.05f, 0.08f, 0.8f);
        GUI.DrawTexture(rect, white);
        GUI.color = Color.white;
        GUI.Label(rect, line, titleStyle);
    }

    private void DrawStim(float vw, float vh)
    {
        HuntStim stim = match.Stim;
        if (stim == null || !stim.Active)
            return;

        float w = 160f;
        float h = 18f;
        var rect = new Rect(24f, vh - 54f, w, h);
        GUI.color = new Color(0.05f, 0.07f, 0.1f, 0.85f);
        GUI.DrawTexture(rect, white);

        float fill = stim.IsReady ? 1f : stim.Recharge01;
        GUI.color = stim.IsReady ? new Color(0.35f, 0.9f, 0.55f, 0.95f) : new Color(0.95f, 0.7f, 0.2f, 0.9f);
        GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 2f, (rect.width - 4f) * fill, rect.height - 4f), white);
        GUI.color = Color.white;
        string label = stim.IsReady ? "STIM  [Q]" : "STIM  " + stim.Remaining.ToString("0.0") + "s";
        GUI.Label(rect, label, labelStyle);
    }

    private void DrawKillFeed(float vw)
    {
        HuntKillFeed feed = match.KillFeed;
        if (feed == null)
            return;
        feed.Prune(Time.unscaledTime);
        IReadOnlyList<HuntKillFeed.Entry> entries = feed.Entries;
        float y = 44f;
        for (int i = 0; i < entries.Count; i++)
        {
            HuntKillFeed.Entry entry = entries[i];
            string killer = string.IsNullOrEmpty(entry.Killer) ? string.Empty : entry.Killer;
            string middle = string.IsNullOrEmpty(killer) ? string.Empty : "  >  ";
            string victim = entry.Victim;
            string line = killer + middle + victim;
            Vector2 size = feedStyle.CalcSize(new GUIContent(line));
            float total = size.x + 16f;
            var rect = new Rect(vw - 12f - total, y, total, 22f);
            GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.78f);
            GUI.DrawTexture(rect, white);
            GUI.color = Color.white;

            float x = rect.x + 8f;
            if (!string.IsNullOrEmpty(killer))
            {
                feedStyle.normal.textColor = entry.FriendlyKiller ? new Color(0.45f, 0.85f, 1f) : new Color(1f, 0.55f, 0.45f);
                float kw = feedStyle.CalcSize(new GUIContent(killer)).x;
                GUI.Label(new Rect(x, rect.y, kw, rect.height), killer, feedStyle);
                x += kw;
                feedStyle.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
                float mw = feedStyle.CalcSize(new GUIContent(middle)).x;
                GUI.Label(new Rect(x, rect.y, mw, rect.height), middle, feedStyle);
                x += mw;
            }

            feedStyle.normal.textColor = entry.FriendlyVictim ? new Color(0.45f, 0.85f, 1f) : new Color(1f, 0.55f, 0.45f);
            GUI.Label(new Rect(x, rect.y, rect.xMax - x, rect.height), victim, feedStyle);
            y += 24f;
        }

        feedStyle.normal.textColor = Color.white;
    }

    private void DrawDirectionArrow(float vw, float vh)
    {
        if (!match.MatchLive || match.Player == null || match.Player.IsDead)
            return;

        if (!TryNearestEnemy(out Vector3 enemyPos))
            return;

        Transform player = match.Player.transform;
        Vector3 to = enemyPos - player.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.01f)
            return;

        float yaw = player.eulerAngles.y;
        float bearing = Quaternion.LookRotation(to.normalized).eulerAngles.y;
        float delta = Mathf.DeltaAngle(yaw, bearing);

        float cx = vw * 0.5f;
        // Sit just under the top score bar so the chevron stays visible at high DPI scales.
        float cy = 58f;
        float radius = 32f;
        float rad = delta * Mathf.Deg2Rad;
        Vector2 tip = new Vector2(cx + Mathf.Sin(rad) * radius, cy - Mathf.Cos(rad) * radius);
        Vector2 left = new Vector2(cx + Mathf.Sin(rad + 2.5f) * (radius * 0.55f), cy - Mathf.Cos(rad + 2.5f) * (radius * 0.55f));
        Vector2 right = new Vector2(cx + Mathf.Sin(rad - 2.5f) * (radius * 0.55f), cy - Mathf.Cos(rad - 2.5f) * (radius * 0.55f));

        GUI.color = new Color(1f, 0.85f, 0.35f, 0.95f);
        DrawLine(tip, left, 3f);
        DrawLine(tip, right, 3f);
        DrawLine(left, right, 2f);
        GUI.color = Color.white;
    }

    private bool TryNearestEnemy(out Vector3 position)
    {
        position = Vector3.zero;
        PlayerHealth local = match.Player;
        float best = float.MaxValue;
        bool found = false;

        for (int slot = 1; slot < HuntMatchModel.PlayerCount; slot++)
        {
            BotController bot = match.GetBotInSlot(slot);
            if (bot == null || bot.IsDead)
                continue;
            if (!HuntCombat.AreEnemies(local, bot))
                continue;
            float d = (bot.transform.position - local.transform.position).sqrMagnitude;
            if (d < best)
            {
                best = d;
                position = bot.AimPoint;
                found = true;
            }
        }

        return found;
    }

    private void DrawLine(Vector2 a, Vector2 b, float thickness)
    {
        Vector2 d = b - a;
        float len = d.magnitude;
        if (len < 0.01f)
            return;
        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        // Compose onto the active GuiScale matrix — RotateAroundPivot breaks under a non-identity GUI.matrix
        // (arrow vanished on 4K captures while killfeed/stim still drew).
        Matrix4x4 prev = GUI.matrix;
        GUI.matrix = prev * Matrix4x4.TRS(new Vector3(a.x, a.y, 0f), Quaternion.Euler(0f, 0f, angle), Vector3.one);
        GUI.DrawTexture(new Rect(0f, -thickness * 0.5f, len, thickness), white);
        GUI.matrix = prev;
    }

    private void DrawPostgame(float vw, float vh)
    {
        HuntMatchModel model = match.Model;
        var panel = new Rect((vw - 420f) * 0.5f, (vh - 240f) * 0.5f, 420f, 240f);
        GUI.color = new Color(0.05f, 0.06f, 0.1f, 0.92f);
        GUI.DrawTexture(panel, white);
        GUI.color = Color.white;

        bool won = model.Winner == 0 || (match.Mode == HuntMode.Squad && model.Winner == 0);
        bool draw = model.Winner < 0;
        string headline = draw ? "DRAW" : won ? "VICTORY" : "DEFEAT";
        GUI.Label(new Rect(panel.x, panel.y + 16f, panel.width, 36f), headline, titleStyle);

        string detail = match.Mode == HuntMode.Solo
            ? "Your kills: " + model.Kills(0) + "  Deaths: " + model.Deaths(0)
            : "Friendly " + model.Score(0) + "  ·  Enemy " + model.Score(1);
        GUI.Label(new Rect(panel.x + 12f, panel.y + 58f, panel.width - 24f, 48f), detail, labelStyle);

        float buttonW = panel.width - 48f;
        float buttonH = 40f;
        float y = panel.yMax - buttonH * 2f - 28f;
        if (GUI.Button(new Rect(panel.x + 24f, y, buttonW, buttonH), "Rematch", buttonStyle))
            match.Restart();
        if (GUI.Button(new Rect(panel.x + 24f, y + buttonH + 10f, buttonW, buttonH), "Return to Lobby", buttonStyle)
            && !LoadoutPauseMenu.ReturnToLobby())
            HuntLaunch.ReturnToLobby();
    }

    private void EnsureStyles()
    {
        if (white == null)
        {
            white = Texture2D.whiteTexture;
        }

        if (titleStyle != null)
            return;
        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = 18
        };
        titleStyle.normal.textColor = Color.white;
        labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 13, wordWrap = true };
        labelStyle.normal.textColor = new Color(0.9f, 0.92f, 0.95f);
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold };
        feedStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.Bold,
            fontSize = 12
        };
        feedStyle.normal.textColor = Color.white;
    }
}
