using System;
using System.Collections.Generic;
using UnityEngine;

// Rules, score, upgrades and all on-screen text (OnGUI, so no UI assets are needed).
public class GameManager : MonoBehaviour
{
    public enum State { Menu, Playing, Upgrade, GameOver }

    public static GameManager I;

    public State state = State.Menu;
    public Ball ball;
    public PlatformSpawner spawner;
    public CameraRig rig;
    public Camera cam;
    public Light sun;

    static readonly Color BallBase = new Color(1f, 0.55f, 0.1f);
    Renderer ballRend;
    Color msgColor = Color.white;

    // stats
    public int floor, score, combo, rescues, bestScore;
    public float lastLandY;      // top of the last pad we landed on (camera uses this)
    float bestTop;               // top of the highest pad reached
    float perfectRadius = 0.9f;
    int nextUpgradeAt = 10;

    const float FallLimit = 20f; // fall this far below your best height and you need a bounce-back
    const int StartRescues = 3;

    // message in the middle of the screen
    string message = "";
    float msgTimer;

    // upgrades
    struct Upgrade
    {
        public string name, desc;
        public Action apply;
        public Upgrade(string n, string d, Action a) { name = n; desc = d; apply = a; }
    }
    List<Upgrade> pool;
    Upgrade[] offer = new Upgrade[3];

    GUIStyle big, mid, small, hud, btn;

    void Awake()
    {
        I = this;
    }

    void Start()
    {
        pool = new List<Upgrade>
        {
            new Upgrade("Springy",    "Bounce higher",         () => ball.bounceSpeed += 1.6f),
            new Upgrade("Feather",    "Fall 12% slower",       () => ball.gravityMul *= 0.88f),
            new Upgrade("Extra Life", "+1 bounce-back",        () => rescues++),
            new Upgrade("Zippy",      "Steer faster",          () => ball.moveSpeed += 1.5f),
            new Upgrade("Wide Pads",  "New pads are wider",    () => spawner.widthBonus += 0.5f),
            new Upgrade("Sweet Spot", "Bigger PERFECT zone",   () => perfectRadius += 0.35f),
        };
        bestScore = PlayerPrefs.GetInt("rebound_best", 0);
        ballRend = ball.GetComponent<Renderer>();
        ResetWorld();
    }

    // Put everything back to the starting state (used by the menu and by Play).
    void ResetWorld()
    {
        spawner.widthBonus = 0f;
        spawner.Begin();
        ball.gameObject.SetActive(true);
        ball.transform.position = new Vector3(0f, 0.25f + Ball.Radius, 0f);
        ball.vel = Vector3.zero;
        ball.active = false;
        if (ballRend != null) ballRend.sharedMaterial.color = BallBase;
        ball.bounceSpeed = 14f;
        ball.gravityMul = 1f;
        ball.moveSpeed = 6f;
        perfectRadius = 0.9f;
        lastLandY = 0.25f;
        bestTop = 0.25f;
        rig.Snap();
    }

