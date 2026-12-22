using UnityEngine;

// On-screen controls for Android (multi-touch):
//  left side  = move joystick
//  right side = drag to look
//  buttons    = ATTACK (hold), JUMP, RUN (hold)
// Coordinates are "virtual": the screen is 720 units tall.
public class TouchInput : MonoBehaviour
{
    public static bool Active { get { return Application.isMobilePlatform; } }

    public Vector2 move;
    public Vector2 look;
    public bool attack, sprint, jumpDown;
    public bool swapDown, bagDown, healDown, useDown, throwDown, aimDown, reloadDown, lightDown, kickDown;   // one-shot buttons

    int stickId = -1, lookId = -1, attackId = -1, sprintId = -1;
    Vector2 stickOrigin, stickPos;
    Rect rAttack, rJump, rSprint, rBag, rSwap, rHeal, rUse, rThrow, rAim, rReload, rLight, rKick;
    GUIStyle btnStyle;

    float Scale { get { return Screen.height / 720f; } }

    void Layout(float vw)
    {
        rAttack = new Rect(vw - 190f, 490f, 150f, 150f);
        rJump = new Rect(vw - 350f, 560f, 110f, 110f);
        rSprint = new Rect(vw - 350f, 430f, 110f, 110f);
        rBag = new Rect(vw - 330f, 110f, 72f, 60f);
        rSwap = new Rect(vw - 250f, 110f, 72f, 60f);
        rHeal = new Rect(vw - 170f, 110f, 72f, 60f);
        rUse = new Rect(vw - 90f, 110f, 72f, 60f);
        rThrow = new Rect(vw - 90f, 180f, 72f, 60f);
        rAim = new Rect(vw - 190f, 350f, 110f, 110f);
        rReload = new Rect(vw - 110f, 250f, 92f, 60f);
        rLight = new Rect(vw - 170f, 180f, 72f, 60f);
        rKick = new Rect(vw - 190f, 250f, 72f, 60f);
    }

    Vector2 ToVirtual(Vector2 p)
    {
        return new Vector2(p.x / Scale, (Screen.height - p.y) / Scale);
    }

    void Update()
    {
        move = Vector2.zero;
        look = Vector2.zero;
        jumpDown = swapDown = bagDown = healDown = useDown = throwDown = aimDown = reloadDown = lightDown = kickDown = false;
        if (!Active)
        {
            attack = false;
            sprint = false;
            return;
        }

        // while the inventory is open the IMGUI buttons handle touches
        if (GameManager.Instance != null && GameManager.Instance.inventoryOpen)
        {
            stickId = lookId = attackId = sprintId = -1;
            attack = sprint = false;
            return;
        }

        float vw = Screen.width / Scale;
        Layout(vw);

        foreach (Touch t in Input.touches)
        {
            Vector2 v = ToVirtual(t.position);
            bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;

            if (t.phase == TouchPhase.Began)
            {
                if (rAttack.Contains(v)) attackId = t.fingerId;
                else if (rJump.Contains(v)) jumpDown = true;
                else if (rBag.Contains(v)) bagDown = true;
                else if (rSwap.Contains(v)) swapDown = true;
                else if (rHeal.Contains(v)) healDown = true;
                else if (rUse.Contains(v)) useDown = true;
                else if (rThrow.Contains(v)) throwDown = true;
                else if (rAim.Contains(v)) aimDown = true;
                else if (rReload.Contains(v)) reloadDown = true;
                else if (rLight.Contains(v)) lightDown = true;
                else if (rKick.Contains(v)) kickDown = true;
                else if (rSprint.Contains(v)) sprintId = t.fingerId;
                else if (v.x < vw * 0.4f)
                {
                    if (stickId == -1) { stickId = t.fingerId; stickOrigin = v; stickPos = v; }
                }
                else if (lookId == -1) lookId = t.fingerId;
            }

            if (t.fingerId == stickId)
            {
                if (ended) stickId = -1;
                else
                {
                    stickPos = v;
                    Vector2 d = (v - stickOrigin) / 70f;
                    move = Vector2.ClampMagnitude(new Vector2(d.x, -d.y), 1f);
                }
            }
            if (t.fingerId == lookId)
            {
                if (ended) lookId = -1;
                else look += t.deltaPosition * 0.12f;
            }
            if (t.fingerId == attackId && ended) attackId = -1;
            if (t.fingerId == sprintId && ended) sprintId = -1;
        }

        attack = attackId != -1;
        sprint = sprintId != -1;
    }

    static void Box(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    // called from GameManager.OnGUI (Repaint event, virtual coordinates)
    public void Draw(float vw)
    {
        if (!Active) return;
        Layout(vw);
        if (btnStyle == null)
        {
            btnStyle = new GUIStyle(GUI.skin.label);
            btnStyle.alignment = TextAnchor.MiddleCenter;
            btnStyle.fontSize = 20;
            btnStyle.fontStyle = FontStyle.Bold;
            btnStyle.normal.textColor = Color.white;
        }

        // joystick
        Vector2 origin = stickId != -1 ? stickOrigin : new Vector2(150f, 560f);
        Vector2 knob = stickId != -1 ? Vector2.ClampMagnitude(stickPos - stickOrigin, 70f) + stickOrigin : origin;
        Box(new Rect(origin.x - 70f, origin.y - 70f, 140f, 140f), new Color(1f, 1f, 1f, 0.12f));
        Box(new Rect(knob.x - 32f, knob.y - 32f, 64f, 64f), new Color(1f, 1f, 1f, 0.35f));

        DrawButton(rAttack, "ATTACK", attackId != -1);
        DrawButton(rJump, "JUMP", false);
        DrawButton(rSprint, "RUN", sprintId != -1);
        DrawButton(rBag, "BAG", false);
        DrawButton(rSwap, "SWAP", false);
        DrawButton(rHeal, "HEAL", false);
        DrawButton(rUse, "USE", false);
        DrawButton(rThrow, "THROW", false);
        DrawButton(rKick, "KICK", false);
        DrawButton(rLight, "LIGHT", GameManager.Instance != null && GameManager.Instance.player != null && GameManager.Instance.player.flashOn);
        DrawButton(rReload, "RELOAD", GameManager.Instance != null && GameManager.Instance.player != null && GameManager.Instance.player.reloading);
        DrawButton(rAim, "AIM", GameManager.Instance != null && GameManager.Instance.player != null && GameManager.Instance.player.aiming);
    }

    void DrawButton(Rect r, string text, bool pressed)
    {
        Box(r, new Color(1f, 1f, 1f, pressed ? 0.4f : 0.18f));
        GUI.Label(r, text, btnStyle);
    }
}
