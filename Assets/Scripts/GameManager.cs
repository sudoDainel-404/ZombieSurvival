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
    GUIStyle label, labelRight, big, medium, small, btn, center;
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

    public void ToggleInventory()
    {
        inventoryOpen = !inventoryOpen;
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
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // ------------------------------------------------------------------ HUD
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
            btn = new GUIStyle(GUI.skin.button) { fontSize = 20, fontStyle = FontStyle.Bold };
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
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

            // day/night strip: marker moves along the cycle
            float tx = vw - 330f, ty = 84f, tw = 310f;
            Fill(new Rect(tx, ty, tw, 8f), new Color(0f, 0f, 0f, 0.55f));
            Fill(new Rect(tx, ty, tw * 0.5f, 8f), new Color(0.95f, 0.8f, 0.35f, 0.9f));
            Fill(new Rect(tx + tw * 0.5f, ty, tw * 0.5f, 8f), new Color(0.2f, 0.25f, 0.5f, 0.9f));
            Fill(new Rect(tx + tw * clock - 3f, ty - 4f, 6f, 16f), Color.white);

            // crosshair
            Fill(new Rect(vw / 2f - 1f, vh / 2f - 8f, 2f, 16f), new Color(1f, 1f, 1f, 0.75f));
            Fill(new Rect(vw / 2f - 8f, vh / 2f - 1f, 16f, 2f), new Color(1f, 1f, 1f, 0.75f));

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

            DrawHotbar(vw, vh);
            DrawSafeArrow();
        }

        GUI.Label(new Rect(24f, 66f, 260f, 20f), "HEALTH " + Mathf.CeilToInt(player.health) + "   STAMINA " + Mathf.CeilToInt(player.stamina), small);
        GUI.Label(new Rect(vw - 330f, 14f, 310f, 30f), (IsNight ? "NIGHT" : "DAY") + "   Nights: " + nights, labelRight);
        GUI.Label(new Rect(vw - 330f, 44f, 310f, 30f), "Kills: " + kills, labelRight);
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
                      "WASD move  Shift run  Space jump  Click attack  1-5 weapons  E search  H heal  Tab bag  W at ladder = climb", label);

        if (repaint && touch != null && !gameOver)
            touch.Draw(vw);

        if (inventoryOpen && !gameOver) DrawInventory(vw, vh);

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
    void DrawHotbar(float vw, float vh)
    {
        float slot = 64f, gap = 8f;
        float x0 = vw / 2f - (5f * slot + 4f * gap) / 2f;
        float y = vh - 86f;
        for (int i = 0; i < 5; i++)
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
                GUI.Label(new Rect(r.x, r.y + 42f, r.width, 20f), player.inv.AmmoFor(d.ammo).ToString(), center);
        }
        GUI.Label(new Rect(x0 + 5f * (slot + gap) + 6f, y + 16f, 160f, 30f), "Medkits: " + player.inv.medkits, label);
    }

    void DrawPrompts(float vw, float vh)
    {
        string prompt = null;
        string act = TouchInput.Active ? "USE" : "E";
        if (player.nearBed && player.nearChest == null)
            prompt = IsNight ? act + ": sleep until morning" : "You can only sleep at night";
        else if (player.nearHatch != null && player.nearChest == null) prompt = act + (player.hatchUp ? ": climb up to the roof" : ": go down through the hatch");
        else if (World.InSafeZone(player.transform.position) && player.nearChest == null && !player.nearLadder)
            prompt = "SAFE ZONE - UV light keeps zombies out. You heal here.";
        else if (player.nearChest != null) prompt = act + ": search chest";
        else if (player.nearLadder) prompt = "Push forward to climb the ladder";
        if (prompt != null)
            GUI.Label(new Rect(0f, vh / 2f + 60f, vw, 40f), prompt, center);
    }

    void DrawInventory(float vw, float vh)
    {
        Fill(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.75f));
        float pw = 760f, ph = 600f;
        float px = (vw - pw) / 2f, py = (vh - ph) / 2f;
        Fill(new Rect(px, py, pw, ph), new Color(0.1f, 0.11f, 0.13f, 0.97f));
        GUI.Label(new Rect(px, py + 8f, pw, 50f), "INVENTORY", medium);

        float y = py + 70f;
        for (int i = 0; i < 5; i++)
        {
            WeaponType t = (WeaponType)i;
            WeaponDef d = Weapons.Get(t);
            bool has = player.inv.owned[i];
            Fill(new Rect(px + 20f, y, pw - 40f, 62f), new Color(1f, 1f, 1f, has ? 0.08f : 0.03f));
            string stats = d.ranged
                ? "Dmg " + (d.damage * d.pellets) + "   Ammo " + player.inv.AmmoFor(d.ammo)
                : "Dmg " + d.damage + "   Range " + d.range.ToString("0.0");
            GUI.Label(new Rect(px + 34f, y + 4f, 380f, 30f), has ? d.name : "??? (not found yet)", label);
            if (has) GUI.Label(new Rect(px + 34f, y + 32f, 380f, 24f), stats, small);
            if (has)
            {
                bool cur = player.current == t;
                if (GUI.Button(new Rect(px + pw - 190f, y + 8f, 150f, 46f), cur ? "EQUIPPED" : "EQUIP", btn) && !cur)
                    player.SetWeapon(t);
            }
            y += 70f;
        }

        GUI.Label(new Rect(px + 34f, y + 6f, 380f, 30f), "Medkits: " + player.inv.medkits + "  (+40 HP)", label);
        if (GUI.Button(new Rect(px + pw - 190f, y, 150f, 46f), "USE", btn))
            player.UseMedkit();
        y += 60f;

        GUI.Label(new Rect(px + 34f, y, pw - 60f, 30f), "Pistol ammo: " + player.inv.pistolAmmo + "     Shells: " + player.inv.shells, label);

        if (GUI.Button(new Rect(vw / 2f - 100f, py + ph - 64f, 200f, 48f), "CLOSE", btn))
            ToggleInventory();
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
