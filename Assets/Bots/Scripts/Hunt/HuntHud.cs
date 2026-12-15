using UnityEngine;

/// <summary>Timer, scores, and the post-game return / rematch panel for Hunt.</summary>
public sealed class HuntHud : MonoBehaviour
{
    private HuntMatch match;
    private GUIStyle titleStyle;
    private GUIStyle labelStyle;
    private GUIStyle buttonStyle;

    public void Bind(HuntMatch owner)
    {
        match = owner;
    }

    private void OnGUI()
    {
        if (match == null || match.Model == null || Event.current.type != EventType.Repaint)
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
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(rect, line, titleStyle);
    }

    private void DrawPostgame(float vw, float vh)
    {
        HuntMatchModel model = match.Model;
        var panel = new Rect((vw - 420f) * 0.5f, (vh - 240f) * 0.5f, 420f, 240f);
        GUI.color = new Color(0.05f, 0.06f, 0.1f, 0.92f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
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
        if (titleStyle != null)
            return;
        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = 18
        };
        titleStyle.normal.textColor = Color.white;
        labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14, wordWrap = true };
        labelStyle.normal.textColor = new Color(0.9f, 0.92f, 0.95f);
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold };
    }
}