    void StartGame()
    {
        ResetWorld();
        floor = 0;
        score = 0;
        combo = 0;
        rescues = StartRescues;
        nextUpgradeAt = 10;
        ball.vel = new Vector3(0f, ball.bounceSpeed, 0f);
        ball.active = true;
        Time.timeScale = 1f;
        state = State.Playing;
        Sfx.StartMusic();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M)) Sfx.ToggleMusic();
        if (msgTimer > 0f) msgTimer -= Time.unscaledDeltaTime;

        // background colour slowly changes as you climb
        float hue = (0.6f + floor * 0.01f) % 1f;
        Color target = Color.HSVToRGB(hue, 0.6f, 0.6f);
        float k = Time.unscaledDeltaTime * 2f;
        cam.backgroundColor = Color.Lerp(cam.backgroundColor, target, k);
        RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, Color.HSVToRGB(hue, 0.3f, 0.65f), k);
        if (sun != null) sun.color = Color.Lerp(sun.color, Color.HSVToRGB((hue + 0.1f) % 1f, 0.2f, 1f), k);

        if (state != State.Playing) return;

        // ball shifts colour with your combo, fades back to orange when it resets
        if (ballRend != null)
        {
            Color bc = combo > 0 ? Color.HSVToRGB((0.08f + combo * 0.12f) % 1f, 0.85f, 1f) : BallBase;
            ballRend.sharedMaterial.color = Color.Lerp(ballRend.sharedMaterial.color, bc, Time.deltaTime * 10f);
        }

        spawner.Tick(ball.transform.position.y, bestTop);

        if (ball.transform.position.y < bestTop - FallLimit)
        {
            if (rescues > 0) Rescue();
            else GameOver();
        }
    }

    // Called by the ball every time it lands. Returns the speed to bounce back up with.
    public float OnLand(Platform p, Vector3 ballPos)
    {
        bool perfect = p.CenterDist(ballPos) <= perfectRadius;
        lastLandY = p.Top;

        if (p.floor > floor)
        {
            floor = p.floor;
            bestTop = p.Top;
            score += 10;
        }

        if (perfect)
        {
            combo++;
            if (combo >= 2)
            {
                score += combo * 5;
                Say("PERFECT x" + combo, 0.8f, Color.HSVToRGB((0.1f + combo * 0.1f) % 1f, 0.7f, 1f));
            }
            Sfx.Perfect(combo);
        }
        else
        {
            combo = 0;
            Sfx.Bounce();
        }

        p.Touch();
        p.Flash();
        Debris.Burst(ballPos - Vector3.up * Ball.Radius, p.baseColor, perfect ? 12 : 6);
        rig.Shake(perfect ? 0.12f : 0.05f);

        if (floor >= nextUpgradeAt) OfferUpgrades();

        return ball.bounceSpeed * (perfect ? 1.1f : 1f);
    }

    // THE THEME: you fell, so the ball shoots back up from the void onto your last pad.
    void Rescue()
    {
        rescues--;
        Platform t = spawner.Nearest(bestTop);
        Vector3 pos = t != null ? t.transform.position : Vector3.zero;
        float top = t != null ? t.Top : bestTop;

        ball.transform.position = new Vector3(pos.x, top - 12f, pos.z);
        float rise = 12f + 2.5f; // start 12 below the pad, peak 2.5 above it
        ball.vel = new Vector3(0f, Mathf.Sqrt(2f * ball.gravity * ball.gravityMul * rise), 0f);

        lastLandY = top;
        combo = 0;
        rig.Snap();
        Say("BOUNCE BACK!", 1.6f, new Color(0.4f, 1f, 0.95f));
        rig.Shake(0.6f);
        Sfx.Rescue();
    }

    void GameOver()
    {
        state = State.GameOver;
        ball.active = false;
        ball.gameObject.SetActive(false);
        if (score > bestScore)
        {
            bestScore = score;
            PlayerPrefs.SetInt("rebound_best", score);
            PlayerPrefs.Save();
        }
        Sfx.StopMusic();
        Sfx.GameOver();
    }

    void OfferUpgrades()
    {
        state = State.Upgrade;
        Time.timeScale = 0f;
        List<int> idx = new List<int>();
        for (int i = 0; i < pool.Count; i++) idx.Add(i);
        for (int i = 0; i < 3; i++)
        {
            int k = UnityEngine.Random.Range(0, idx.Count);
            offer[i] = pool[idx[k]];
            idx.RemoveAt(k);
        }
        Sfx.Upgrade();
    }

    void ChooseUpgrade(int i)
    {
        offer[i].apply();
        nextUpgradeAt += 10;
        Time.timeScale = 1f;
        state = State.Playing;
    }

    void Say(string text, float seconds, Color? c = null)
    {
        message = text;
        msgTimer = seconds;
        msgColor = c ?? Color.white;
    }

    // slowly cycling rainbow colour for titles
    Color Rainbow(float offset)
    {
        return Color.HSVToRGB((Time.unscaledTime * 0.25f + offset) % 1f, 0.6f, 1f);
    }

    // ---------------------------------------------------------------- UI

    GUIStyle lblL, valR, pill;

    static readonly Color Grey = new Color(0.72f, 0.76f, 0.82f);
    static readonly Color Accent = new Color(0.45f, 0.9f, 1f);
    static readonly Color PanelCol = new Color(0.06f, 0.08f, 0.14f, 0.78f);

    void MakeStyles()
    {
        if (big != null) return;
        big = new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        mid = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        small = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        lblL = new GUIStyle(GUI.skin.label) { fontSize = 17, alignment = TextAnchor.MiddleLeft };
        valR = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
        pill = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        btn = new GUIStyle(GUI.skin.button) { fontSize = 24, fontStyle = FontStyle.Bold, wordWrap = true };
        btn.normal.textColor = Color.white;
        btn.hover.textColor = Color.white;
        btn.active.textColor = Color.white;
    }

    // text with a very light shadow so it stays readable
    void Lbl(Rect r, string t, GUIStyle s, Color? c = null)
    {
        s.normal.textColor = new Color(0f, 0f, 0f, 0.35f);
        GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), t, s);
        s.normal.textColor = c ?? Color.white;
        GUI.Label(r, t, s);
    }

    void Box(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    // coloured button (backgroundColor tints the default button)
    bool ColorButton(Rect r, string t, Color tint)
    {
        Color old = GUI.backgroundColor;
        GUI.backgroundColor = tint;
        bool clicked = GUI.Button(r, t, btn);
        GUI.backgroundColor = old;
        return clicked;
    }

    void Dim(float w)
    {
        Box(new Rect(0f, 0f, w, 600f), new Color(0f, 0f, 0f, 0.5f));
    }

    void OnGUI()
    {
        MakeStyles();
        float s = Screen.height / 600f; // UI is designed for a 600px-tall screen and scaled
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        float W = Screen.width / s;
        float cx = W / 2f;

        if (state == State.Menu)
        {
            Dim(W);
            Box(new Rect(cx - 270f, 90f, 540f, 380f), PanelCol);
            Lbl(new Rect(cx - 270f, 112f, 540f, 76f), "REBOUND", big);
            Lbl(new Rect(cx - 270f, 190f, 540f, 36f), "Fall? Bounce back.", small, Accent);
            Lbl(new Rect(cx - 270f, 258f, 540f, 28f), "WASD / arrow keys: steer in the air", small, Grey);
            Lbl(new Rect(cx - 270f, 288f, 540f, 28f), "Land in the middle of a pad for PERFECT combos", small, Grey);
            Lbl(new Rect(cx - 270f, 318f, 540f, 28f), "M: music on/off", small, Grey);
            if (ColorButton(new Rect(cx - 110f, 378f, 220f, 56f), "PLAY", new Color(0.45f, 0.9f, 0.55f))) StartGame();
            return;
        }

        // HUD: one panel top-left, best score top-right, combo pill top-centre
        Box(new Rect(16f, 16f, 260f, 112f), PanelCol);
        Lbl(new Rect(28f, 22f, 110f, 28f), "Floor", lblL, Grey);
        Lbl(new Rect(136f, 22f, 128f, 28f), floor.ToString(), valR);
        Lbl(new Rect(28f, 54f, 110f, 28f), "Score", lblL, Grey);
        Lbl(new Rect(136f, 54f, 128f, 28f), score.ToString(), valR);
        Lbl(new Rect(28f, 86f, 110f, 28f), "Bounce-backs", lblL, Grey);

        int total = Mathf.Max(StartRescues, rescues);
        Color pip = rescues <= 1 ? new Color(1f, 0.5f, 0.45f) : Accent;
        for (int i = 0; i < total; i++)
        {
            Rect pr = new Rect(264f - (total - i) * 20f + 6f, 93f, 14f, 14f);
            Box(pr, i < rescues ? pip : new Color(1f, 1f, 1f, 0.18f));
        }

        Box(new Rect(W - 196f, 16f, 180f, 40f), PanelCol);
        Lbl(new Rect(W - 184f, 16f, 70f, 40f), "Best", lblL, Grey);
        Lbl(new Rect(W - 120f, 16f, 96f, 40f), bestScore.ToString(), valR);

        if (combo >= 2)
        {
            Color pc = Color.HSVToRGB((0.08f + combo * 0.12f) % 1f, 0.75f, 0.9f);
            pc.a = 0.9f;
            Box(new Rect(cx - 80f, 16f, 160f, 40f), pc);
            Lbl(new Rect(cx - 80f, 16f, 160f, 40f), "COMBO x" + combo, pill);
        }

        if (msgTimer > 0f && state == State.Playing)
            Lbl(new Rect(0f, 150f, W, 50f), message, mid, msgColor);

        if (state == State.Upgrade)
        {
            Dim(W);
            Box(new Rect(cx - 370f, 100f, 740f, 320f), PanelCol);
            Lbl(new Rect(cx - 370f, 112f, 740f, 44f), "Choose an upgrade", mid);
            for (int i = 0; i < 3; i++)
            {
                Rect r = new Rect(cx - 345f + i * 235f, 180f, 220f, 200f);
                if (ColorButton(r, offer[i].name + "\n\n" + offer[i].desc, new Color(0.6f, 0.8f, 1f))) ChooseUpgrade(i);
            }
        }
        else if (state == State.GameOver)
        {
            Dim(W);
            Box(new Rect(cx - 270f, 100f, 540f, 360f), PanelCol);
            Lbl(new Rect(cx - 270f, 120f, 540f, 76f), "GAME OVER", big, new Color(1f, 0.5f, 0.5f));
            Lbl(new Rect(cx - 270f, 215f, 540f, 34f), "Floor " + floor, mid);
            Lbl(new Rect(cx - 270f, 255f, 540f, 34f), "Score " + score, mid);
            Lbl(new Rect(cx - 270f, 295f, 540f, 30f), "Best " + bestScore, small, Grey);
            if (ColorButton(new Rect(cx - 130f, 360f, 260f, 56f), "PLAY AGAIN", new Color(0.45f, 0.9f, 0.55f))) StartGame();
        }
    }
}
