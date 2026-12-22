using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs the game: day/night cycle, zombie spawning, HUD (drawn with OnGUI), game over.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public Player player;
    public TouchInput touch;
    public bool gameOver;
    public bool inventoryOpen;
    public bool benchMode;   // the open panel is the workbench, not the backpack
    public bool sleeping;
    float sleepT;
    bool slept;
    public int kills;
    public int nights;
    public bool IsNight { get; private set; }
    public float Dayness { get; private set; } = 1f;   // 1 = bright day, 0 = night

    const float CycleSeconds = 720f;   // one full day + night (12 minutes: 6 min day, 6 min night)
    float clock = 0.12f;               // 0 = sunrise, 0.25 = noon, 0.5 = sunset, 0.75 = midnight
    Light sun;
    Atmosphere atmosphere;
    readonly List<Zombie> zombies = new List<Zombie>();
    float spawnTimer;
    string banner = "";
    float bannerTimer;
    GUIStyle label, labelRight, big, medium, small, btn, center, wrap, tiny, mediumLeft, centerGreen, centerGray, smallRight, small20;
    Texture2D scopeTex;
    int selSlot = -1;
    int invTab;   // backpack filter: 0 all, 1 weapons, 2 ammo, 3 aid, 4 gear
    Texture2D vignette;

    static readonly Color DayAmbient = new Color(0.55f, 0.55f, 0.5f);
    static readonly Color NightAmbient = new Color(0.09f, 0.1f, 0.16f);
    static readonly Color DayFog = new Color(0.62f, 0.68f, 0.72f);
    static readonly Color NightFog = new Color(0.03f, 0.035f, 0.06f);

    void Awake()
    {
        Instance = this;
        Application.targetFrameRate = 60;
        QualitySettings.shadowDistance = 50f;

        World.Build();

        GameObject sunGo = new GameObject("Sun");
        sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.95f, 0.85f);

        GameObject p = new GameObject("Player");
        p.transform.position = new Vector3(0f, 0.1f, 0f);
        CharacterController c = p.AddComponent<CharacterController>();
        c.height = 1.8f;
        c.radius = 0.4f;
        c.center = new Vector3(0f, 0.9f, 0f);
        c.stepOffset = 0.4f;
        player = p.AddComponent<Player>();

        touch = gameObject.AddComponent<TouchInput>();
        atmosphere = gameObject.AddComponent<Atmosphere>();
        atmosphere.Init(player.cam, sun);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        ApplyLighting();

        for (int i = 0; i < 8; i++) SpawnZombie(ZType.Walker, 18f, 45f);

        // some zombies wait inside buildings
        int indoor = 0;
        foreach (Vector3 spot in World.InteriorSpots)
        {
            if (indoor >= 24) break;
            if (Random.value > 0.6f || spot.magnitude < 14f) continue;
            zombies.Add(Zombie.Create(spot, Random.value < 0.35f ? ZType.Volatile : ZType.Walker));   // volatiles sleep indoors by day
            indoor++;
        }
        ShowBanner("Survive. Collect medkits. Beware the night.");
    }

    void Update()
    {
        if (!gameOver && (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I) ||
                          (inventoryOpen && Input.GetKeyDown(KeyCode.Escape)) ||
                          (touch != null && touch.bagDown)))
            ToggleInventory();

        if (sleeping)
        {
            sleepT += Time.deltaTime;
            if (!slept && sleepT > 1.5f)
            {
                // the night is over: jump to just after sunrise
                slept = true;
                clock = 0.99f;
                nights++;
                player.health = 100f;
                player.stamina = 100f;
                ApplyLighting();
                ShowBanner("Good morning! You survived night " + nights + ".");
            }
            if (sleepT > 3.2f) sleeping = false;
            bannerTimer -= Time.deltaTime;
            return;
        }

        if (gameOver || inventoryOpen) return;

        clock += Time.deltaTime / CycleSeconds;
        if (clock >= 1f) clock -= 1f;

        bool wasNight = IsNight;
        ApplyLighting();
        if (wasNight && !IsNight)
        {
            nights++;
            ShowBanner("You survived night " + nights + "! Volatiles hide from the sun.");
        }
        if (!wasNight && IsNight)
            ShowBanner("NIGHT FALLS - volatiles are hunting! Get to the safe house!");

        bannerTimer -= Time.deltaTime;
        RunSpawner();
    }

    void ApplyLighting()
    {
        float s = Mathf.Sin(clock * Mathf.PI * 2f);
        IsNight = s < -0.08f;
        Dayness = Mathf.Clamp01(s * 2f + 0.5f);

        sun.transform.rotation = Quaternion.Euler(clock * 360f, -30f, 0f);
        sun.intensity = Mathf.Clamp01(s * 3f) * 1.1f;

        RenderSettings.ambientLight = Color.Lerp(NightAmbient, DayAmbient, Dayness);
        RenderSettings.fogColor = Color.Lerp(NightFog, DayFog, Dayness);
        RenderSettings.fogDensity = Mathf.Lerp(0.03f, 0.012f, Dayness);

        if (atmosphere != null) atmosphere.Tick(Dayness, clock);

        foreach (Light l in World.InteriorLights)
            if (l != null) l.intensity = 0.5f + (1f - Dayness) * 0.9f;

        foreach (Light l in World.Lamps)
            if (l != null) l.intensity = (1f - Dayness) * 1.6f;

        // lit windows and lamp bulbs glow only when it is dark
        bool lightsOn = Dayness < 0.4f;
        foreach (Renderer r in World.LitWindows)
            if (r != null) r.enabled = lightsOn;
        foreach (Renderer r in World.LampBulbs)
            if (r != null) r.enabled = lightsOn;
    }

    void RunSpawner()
    {
        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;
        spawnTimer = 1.2f;

        zombies.RemoveAll(z => z == null);
        int normal = 0, vols = 0, brutes = 0;
        foreach (Zombie z in zombies)
        {
            if (z.dead) continue;
            if (z.type == ZType.Volatile) vols++;
            else
            {
                normal++;
                if (z.type == ZType.Brute) brutes++;
            }
        }

        int normalTarget = Mathf.Min(10 + nights * 2 + (IsNight ? 4 : 0), 28);
        int volTarget = IsNight ? Mathf.Min(2 + nights * 2, 10) : 0;

        if (vols < volTarget) SpawnZombie(ZType.Volatile, 25f, 40f);
        else if (normal < normalTarget)
        {
            // mix of kinds: runners and brutes appear more at night and in later nights
            float r = Random.value;
            ZType t = ZType.Walker;
            if (brutes < 1 + nights / 2 && r < (IsNight ? 0.1f : 0.05f)) t = ZType.Brute;
            else if (r < (IsNight ? 0.4f : 0.22f)) t = ZType.Runner;
            SpawnZombie(t, 28f, 50f);
        }
    }

    void SpawnZombie(ZType type, float min, float max)
    {
        for (int i = 0; i < 8; i++)
        {
            float a = Random.value * Mathf.PI * 2f;
            float d = Random.Range(min, max);
            Vector3 p = player.transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d;
            p.y = 0.1f;
            if (Mathf.Abs(p.x) > World.Half - 3f || Mathf.Abs(p.z) > World.Half - 3f) continue;
            if (World.IsBlocked(p, 1.5f) || World.InSafeZone(p)) continue;
            zombies.Add(Zombie.Create(p, type));
            return;
        }
    }

    public void ShowBanner(string text)
    {
        banner = text;
        bannerTimer = 4f;
    }

    // gunshots and running wake up zombies nearby
    public void AlertNoise(Vector3 pos, float radius)
    {
        foreach (Zombie z in zombies)
            if (z != null && !z.dead && (z.transform.position - pos).sqrMagnitude < radius * radius) z.Alert();
    }

    public void TrySleep()
    {
        if (sleeping || gameOver) return;
        if (!IsNight)
        {
            ShowBanner("You can only sleep at night.");
            return;
        }
        sleeping = true;
        slept = false;
        sleepT = 0f;
    }

    public void OpenBench()
    {
        if (inventoryOpen) return;
        benchMode = true;
        ToggleInventory();
    }

    public void ToggleInventory()
    {
        inventoryOpen = !inventoryOpen;
        if (!inventoryOpen) benchMode = false;
        Time.timeScale = inventoryOpen ? 0f : 1f;
        if (!TouchInput.Active)
        {
            Cursor.lockState = inventoryOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = inventoryOpen;
        }
    }

    public void GameOver()
    {
        gameOver = true;
        inventoryOpen = false;
        benchMode = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // ------------------------------------------------------------------ HUD
    // black with a round hole in the middle (sniper scope view)
    static Texture2D MakeScope()
    {
        int n = 256;
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((r - 0.86f) / 0.04f);
                t.SetPixel(x, y, new Color(0f, 0f, 0f, a));
            }
        t.Apply();
        return t;
    }

    static Texture2D MakeVignette()
    {
        Texture2D t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float dx = (x - 31.5f) / 32f, dy = (y - 31.5f) / 32f;
                float a = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.45f) / 0.8f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }
        t.Apply();
        return t;
    }

    void Vignette(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, vignette);
        GUI.color = old;
    }

    static void Fill(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    static void Bar(float x, float y, float w, float h, float value, Color c)
    {
        Fill(new Rect(x - 2f, y - 2f, w + 4f, h + 4f), new Color(0f, 0f, 0f, 0.6f));
        Fill(new Rect(x, y, w * Mathf.Clamp01(value), h), c);
    }

    void OnGUI()
    {
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            label.normal.textColor = Color.white;
            labelRight = new GUIStyle(label) { alignment = TextAnchor.UpperRight };
            big = new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            big.normal.textColor = Color.white;
            medium = new GUIStyle(big) { fontSize = 28 };
            small = new GUIStyle(label) { fontSize = 15 };
            vignette = MakeVignette();
            scopeTex = MakeScope();
            wrap = new GUIStyle(small) { wordWrap = true, alignment = TextAnchor.UpperLeft };
            tiny = new GUIStyle(small) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
            btn = new GUIStyle(GUI.skin.button) { fontSize = 20, fontStyle = FontStyle.Bold };
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            mediumLeft = new GUIStyle(medium) { alignment = TextAnchor.MiddleLeft };
            centerGreen = new GUIStyle(center) { normal = { textColor = new Color(0.4f, 0.9f, 0.4f) } };
            centerGray = new GUIStyle(center) { normal = { textColor = new Color(0.6f, 0.6f, 0.6f) } };
            smallRight = new GUIStyle(small) { alignment = TextAnchor.LowerRight };
            small20 = new GUIStyle(small) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        }

        float s = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        float vw = Screen.width / s;
        const float vh = 720f;
        bool repaint = Event.current.type == EventType.Repaint;

        if (repaint && player != null)
        {
            // screen-edge darkening (stronger at night) and red flash when hit
            Vignette(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, Mathf.Lerp(0.5f, 0.25f, Dayness)));
            if (player.hurt > 0f)
                Vignette(new Rect(0f, 0f, vw, vh), new Color(0.9f, 0f, 0f, Mathf.Clamp01(player.hurt)));

            // health and stamina bars with labels
            Bar(20f, 20f, 260f, 22f, player.health / 100f, new Color(0.8f, 0.15f, 0.15f));
            Bar(20f, 52f, 260f, 12f, player.stamina / 100f, new Color(0.9f, 0.75f, 0.2f));
            if (player.armor > 0f) Bar(20f, 70f, 260f, 8f, player.armor / 100f, new Color(0.35f, 0.55f, 0.9f));

            // day/night strip: marker moves along the cycle
            float tx = vw - 330f, ty = 84f, tw = 310f;
            Fill(new Rect(tx, ty, tw, 8f), new Color(0f, 0f, 0f, 0.55f));
            Fill(new Rect(tx, ty, tw * 0.5f, 8f), new Color(0.95f, 0.8f, 0.35f, 0.9f));
            Fill(new Rect(tx + tw * 0.5f, ty, tw * 0.5f, 8f), new Color(0.2f, 0.25f, 0.5f, 0.9f));
            Fill(new Rect(tx + tw * clock - 3f, ty - 4f, 6f, 16f), Color.white);

            // crosshair: shrinks when aiming; the SVD uses its scope reticle instead
            bool scoped = player.ScopeView && player.aimK > 0.85f;
            if (!scoped)
            {
                float gapA = Mathf.Lerp(8f, 2f, player.aimK);
                float lenA = Mathf.Lerp(10f, 6f, player.aimK);
                Color cc = new Color(1f, 1f, 1f, 0.8f);
                Fill(new Rect(vw / 2f - 1f, vh / 2f - gapA - lenA, 2f, lenA), cc);
                Fill(new Rect(vw / 2f - 1f, vh / 2f + gapA, 2f, lenA), cc);
                Fill(new Rect(vw / 2f - gapA - lenA, vh / 2f - 1f, lenA, 2f), cc);
                Fill(new Rect(vw / 2f + gapA, vh / 2f - 1f, lenA, 2f), cc);
            }
            else DrawScope(vw, vh);

            // hit marker (X around the crosshair when a hit connects)
            if (player.hitMarker > 0f)
            {
                Matrix4x4 m = GUI.matrix;
                GUIUtility.RotateAroundPivot(45f, new Vector2(vw / 2f, vh / 2f));
                Color hc = new Color(1f, 0.25f, 0.2f, Mathf.Clamp01(player.hitMarker * 4f));
                Fill(new Rect(vw / 2f - 1.5f, vh / 2f - 16f, 3f, 32f), hc);
                Fill(new Rect(vw / 2f - 16f, vh / 2f - 1.5f, 32f, 3f), hc);
                GUI.matrix = m;
            }

            DrawAmmo(vw, vh);
            DrawCompass(vw);

            if (!scoped)
            {
                DrawHotbar(vw, vh);
                DrawSafeArrow();
            }
        }

        GUI.Label(new Rect(24f, 80f, 260f, 20f), "HEALTH " + Mathf.CeilToInt(player.health) + "   STAMINA " + Mathf.CeilToInt(player.stamina), small);
        GUI.Label(new Rect(vw - 330f, 14f, 310f, 30f), (IsNight ? "NIGHT" : "DAY") + "   Nights: " + nights, labelRight);
        GUI.Label(new Rect(vw - 330f, 44f, 310f, 30f), "Kills: " + kills, labelRight);
        if (player != null && player.boostT > 0f)
            GUI.Label(new Rect(24f, 100f, 260f, 20f), "BOOST " + Mathf.CeilToInt(player.boostT) + " s", small);
        if (player != null)
        {
            // which floor of a multi-storey building you are on
            World.BuildingInfo bi = World.BuildingAt(player.transform.position);
            if (bi != null && bi.storeys > 1)
            {
                float py = player.transform.position.y;
                string fl = py > bi.height - 0.3f ? "ROOF" : "FLOOR " + (Mathf.RoundToInt((py - 0.1f) / Storeys.FloorH) + 1) + " / " + bi.storeys;
                GUI.Label(new Rect(24f, 120f, 260f, 20f), fl, small);
            }
        }
        if (World.SafeRadius > 0f && player != null)
        {
            float sd = (World.NearestSafe(player.transform.position) - player.transform.position).magnitude;
            GUI.Label(new Rect(80f, 138f, 260f, 24f), "NEAREST SAFE HOUSE " + Mathf.RoundToInt(sd) + " m", small);
        }

        if (!gameOver && !inventoryOpen) DrawPrompts(vw, vh);

        if (bannerTimer > 0f && !gameOver)
            GUI.Label(new Rect(0f, 90f, vw, 50f), banner, medium);

        if (!TouchInput.Active && Time.timeSinceLevelLoad < 15f && !gameOver)
            GUI.Label(new Rect(20f, vh - 40f, 900f, 30f),
                      "WASD move  Shift run  Click attack  1-9 weapons  Right-click aim  R reload  F light  Q last weapon  X kick  Space at a ledge: climb  E use  H medkit  B bandage  V energy  C vest  G throw  Tab bag", label);

        if (repaint && touch != null && !gameOver)
            touch.Draw(vw);

        if (inventoryOpen && !gameOver)
        {
            if (benchMode) DrawBench(vw, vh);
            else DrawInventory(vw, vh);
        }

        if (sleeping)
        {
            float a = Mathf.Clamp01(1.6f - Mathf.Abs(sleepT - 1.6f) * 1.6f);
            if (repaint) Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, a));
            if (a > 0.5f) GUI.Label(new Rect(0f, vh / 2f - 40f, vw, 80f), "Zzz...", big);
        }

        if (gameOver)
        {
            if (repaint) Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.7f));
            GUI.Label(new Rect(0f, 190f, vw, 80f), "YOU DIED", big);
            GUI.Label(new Rect(0f, 280f, vw, 50f), "Nights survived: " + nights + "     Kills: " + kills, medium);
            if (GUI.Button(new Rect(vw / 2f - 120f, 400f, 240f, 70f), "RESTART"))
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }
    }

    // ------------------------------------------------------------------ inventory HUD
    void DrawScope(float vw, float vh)
    {
        float a = Mathf.Clamp01((player.aimK - 0.85f) / 0.15f);
        Color black = new Color(0f, 0f, 0f, a);
        float side = vh;
        float x0 = vw / 2f - side / 2f;
        Color old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, a);
        GUI.DrawTexture(new Rect(x0, 0f, side, side), scopeTex);
        GUI.color = old;
        Fill(new Rect(0f, 0f, x0 + 1f, vh), black);
        Fill(new Rect(x0 + side - 1f, 0f, vw - x0 - side + 1f, vh), black);

        // reticle: thin lines, thick outer bars and mil dots
        Color l = new Color(0f, 0f, 0f, 0.9f * a);
        float cx = vw / 2f, cy = vh / 2f, r = side * 0.43f;
        Fill(new Rect(cx - r, cy - 0.5f, r * 2f, 1f), l);
        Fill(new Rect(cx - 0.5f, cy - r, 1f, r * 2f), l);
        Fill(new Rect(cx - r, cy - 2f, r * 0.35f, 4f), l);
        Fill(new Rect(cx + r * 0.65f, cy - 2f, r * 0.35f, 4f), l);
        Fill(new Rect(cx - 2f, cy - r, 4f, r * 0.35f), l);
        Fill(new Rect(cx - 2f, cy + r * 0.65f, 4f, r * 0.35f), l);
        for (int i = 1; i <= 5; i++)
        {
            Fill(new Rect(cx + i * 22f - 1.5f, cy - 1.5f, 3f, 3f), l);
            Fill(new Rect(cx - i * 22f - 1.5f, cy - 1.5f, 3f, 3f), l);
            Fill(new Rect(cx - 1.5f, cy + i * 22f - 1.5f, 3f, 3f), l);
        }
    }

    // compass strip at the top: N/E/S/W and the nearest safe house (purple)
    void DrawCompass(float vw)
    {
        float cx = vw / 2f, w = 380f, y = 10f;
        Fill(new Rect(cx - w / 2f, y, w, 24f), new Color(0f, 0f, 0f, 0.35f));
        float heading = player.transform.eulerAngles.y;
        string[] names = { "N", "E", "S", "W" };
        for (int a = 0; a < 360; a += 15)
        {
            float rel = Mathf.DeltaAngle(heading, a);
            if (Mathf.Abs(rel) > 90f) continue;
            float px = cx + rel / 90f * (w / 2f);
            float alpha = 1f - Mathf.Abs(rel) / 100f;
            if (a % 90 == 0)
                GUI.Label(new Rect(px - 15f, y + 1f, 30f, 22f), names[a / 90], center);
            else
                Fill(new Rect(px - 1f, y + 9f, 2f, 7f), new Color(1f, 1f, 1f, 0.6f * alpha));
        }
        if (World.SafeRadius > 0f)
        {
            Vector3 to = World.NearestSafe(player.transform.position) - player.transform.position;
            float bearing = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float rel = Mathf.DeltaAngle(heading, bearing);
            float px = cx + Mathf.Clamp(rel, -90f, 90f) / 90f * (w / 2f);
            Fill(new Rect(px - 5f, y + 25f, 10f, 10f), new Color(0.7f, 0.35f, 1f, 0.95f));
        }
        Fill(new Rect(cx - 2f, y + 24f, 4f, 6f), Color.white);
    }

    // ammo counter above the hotbar and a reload bar under the crosshair
    void DrawAmmo(float vw, float vh)
    {
        WeaponDef d = Weapons.Get(player.current);
        if (!d.ranged) return;
        Inventory inv = player.inv;
        int w = (int)player.current;
        string spare = d.tube ? inv.shells + " shells" : inv.fullMags[w] + " mags";
        int msz = inv.MagSize(player.current);
        string line = "AMMO " + inv.loaded[w] + "/" + msz + "   spare: " + spare + "   box: " + inv.AmmoFor(d.ammo);
        if (!d.tube && inv.emptyMags[w] > 0) line += "   empty mags: " + inv.emptyMags[w];
        if (!player.reloading && inv.loaded[w] < msz / 3 + 1 && !TouchInput.Active) line += "   [R] reload";
        GUI.Label(new Rect(0f, vh - 144f, vw, 26f), line, center);

        if (player.reloading)
        {
            float bw = 180f, bx = vw / 2f - bw / 2f, by = vh / 2f + 44f;
            Fill(new Rect(bx - 2f, by - 2f, bw + 4f, 14f), new Color(0f, 0f, 0f, 0.6f));
            Fill(new Rect(bx, by, bw * player.reloadProgress, 10f), new Color(1f, 0.8f, 0.2f, 0.95f));
            GUI.Label(new Rect(0f, by + 12f, vw, 24f), "RELOADING", center);
        }
    }

    void DrawHotbar(float vw, float vh)
    {
        int n = Weapons.All.Length;
        float slot = 58f, gap = 6f;
        float x0 = vw / 2f - (n * slot + (n - 1) * gap) / 2f;
        float y = vh - 84f;
        for (int i = 0; i < n; i++)
        {
            WeaponType t = (WeaponType)i;
            bool has = player.inv.owned[i];
            bool sel = player.current == t;
            Rect r = new Rect(x0 + i * (slot + gap), y, slot, slot);
            Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), sel ? new Color(1f, 0.8f, 0.2f, 0.95f) : new Color(0f, 0f, 0f, 0.5f));
            Fill(r, new Color(0.08f, 0.08f, 0.1f, has ? 0.8f : 0.45f));
            WeaponDef d = Weapons.Get(t);
            GUI.Label(new Rect(r.x + 4f, r.y, 20f, 20f), (i + 1).ToString(), small);
            GUI.Label(r, has ? d.shortName : "-", center);
            if (has && d.ranged)
                GUI.Label(new Rect(r.x, r.y + 38f, r.width, 20f), player.inv.loaded[i] + "|" + (d.tube ? player.inv.shells : player.inv.fullMags[i]), center);
        }

        // quick counts of consumables above the hotbar
        Inventory inv = player.inv;
        string line = "Medkit " + inv.medkits + " [H]   Bandage " + inv.bandages + " [B]   Energy " + inv.energy + " [V]   Vest " + inv.vests + " [C]   Grenade " + inv.grenades + "   Molotov " + inv.molotovs + " [G]";
        GUI.Label(new Rect(0f, y - 30f, vw, 24f), line, center);
    }

    void DrawPrompts(float vw, float vh)
    {
        string prompt = null;
        string act = TouchInput.Active ? "USE" : "E";
        if (player.nearBench && player.nearChest == null)
            prompt = act + ": workbench - upgrade your weapons";
        else if (player.nearBed && player.nearChest == null)
            prompt = IsNight ? act + ": sleep until morning" : "You can only sleep at night";
        else if (player.nearHatch != null && player.nearChest == null) prompt = act + (player.hatchUp ? ": climb up to the roof" : ": go down through the hatch");
        else if (World.InSafeZone(player.transform.position) && player.nearChest == null && !player.nearLadder)
            prompt = "SAFE ZONE - UV light keeps zombies out. You heal here.";
        else if (player.nearChest != null) prompt = act + ": search chest";
        else if (player.nearLadder) prompt = "Push forward to climb the ladder";
        if (prompt != null)
            GUI.Label(new Rect(0f, vh / 2f + 60f, vw, 40f), prompt, center);
    }

    // ------------------------------------------------------------------ backpack (Last Day on Earth style)
    class Slot
    {
        public string name, desc;
        public int count;          // 0 = single item (weapons)
        public bool weapon;
        public WeaponType wt;
        public PickupKind kind;
        public bool ammo;
        public bool empty;         // an empty spare magazine
        public bool mag;           // a spare magazine (full or empty)
        public int cat;            // backpack tab: 1 weapons, 2 ammo, 3 aid, 4 gear
    }

    List<Slot> BuildSlots()
    {
        List<Slot> list = new List<Slot>();
        Inventory inv = player.inv;
        for (int i = 0; i < Weapons.All.Length; i++)
        {
            if (!inv.owned[i]) continue;
            WeaponDef d = Weapons.Get((WeaponType)i);
            Slot sl = new Slot();
            sl.weapon = true;
            sl.wt = (WeaponType)i;
            sl.name = d.name;
            sl.desc = d.ranged
                ? (d.semiAuto ? "Semi-auto. " : "Full-auto. ") + (d.ammo == AmmoType.Shells ? "Shells" : (d.ammo == AmmoType.Rifle ? "Rifle rounds" : "Pistol ammo")) + ". " + (d.tube ? "Holds " + inv.MagSize((WeaponType)i) + " shells. " : "Magazine " + inv.MagSize((WeaponType)i) + ". ") + "Right-click aims, R reloads."
                : "Melee weapon. Reach " + d.range.ToString("0.0") + " m. Costs stamina per swing.";
            list.Add(sl);
        }
        AddItem(list, PickupKind.Medkit, "Medkit", inv.medkits, "Restores 40 HP.");
        AddItem(list, PickupKind.Bandage, "Bandage", inv.bandages, "Restores 20 HP.");
        AddItem(list, PickupKind.Energy, "Energy Drink", inv.energy, "25 s of speed, no stamina loss.");
        AddItem(list, PickupKind.Vest, "Armor Vest", inv.vests, "Absorbs 60% of damage until it breaks.");
        AddItem(list, PickupKind.Grenade, "Grenade", inv.grenades, "Explodes 2 s after the throw. Big damage in 7 m. Hurts you too.");
        AddItem(list, PickupKind.Molotov, "Molotov", inv.molotovs, "Sets the ground on fire for 9 s.");
        AddAmmo(list, PickupKind.PistolAmmo, "Pistol Ammo Box", inv.pistolAmmo, "Loose 9mm rounds for the pistol and the SMG. Use FILL MAGS to refill empty magazines. With no spare magazine, RELOAD loads straight from the box.");
        AddAmmo(list, PickupKind.Shells, "Shotgun Shell Box", inv.shells, "Shells for the shotgun. Reload loads them one by one.");
        AddAmmo(list, PickupKind.RifleAmmo, "Rifle Ammo Box", inv.rifleAmmo, "Loose rifle rounds for the hunting rifle and the SVD. Use FILL MAGS to refill empty magazines.");
        for (int i = 0; i < Weapons.All.Length; i++)
        {
            WeaponType wt = (WeaponType)i;
            if (!Inventory.UsesMags(wt)) continue;
            WeaponDef md = Weapons.Get(wt);
            if (inv.fullMags[i] > 0)
                list.Add(new Slot { kind = Pickup.MagKind(wt), wt = wt, mag = true, name = md.name + " Magazine", count = inv.fullMags[i], desc = "Full magazine, " + inv.MagSize(wt) + " rounds. Press R (or LOAD) to swap it in." });
            if (inv.emptyMags[i] > 0)
                list.Add(new Slot { kind = Pickup.MagKind(wt), wt = wt, mag = true, empty = true, name = "Empty " + md.name + " Mag", count = inv.emptyMags[i], desc = "Empty. Fill it from the ammo box (needs " + inv.MagSize(wt) + " rounds)." });
        }
        AddItem(list, PickupKind.Suppressor, "Suppressor", inv.suppressors, "Makes shots much quieter. Fit it at a workbench in a UV safe house.");
        AddItem(list, PickupKind.Scope, "Scope", inv.scopes, "More zoom and a tighter aim. Fit it at a workbench in a UV safe house.");
        AddItem(list, PickupKind.ExtMag, "Extended Mag Kit", inv.extKits, "+50% magazine size. Fit it at a workbench in a UV safe house.");
        foreach (Slot sl in list) sl.cat = sl.weapon ? 1 : Category(sl.kind);
        return list;
    }

    static int Category(PickupKind k)
    {
        if (k == PickupKind.Medkit || k == PickupKind.Bandage || k == PickupKind.Energy) return 3;
        if (k == PickupKind.Vest || k == PickupKind.Grenade || k == PickupKind.Molotov || k == PickupKind.Suppressor || k == PickupKind.Scope || k == PickupKind.ExtMag) return 4;
        return 2;   // ammo boxes and magazines
    }

    static void AddItem(List<Slot> list, PickupKind k, string name, int count, string desc)
    {
        if (count <= 0) return;
        list.Add(new Slot { kind = k, name = name, count = count, desc = desc });
    }

    static void AddAmmo(List<Slot> list, PickupKind k, string name, int count, string desc)
    {
        if (count <= 0) return;
        list.Add(new Slot { kind = k, name = name, count = count, desc = desc, ammo = true });
    }

    // simple pictograms drawn from rectangles
    void DrawIcon(Rect r, Slot s)
    {
        float cx = r.x + r.width / 2f, cy = r.y + r.height / 2f;
        Color steel = new Color(0.75f, 0.77f, 0.8f);
        Color dark = new Color(0.12f, 0.12f, 0.14f);
        Color wood = new Color(0.5f, 0.33f, 0.16f);
        if (s.weapon)
        {
            WeaponDef d = Weapons.Get(s.wt);
            Matrix4x4 m = GUI.matrix;
            GUIUtility.RotateAroundPivot(-35f, new Vector2(cx, cy));
            if (d.ranged)
            {
                float len = s.wt == WeaponType.Pistol ? 34f : (s.wt == WeaponType.Svd || s.wt == WeaponType.Rifle ? 66f : 50f);
                Fill(new Rect(cx - len / 2f, cy - 5f, len, 8f), dark);
                Fill(new Rect(cx - len / 2f, cy - 3f, len * 0.35f, 12f), s.wt == WeaponType.Pistol ? dark : wood);
                Fill(new Rect(cx - 4f, cy + 3f, 8f, 14f), dark);
                if (s.wt == WeaponType.Svd || s.wt == WeaponType.Rifle) Fill(new Rect(cx - 8f, cy - 11f, 22f, 5f), new Color(0.3f, 0.5f, 0.9f));
            }
            else
            {
                Color c = s.wt == WeaponType.Bat || s.wt == WeaponType.Axe ? wood : steel;
                Fill(new Rect(cx - 33f, cy - 3f, 66f, 6f), c);
                if (s.wt == WeaponType.Axe) Fill(new Rect(cx + 14f, cy - 13f, 14f, 22f), steel);
                if (s.wt == WeaponType.Machete) Fill(new Rect(cx - 5f, cy - 6f, 40f, 12f), steel);
            }
            GUI.matrix = m;
            return;
        }
        switch (s.kind)
        {
            case PickupKind.Medkit:
                Fill(new Rect(cx - 22f, cy - 16f, 44f, 32f), Color.white);
                Fill(new Rect(cx - 4f, cy - 12f, 8f, 24f), new Color(0.85f, 0.1f, 0.1f));
                Fill(new Rect(cx - 12f, cy - 4f, 24f, 8f), new Color(0.85f, 0.1f, 0.1f));
                break;
            case PickupKind.Bandage:
                Fill(new Rect(cx - 20f, cy - 12f, 40f, 24f), new Color(0.92f, 0.9f, 0.82f));
                Fill(new Rect(cx - 5f, cy - 12f, 10f, 24f), new Color(0.8f, 0.15f, 0.15f));
                break;
            case PickupKind.Energy:
                Fill(new Rect(cx - 10f, cy - 20f, 20f, 40f), steel);
                Fill(new Rect(cx - 10f, cy - 6f, 20f, 10f), new Color(0.3f, 0.95f, 0.2f));
                break;
            case PickupKind.Vest:
                Fill(new Rect(cx - 20f, cy - 18f, 40f, 36f), new Color(0.25f, 0.3f, 0.38f));
                Fill(new Rect(cx - 12f, cy - 8f, 24f, 20f), new Color(0.4f, 0.45f, 0.5f));
                break;
            case PickupKind.Grenade:
                Fill(new Rect(cx - 13f, cy - 12f, 26f, 28f), new Color(0.25f, 0.4f, 0.2f));
                Fill(new Rect(cx - 5f, cy - 20f, 10f, 8f), steel);
                break;
            case PickupKind.Molotov:
                Fill(new Rect(cx - 12f, cy - 6f, 24f, 28f), new Color(0.3f, 0.5f, 0.25f));
                Fill(new Rect(cx - 4f, cy - 20f, 8f, 14f), new Color(0.3f, 0.5f, 0.25f));
                Fill(new Rect(cx - 5f, cy - 28f, 10f, 9f), new Color(1f, 0.6f, 0.1f));
                break;
            case PickupKind.MagPistol:
            case PickupKind.MagSmg:
            case PickupKind.MagRifle:
            case PickupKind.MagSvd:
            {
                float mh = s.kind == PickupKind.MagPistol ? 34f : (s.kind == PickupKind.MagSmg ? 52f : 44f);
                Matrix4x4 mm = GUI.matrix;
                GUIUtility.RotateAroundPivot(s.kind == PickupKind.MagPistol ? 0f : 12f, new Vector2(cx, cy));
                Fill(new Rect(cx - 11f, cy - mh / 2f, 22f, mh), new Color(0.2f, 0.21f, 0.24f));
                Fill(new Rect(cx - 9f, cy - mh / 2f - 4f, 18f, 5f), s.empty ? new Color(0.35f, 0.35f, 0.38f) : new Color(0.85f, 0.7f, 0.25f));
                if (!s.empty) Fill(new Rect(cx - 7f, cy - mh / 2f + 5f, 14f, mh - 10f), new Color(0.3f, 0.26f, 0.12f));
                GUI.matrix = mm;
                break;
            }
            case PickupKind.Suppressor:
                Fill(new Rect(cx - 26f, cy - 8f, 52f, 16f), new Color(0.12f, 0.12f, 0.14f));
                Fill(new Rect(cx - 26f, cy - 8f, 6f, 16f), steel);
                Fill(new Rect(cx - 8f, cy - 8f, 3f, 16f), new Color(0.3f, 0.3f, 0.33f));
                Fill(new Rect(cx + 8f, cy - 8f, 3f, 16f), new Color(0.3f, 0.3f, 0.33f));
                break;
            case PickupKind.Scope:
                Fill(new Rect(cx - 26f, cy - 8f, 52f, 14f), new Color(0.1f, 0.1f, 0.12f));
                Fill(new Rect(cx - 30f, cy - 11f, 8f, 20f), new Color(0.05f, 0.05f, 0.06f));
                Fill(new Rect(cx + 22f, cy - 12f, 8f, 22f), new Color(0.05f, 0.05f, 0.06f));
                Fill(new Rect(cx + 28f, cy - 8f, 2f, 14f), new Color(0.3f, 0.5f, 1f));
                Fill(new Rect(cx - 6f, cy + 6f, 12f, 8f), steel);
                break;
            case PickupKind.ExtMag:
                Fill(new Rect(cx - 11f, cy - 22f, 22f, 44f), new Color(0.2f, 0.21f, 0.24f));
                Fill(new Rect(cx - 9f, cy - 26f, 18f, 5f), new Color(0.9f, 0.65f, 0.1f));
                Fill(new Rect(cx - 13f, cy + 4f, 26f, 6f), new Color(0.9f, 0.65f, 0.1f));
                break;
            default:   // ammo: three bullets
                Color brass = s.kind == PickupKind.Shells ? new Color(0.8f, 0.2f, 0.15f) : new Color(0.85f, 0.7f, 0.25f);
                for (int i = -1; i <= 1; i++)
                {
                    Fill(new Rect(cx + i * 12f - 4f, cy - 6f, 8f, 22f), brass);
                    Fill(new Rect(cx + i * 12f - 3f, cy - 14f, 6f, 8f), steel);
                }
                break;
        }
    }

    // ------------------------------------------------------------------ workbench
    void DrawBench(float vw, float vh)
    {
        Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.8f));
        float pw = 980f, ph = 560f;
        float px = (vw - pw) / 2f, py = (vh - ph) / 2f;
        Color uv = new Color(0.62f, 0.2f, 1f);
        Fill(new Rect(px - 3f, py - 3f, pw + 6f, ph + 6f), uv);
        Fill(new Rect(px, py, pw, ph), new Color(0.12f, 0.1f, 0.14f, 1f));
        Fill(new Rect(px, py, pw, 52f), new Color(0.18f, 0.12f, 0.24f, 1f));
        GUI.Label(new Rect(px + 20f, py + 6f, 500f, 40f), "WORKBENCH", mediumLeft);
        if (GUI.Button(new Rect(px + pw - 130f, py + 6f, 110f, 40f), "X", btn)) { ToggleInventory(); return; }

        Inventory inv = player.inv;
        GUI.Label(new Rect(px + 20f, py + 62f, pw - 40f, 26f),
                  "Parts in your bag:   Suppressor x" + inv.suppressors + "     Scope x" + inv.scopes + "     Extended Mag Kit x" + inv.extKits, small);

        string[] heads = { "WEAPON", "SUPPRESSOR", "SCOPE", "EXTENDED MAG" };
        float[] colX = { 20f, 280f, 500f, 720f };
        for (int h = 0; h < heads.Length; h++)
            GUI.Label(new Rect(px + colX[h], py + 100f, 220f, 24f), heads[h], tiny);

        int row = 0;
        for (int i = 0; i < Weapons.All.Length; i++)
        {
            WeaponType wt = (WeaponType)i;
            if (!inv.owned[i] || !Weapons.Get(wt).ranged) continue;
            float ry = py + 128f + row * 62f;
            Fill(new Rect(px + 14f, ry, pw - 28f, 56f), new Color(1f, 1f, 1f, 0.05f));
            GUI.Label(new Rect(px + colX[0], ry + 14f, 250f, 28f), Weapons.Get(wt).name, small);
            for (int part = 0; part < 3; part++)
            {
                Rect cell = new Rect(px + colX[part + 1], ry + 8f, 200f, 40f);
                if (!Inventory.CanFit(wt, part))
                    GUI.Label(cell, "-", center);
                else if (inv.Installed(wt, part))
                    GUI.Label(cell, "INSTALLED", centerGreen);
                else if (inv.PartCount(part) > 0)
                {
                    if (GUI.Button(cell, "INSTALL", btn)) player.InstallMod(wt, part);
                }
                else
                    GUI.Label(cell, "need part", centerGray);
            }
            row++;
        }
        if (row == 0)
            GUI.Label(new Rect(px + 20f, py + 140f, pw - 40f, 60f), "You do not carry any gun that can be upgraded.", wrap);

        float fy = py + ph - 120f;
        GUI.Label(new Rect(px + 20f, fy, pw - 40f, 110f),
                  "Suppressor: shots are much quieter, so fewer zombies hear you. Slightly less damage.\n" +
                  "Scope: more zoom when aiming and a tighter spread (the hunting rifle gets a full scope view).\n" +
                  "Extended mag: magazines hold 50% more rounds (the shotgun holds more shells).\n" +
                  "Parts are rare. Look in chests and on the streets. Upgrades are permanent.", wrap);
    }

    void StatBar(float x, float y, float w, string label, float frac, Color c)
    {
        GUI.Label(new Rect(x, y - 5f, 74f, 20f), label, tiny);
        Bar(x + 76f, y + 1f, w - 76f, 10f, frac, c);
    }

    void FillMagsFrom(AmmoType a)
    {
        int n = player.inv.FillMags(a);
        if (n > 0) { Sfx.Play2D(Sfx.Click, 0.9f, 0.7f); ShowBanner("Filled " + n + " magazine" + (n > 1 ? "s" : "")); }
        else ShowBanner("Nothing to fill - need empty magazines and a full set of rounds in the ammo box");
    }

    void DrawInventory(float vw, float vh)
    {
        Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.8f));
        float pw = 1140f, ph = 660f;
        float px = (vw - pw) / 2f, py = (vh - ph) / 2f;
        Color orange = new Color(0.95f, 0.55f, 0.1f);
        Fill(new Rect(px - 3f, py - 3f, pw + 6f, ph + 6f), orange);
        Fill(new Rect(px, py, pw, ph), new Color(0.13f, 0.11f, 0.1f, 1f));

        // header tab
        Fill(new Rect(px, py, pw, 52f), new Color(0.2f, 0.16f, 0.13f, 1f));
        GUI.Label(new Rect(px + 20f, py + 6f, 400f, 40f), "BACKPACK", mediumLeft);
        if (GUI.Button(new Rect(px + pw - 130f, py + 6f, 110f, 40f), "X", btn)) { ToggleInventory(); return; }

        Inventory inv = player.inv;
        List<Slot> slots = BuildSlots();
        if (invTab != 0) slots = slots.FindAll(sl => sl.cat == invTab);
        if (selSlot >= slots.Count) selSlot = slots.Count - 1;

        // ---- tabs: filter the grid ----
        string[] tabNames = { "ALL", "WEAPONS", "AMMO", "AID", "GEAR" };
        for (int ti = 0; ti < tabNames.Length; ti++)
        {
            Rect tr = new Rect(px + 340f + ti * 106f, py + 62f, 102f, 32f);
            Fill(new Rect(tr.x - 2f, tr.y - 2f, tr.width + 4f, tr.height + 4f), invTab == ti ? orange : new Color(0.3f, 0.24f, 0.2f));
            Fill(tr, invTab == ti ? new Color(0.35f, 0.22f, 0.08f) : new Color(0.18f, 0.15f, 0.13f));
            GUI.Label(tr, tabNames[ti], center);
            if (GUI.Button(tr, GUIContent.none, GUIStyle.none)) { invTab = ti; selSlot = 0; }
        }

        // ---- left: survivor and equipment ----
        float lx = px + 20f, ly = py + 70f;
        Fill(new Rect(lx, ly, 300f, 570f), new Color(1f, 1f, 1f, 0.05f));
        GUI.Label(new Rect(lx + 10f, ly + 6f, 280f, 26f), "SURVIVOR", small);
        // body figure
        Fill(new Rect(lx + 120f, ly + 40f, 60f, 60f), new Color(0.55f, 0.45f, 0.38f));
        Fill(new Rect(lx + 105f, ly + 105f, 90f, 120f), player.armor > 0f ? new Color(0.28f, 0.34f, 0.42f) : new Color(0.3f, 0.25f, 0.2f));
        Fill(new Rect(lx + 110f, ly + 228f, 34f, 90f), new Color(0.15f, 0.16f, 0.22f));
        Fill(new Rect(lx + 156f, ly + 228f, 34f, 90f), new Color(0.15f, 0.16f, 0.22f));
        // stat bars
        GUI.Label(new Rect(lx + 10f, ly + 330f, 280f, 22f), "Health " + Mathf.CeilToInt(player.health), small);
        Bar(lx + 12f, ly + 354f, 270f, 14f, player.health / 100f, new Color(0.8f, 0.15f, 0.15f));
        GUI.Label(new Rect(lx + 10f, ly + 376f, 280f, 22f), "Stamina " + Mathf.CeilToInt(player.stamina), small);
        Bar(lx + 12f, ly + 400f, 270f, 14f, player.stamina / 100f, new Color(0.9f, 0.75f, 0.2f));
        GUI.Label(new Rect(lx + 10f, ly + 422f, 280f, 22f), "Armor " + Mathf.CeilToInt(player.armor), small);
        Bar(lx + 12f, ly + 446f, 270f, 14f, player.armor / 100f, new Color(0.35f, 0.55f, 0.9f));
        GUI.Label(new Rect(lx + 10f, ly + 474f, 280f, 22f), "Equipped: " + Weapons.Get(player.current).name, small);
        GUI.Label(new Rect(lx + 10f, ly + 498f, 280f, 22f), "Kills " + kills + "     Nights " + nights, small);
        WeaponDef eq = Weapons.Get(player.current);
        if (eq.ranged)
            GUI.Label(new Rect(lx + 10f, ly + 546f, 280f, 22f), "Ammo " + inv.loaded[(int)player.current] + "/" + inv.MagSize(player.current) + "   spare " + (eq.tube ? inv.shells + " shells" : inv.fullMags[(int)player.current] + " mags"), small);
        if (player.boostT > 0f) GUI.Label(new Rect(lx + 10f, ly + 522f, 280f, 22f), "Boost " + Mathf.CeilToInt(player.boostT) + " s", small);

        // ---- middle: grid of slots ----
        int cols = 6, rows = 6;
        float cell = 84f, gapC = 6f;
        float gx = px + 340f, gy = py + 104f;
        for (int i = 0; i < cols * rows; i++)
        {
            int cxI = i % cols, cyI = i / cols;
            Rect r = new Rect(gx + cxI * (cell + gapC), gy + cyI * (cell + gapC), cell, cell);
            bool has = i < slots.Count;
            bool sel = has && i == selSlot;
            bool equipped = has && slots[i].weapon && slots[i].wt == player.current;
            Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), sel ? orange : (equipped ? new Color(0.4f, 0.8f, 0.3f) : new Color(0.3f, 0.24f, 0.2f)));
            Fill(r, has ? new Color(0.22f, 0.18f, 0.15f) : new Color(0.1f, 0.09f, 0.08f));
            if (!has) continue;
            DrawIcon(r, slots[i]);
            if (slots[i].count > 0)
                GUI.Label(new Rect(r.x, r.y + r.height - 22f, r.width - 6f, 20f), "x" + slots[i].count, smallRight);
            if (equipped) GUI.Label(new Rect(r.x + 4f, r.y + 2f, 60f, 16f), "EQUIP", tiny);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) selSlot = i;
        }

        // ---- right: details of the selected item ----
        float dx = gx + cols * (cell + gapC) + 10f, dw = px + pw - 20f - dx;
        Fill(new Rect(dx, py + 70f, dw, 570f), new Color(1f, 1f, 1f, 0.05f));
        if (selSlot >= 0 && selSlot < slots.Count)
        {
            Slot s = slots[selSlot];
            DrawIcon(new Rect(dx + dw / 2f - 45f, py + 80f, 90f, 90f), s);
            GUI.Label(new Rect(dx + 8f, py + 175f, dw - 16f, 30f), s.name, small20);
            if (s.count > 0) GUI.Label(new Rect(dx + 8f, py + 205f, dw - 16f, 24f), "Amount: " + s.count, tiny);
            GUI.Label(new Rect(dx + 10f, py + 235f, dw - 20f, s.weapon ? 80f : 140f), s.desc, wrap);
            if (s.weapon)
            {
                WeaponDef sd = Weapons.Get(s.wt);
                float sy = py + 330f;
                StatBar(dx + 10f, sy, dw - 20f, "DAMAGE", Mathf.Clamp01(sd.damage * sd.pellets / 150f), new Color(0.85f, 0.3f, 0.2f));
                StatBar(dx + 10f, sy + 24f, dw - 20f, "DPS", Mathf.Clamp01(sd.damage * sd.pellets / sd.cooldown / 250f), new Color(0.9f, 0.7f, 0.2f));
                if (sd.ranged) StatBar(dx + 10f, sy + 48f, dw - 20f, "RANGE", Mathf.Clamp01(sd.range / 220f), new Color(0.35f, 0.6f, 0.95f));
                else StatBar(dx + 10f, sy + 48f, dw - 20f, "STAMINA", Mathf.Clamp01(sd.stamina / 16f), new Color(0.5f, 0.8f, 0.3f));
            }

            float by = py + 400f;
            if (s.weapon)
            {
                bool cur = player.current == s.wt;
                if (GUI.Button(new Rect(dx + 10f, by, dw - 20f, 46f), cur ? "EQUIPPED" : "EQUIP", btn) && !cur) player.SetWeapon(s.wt);
                if (s.wt != WeaponType.Bat && GUI.Button(new Rect(dx + 10f, by + 56f, dw - 20f, 40f), "DROP", btn)) player.DropWeapon(s.wt);
            }
            else
            {
                string main = null;
                System.Action act = null;
                switch (s.kind)
                {
                    case PickupKind.Medkit: main = "USE"; act = player.UseMedkit; break;
                    case PickupKind.Bandage: main = "USE"; act = player.UseBandage; break;
                    case PickupKind.Energy: main = "DRINK"; act = player.UseEnergy; break;
                    case PickupKind.Vest: main = "WEAR"; act = player.UseVest; break;
                    case PickupKind.Grenade: main = "THROW"; act = () => { ToggleInventory(); player.ThrowType(false); }; break;
                    case PickupKind.Molotov: main = "THROW"; act = () => { ToggleInventory(); player.ThrowType(true); }; break;
                    case PickupKind.PistolAmmo: main = "FILL MAGS"; act = () => FillMagsFrom(AmmoType.Pistol); break;
                    case PickupKind.RifleAmmo: main = "FILL MAGS"; act = () => FillMagsFrom(AmmoType.Rifle); break;
                }
                if (s.mag)
                {
                    WeaponType mw = s.wt;
                    if (s.empty) { main = "FILL"; act = () => FillMagsFrom(Weapons.Get(mw).ammo); }
                    else
                    {
                        main = "LOAD";
                        act = () =>
                        {
                            if (!player.inv.Has(mw)) { ShowBanner("You do not have the " + Weapons.Get(mw).name); return; }
                            if (player.current != mw) player.SetWeapon(mw);
                            player.Reload();
                        };
                    }
                }
                if (main != null && GUI.Button(new Rect(dx + 10f, by, dw - 20f, 46f), main, btn)) act();
                if (!s.empty && GUI.Button(new Rect(dx + 10f, by + 56f, dw - 20f, 40f), s.ammo ? "DROP " + Mathf.Min(10, s.count) : "DROP 1", btn))
                    player.DropItem(s.kind, s.ammo ? 10 : 1);
            }
        }
        else
        {
            GUI.Label(new Rect(dx + 10f, py + 100f, dw - 20f, 100f), "Select an item.", wrap);
        }
    }

    // purple arrow that points to the safe house
    void DrawSafeArrow()
    {
        if (World.SafeRadius <= 0f) return;
        Vector3 to = World.NearestSafe(player.transform.position) - player.transform.position;
        to.y = 0f;
        float dist = to.magnitude;
        float ang = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - player.transform.eulerAngles.y;

        Vector2 pivot = new Vector2(48f, 150f);
        Matrix4x4 m = GUI.matrix;
        GUIUtility.RotateAroundPivot(ang, pivot);
        Color uv = new Color(0.7f, 0.35f, 1f, 0.95f);
        Fill(new Rect(pivot.x - 3f, pivot.y - 6f, 6f, 28f), uv);
        Fill(new Rect(pivot.x - 11f, pivot.y - 12f, 22f, 7f), uv);
        Fill(new Rect(pivot.x - 6f, pivot.y - 18f, 12f, 7f), uv);
        GUI.matrix = m;
    }
}
