using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// First-person player: move, sprint (stamina), jump, climb ladders, five weapons,
// inventory, medkits, loot chests, flashlight.
// PC:  WASD + mouse, Shift run, Space jump, Left click attack, 1-5 / wheel weapons,
//      E search chest, H medkit, Tab or I inventory.
// Android: on-screen joystick and buttons (see TouchInput).
public class Player : MonoBehaviour
{
    public float health = 100f;
    public float stamina = 100f;
    public float armor;                 // absorbs part of the damage (0..100)
    public float boostT;                // energy drink time left
    float throwCd;
    public float aimK;                  // 0 = hip, 1 = fully aimed
    public bool aiming { get { return aimHeld && Weapons.Get(current).ranged; } }
    bool aimHeld, aimToggle, prevAttack;

    // reloading: 1 = swap in a full magazine, 2 = fill the gun from the ammo box, 3 = one shotgun shell
    public bool reloading;
    // ---- parkour ----
    bool mantling;                      // climbing over a ledge
    float mantleT, mantleDur, mantleCd;
    Vector3 mantleA, mantleB, mantleC;
    bool dropKick;                      // flying kick in the air
    Vector3 kickDir;
    float kickCd, kickAnim;
    float rollT;                        // landing roll (camera flips)
    float jumpBoost = 1f;               // a running jump carries more speed through the air
    public float slowT;                 // slowed down (barbed wire)
    Transform legT, legPivot;

    public bool nearBench;              // workbench within reach (safe houses)
    public bool flashOn = true;         // flashlight switch (F)
    WeaponType lastWeapon = WeaponType.Bat;   // Q swaps back to it
    float reloadT, reloadDur;
    int reloadMode;
    public float reloadProgress { get { return reloading ? Mathf.Clamp01(reloadT / Mathf.Max(0.01f, reloadDur)) : 0f; } }
    public float hurt;                  // red screen flash (0..1)
    public float hitMarker;             // shows when a shot or swing connects
    public Camera cam;
    public Inventory inv = new Inventory();
    public WeaponType current = WeaponType.Bat;
    public LootChest nearChest;         // chest you could search right now
    public World.Hatch nearHatch;       // roof hatch within reach
    public bool hatchUp;                // true = it leads up to the roof
    public bool nearBed;                // safe-house bed within reach
    public bool nearLadder;             // ladder you could climb right now

    CharacterController cc;
    Light flashlight, muzzle;
    Transform[] vm = new Transform[9];  // first-person model of each weapon
    Transform[] supT = new Transform[9], scopeT = new Transform[9], extT = new Transform[9];   // installed upgrades
    Vector3[] restPos = new Vector3[9];
    Vector3[] restRot = new Vector3[9];
    float yaw, pitch, velY;
    float cooldown;
    float swingT = 1f;
    float swingSide = 1f;               // melee swings alternate left/right
    float shotRoll;                     // small random twist of the gun per shot
    float punchP, punchR;               // camera punch (pitch / roll), fades quickly
    float muzzleT;
    bool exhausted;
    bool climbing;
    World.Ladder ladder;
    Transform flashT;                   // visible muzzle flash
    float bobPhase, bobAmt;
    Vector2 sway;
    float lastStep;
    AudioSource heartSrc;

