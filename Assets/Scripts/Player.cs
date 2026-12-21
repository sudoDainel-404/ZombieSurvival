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
    Vector3[] restPos = new Vector3[9];
    Vector3[] restRot = new Vector3[9];
    float yaw, pitch, velY;
    float cooldown;
    float swingT = 1f;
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
        current = t;
        reloading = false;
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

    void UpdateViewModel(float dt)
    {
        int i = (int)current;
        WeaponDef def = Weapons.Get(current);
        Transform t = vm[i];
        if (t == null) return;

        if (swingT < 1f) swingT += dt / (def.ranged ? 0.18f : Mathf.Min(0.35f, def.cooldown * 0.7f));
        float k = Mathf.Sin(Mathf.Clamp01(swingT) * Mathf.PI);

        Vector3 idle = new Vector3(Mathf.Sin(bobPhase * 0.5f) * 0.012f, Mathf.Abs(Mathf.Sin(bobPhase)) * 0.014f - 0.004f, 0f) * bobAmt
                       + new Vector3(sway.x, sway.y, 0f)
                       + new Vector3(0f, Mathf.Sin(Time.time * 1.6f) * 0.003f, 0f);   // breathing

        // aiming moves the gun to the middle of the screen; the SVD hides behind the scope view
        Vector3 ads = Vector3.Lerp(Vector3.zero, new Vector3(-restPos[i].x, 0.07f, -0.1f), aimK);
        bool hidden = current == WeaponType.Svd && aimK > 0.7f;
        t.gameObject.SetActive(!hidden);
        if (aimK > 0.1f) idle *= 0.25f;

        if (def.ranged)
        {
            // recoil: kick back and up
            float rl = reloading ? Mathf.Sin(reloadProgress * Mathf.PI) : 0f;   // gun dips while reloading
            t.localPosition = restPos[i] + idle + ads + new Vector3(0.04f * rl, 0.02f * k - 0.2f * rl, -0.12f * k);
            t.localRotation = Quaternion.Euler(-10f * k + 40f * rl, 0f, -14f * rl);
        }
        else
        {
            t.localPosition = restPos[i] + idle + ads;
            t.localRotation = Quaternion.Euler(Mathf.Lerp(restRot[i].x, restRot[i].x + 95f, k), Mathf.Lerp(0f, -25f, k), 0f);
        }

        if (muzzleT > 0f) muzzleT -= dt;
        muzzle.intensity = muzzleT > 0f ? 3.5f : 0f;
        if (flashT != null)
        {
            bool on = muzzleT > 0f && def.ranged && !(current == WeaponType.Svd && aimK > 0.7f);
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
            muzzleT = 0.07f;
            if (current == WeaponType.Shotgun) Sfx.Play2D(Sfx.Shotgun, 0.9f, Random.Range(0.95f, 1.05f));
            else if (current == WeaponType.Rifle) Sfx.Play2D(Sfx.Shotgun, 0.9f, Random.Range(1.25f, 1.4f));
            else if (current == WeaponType.Svd) { Sfx.Play2D(Sfx.Shotgun, 1f, Random.Range(1.5f, 1.6f)); Sfx.Play2D(Sfx.Pistol, 0.7f, 0.7f); }
            else if (current == WeaponType.Smg) Sfx.Play2D(Sfx.Pistol, 0.6f, Random.Range(1.15f, 1.35f));
            else Sfx.Play2D(Sfx.Pistol, 0.9f, Random.Range(0.95f, 1.05f));
            Fire(def);
            GameManager.Instance.AlertNoise(transform.position, current == WeaponType.Svd ? 90f : (current == WeaponType.Rifle ? 70f : (current == WeaponType.Smg ? 50f : 45f)));
        }
        else
        {
            if (stamina < def.stamina) return;
            cooldown = def.cooldown;
            stamina -= def.stamina;
            swingT = 0f;
            Sfx.Play2D(Sfx.Swing, 0.6f, Random.Range(0.85f, 1.15f) * (current == WeaponType.Axe ? 0.8f : 1f));
            StartCoroutine(MeleeHit(def));
        }
    }

    void Fire(WeaponDef def)
    {
        Transform c = cam.transform;
        for (int p = 0; p < def.pellets; p++)
        {
            float sp = def.spread * Mathf.Lerp(1f, current == WeaponType.Shotgun ? 0.6f : 0.2f, aimK);   // aiming is more accurate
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
            z.TakeDamage(def.damage * (head ? 2f : 1f), dir, true, def.knock);
            Sfx.Play3D(Sfx.Hit, hit.point, 0.6f, head ? 1.4f : 1.1f);
            hitMarker = head ? 0.4f : 0.25f;
        }
    }

    IEnumerator MeleeHit(WeaponDef def)
    {
        yield return new WaitForSeconds(0.16f);   // the hit lands mid-swing
        if (GameManager.Instance == null || GameManager.Instance.gameOver) yield break;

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
        }
    }

    // ------------------------------------------------------------------ reload
    public void Reload()
    {
        GameManager gm = GameManager.Instance;
        WeaponDef def = Weapons.Get(current);
        if (!def.ranged || reloading || climbing) return;
        int w = (int)current;
        if (inv.loaded[w] >= def.mag) { gm.ShowBanner("Magazine is full"); return; }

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
            inv.loaded[w] = def.mag;
        }
        else if (reloadMode == 2)
        {
            int take = Mathf.Min(def.mag - inv.loaded[w], inv.AmmoFor(def.ammo));
            inv.AddAmmo(def.ammo, -take);
            inv.loaded[w] += take;
        }
        else
        {
            inv.shells--;
            inv.loaded[w]++;
        }
        Sfx.Play2D(Sfx.Click, 0.9f, reloadMode == 3 ? 1.1f : 0.8f);

        if (reloadMode == 3 && inv.loaded[w] < def.mag && inv.shells > 0)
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
        }

        WeaponDef def = Weapons.Get(w);
        if (!inv.owned[(int)w])
        {
            inv.owned[(int)w] = true;
            if (def.ranged)
            {
                inv.loaded[(int)w] = def.mag;                              // comes loaded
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
        flashlight.intensity = Mathf.Lerp(0f, 3.2f, 1f - gm.Dayness);
        cam.backgroundColor = RenderSettings.fogColor;
        Grade gr = cam.GetComponent<Grade>();
        if (gr != null) gr.hurt = hurt;

        // aiming: zoom in, slower movement, steadier shots
        if (gm.gameOver || gm.inventoryOpen || gm.sleeping) { aimHeld = false; aimToggle = false; }
        bool canAim = Weapons.Get(current).ranged && !climbing;
        aimK = Mathf.MoveTowards(aimK, (aimHeld && canAim && !reloading) ? 1f : 0f, 9f * dt);
        if (reloading && !gm.gameOver) { reloadT += dt; if (reloadT >= reloadDur) FinishReload(); }
        cam.fieldOfView = Mathf.Lerp(75f, ZoomFov(current), aimK);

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
        if (TouchInput.Active)
        {
            TouchInput t = gm.touch;
            mv = t.move; lk = t.look; sprint = t.sprint; jump = t.jumpDown; attack = t.attack;
            interact = t.useDown; heal = t.healDown; throwIt = t.throwDown;
            if (t.aimDown) aimToggle = !aimToggle;
            aimHeld = aimToggle;
            if (t.swapDown) cycle = 1;
            if (t.reloadDown) Reload();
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
            aimHeld = Input.GetMouseButton(1) && Cursor.lockState == CursorLockMode.Locked;
            if (Input.GetKeyDown(KeyCode.R)) Reload();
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
        throwCd -= dt;
        if (boostT > 0f) boostT -= dt;

        sway = Vector2.Lerp(sway, new Vector2(Mathf.Clamp(-lk.x * 0.004f, -0.05f, 0.05f), Mathf.Clamp(-lk.y * 0.004f, -0.04f, 0.04f)), 10f * dt);

        // ---- look (slower when zoomed in) ----
        lk *= Mathf.Lerp(1f, ZoomFov(current) / 75f, aimK);
        yaw += lk.x;
        pitch = Mathf.Clamp(pitch - lk.y, -80f, 80f);
        transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        float breathe = aimK * (current == WeaponType.Svd ? 0.35f : 0.1f);   // scope sway
        cam.transform.localRotation = Quaternion.Euler(pitch + Mathf.Sin(Time.time * 1.1f) * breathe, Mathf.Sin(Time.time * 0.8f + 1f) * breathe, 0f);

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

        nearHatch = null;
        foreach (World.Hatch ht in World.Hatches)
        {
            Vector3 pp = transform.position;
            if (Mathf.Abs(pp.y - ht.roofPoint.y) < 2f && new Vector2(pp.x - ht.roofPoint.x, pp.z - ht.roofPoint.z).magnitude < 1.9f)
            { nearHatch = ht; hatchUp = false; break; }
            if (pp.y < 2.5f && pp.x < ht.innerPoint.x + 0.5f && new Vector2(pp.x - ht.innerPoint.x, pp.z - ht.innerPoint.z).magnitude < 1.9f)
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
        else if (interact && nearBed)
            gm.TrySleep();

        // ---- ladder climbing ----
        nearLadder = !climbing && World.FindLadder(transform.position, transform.forward) != null;
        if (!climbing && nearLadder && mv.y > 0.2f)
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
        if (attack && cooldown <= 0f && !climbing)
            Attack();
    }

    void Walk(Vector2 mv, bool sprint, bool jump, float dt)
    {
        Vector3 dir = transform.right * mv.x + transform.forward * mv.y;
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        bool moving = dir.sqrMagnitude > 0.01f;

        bool running = sprint && moving && !exhausted && stamina > 0f && aimK < 0.3f;
        float speed = running ? 8f : 4.6f;
        if (boostT > 0f) speed *= 1.3f;
        speed *= Mathf.Lerp(1f, 0.55f, aimK);
        if (running && boostT <= 0f) stamina -= 20f * dt;
        else stamina = Mathf.Min(100f, stamina + 16f * dt);
        if (stamina <= 0f) { stamina = 0f; exhausted = true; }
        if (exhausted && stamina > 25f) exhausted = false;

        if (cc.isGrounded)
        {
            if (velY < 0f)
            {
                // landing hard from a roof hurts
                if (velY < -16f) TakeDamage((-velY - 16f) * 3f);
                velY = -2f;
            }
            if (jump && stamina >= 10f)
            {
                velY = 7.6f;
                stamina -= 10f;
            }
        }
        velY -= 22f * dt;
        cc.Move((dir * speed + Vector3.up * velY) * dt);

        if (transform.position.y < -10f)   // safety net
        {
            cc.enabled = false;
            transform.position = new Vector3(0f, 0.1f, 0f);
            cc.enabled = true;
            velY = 0f;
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