    // ------------------------------------------------------------------ setup
    void Awake()
    {
        cc = GetComponent<CharacterController>();

        GameObject camGo = new GameObject("PlayerCamera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 75f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 160f;
        cam.clearFlags = CameraClearFlags.SolidColor;   // Atmosphere switches this to the sky
        camGo.AddComponent<AudioListener>();

        // flashlight
        GameObject fl = new GameObject("Flashlight");
        fl.transform.SetParent(camGo.transform, false);
        flashlight = fl.AddComponent<Light>();
        flashlight.type = LightType.Spot;
        flashlight.range = 30f;
        flashlight.spotAngle = 60f;
        flashlight.intensity = 0f;
        flashlight.shadows = LightShadows.None;

        // muzzle flash for guns
        GameObject mz = new GameObject("MuzzleFlash");
        mz.transform.SetParent(camGo.transform, false);
        mz.transform.localPosition = new Vector3(0.3f, -0.1f, 1.2f);
        muzzle = mz.AddComponent<Light>();
        muzzle.type = LightType.Point;
        muzzle.color = new Color(1f, 0.8f, 0.4f);
        muzzle.range = 14f;
        muzzle.intensity = 0f;
        muzzle.shadows = LightShadows.None;

        GameObject fo = Util.GlowPrim(PrimitiveType.Cube, "Flash", camGo.transform, new Vector3(0.3f, -0.2f, 0.9f), new Vector3(0.22f, 0.22f, 0.04f), new Color(1f, 0.85f, 0.4f));
        flashT = fo.transform;
        flashT.gameObject.SetActive(false);

        BuildViewModels();
        SetWeapon(WeaponType.Bat);
    }

    void Start()
    {
        if (!TouchInput.Active)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    Transform MakePivot(string name, int index, Vector3 pos, Vector3 rot)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(cam.transform, false);
        restPos[index] = pos;
        restRot[index] = rot;
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(rot);
        vm[index] = t;
        return t;
    }

    void BuildViewModels()
    {
        Color steel = new Color(0.72f, 0.74f, 0.78f);
        Color darkSteel = new Color(0.14f, 0.14f, 0.16f);
        Color wood = new Color(0.45f, 0.3f, 0.15f);
        Color grip = new Color(0.08f, 0.08f, 0.08f);

        // baseball bat
        Transform bat = MakePivot("Bat", 0, new Vector3(0.38f, -0.32f, 0.45f), new Vector3(-45f, 0f, 0f));
        Util.Prim(PrimitiveType.Cube, "Bat", bat, new Vector3(0f, 0f, 0.38f), new Vector3(0.07f, 0.07f, 0.85f), new Color(0.5f, 0.33f, 0.16f), false);
        Util.Prim(PrimitiveType.Cube, "Grip", bat, new Vector3(0f, 0f, 0.02f), new Vector3(0.09f, 0.09f, 0.2f), grip, false);
        Hand(bat, new Vector3(0f, 0f, 0.02f), new Vector3(0.25f, -0.35f, -0.9f));

        // machete
        Transform mach = MakePivot("Machete", 1, new Vector3(0.36f, -0.3f, 0.42f), new Vector3(-40f, 0f, 0f));
        Util.Prim(PrimitiveType.Cube, "Handle", mach, new Vector3(0f, 0f, 0.05f), new Vector3(0.06f, 0.06f, 0.22f), grip, false);
        Util.Prim(PrimitiveType.Cube, "Guard", mach, new Vector3(0f, 0f, 0.17f), new Vector3(0.05f, 0.14f, 0.03f), darkSteel, false);
        Util.Prim(PrimitiveType.Cube, "Blade", mach, new Vector3(0f, 0f, 0.5f), new Vector3(0.025f, 0.11f, 0.62f), steel, false);
        Hand(mach, new Vector3(0f, 0f, 0.05f), new Vector3(0.25f, -0.35f, -0.9f));

        // crowbar
        Transform bar = MakePivot("Crowbar", 5, new Vector3(0.38f, -0.32f, 0.45f), new Vector3(-45f, 0f, 0f));
        Util.Prim(PrimitiveType.Cube, "Shaft", bar, new Vector3(0f, 0f, 0.35f), new Vector3(0.05f, 0.05f, 0.85f), new Color(0.6f, 0.12f, 0.1f), false);
        GameObject hook = Util.Prim(PrimitiveType.Cube, "Hook", bar, new Vector3(0f, 0.05f, 0.78f), new Vector3(0.05f, 0.05f, 0.18f), new Color(0.6f, 0.12f, 0.1f), false);
        hook.transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
        Util.Prim(PrimitiveType.Cube, "Claw", bar, new Vector3(0f, 0f, -0.05f), new Vector3(0.05f, 0.05f, 0.12f), new Color(0.7f, 0.7f, 0.72f), false);
        Hand(bar, new Vector3(0f, 0f, 0.1f), new Vector3(0.25f, -0.35f, -0.9f));

        // submachine gun
        Transform smg = MakePivot("Smg", 6, new Vector3(0.28f, -0.22f, 0.5f), Vector3.zero);
        Util.Prim(PrimitiveType.Cube, "Body", smg, new Vector3(0f, 0.02f, 0.2f), new Vector3(0.07f, 0.1f, 0.5f), darkSteel, false);
        Util.Prim(PrimitiveType.Cube, "Barrel", smg, new Vector3(0f, 0.03f, 0.52f), new Vector3(0.035f, 0.035f, 0.2f), steel * 0.6f, false);
        Util.Prim(PrimitiveType.Cube, "Mag", smg, new Vector3(0f, -0.13f, 0.18f), new Vector3(0.05f, 0.2f, 0.07f), grip, false);
        Util.Prim(PrimitiveType.Cube, "Stock", smg, new Vector3(0f, 0.0f, -0.12f), new Vector3(0.05f, 0.07f, 0.22f), grip, false);
        Hand(smg, new Vector3(0f, -0.09f, 0.0f), new Vector3(0.25f, -0.2f, -0.95f));
        Hand(smg, new Vector3(0f, -0.05f, 0.34f), new Vector3(-0.3f, -0.3f, -0.9f));

        // hunting rifle with scope
        Transform rifle = MakePivot("Rifle", 7, new Vector3(0.3f, -0.26f, 0.45f), Vector3.zero);
        Util.Prim(PrimitiveType.Cube, "Barrel", rifle, new Vector3(0f, 0.03f, 0.62f), new Vector3(0.04f, 0.04f, 1.0f), darkSteel, false);
        Util.Prim(PrimitiveType.Cube, "Receiver", rifle, new Vector3(0f, 0.0f, 0.1f), new Vector3(0.07f, 0.1f, 0.4f), darkSteel, false);
        Util.Prim(PrimitiveType.Cube, "Stock", rifle, new Vector3(0f, -0.03f, -0.22f), new Vector3(0.07f, 0.13f, 0.45f), wood, false);
        Util.Prim(PrimitiveType.Cube, "Scope", rifle, new Vector3(0f, 0.1f, 0.15f), new Vector3(0.05f, 0.05f, 0.3f), new Color(0.05f, 0.05f, 0.06f), false);
        Util.GlowPrim(PrimitiveType.Cube, "Lens", rifle, new Vector3(0f, 0.1f, 0.31f), new Vector3(0.04f, 0.04f, 0.01f), new Color(0.3f, 0.5f, 1f));
        Hand(rifle, new Vector3(0f, -0.1f, 0.0f), new Vector3(0.3f, -0.3f, -0.9f));
        Hand(rifle, new Vector3(0f, -0.06f, 0.5f), new Vector3(-0.3f, -0.45f, -0.85f));

        // SVD Dragunov: long wooden rifle with a PSO scope
        Transform svd = MakePivot("Svd", 8, new Vector3(0.3f, -0.26f, 0.45f), Vector3.zero);
        Util.Prim(PrimitiveType.Cube, "Barrel", svd, new Vector3(0f, 0.04f, 0.8f), new Vector3(0.035f, 0.035f, 1.2f), darkSteel, false);
        Util.Prim(PrimitiveType.Cube, "FlashHider", svd, new Vector3(0f, 0.04f, 1.42f), new Vector3(0.05f, 0.05f, 0.1f), grip, false);
        Util.Prim(PrimitiveType.Cube, "Handguard", svd, new Vector3(0f, 0.0f, 0.55f), new Vector3(0.07f, 0.08f, 0.5f), wood, false);
        Util.Prim(PrimitiveType.Cube, "Receiver", svd, new Vector3(0f, 0.01f, 0.1f), new Vector3(0.07f, 0.1f, 0.4f), darkSteel, false);
        Util.Prim(PrimitiveType.Cube, "StockTop", svd, new Vector3(0f, 0.0f, -0.25f), new Vector3(0.05f, 0.1f, 0.35f), wood, false);
        Util.Prim(PrimitiveType.Cube, "StockHole", svd, new Vector3(0f, -0.07f, -0.2f), new Vector3(0.05f, 0.06f, 0.25f), wood, false);
        Util.Prim(PrimitiveType.Cube, "Cheek", svd, new Vector3(0f, 0.08f, -0.2f), new Vector3(0.05f, 0.04f, 0.2f), grip, false);
        Util.Prim(PrimitiveType.Cube, "Mount", svd, new Vector3(0f, 0.08f, 0.12f), new Vector3(0.04f, 0.03f, 0.3f), darkSteel, false);
        Util.Prim(PrimitiveType.Cylinder, "Scope", svd, new Vector3(0f, 0.12f, 0.12f), new Vector3(0.055f, 0.14f, 0.055f), new Color(0.05f, 0.05f, 0.06f), false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Util.GlowPrim(PrimitiveType.Cube, "Lens", svd, new Vector3(0f, 0.12f, 0.27f), new Vector3(0.05f, 0.05f, 0.01f), new Color(0.3f, 0.5f, 1f));
        Hand(svd, new Vector3(0f, -0.08f, 0.0f), new Vector3(0.3f, -0.3f, -0.9f));
        Hand(svd, new Vector3(0f, -0.06f, 0.55f), new Vector3(-0.3f, -0.45f, -0.85f));

        // fire axe
        Transform axe = MakePivot("Axe", 2, new Vector3(0.4f, -0.34f, 0.4f), new Vector3(-45f, 0f, 0f));
        Util.Prim(PrimitiveType.Cube, "Handle", axe, new Vector3(0f, 0f, 0.4f), new Vector3(0.05f, 0.05f, 0.95f), wood, false);
        Util.Prim(PrimitiveType.Cube, "Head", axe, new Vector3(0f, 0.04f, 0.88f), new Vector3(0.05f, 0.2f, 0.22f), darkSteel, false);
        Util.Prim(PrimitiveType.Cube, "Edge", axe, new Vector3(0f, 0.04f, 0.99f), new Vector3(0.03f, 0.26f, 0.03f), steel, false);
        Hand(axe, new Vector3(0f, 0f, 0.2f), new Vector3(0.25f, -0.35f, -0.9f));
        Hand(axe, new Vector3(0f, 0f, 0.55f), new Vector3(-0.2f, -0.5f, -0.8f));

        // pistol
        Transform pistol = MakePivot("Pistol", 3, new Vector3(0.28f, -0.22f, 0.5f), Vector3.zero);
        Util.Prim(PrimitiveType.Cube, "Slide", pistol, new Vector3(0f, 0.02f, 0.14f), new Vector3(0.055f, 0.08f, 0.34f), darkSteel, false);
        Util.Prim(PrimitiveType.Cube, "Frame", pistol, new Vector3(0f, -0.03f, 0.08f), new Vector3(0.05f, 0.05f, 0.22f), grip, false);
        GameObject pg = Util.Prim(PrimitiveType.Cube, "Grip", pistol, new Vector3(0f, -0.1f, 0.01f), new Vector3(0.05f, 0.16f, 0.07f), grip, false);
        pg.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
        Hand(pistol, new Vector3(0f, -0.1f, 0.02f), new Vector3(0.25f, -0.2f, -0.95f));
        Util.Prim(PrimitiveType.Cube, "Sight", pistol, new Vector3(0f, 0.07f, 0.28f), new Vector3(0.015f, 0.025f, 0.02f), steel, false);

        // shotgun
        Transform sg = MakePivot("Shotgun", 4, new Vector3(0.3f, -0.26f, 0.45f), Vector3.zero);
        Util.Prim(PrimitiveType.Cube, "Barrel", sg, new Vector3(0f, 0.03f, 0.5f), new Vector3(0.07f, 0.07f, 0.95f), darkSteel, false);
        Util.Prim(PrimitiveType.Cube, "Mag", sg, new Vector3(0f, -0.02f, 0.45f), new Vector3(0.06f, 0.06f, 0.75f), darkSteel * 1.3f, false);
        Util.Prim(PrimitiveType.Cube, "Pump", sg, new Vector3(0f, -0.04f, 0.4f), new Vector3(0.1f, 0.08f, 0.26f), wood, false);
        Util.Prim(PrimitiveType.Cube, "Stock", sg, new Vector3(0f, -0.04f, -0.12f), new Vector3(0.08f, 0.13f, 0.45f), wood, false);
        Hand(sg, new Vector3(0f, -0.1f, 0.05f), new Vector3(0.3f, -0.3f, -0.9f));
        Hand(sg, new Vector3(0f, -0.1f, 0.4f), new Vector3(-0.3f, -0.45f, -0.85f));

        AddDetails();
    }

    // ---- extra detail on the first-person weapon models ----
    static GameObject Part(Transform p, string n, Vector3 pos, Vector3 sc, Color c, float gloss, Vector3 rot)
    {
        GameObject g = Util.Prim(PrimitiveType.Cube, n, p, pos, sc, c, false);
        if (gloss > 0.2f)
        {
            Material m = g.GetComponent<Renderer>().material;
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_Metallic", 0.55f);
        }
        if (rot != Vector3.zero) g.transform.localRotation = Quaternion.Euler(rot);
        return g;
    }

    static GameObject Part(Transform p, string n, Vector3 pos, Vector3 sc, Color c)
    {
        return Part(p, n, pos, sc, c, 0.12f, Vector3.zero);
    }

    void AddDetails()
    {
        Color black = new Color(0.04f, 0.04f, 0.045f);
        Color dark = new Color(0.14f, 0.14f, 0.16f);
        Color steel = new Color(0.78f, 0.8f, 0.84f);
        Color brass = new Color(0.8f, 0.62f, 0.2f);
        Color blood = new Color(0.32f, 0.04f, 0.04f);
        Color rust = new Color(0.45f, 0.22f, 0.1f);
        Color wood = new Color(0.45f, 0.3f, 0.15f);
        Color woodDark = new Color(0.3f, 0.19f, 0.09f);
        Color red = new Color(0.6f, 0.1f, 0.08f);
        Transform t;

        // baseball bat: taped grip, knob, nails, blood
        t = vm[0];
        for (int i = 0; i < 4; i++) Part(t, "Tape", new Vector3(0f, 0f, -0.06f + i * 0.04f), new Vector3(0.1f, 0.1f, 0.025f), black);
        Part(t, "Knob", new Vector3(0f, 0f, -0.1f), new Vector3(0.11f, 0.11f, 0.04f), black);
        for (int i = 0; i < 3; i++)
        {
            float nz = 0.58f + i * 0.08f;
            Part(t, "Nail", new Vector3(0f, 0.045f, nz), new Vector3(0.012f, 0.06f, 0.012f), steel, 0.7f, Vector3.zero);
            Part(t, "NailHead", new Vector3(0f, 0.078f, nz), new Vector3(0.03f, 0.008f, 0.03f), steel, 0.7f, Vector3.zero);
        }
        Part(t, "Stain", new Vector3(0f, 0.037f, 0.7f), new Vector3(0.05f, 0.006f, 0.16f), blood);
        Part(t, "Stain", new Vector3(0.037f, 0f, 0.5f), new Vector3(0.006f, 0.04f, 0.12f), blood);

        // machete: bright edge, spine, rivets, rust and a bit of blood
        t = vm[1];
        Part(t, "Edge", new Vector3(0f, -0.055f, 0.5f), new Vector3(0.012f, 0.012f, 0.62f), steel, 0.8f, Vector3.zero);
        Part(t, "Spine", new Vector3(0f, 0.055f, 0.5f), new Vector3(0.03f, 0.02f, 0.62f), dark, 0.5f, Vector3.zero);
        Part(t, "Tip", new Vector3(0f, 0f, 0.82f), new Vector3(0.02f, 0.07f, 0.07f), steel, 0.7f, new Vector3(0f, 0f, 30f));
        for (int i = 0; i < 3; i++)
            for (int s = -1; s <= 1; s += 2)
                Part(t, "Rivet", new Vector3(s * 0.032f, 0f, 0.0f + i * 0.055f), new Vector3(0.012f, 0.02f, 0.02f), brass, 0.6f, Vector3.zero);
        Part(t, "Pommel", new Vector3(0f, 0f, -0.07f), new Vector3(0.07f, 0.07f, 0.03f), dark, 0.5f, Vector3.zero);
        Part(t, "Rust", new Vector3(0.014f, 0.02f, 0.4f), new Vector3(0.003f, 0.03f, 0.05f), rust);
        Part(t, "Rust", new Vector3(-0.014f, -0.02f, 0.6f), new Vector3(0.003f, 0.025f, 0.07f), rust);
        Part(t, "Blood", new Vector3(0.014f, -0.01f, 0.68f), new Vector3(0.003f, 0.04f, 0.1f), blood);

        // fire axe: wedge head, bright bevel, red paint, wrapped grip
        t = vm[2];
        Part(t, "HeadBack", new Vector3(0f, 0.04f, 0.8f), new Vector3(0.05f, 0.14f, 0.1f), dark, 0.5f, Vector3.zero);
        Part(t, "Bevel", new Vector3(0f, 0.04f, 1.02f), new Vector3(0.012f, 0.28f, 0.05f), steel, 0.85f, Vector3.zero);
        Part(t, "Paint", new Vector3(0.0255f, 0.06f, 0.88f), new Vector3(0.003f, 0.1f, 0.18f), red);
        Part(t, "ButtCap", new Vector3(0f, 0f, -0.09f), new Vector3(0.07f, 0.07f, 0.05f), dark, 0.5f, Vector3.zero);
        for (int i = 0; i < 3; i++) Part(t, "Wrap", new Vector3(0f, 0f, 0.1f + i * 0.06f), new Vector3(0.056f, 0.056f, 0.035f), black);
        Part(t, "Blood", new Vector3(0.0255f, 0.04f, 0.96f), new Vector3(0.003f, 0.12f, 0.06f), blood);

        // pistol: serrations, trigger guard, hammer, sights, polished slide
        t = vm[3];
        for (int i = 0; i < 4; i++)
            for (int s = -1; s <= 1; s += 2)
                Part(t, "Serration", new Vector3(s * 0.0285f, 0.02f, 0.0f + i * 0.025f), new Vector3(0.004f, 0.06f, 0.01f), black);
        Part(t, "Muzzle", new Vector3(0f, 0.02f, 0.32f), new Vector3(0.035f, 0.035f, 0.03f), steel, 0.8f, Vector3.zero);
        Part(t, "GuardBottom", new Vector3(0f, -0.075f, 0.13f), new Vector3(0.03f, 0.01f, 0.1f), black);
        Part(t, "GuardFront", new Vector3(0f, -0.055f, 0.18f), new Vector3(0.03f, 0.04f, 0.01f), black);
        Part(t, "Trigger", new Vector3(0f, -0.058f, 0.1f), new Vector3(0.01f, 0.04f, 0.01f), steel, 0.7f, Vector3.zero);
        Part(t, "Hammer", new Vector3(0f, 0.055f, -0.02f), new Vector3(0.015f, 0.03f, 0.025f), steel, 0.7f, Vector3.zero);
        Part(t, "RearSight", new Vector3(0f, 0.07f, 0.0f), new Vector3(0.03f, 0.02f, 0.015f), steel, 0.6f, Vector3.zero);
        Part(t, "SlideTop", new Vector3(0f, 0.062f, 0.14f), new Vector3(0.02f, 0.004f, 0.34f), steel, 0.85f, Vector3.zero);
        Part(t, "MagBase", new Vector3(0f, -0.185f, -0.015f), new Vector3(0.055f, 0.02f, 0.08f), dark, 0.5f, new Vector3(-12f, 0f, 0f));

        // shotgun: receiver, pump grooves, shells on the stock, bead sight, butt pad
        t = vm[4];
        Part(t, "Receiver", new Vector3(0f, 0.0f, 0.02f), new Vector3(0.09f, 0.12f, 0.3f), dark, 0.55f, Vector3.zero);
        Part(t, "Port", new Vector3(0.0455f, 0.02f, 0.05f), new Vector3(0.003f, 0.04f, 0.1f), black);
        for (int i = 0; i < 5; i++) Part(t, "Groove", new Vector3(0f, -0.04f, 0.3f + i * 0.04f), new Vector3(0.104f, 0.05f, 0.008f), black);
        Part(t, "Bead", new Vector3(0f, 0.075f, 0.96f), new Vector3(0.01f, 0.02f, 0.01f), brass, 0.6f, Vector3.zero);
        Part(t, "MuzzleRing", new Vector3(0f, 0.03f, 0.98f), new Vector3(0.085f, 0.085f, 0.02f), dark, 0.6f, Vector3.zero);
        Part(t, "GuardBottom", new Vector3(0f, -0.1f, 0.0f), new Vector3(0.03f, 0.01f, 0.12f), black);
        Part(t, "Trigger", new Vector3(0f, -0.07f, 0.0f), new Vector3(0.01f, 0.04f, 0.01f), steel, 0.7f, Vector3.zero);
        for (int i = 0; i < 3; i++)
        {
            Part(t, "ShellBody", new Vector3(0.05f, -0.02f, -0.2f + i * 0.06f), new Vector3(0.02f, 0.035f, 0.035f), red);
            Part(t, "ShellBase", new Vector3(0.05f, -0.02f, -0.2f + i * 0.06f), new Vector3(0.022f, 0.036f, 0.012f), brass, 0.6f, Vector3.zero);
        }
        Part(t, "ButtPad", new Vector3(0f, -0.04f, -0.35f), new Vector3(0.085f, 0.14f, 0.03f), black);
        Part(t, "Grain", new Vector3(0.041f, 0f, -0.12f), new Vector3(0.003f, 0.02f, 0.4f), woodDark);

        // crowbar: second bend, split claw, taped grip, worn paint
        t = vm[5];
        Part(t, "Hook2", new Vector3(0f, 0.1f, 0.86f), new Vector3(0.05f, 0.05f, 0.14f), red, 0.12f, new Vector3(-70f, 0f, 0f));
        for (int s = -1; s <= 1; s += 2)
            Part(t, "Prong", new Vector3(s * 0.018f, -0.01f, -0.1f), new Vector3(0.018f, 0.05f, 0.14f), steel, 0.75f, new Vector3(15f, 0f, 0f));
        for (int i = 0; i < 3; i++) Part(t, "Tape", new Vector3(0f, 0f, 0.12f + i * 0.06f), new Vector3(0.056f, 0.056f, 0.04f), black);
        Part(t, "Wear", new Vector3(0.026f, 0f, 0.5f), new Vector3(0.003f, 0.03f, 0.08f), steel, 0.7f, Vector3.zero);
        Part(t, "Wear", new Vector3(-0.026f, 0f, 0.62f), new Vector3(0.003f, 0.03f, 0.06f), steel, 0.7f, Vector3.zero);

        // SMG: shroud with vents, foregrip, curved magazine, sights, ejection port
        t = vm[6];
        Part(t, "Shroud", new Vector3(0f, 0.03f, 0.5f), new Vector3(0.06f, 0.06f, 0.16f), dark, 0.55f, Vector3.zero);
        for (int i = 0; i < 3; i++)
            for (int s = -1; s <= 1; s += 2)
                Part(t, "Vent", new Vector3(s * 0.031f, 0.03f, 0.46f + i * 0.035f), new Vector3(0.004f, 0.02f, 0.015f), black);
        Part(t, "Foregrip", new Vector3(0f, -0.1f, 0.42f), new Vector3(0.04f, 0.14f, 0.05f), black, 0.12f, new Vector3(-15f, 0f, 0f));
        Part(t, "Port", new Vector3(0.036f, 0.04f, 0.15f), new Vector3(0.004f, 0.035f, 0.1f), black);
        Part(t, "RearSight", new Vector3(0f, 0.085f, 0.02f), new Vector3(0.03f, 0.025f, 0.015f), steel, 0.6f, Vector3.zero);
        Part(t, "FrontSight", new Vector3(0f, 0.075f, 0.58f), new Vector3(0.012f, 0.03f, 0.012f), steel, 0.6f, Vector3.zero);
        Part(t, "MagCurve", new Vector3(0f, -0.24f, 0.2f), new Vector3(0.05f, 0.1f, 0.07f), black, 0.12f, new Vector3(-10f, 0f, 0f));
        Part(t, "StockPad", new Vector3(0f, 0f, -0.24f), new Vector3(0.05f, 0.09f, 0.03f), black);
        Part(t, "GuardBottom", new Vector3(0f, -0.075f, 0.06f), new Vector3(0.03f, 0.01f, 0.12f), black);
        Part(t, "Trigger", new Vector3(0f, -0.055f, 0.04f), new Vector3(0.01f, 0.035f, 0.01f), steel, 0.7f, Vector3.zero);
        Part(t, "Charging", new Vector3(0.04f, 0.05f, 0.05f), new Vector3(0.04f, 0.03f, 0.04f), steel, 0.7f, Vector3.zero);
        Part(t, "TopStrip", new Vector3(0f, 0.072f, 0.2f), new Vector3(0.04f, 0.004f, 0.5f), steel, 0.8f, Vector3.zero);

        // hunting rifle: scope rings and bells, bolt handle, forend, cheek pad, butt pad
        t = vm[7];
        Part(t, "Ring", new Vector3(0f, 0.1f, 0.05f), new Vector3(0.06f, 0.06f, 0.025f), dark, 0.6f, Vector3.zero);
        Part(t, "Ring", new Vector3(0f, 0.1f, 0.25f), new Vector3(0.06f, 0.06f, 0.025f), dark, 0.6f, Vector3.zero);
        Part(t, "Objective", new Vector3(0f, 0.1f, 0.33f), new Vector3(0.07f, 0.07f, 0.06f), black);
        Part(t, "Eyepiece", new Vector3(0f, 0.1f, -0.02f), new Vector3(0.06f, 0.06f, 0.05f), black);
        Part(t, "Turret", new Vector3(0f, 0.14f, 0.15f), new Vector3(0.03f, 0.03f, 0.03f), steel, 0.7f, Vector3.zero);
        Part(t, "BoltArm", new Vector3(0.06f, 0f, 0.02f), new Vector3(0.05f, 0.02f, 0.02f), steel, 0.8f, Vector3.zero);
        Part(t, "BoltKnob", new Vector3(0.09f, -0.005f, 0.02f), new Vector3(0.03f, 0.03f, 0.03f), steel, 0.8f, Vector3.zero);
        Part(t, "GuardBottom", new Vector3(0f, -0.075f, 0.08f), new Vector3(0.03f, 0.01f, 0.14f), black);
        Part(t, "Trigger", new Vector3(0f, -0.055f, 0.06f), new Vector3(0.01f, 0.035f, 0.01f), steel, 0.7f, Vector3.zero);
        Part(t, "FloorPlate", new Vector3(0f, -0.065f, 0.2f), new Vector3(0.06f, 0.02f, 0.12f), dark, 0.5f, Vector3.zero);
        Part(t, "Forend", new Vector3(0f, -0.02f, 0.4f), new Vector3(0.065f, 0.05f, 0.3f), wood);
        Part(t, "Cheek", new Vector3(0f, 0.04f, -0.28f), new Vector3(0.06f, 0.03f, 0.18f), woodDark);
        Part(t, "ButtPad", new Vector3(0f, -0.03f, -0.45f), new Vector3(0.075f, 0.14f, 0.03f), black);
        Part(t, "Crown", new Vector3(0f, 0.03f, 1.13f), new Vector3(0.055f, 0.055f, 0.02f), dark, 0.6f, Vector3.zero);

        // SVD: gas tube, front sight, curved magazine, pistol grip, PSO scope, vented handguard
        t = vm[8];
        Part(t, "GasTube", new Vector3(0f, 0.085f, 0.7f), new Vector3(0.03f, 0.03f, 0.6f), dark, 0.55f, Vector3.zero);
        Part(t, "SightBase", new Vector3(0f, 0.065f, 1.3f), new Vector3(0.03f, 0.03f, 0.04f), dark, 0.5f, Vector3.zero);
        Part(t, "SightPost", new Vector3(0f, 0.09f, 1.3f), new Vector3(0.012f, 0.04f, 0.012f), steel, 0.7f, Vector3.zero);
        Part(t, "Magazine", new Vector3(0f, -0.12f, 0.1f), new Vector3(0.045f, 0.18f, 0.1f), dark, 0.5f, new Vector3(-8f, 0f, 0f));
        Part(t, "MagFloor", new Vector3(0f, -0.21f, 0.09f), new Vector3(0.05f, 0.01f, 0.11f), black);
        Part(t, "GuardBottom", new Vector3(0f, -0.075f, 0.0f), new Vector3(0.03f, 0.01f, 0.14f), black);
        Part(t, "Trigger", new Vector3(0f, -0.055f, -0.02f), new Vector3(0.01f, 0.035f, 0.01f), steel, 0.7f, Vector3.zero);
        Part(t, "PistolGrip", new Vector3(0f, -0.1f, -0.06f), new Vector3(0.05f, 0.14f, 0.07f), wood, 0.12f, new Vector3(-15f, 0f, 0f));
        Part(t, "BoltArm", new Vector3(0.05f, 0.03f, 0.05f), new Vector3(0.04f, 0.02f, 0.02f), steel, 0.8f, Vector3.zero);
        Part(t, "BoltKnob", new Vector3(0.075f, 0.03f, 0.05f), new Vector3(0.025f, 0.025f, 0.025f), steel, 0.8f, Vector3.zero);
        for (int i = 0; i < 3; i++) Part(t, "HiderSlot", new Vector3(0f, 0.04f, 1.39f + i * 0.03f), new Vector3(0.052f, 0.01f, 0.012f), black);
        Part(t, "Objective", new Vector3(0f, 0.12f, 0.25f), new Vector3(0.07f, 0.07f, 0.06f), black);
        Part(t, "Eyepiece", new Vector3(0f, 0.12f, -0.02f), new Vector3(0.055f, 0.055f, 0.06f), black);
        Part(t, "ScopeKnob", new Vector3(0.045f, 0.12f, 0.12f), new Vector3(0.025f, 0.025f, 0.025f), steel, 0.7f, Vector3.zero);
        Part(t, "ButtPad", new Vector3(0f, 0f, -0.43f), new Vector3(0.06f, 0.1f, 0.03f), black);
        for (int i = 0; i < 4; i++)
            for (int s = -1; s <= 1; s += 2)
                Part(t, "Vent", new Vector3(s * 0.036f, 0f, 0.4f + i * 0.06f), new Vector3(0.004f, 0.03f, 0.03f), black);

        // ---- workbench upgrades (hidden until installed) ----
        MakeSuppressor(3, 0.41f, 0.02f, 0.2f);
        MakeSuppressor(6, 0.75f, 0.03f, 0.26f);
        MakeSuppressor(7, 1.26f, 0.03f, 0.28f);
        MakeSuppressor(8, 1.62f, 0.04f, 0.3f);

        // red dot sights (pistol, SMG) and a thick scope band (rifle, SVD)
        scopeT[3] = MakeHolder(3, "ScopeMod");
        Part(scopeT[3], "Dot", new Vector3(0f, 0.1f, 0.1f), new Vector3(0.04f, 0.04f, 0.08f), black);
        Util.GlowPrim(PrimitiveType.Cube, "Lens", scopeT[3], new Vector3(0f, 0.1f, 0.141f), new Vector3(0.03f, 0.03f, 0.005f), new Color(1f, 0.15f, 0.1f));
        scopeT[6] = MakeHolder(6, "ScopeMod");
        Part(scopeT[6], "Dot", new Vector3(0f, 0.11f, 0.2f), new Vector3(0.045f, 0.045f, 0.09f), black);
        Util.GlowPrim(PrimitiveType.Cube, "Lens", scopeT[6], new Vector3(0f, 0.11f, 0.246f), new Vector3(0.033f, 0.033f, 0.005f), new Color(1f, 0.15f, 0.1f));
        scopeT[7] = MakeHolder(7, "ScopeMod");
        Part(scopeT[7], "Band", new Vector3(0f, 0.1f, 0.15f), new Vector3(0.075f, 0.075f, 0.12f), new Color(0.6f, 0.1f, 0.1f));
        scopeT[8] = MakeHolder(8, "ScopeMod");
        Part(scopeT[8], "Band", new Vector3(0f, 0.12f, 0.12f), new Vector3(0.075f, 0.075f, 0.12f), new Color(0.6f, 0.1f, 0.1f));

        // longer magazines
        extT[3] = MakeHolder(3, "ExtMod");
        Part(extT[3], "ExtMag", new Vector3(0f, -0.23f, -0.03f), new Vector3(0.055f, 0.08f, 0.08f), black, 0.12f, new Vector3(-12f, 0f, 0f));
        extT[4] = MakeHolder(4, "ExtMod");
        Part(extT[4], "ExtTube", new Vector3(0f, -0.02f, 0.87f), new Vector3(0.065f, 0.065f, 0.1f), dark, 0.55f, Vector3.zero);
        extT[6] = MakeHolder(6, "ExtMod");
        Part(extT[6], "ExtMag", new Vector3(0f, -0.33f, 0.19f), new Vector3(0.05f, 0.1f, 0.07f), black, 0.12f, new Vector3(-10f, 0f, 0f));
        extT[7] = MakeHolder(7, "ExtMod");
        Part(extT[7], "ExtMag", new Vector3(0f, -0.1f, 0.2f), new Vector3(0.06f, 0.07f, 0.12f), dark, 0.5f, Vector3.zero);
        extT[8] = MakeHolder(8, "ExtMod");
        Part(extT[8], "ExtMag", new Vector3(0f, -0.27f, 0.07f), new Vector3(0.045f, 0.1f, 0.1f), dark, 0.5f, new Vector3(-8f, 0f, 0f));
        RefreshMods();
        MakeLeg();
    }

    // first-person leg for kicks
    void MakeLeg()
    {
        legT = new GameObject("Leg").transform;
        legT.SetParent(cam.transform, false);
        legPivot = new GameObject("LegPivot").transform;
        legPivot.SetParent(legT, false);
        Color pants = new Color(0.14f, 0.16f, 0.24f);
        GameObject thigh = Util.Prim(PrimitiveType.Cylinder, "Shin", legPivot, new Vector3(0f, 0f, 0.4f), new Vector3(0.17f, 0.4f, 0.17f), pants, false);
        thigh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Util.Prim(PrimitiveType.Cube, "Boot", legPivot, new Vector3(0f, -0.02f, 0.86f), new Vector3(0.17f, 0.14f, 0.36f), new Color(0.07f, 0.06f, 0.05f), false);
        Util.Prim(PrimitiveType.Cube, "Sole", legPivot, new Vector3(0f, -0.1f, 0.88f), new Vector3(0.18f, 0.04f, 0.38f), new Color(0.18f, 0.16f, 0.14f), false);
        legT.gameObject.SetActive(false);
    }

    Transform MakeHolder(int index, string name)
    {
        Transform h = new GameObject(name).transform;
        h.SetParent(vm[index], false);
        h.gameObject.SetActive(false);
        return h;
    }

    void MakeSuppressor(int index, float z, float y, float len)
    {
        supT[index] = MakeHolder(index, "SuppressorMod");
        GameObject tube = Util.Prim(PrimitiveType.Cylinder, "Suppressor", supT[index], new Vector3(0f, y, z), new Vector3(0.055f, len / 2f, 0.055f), new Color(0.07f, 0.07f, 0.08f), false);
        tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        GameObject ring = Util.Prim(PrimitiveType.Cylinder, "SuppressorRing", supT[index], new Vector3(0f, y, z - len / 2f + 0.01f), new Vector3(0.06f, 0.008f, 0.06f), new Color(0.45f, 0.45f, 0.5f), false);
        ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    // fist + sleeve in the weapon's local space
    void Hand(Transform pivot, Vector3 pos, Vector3 backDir)
    {
        Color skin = new Color(0.78f, 0.6f, 0.48f);
        Color sleeve = new Color(0.2f, 0.26f, 0.18f);
        Util.Prim(PrimitiveType.Cube, "Hand", pivot, pos, new Vector3(0.1f, 0.09f, 0.12f), skin, false);
        GameObject arm = Util.Prim(PrimitiveType.Cube, "Sleeve", pivot, pos + backDir * 0.3f, new Vector3(0.12f, 0.12f, 0.5f), sleeve, false);
        arm.transform.localRotation = Quaternion.LookRotation(backDir);
        Util.Prim(PrimitiveType.Cube, "Cuff", pivot, pos + backDir * 0.07f, new Vector3(0.125f, 0.125f, 0.06f), new Color(0.12f, 0.12f, 0.1f), false).transform.localRotation = Quaternion.LookRotation(backDir);
    }

    // ------------------------------------------------------------------ weapons
    public void SetWeapon(WeaponType t)
    {
        if (current != t) lastWeapon = current;
        current = t;
        reloading = false;
        RefreshMods();
        for (int i = 0; i < vm.Length; i++)
            if (vm[i] != null) vm[i].gameObject.SetActive(i == (int)t);
        swingT = 1f;
        cooldown = Mathf.Max(cooldown, 0.25f);
        if (flashT != null)
        {
            if (t == WeaponType.Pistol) flashT.localPosition = new Vector3(0.28f, -0.19f, 0.85f);
            else if (t == WeaponType.Smg) flashT.localPosition = new Vector3(0.28f, -0.19f, 1.05f);
            else if (t == WeaponType.Rifle) flashT.localPosition = new Vector3(0.3f, -0.23f, 1.5f);
            else if (t == WeaponType.Svd) flashT.localPosition = new Vector3(0.3f, -0.22f, 1.95f);
            else flashT.localPosition = new Vector3(0.3f, -0.21f, 1.0f);
        }
    }

    void CycleWeapon(int dir)
    {
        WeaponType next = inv.NextOwned(current, dir);
        if (next != current) SetWeapon(next);
    }

    // how long the gun animation of one shot lasts, and how strongly the gun kicks
    static float RangedDur(WeaponType w)
    {
        switch (w)
        {
            case WeaponType.Smg: return 0.12f;
            case WeaponType.Shotgun: return 0.45f;
            case WeaponType.Rifle: return 0.5f;
            case WeaponType.Svd: return 0.4f;
            default: return 0.18f;
        }
    }

    static float RecoilScale(WeaponType w)
    {
        switch (w)
        {
            case WeaponType.Smg: return 0.55f;
            case WeaponType.Shotgun: return 1.9f;
            case WeaponType.Rifle: return 1.6f;
            case WeaponType.Svd: return 1.3f;
            default: return 1f;
        }
    }

    void UpdateViewModel(float dt)
    {
        int i = (int)current;
        WeaponDef def = Weapons.Get(current);
        Transform t = vm[i];
        if (t == null) return;

        float swingDur = def.ranged ? RangedDur(current) : Mathf.Min(0.35f, def.cooldown * 0.7f);
        if (swingT < 1f) swingT += dt / swingDur;
        float u = Mathf.Clamp01(swingT);

        Vector3 idle = new Vector3(Mathf.Sin(bobPhase * 0.5f) * 0.012f, Mathf.Abs(Mathf.Sin(bobPhase)) * 0.014f - 0.004f, 0f) * bobAmt
                       + new Vector3(sway.x, sway.y, 0f)
                       + new Vector3(0f, Mathf.Sin(Time.time * 1.6f) * 0.003f, 0f);   // breathing

        // aiming moves the gun to the middle of the screen; the SVD hides behind the scope view
        Vector3 ads = Vector3.Lerp(Vector3.zero, new Vector3(-restPos[i].x, 0.07f, -0.1f), aimK);
        bool hidden = ScopeView && aimK > 0.7f;
        bool kicking = kickAnim > 0f || dropKick;
        t.gameObject.SetActive(!hidden && !kicking);
        if (aimK > 0.1f) idle *= 0.25f;

        if (def.ranged)
        {
            // recoil: a sharp kick back and up, then a slower return. Bolt/pump guns also cycle after the shot.
            float rl = reloading ? Mathf.Sin(reloadProgress * Mathf.PI) : 0f;   // gun dips while reloading
            float kick = u < 0.18f ? Mathf.SmoothStep(0f, 1f, u / 0.18f) : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.18f) / 0.82f);
            if (swingT >= 1f) kick = 0f;
            float rs = RecoilScale(current) * (1f - 0.5f * aimK);
            bool cycles = current == WeaponType.Shotgun || current == WeaponType.Rifle || current == WeaponType.Svd;
            float cyc = cycles && swingT < 1f && u > 0.35f && u < 0.9f ? Mathf.Sin((u - 0.35f) / 0.55f * Mathf.PI) : 0f;
            t.localPosition = restPos[i] + idle + ads
                              + new Vector3(0.04f * rl + 0.025f * cyc, 0.02f * kick * rs - 0.2f * rl - 0.02f * cyc, -0.12f * kick * rs);
            t.localRotation = Quaternion.Euler(-10f * kick * rs + 40f * rl + 4f * cyc,
                                               shotRoll * 0.3f * kick,
                                               -14f * rl + shotRoll * kick * rs - 20f * cyc);
        }
        else
        {
            // melee: wind up, fast strike (lands at the moment the hit is applied), follow through, recover
            float s = swingSide;
            bool slash = current == WeaponType.Machete;
            float hv = current == WeaponType.Axe ? 1.35f : 1f;
            Vector3 pW, rW, pS, rS, pF, rF;
            if (slash)
            {
                pW = new Vector3(0.10f * s, 0.04f, -0.08f); rW = new Vector3(5f, 55f * s, -35f * s);
                pS = new Vector3(-0.22f * s, -0.02f, 0.14f); rS = new Vector3(30f, -50f * s, 25f * s);
                pF = new Vector3(-0.28f * s, -0.05f, 0.12f); rF = new Vector3(38f, -62f * s, 32f * s);
            }
            else
            {
                pW = new Vector3(0.06f * s, 0.16f * hv, -0.16f * hv); rW = new Vector3(-38f * hv, 18f * s, -20f * s);
                pS = new Vector3(-0.14f * s, -0.10f, 0.16f); rS = new Vector3(95f, -22f * s, 14f * s);
                pF = new Vector3(-0.18f * s, -0.16f, 0.14f); rF = new Vector3(112f, -30f * s, 18f * s);
            }
            float uh = Mathf.Clamp(0.16f / swingDur, 0.3f, 0.6f);   // the hit lands 0.16 s after the swing starts
            float uw = uh * 0.45f;
            Vector3 pO, rO;
            if (swingT >= 1f) { pO = Vector3.zero; rO = Vector3.zero; }
            else if (u < uw)
            {
                float e = u / uw;
                e = 1f - (1f - e) * (1f - e);                      // windup eases out
                pO = pW * e; rO = rW * e;
            }
            else if (u < uh)
            {
                float e = (u - uw) / (uh - uw);
                e = e * e;                                         // strike accelerates
                pO = Vector3.Lerp(pW, pS, e); rO = Vector3.Lerp(rW, rS, e);
            }
            else if (u < uh + 0.15f)
            {
                float e = Mathf.SmoothStep(0f, 1f, (u - uh) / 0.15f);
                pO = Vector3.Lerp(pS, pF, e); rO = Vector3.Lerp(rS, rF, e);
            }
            else
            {
                float e = Mathf.SmoothStep(0f, 1f, (u - uh - 0.15f) / (1f - uh - 0.15f));
                pO = Vector3.Lerp(pF, Vector3.zero, e); rO = Vector3.Lerp(rF, Vector3.zero, e);
            }
            t.localPosition = restPos[i] + idle + ads + pO;
            t.localRotation = Quaternion.Euler(restRot[i].x + rO.x, restRot[i].y + rO.y, restRot[i].z + rO.z);
        }

        // the kicking leg
        if (kickAnim > 0f) kickAnim -= dt;
        if (legT != null)
        {
            legT.gameObject.SetActive(kicking);
            if (kicking)
            {
                float ang, fwdK;
                if (dropKick) { ang = -12f; fwdK = 0.2f; }
                else
                {
                    float s2 = Mathf.Sin(Mathf.Clamp01(1f - kickAnim / 0.35f) * Mathf.PI);
                    ang = 80f - 90f * s2;
                    fwdK = 0.25f * s2;
                }
                legPivot.localRotation = Quaternion.Euler(ang, 0f, 0f);
                legT.localPosition = new Vector3(0.14f, -0.5f + (dropKick ? 0.15f : 0f), 0.2f + fwdK);
            }
        }

        if (muzzleT > 0f) muzzleT -= dt;
        muzzle.intensity = muzzleT > 0f ? 3.5f : 0f;
        if (flashT != null)
        {
            bool on = muzzleT > 0f && def.ranged && !(ScopeView && aimK > 0.7f) && !inv.hasSup[i];
            flashT.gameObject.SetActive(on);
            if (on) flashT.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
        }
    }

    void Attack()
    {
        WeaponDef def = Weapons.Get(current);
        if (def.ranged)
        {
            if (reloading)
            {
                // a shotgun can be fired between shells; everything else waits for the reload
                if (def.tube && inv.loaded[(int)current] > 0) reloading = false;
                else return;
            }
            if (!inv.Fire(current))
            {
                cooldown = 0.5f;
                Sfx.Play2D(Sfx.Click, 0.7f, 1f);
                if (inv.fullMags[(int)current] > 0 || inv.AmmoFor(def.ammo) > 0) Reload();   // empty: reload automatically
                else GameManager.Instance.ShowBanner("Out of ammo - " + def.name);
                return;
            }
            cooldown = def.cooldown;
            swingT = 0f;
            shotRoll = Random.Range(-2.5f, 2.5f);
            punchR = shotRoll * 0.25f * RecoilScale(current);   // a little camera roll only; the aim is not moved
            bool sup = inv.hasSup[(int)current];
            float sv = sup ? 0.3f : 1f;                  // a suppressor makes the shot much quieter
            muzzleT = sup ? 0.03f : 0.07f;
            if (current == WeaponType.Shotgun) Sfx.Play2D(Sfx.Shotgun, 0.9f * sv, Random.Range(0.95f, 1.05f));
            else if (current == WeaponType.Rifle) Sfx.Play2D(Sfx.Shotgun, 0.9f * sv, Random.Range(1.25f, 1.4f) * (sup ? 1.2f : 1f));
            else if (current == WeaponType.Svd) { Sfx.Play2D(Sfx.Shotgun, 1f * sv, Random.Range(1.5f, 1.6f) * (sup ? 1.2f : 1f)); Sfx.Play2D(Sfx.Pistol, 0.7f * sv, 0.7f); }
            else if (current == WeaponType.Smg) Sfx.Play2D(Sfx.Pistol, 0.6f * sv, Random.Range(1.15f, 1.35f) * (sup ? 1.3f : 1f));
            else Sfx.Play2D(Sfx.Pistol, 0.9f * sv, Random.Range(0.95f, 1.05f) * (sup ? 1.3f : 1f));
            Fire(def);
            GameManager.Instance.AlertNoise(transform.position, (current == WeaponType.Svd ? 90f : (current == WeaponType.Rifle ? 70f : (current == WeaponType.Smg ? 50f : 45f))) * sv);
        }
        else
        {
            if (stamina < def.stamina) return;
            cooldown = def.cooldown;
            stamina -= def.stamina;
            swingT = 0f;
            swingSide = -swingSide;
            Sfx.Play2D(Sfx.Swing, 0.6f, Random.Range(0.85f, 1.15f) * (current == WeaponType.Axe ? 0.8f : 1f));
            StartCoroutine(MeleeHit(def));
        }
    }

    void Fire(WeaponDef def)
    {
        Transform c = cam.transform;
        for (int p = 0; p < def.pellets; p++)
        {
            float sp = def.spread * Mathf.Lerp(1f, current == WeaponType.Shotgun ? 0.6f : 0.2f, aimK) * (inv.hasScope[(int)current] ? 0.6f : 1f);   // aiming (and a scope) is more accurate
            Quaternion rot = c.rotation * Quaternion.Euler(Random.Range(-sp, sp), Random.Range(-sp, sp), 0f);
            Vector3 dir = rot * Vector3.forward;

            RaycastHit hit;
            Vector3 muzzlePos = flashT != null ? flashT.position : c.position + c.forward * 0.8f;
            if (!Physics.Raycast(c.position, dir, out hit, def.range, ~0, QueryTriggerInteraction.Ignore))
            {
                if (p < 3) Effects.Tracer(muzzlePos, c.position + dir * 60f);
                continue;
            }
            if (p < 3) Effects.Tracer(muzzlePos, hit.point);

            Zombie z = hit.collider.GetComponentInParent<Zombie>();
            if (z == null)
            {
                Effects.Impact(hit.point, hit.normal);
                continue;
            }
            if (z.dead) continue;
            Effects.Blood(hit.point, -dir);

            bool head = hit.point.y > z.transform.position.y + 1.55f;   // headshots do double damage
            z.TakeDamage(def.damage * (inv.hasSup[(int)current] ? 0.92f : 1f) * (head ? 2f : 1f), dir, true, def.knock);
            Sfx.Play3D(Sfx.Hit, hit.point, 0.6f, head ? 1.4f : 1.1f);
            hitMarker = head ? 0.4f : 0.25f;
        }
    }

    IEnumerator MeleeHit(WeaponDef def)
    {
        yield return new WaitForSeconds(0.16f);   // the hit lands mid-swing
        if (GameManager.Instance == null || GameManager.Instance.gameOver) yield break;

        punchP = 1.2f;                    // the swing itself shakes the view a little
        punchR = -swingSide * 1.4f;
        Vector3 center = transform.position + Vector3.up * 1.0f + transform.forward * 1.2f;
        Collider[] cols = Physics.OverlapSphere(center, 1.7f);
        HashSet<Zombie> done = new HashSet<Zombie>();
        foreach (Collider col in cols)
        {
            Zombie z = col.GetComponentInParent<Zombie>();
            if (z == null || z.dead || !done.Add(z)) continue;

            Vector3 to = z.transform.position - transform.position;
            to.y = 0f;
            if (to.magnitude > def.range || Vector3.Angle(transform.forward, to) > 75f) continue;
            z.TakeDamage(def.damage, transform.forward, true, def.knock);
            Effects.Blood(z.transform.position + Vector3.up * 1.3f, transform.forward);
            Sfx.Play3D(Sfx.Hit, z.transform.position, 0.9f, Random.Range(0.9f, 1.1f));
            hitMarker = 0.25f;
            punchP = 3.2f;                    // impact thud
            punchR = -swingSide * 2.2f;
        }
    }

    // fits a part from the bag onto a weapon (used at the workbench)
    public void InstallMod(WeaponType w, int part)
    {
        GameManager gm = GameManager.Instance;
        if (!inv.Install(w, part)) { gm.ShowBanner("Cannot install that"); return; }
        Sfx.Play2D(Sfx.Pickup, 0.8f, 0.6f);
        Sfx.Play2D(Sfx.Click, 0.9f, 0.7f);
        string[] names = { "Suppressor", "Scope", "Extended magazine" };
        gm.ShowBanner(names[part] + " installed on the " + Weapons.Get(w).name);
        RefreshMods();
    }

    // shows or hides the upgrade parts on the first-person models
    void RefreshMods()
    {
        for (int i = 0; i < vm.Length; i++)
        {
            if (supT[i] != null) supT[i].gameObject.SetActive(inv.hasSup[i]);
            if (scopeT[i] != null) scopeT[i].gameObject.SetActive(inv.hasScope[i]);
            if (extT[i] != null) extT[i].gameObject.SetActive(inv.hasExt[i]);
        }
    }

    void ToggleLight()
    {
        flashOn = !flashOn;
        Sfx.Play2D(Sfx.Click, 0.7f, flashOn ? 1.2f : 0.9f);
        GameManager.Instance.ShowBanner(flashOn ? "Flashlight on" : "Flashlight off");
    }

    // ------------------------------------------------------------------ reload
    public void Reload()
    {
        GameManager gm = GameManager.Instance;
        WeaponDef def = Weapons.Get(current);
        if (!def.ranged || reloading || climbing) return;
        int w = (int)current;
        if (inv.loaded[w] >= inv.MagSize(current)) { gm.ShowBanner("Magazine is full"); return; }

        if (def.tube)
        {
            if (inv.shells <= 0) { gm.ShowBanner("No shells - find a box of shells"); return; }
            reloadMode = 3;
            reloadDur = def.reload;
        }
        else if (inv.fullMags[w] > 0)
        {
            reloadMode = 1;
            reloadDur = def.reload;
        }
        else if (inv.AmmoFor(def.ammo) > 0)
        {
            // no spare magazine: load the rounds straight from the ammo box (slower)
            reloadMode = 2;
            reloadDur = def.reload * 1.5f;
            gm.ShowBanner("No spare magazine - loading from the ammo box");
        }
        else
        {
            gm.ShowBanner(inv.emptyMags[w] > 0 ? "Magazines are empty - you need an ammo box" : "No magazines and no ammo");
            return;
        }
        reloading = true;
        reloadT = 0f;
        aimToggle = false;
        Sfx.Play2D(Sfx.Click, 0.8f, 0.6f);
    }

    void FinishReload()
    {
        WeaponDef def = Weapons.Get(current);
        int w = (int)current;
        if (reloadMode == 1)
        {
            int left = inv.loaded[w];
            if (left > 0) inv.AddAmmo(def.ammo, left);   // rounds left in the old magazine go back to the ammo box
            inv.emptyMags[w]++;
            inv.fullMags[w]--;
            inv.loaded[w] = inv.MagSize(current);
        }
        else if (reloadMode == 2)
        {
            int take = Mathf.Min(inv.MagSize(current) - inv.loaded[w], inv.AmmoFor(def.ammo));
            inv.AddAmmo(def.ammo, -take);
            inv.loaded[w] += take;
        }
        else
        {
            inv.shells--;
            inv.loaded[w]++;
        }
        Sfx.Play2D(Sfx.Click, 0.9f, reloadMode == 3 ? 1.1f : 0.8f);

        if (reloadMode == 3 && inv.loaded[w] < inv.MagSize(current) && inv.shells > 0)
        {
            reloadT = 0f;   // next shell
            return;
        }
        reloading = false;
    }

    // ------------------------------------------------------------------ inventory
    // Adds an item and returns its name for the pickup message.
    public string Collect(PickupKind kind, int amount, WeaponType w)
    {
        Sfx.Play2D(Sfx.Pickup, 0.7f, 1f);
        switch (kind)
        {
            case PickupKind.Medkit: inv.medkits += amount; return "Medkit";
            case PickupKind.Bandage: inv.bandages += amount; return amount + " bandage" + (amount > 1 ? "s" : "");
            case PickupKind.Energy: inv.energy += amount; return "Energy drink";
            case PickupKind.Grenade: inv.grenades += amount; return "Grenade";
            case PickupKind.Molotov: inv.molotovs += amount; return amount > 1 ? amount + " molotovs" : "Molotov";
            case PickupKind.Vest: inv.vests += amount; return "Armor vest";
            case PickupKind.PistolAmmo: inv.pistolAmmo += amount; return amount + " pistol ammo";
            case PickupKind.Shells: inv.shells += amount; return amount + " shotgun shells";
            case PickupKind.RifleAmmo: inv.rifleAmmo += amount; return amount + " rifle rounds";
            case PickupKind.MagPistol:
            case PickupKind.MagSmg:
            case PickupKind.MagRifle:
            case PickupKind.MagSvd:
                WeaponType mw = Pickup.MagWeapon(kind);
                inv.fullMags[(int)mw] += amount;
                return Weapons.Get(mw).name + " magazine";
            case PickupKind.Suppressor: inv.suppressors += amount; return "Suppressor (install at a workbench)";
            case PickupKind.Scope: inv.scopes += amount; return "Scope (install at a workbench)";
            case PickupKind.ExtMag: inv.extKits += amount; return "Extended magazine kit (install at a workbench)";
        }

        WeaponDef def = Weapons.Get(w);
        if (!inv.owned[(int)w])
        {
            inv.owned[(int)w] = true;
            if (def.ranged)
            {
                inv.loaded[(int)w] = inv.MagSize(w);                       // comes loaded
                if (Inventory.UsesMags(w)) inv.fullMags[(int)w] += 1;      // plus one spare magazine
                inv.AddAmmo(def.ammo, StartAmmo(def));                     // and a little loose ammo
            }
            SetWeapon(w);
            return def.name;
        }
        if (def.ranged)
        {
            int n = StartAmmo(def);
            inv.AddAmmo(def.ammo, n);
            return n + " " + (def.ammo == AmmoType.Pistol ? "pistol ammo" : (def.ammo == AmmoType.Shells ? "shotgun shells" : "rifle rounds"));
        }
        return def.name + " (already owned)";
    }

    // zoom with the installed scope
    public float ZoomNow()
    {
        float z = ZoomFov(current);
        return inv.hasScope[(int)current] ? z * 0.62f : z;
    }

    // true when aiming shows a full scope view (SVD, or the hunting rifle with the scope upgrade)
    public bool ScopeView { get { return current == WeaponType.Svd || (current == WeaponType.Rifle && inv.hasScope[(int)WeaponType.Rifle]); } }

    public static float ZoomFov(WeaponType t)
    {
        switch (t)
        {
            case WeaponType.Pistol: return 62f;
            case WeaponType.Smg: return 60f;
            case WeaponType.Shotgun: return 64f;
            case WeaponType.Rifle: return 42f;
            case WeaponType.Svd: return 14f;
        }
        return 75f;
    }

    // ---- dropping items from the inventory ----
    Vector3 DropPoint() { return transform.position + transform.forward * 2.3f + Vector3.up * 0.5f; }

    public void DropItem(PickupKind k, int amount)
    {
        int have = 0;
        switch (k)
        {
            case PickupKind.Medkit: have = inv.medkits; break;
            case PickupKind.Bandage: have = inv.bandages; break;
            case PickupKind.Energy: have = inv.energy; break;
            case PickupKind.Vest: have = inv.vests; break;
            case PickupKind.Grenade: have = inv.grenades; break;
            case PickupKind.Molotov: have = inv.molotovs; break;
            case PickupKind.PistolAmmo: have = inv.pistolAmmo; break;
            case PickupKind.Shells: have = inv.shells; break;
            case PickupKind.RifleAmmo: have = inv.rifleAmmo; break;
            case PickupKind.MagPistol:
            case PickupKind.MagSmg:
            case PickupKind.MagRifle:
            case PickupKind.MagSvd: have = inv.fullMags[(int)Pickup.MagWeapon(k)]; break;
            case PickupKind.Suppressor: have = inv.suppressors; break;
            case PickupKind.Scope: have = inv.scopes; break;
            case PickupKind.ExtMag: have = inv.extKits; break;
        }
        amount = Mathf.Min(amount, have);
        if (amount <= 0) return;
        switch (k)
        {
            case PickupKind.Medkit: inv.medkits -= amount; break;
            case PickupKind.Bandage: inv.bandages -= amount; break;
            case PickupKind.Energy: inv.energy -= amount; break;
            case PickupKind.Vest: inv.vests -= amount; break;
            case PickupKind.Grenade: inv.grenades -= amount; break;
            case PickupKind.Molotov: inv.molotovs -= amount; break;
            case PickupKind.PistolAmmo: inv.pistolAmmo -= amount; break;
            case PickupKind.Shells: inv.shells -= amount; break;
            case PickupKind.RifleAmmo: inv.rifleAmmo -= amount; break;
            case PickupKind.MagPistol:
            case PickupKind.MagSmg:
            case PickupKind.MagRifle:
            case PickupKind.MagSvd: inv.fullMags[(int)Pickup.MagWeapon(k)] -= amount; break;
            case PickupKind.Suppressor: inv.suppressors -= amount; break;
            case PickupKind.Scope: inv.scopes -= amount; break;
            case PickupKind.ExtMag: inv.extKits -= amount; break;
        }
        Pickup.Spawn(DropPoint(), k, amount, WeaponType.Bat, 0f);
    }

    public void DropWeapon(WeaponType w)
    {
        if (w == WeaponType.Bat || !inv.owned[(int)w]) return;
        inv.owned[(int)w] = false;
        if (current == w) SetWeapon(WeaponType.Bat);
        Pickup.Spawn(DropPoint(), PickupKind.Weapon, 1, w, 0f);
    }

    static int StartAmmo(WeaponDef def)
    {
        if (def.ammo == AmmoType.Pistol) return def.name == "SMG" ? 24 : 8;
        if (def.ammo == AmmoType.Shells) return 4;
        return def.name.StartsWith("SVD") ? 6 : 5;
    }

    // ---- consumables ----
    public void UseBandage()
    {
        GameManager gm = GameManager.Instance;
        if (inv.bandages <= 0) { gm.ShowBanner("No bandages"); return; }
        if (health >= 100f) { gm.ShowBanner("Health is full"); return; }
        inv.bandages--;
        Heal(20f);
        Sfx.Play2D(Sfx.Pickup, 0.7f, 0.8f);
        gm.ShowBanner("Used a bandage (+20 HP)");
    }

    // best heal for the situation (used by the HEAL button)
    public void SmartHeal()
    {
        if (health < 55f && inv.medkits > 0) UseMedkit();
        else if (inv.bandages > 0) UseBandage();
        else UseMedkit();
    }

    public void UseEnergy()
    {
        GameManager gm = GameManager.Instance;
        if (inv.energy <= 0) { gm.ShowBanner("No energy drinks"); return; }
        inv.energy--;
        boostT = 25f;
        stamina = 100f;
        Sfx.Play2D(Sfx.Pickup, 0.8f, 1.4f);
        gm.ShowBanner("Energy drink: faster and no stamina loss for 25 s");
    }

    public void UseVest()
    {
        GameManager gm = GameManager.Instance;
        if (inv.vests <= 0) { gm.ShowBanner("No armor vests"); return; }
        if (armor >= 99f) { gm.ShowBanner("Armor is already full"); return; }
        inv.vests--;
        armor = 100f;
        Sfx.Play2D(Sfx.Pickup, 0.8f, 0.7f);
        gm.ShowBanner("Armor vest on (absorbs 60% of damage)");
    }

    // throws a grenade, or a molotov if there are no grenades
    public void ThrowItem() { ThrowType(inv.grenades <= 0); }

    public void ThrowType(bool wantMolotov)
    {
        GameManager gm = GameManager.Instance;
        if (throwCd > 0f) return;
        bool molotov;
        if (!wantMolotov && inv.grenades > 0) { inv.grenades--; molotov = false; }
        else if (wantMolotov && inv.molotovs > 0) { inv.molotovs--; molotov = true; }
        else { gm.ShowBanner("Nothing to throw"); return; }

        throwCd = 0.8f;
        Transform c = cam.transform;
        Thrown.Throw(c.position + c.forward * 0.9f, c.forward, molotov);
        Sfx.Play2D(Sfx.Swing, 0.7f, 0.7f);
        swingT = 0f;
    }

    public void UseMedkit()
    {
        if (inv.medkits <= 0) { GameManager.Instance.ShowBanner("No medkits"); return; }
        if (health >= 100f) { GameManager.Instance.ShowBanner("Health is full"); return; }
        inv.medkits--;
        Heal(40f);
        Sfx.Play2D(Sfx.Pickup, 0.8f, 0.6f);
        GameManager.Instance.ShowBanner("Used a medkit (+40 HP)");
    }

    public void Heal(float h)
    {
        health = Mathf.Min(100f, health + h);
    }

    public void TakeDamage(float d)
    {
        if (GameManager.Instance.gameOver) return;
        if (armor > 0f)
        {
            float absorbed = Mathf.Min(armor, d * 0.6f);
            armor -= absorbed;
            d -= absorbed;
        }
        health -= d;
        hurt = 1f;
        Sfx.Play2D(Sfx.Hurt, 0.9f, Random.Range(0.9f, 1.05f));
        if (health <= 0f)
        {
            health = 0f;
            GameManager.Instance.GameOver();
        }
    }

    // ------------------------------------------------------------------ update
    void Update()
    {
        GameManager gm = GameManager.Instance;
        float dt = Time.deltaTime;

        hurt = Mathf.Max(0f, hurt - dt * 1.5f);
        hitMarker = Mathf.Max(0f, hitMarker - dt);
        // flashlight: on in the dark and indoors, can be switched off with F
        float lightWant = Mathf.Lerp(0f, 3.2f, 1f - gm.Dayness);
        if (World.BuildingAt(transform.position) != null) lightWant = Mathf.Max(lightWant, 1.6f);
        flashlight.intensity = flashOn ? lightWant : 0f;
        cam.backgroundColor = RenderSettings.fogColor;
        Grade gr = cam.GetComponent<Grade>();
        if (gr != null) gr.hurt = hurt;

        // aiming: zoom in, slower movement, steadier shots
        if (gm.gameOver || gm.inventoryOpen || gm.sleeping) { aimHeld = false; aimToggle = false; }
        bool canAim = Weapons.Get(current).ranged && !climbing;
        aimK = Mathf.MoveTowards(aimK, (aimHeld && canAim && !reloading && !dropKick && !mantling) ? 1f : 0f, 9f * dt);
        if (reloading && !gm.gameOver) { reloadT += dt; if (reloadT >= reloadDur) FinishReload(); }
        cam.fieldOfView = Mathf.Lerp(75f, ZoomNow(), aimK) + (dropKick ? 12f : 0f);

        UpdateViewModel(dt);

        // heartbeat when badly hurt
        if (heartSrc == null)
        {
            heartSrc = gameObject.AddComponent<AudioSource>();
            heartSrc.clip = Sfx.Heart;
            heartSrc.loop = true;
            heartSrc.spatialBlend = 0f;
        }
        bool low = health < 35f && !gm.gameOver;
        heartSrc.volume = Mathf.Lerp(heartSrc.volume, low ? 0.8f : 0f, 4f * dt);
        heartSrc.pitch = Mathf.Lerp(1.4f, 0.9f, health / 35f);
        if (low && !heartSrc.isPlaying) heartSrc.Play();
        if (!low && heartSrc.volume < 0.02f && heartSrc.isPlaying) heartSrc.Pause();

        if (gm.gameOver || gm.inventoryOpen || gm.sleeping) return;

        // ---- read input ----
        Vector2 mv, lk;
        bool sprint, jump, attack, interact, heal, throwIt = false;
        int cycle = 0;
        bool kickIt = false;
        if (TouchInput.Active)
        {
            TouchInput t = gm.touch;
            mv = t.move; lk = t.look; sprint = t.sprint; jump = t.jumpDown; attack = t.attack;
            interact = t.useDown; heal = t.healDown; throwIt = t.throwDown; kickIt = t.kickDown;
            if (t.aimDown) aimToggle = !aimToggle;
            aimHeld = aimToggle;
            if (t.swapDown) cycle = 1;
            if (t.reloadDown) Reload();
            if (t.lightDown) ToggleLight();
        }
        else
        {
            mv = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            lk = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2f;
            sprint = Input.GetKey(KeyCode.LeftShift);
            jump = Input.GetKeyDown(KeyCode.Space);
            attack = Input.GetMouseButton(0);
            interact = Input.GetKeyDown(KeyCode.E);
            heal = Input.GetKeyDown(KeyCode.H);
            throwIt = Input.GetKeyDown(KeyCode.G);
            kickIt = Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.LeftControl);
            aimHeld = Input.GetMouseButton(1) && Cursor.lockState == CursorLockMode.Locked;
            if (Input.GetKeyDown(KeyCode.R)) Reload();
            if (Input.GetKeyDown(KeyCode.F)) ToggleLight();
            if (Input.GetKeyDown(KeyCode.Q) && lastWeapon != current && inv.owned[(int)lastWeapon]) SetWeapon(lastWeapon);
            if (Input.GetKeyDown(KeyCode.B)) UseBandage();
            if (Input.GetKeyDown(KeyCode.V)) UseEnergy();
            if (Input.GetKeyDown(KeyCode.C)) UseVest();

            for (int i = 0; i < inv.owned.Length; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) && inv.owned[i]) SetWeapon((WeaponType)i);
            float wheel = Input.GetAxis("Mouse ScrollWheel");
            if (wheel > 0.01f) cycle = 1;
            else if (wheel < -0.01f) cycle = -1;

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                // click the game window to capture the mouse again
                if (Input.GetMouseButtonDown(0))
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                lk = Vector2.zero;
                attack = false;
            }
        }
        if (cycle != 0) CycleWeapon(cycle);
        if (heal) { if (TouchInput.Active) SmartHeal(); else UseMedkit(); }
        if (throwIt) ThrowItem();
        if (kickIt) Kick();
        throwCd -= dt;
        if (boostT > 0f) boostT -= dt;

        sway = Vector2.Lerp(sway, new Vector2(Mathf.Clamp(-lk.x * 0.004f, -0.05f, 0.05f), Mathf.Clamp(-lk.y * 0.004f, -0.04f, 0.04f)), 10f * dt);

        // ---- look (slower when zoomed in) ----
        lk *= Mathf.Lerp(1f, ZoomNow() / 75f, aimK);
        yaw += lk.x;
        pitch = Mathf.Clamp(pitch - lk.y, -80f, 80f);
        transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        float breathe = aimK * (current == WeaponType.Svd ? 0.35f : 0.1f);   // scope sway
        if (rollT > 0f) rollT -= dt;
        float camExtra = (mantling ? Mathf.Sin(Mathf.Clamp01(mantleT / mantleDur) * Mathf.PI) * 14f : 0f)
                         + (rollT > 0f ? (1f - rollT / 0.55f) * 360f : 0f);   // dip while climbing, flip while rolling
        punchP = Mathf.Lerp(punchP, 0f, 9f * dt);
        punchR = Mathf.Lerp(punchR, 0f, 10f * dt);
        cam.transform.localRotation = Quaternion.Euler(pitch + camExtra + punchP + Mathf.Sin(Time.time * 1.1f) * breathe, Mathf.Sin(Time.time * 0.8f + 1f) * breathe, punchR);

        // ---- nearby things (chest / ladder) ----
        nearChest = null;
        float best = 2.4f;
        foreach (LootChest chest in LootChest.All)
        {
            if (chest == null || chest.Opened) continue;
            Vector3 d = chest.transform.position - transform.position;
            float dy = Mathf.Abs(d.y);
            d.y = 0f;
            if (dy < 2f && d.magnitude < best) { best = d.magnitude; nearChest = chest; }
        }
        nearBed = false;
        foreach (Vector3 bed in World.Beds)
            if (new Vector2(bed.x - transform.position.x, bed.z - transform.position.z).magnitude < 2.6f && Mathf.Abs(transform.position.y - bed.y) < 2f) nearBed = true;

        nearBench = false;
        foreach (Vector3 bench in World.Benches)
            if (new Vector2(bench.x - transform.position.x, bench.z - transform.position.z).magnitude < 2.8f && Mathf.Abs(transform.position.y - bench.y) < 2f) nearBench = true;

        nearHatch = null;
        foreach (World.Hatch ht in World.Hatches)
        {
            Vector3 pp = transform.position;
            if (Mathf.Abs(pp.y - ht.roofPoint.y) < 2f && new Vector2(pp.x - ht.roofPoint.x, pp.z - ht.roofPoint.z).magnitude < 1.9f)
            { nearHatch = ht; hatchUp = false; break; }
            if (Mathf.Abs(pp.y - ht.innerPoint.y) < 2.5f && pp.x < ht.innerPoint.x + 0.5f && new Vector2(pp.x - ht.innerPoint.x, pp.z - ht.innerPoint.z).magnitude < 1.9f)
            { nearHatch = ht; hatchUp = true; break; }
        }

        if (interact && nearChest != null)
            gm.ShowBanner(nearChest.Open(this));
        else if (interact && nearHatch != null)
        {
            Vector3 dest = hatchUp ? nearHatch.roofLand : nearHatch.innerLand;
            cc.enabled = false;
            transform.position = dest;
            cc.enabled = true;
            velY = 0f;
            climbing = false;
            gm.ShowBanner(hatchUp ? "You climb up to the roof." : "You climb down through the hatch.");
        }
        else if (interact && nearBench)
            gm.OpenBench();
        else if (interact && nearBed)
            gm.TrySleep();

        // ---- ladder climbing ----
        nearLadder = !climbing && !mantling && World.FindLadder(transform.position, transform.forward) != null;
        if (!climbing && !mantling && nearLadder && mv.y > 0.2f)
        {
            climbing = true;
            ladder = World.FindLadder(transform.position, transform.forward);
        }

        if (climbing)
        {
            Climb(mv, jump, dt);
        }
        else
        {
            Walk(mv, sprint, jump, dt);
        }

        // ---- head bob while walking ----
        Vector3 hv = new Vector3(cc.velocity.x, 0f, cc.velocity.z);
        bool walking = !climbing && cc.isGrounded && hv.magnitude > 0.5f;
        bobAmt = Mathf.Lerp(bobAmt, walking ? 1f : 0f, 8f * dt);
        bobPhase += dt * hv.magnitude * 1.7f;
        float stepIndex = Mathf.Floor(bobPhase / Mathf.PI);
        if (walking && stepIndex != lastStep)
        {
            Sfx.Play2D(Sfx.Step, hv.magnitude > 6f ? 0.55f : 0.35f, Random.Range(0.85f, 1.15f));
            GameManager.Instance.AlertNoise(transform.position, hv.magnitude > 6f ? 18f : 8f);
        }
        lastStep = stepIndex;
        cam.transform.localPosition = new Vector3(Mathf.Sin(bobPhase * 0.5f) * 0.025f * bobAmt, 1.6f + Mathf.Sin(bobPhase) * 0.045f * bobAmt, 0f);

        // ---- safe zone: slow healing ----
        if (World.InSafeZone(transform.position))
        {
            Heal(2.5f * dt);
            stamina = Mathf.Min(100f, stamina + 12f * dt);
        }

        // ---- attack ----
        cooldown -= dt;
        bool edge = attack && !prevAttack;
        prevAttack = attack;
        if (Weapons.Get(current).semiAuto) attack = edge;
        if (attack && cooldown <= 0f && !climbing && !mantling && !dropKick)
            Attack();
    }

    void Walk(Vector2 mv, bool sprint, bool jump, float dt)
    {
        if (mantling) { MantleStep(dt); return; }
        mantleCd -= dt;
        kickCd -= dt;

        Vector3 dir = transform.right * mv.x + transform.forward * mv.y;
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        bool moving = dir.sqrMagnitude > 0.01f;

        bool running = sprint && moving && !exhausted && stamina > 0f && aimK < 0.3f;
        float speed = running ? 8f : 4.6f;
        if (boostT > 0f) speed *= 1.3f;
        speed *= Mathf.Lerp(1f, 0.55f, aimK);
        if (slowT > 0f) { speed *= 0.55f; slowT -= dt; }
        if (running && boostT <= 0f) stamina -= 20f * dt;
        else stamina = Mathf.Min(100f, stamina + 16f * dt);
        if (stamina <= 0f) { stamina = 0f; exhausted = true; }
        if (exhausted && stamina > 25f) exhausted = false;

        bool grounded = cc.isGrounded;
        if (grounded)
        {
            if (velY < 0f)
            {
                dropKick = false;
                // landing hard from a roof hurts, unless you roll out of it while moving
                if (velY < -16f)
                {
                    float dmg = (-velY - 16f) * 3f;
                    if (moving) { dmg *= 0.25f; rollT = 0.55f; Sfx.Play2D(Sfx.Step, 0.8f, 0.6f); }
                    if (dmg > 1f) TakeDamage(dmg);
                }
                else if (velY < -9f && moving) rollT = 0.45f;   // a smaller drop: a quick roll
                velY = -2f;
            }
            jumpBoost = 1f;
            if (jump && stamina >= 10f)
            {
                if (TryMantle()) return;       // a ledge in front: climb it instead of jumping
                velY = running ? 8.0f : 7.6f;
                jumpBoost = running ? 1.15f : 1f;   // running jumps carry speed over wide gaps
                stamina -= 10f;
            }
        }
        else if (!dropKick && mantleCd <= 0f && mv.y > 0.3f && velY < 3f && stamina >= 8f && transform.position.y > 0.5f)
        {
            if (TryMantle()) return;           // grab a ledge while falling or at the top of a jump
        }

        if (dropKick)
        {
            // flying kick: fast dive forward, hits the first zombie in the way
            dir = kickDir;
            speed = 12f;
            velY = Mathf.Min(velY, -6f);
            Vector3 c = transform.position + Vector3.up * 0.9f + kickDir * 0.9f;
            foreach (Collider col in Physics.OverlapSphere(c, 0.9f))
            {
                Zombie z = col.GetComponentInParent<Zombie>();
                if (z == null || z.dead) continue;
                z.TakeDamage(70f, kickDir, true, 20f);
                Effects.Blood(z.transform.position + Vector3.up * 1.2f, kickDir);
                Sfx.Play3D(Sfx.Hit, z.transform.position, 1f, 0.7f);
                hitMarker = 0.4f;
                velY = 5f;            // bounce off
                dropKick = false;
                kickCd = 0.6f;
                break;
            }
        }
        else if (!grounded) speed *= jumpBoost;

        velY -= 22f * dt;
        cc.Move((dir * speed + Vector3.up * velY) * dt);

        if (transform.position.y < -10f)   // safety net
        {
            cc.enabled = false;
            transform.position = new Vector3(0f, 0.1f, 0f);
            cc.enabled = true;
            velY = 0f;
            dropKick = false;
        }
    }

    // ---- parkour: climb or vault over a ledge in front of you (0.6 - 2.4 m high) ----
    bool TryMantle()
    {
        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) return false;
        fwd.Normalize();
        Vector3 feet = transform.position;

        RaycastHit hit;
        if (!Physics.Raycast(feet + Vector3.up * 1.0f, fwd, out hit, 0.95f, ~0, QueryTriggerInteraction.Ignore)) return false;
        if (Mathf.Abs(hit.normal.y) > 0.35f || hit.collider.GetComponentInParent<Zombie>() != null) return false;

        // find the flat top of the obstacle
        Vector3 probe = hit.point - hit.normal * 0.3f + Vector3.up * 3.0f;
        RaycastHit top;
        if (!Physics.Raycast(probe, Vector3.down, out top, 3.1f, ~0, QueryTriggerInteraction.Ignore)) return false;
        if (top.normal.y < 0.7f || top.collider.GetComponentInParent<Zombie>() != null) return false;
        float h = top.point.y - feet.y;
        if (h < 0.6f || h > 2.4f) return false;

        // room to stand on top
        Vector3 stand = new Vector3(top.point.x, top.point.y, top.point.z) + fwd * 0.35f;
        if (Physics.CheckCapsule(stand + Vector3.up * 0.5f, stand + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) return false;

        mantleA = feet;
        mantleB = new Vector3(feet.x, top.point.y + 0.05f, feet.z) + fwd * 0.05f;
        mantleC = stand + Vector3.up * 0.05f;
        mantleDur = 0.3f + h * 0.18f;
        mantleT = 0f;
        mantling = true;
        mantleCd = 0.5f;
        stamina -= 12f;
        velY = 0f;
        dropKick = false;
        cc.enabled = false;
        Sfx.Play2D(Sfx.Swing, 0.5f, 1.3f);
        return true;
    }

    void MantleStep(float dt)
    {
        mantleT += dt;
        float k = mantleT / mantleDur;
        if (k >= 1f)
        {
            transform.position = mantleC;
            cc.enabled = true;
            mantling = false;
            velY = 0f;
            Sfx.Play2D(Sfx.Step, 0.5f, 0.9f);
            return;
        }
        transform.position = k < 0.65f
            ? Vector3.Lerp(mantleA, mantleB, Mathf.SmoothStep(0f, 1f, k / 0.65f))
            : Vector3.Lerp(mantleB, mantleC, Mathf.SmoothStep(0f, 1f, (k - 0.65f) / 0.35f));
    }

    // ---- kick: on the ground a short push; in the air a flying drop kick ----
    void Kick()
    {
        if (kickCd > 0f || mantling || climbing || stamina < 12f) return;
        stamina -= 12f;
        kickCd = 0.8f;
        reloading = false;
        Vector3 f = transform.forward;
        f.y = 0f;
        f.Normalize();

        bool nearGround = Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, 0.9f, ~0, QueryTriggerInteraction.Ignore);
        if (!cc.isGrounded && !nearGround)
        {
            kickDir = f;
            dropKick = true;
            Sfx.Play2D(Sfx.Swing, 0.9f, 0.6f);
            GameManager.Instance.ShowBanner("Drop kick!");
            return;
        }
        kickAnim = 0.35f;
        Sfx.Play2D(Sfx.Swing, 0.7f, 0.7f);
        StartCoroutine(KickHit(f));
    }

    IEnumerator KickHit(Vector3 f)
    {
        yield return new WaitForSeconds(0.12f);
        if (GameManager.Instance == null || GameManager.Instance.gameOver) yield break;
        HashSet<Zombie> done = new HashSet<Zombie>();
        foreach (Collider col in Physics.OverlapSphere(transform.position + Vector3.up * 0.9f + f * 1.1f, 1.1f))
        {
            Zombie z = col.GetComponentInParent<Zombie>();
            if (z == null || z.dead || !done.Add(z)) continue;
            z.TakeDamage(25f, f, true, 16f);
            Effects.Blood(z.transform.position + Vector3.up * 1.2f, f);
            Sfx.Play3D(Sfx.Hit, z.transform.position, 0.9f, 0.8f);
            hitMarker = 0.3f;
        }
    }

    void Climb(Vector2 mv, bool jump, float dt)
    {
        // let go: jump or walk backwards
        if (jump || mv.y < -0.6f && transform.position.y > 0.3f)
        {
            climbing = false;
            velY = 0f;
            return;
        }

        float vy = mv.y > 0.2f ? 3.2f : (mv.y < -0.2f ? -3.2f : 0f);
        Vector3 target = ladder.pos + ladder.normal * 0.55f;
        Vector3 pull = target - transform.position;
        pull.y = 0f;
        cc.Move((pull * 6f + Vector3.up * vy) * dt);
        velY = 0f;
        stamina = Mathf.Min(100f, stamina + 10f * dt);

        if (transform.position.y > ladder.height)
        {
            // over the edge: step onto the roof
            cc.Move(-ladder.normal * 1.6f + Vector3.up * 0.2f);
            climbing = false;
            velY = 0f;
        }
        else if (vy < 0f && transform.position.y <= 0.12f)
        {
            climbing = false;   // back on the ground
        }
    }
}
