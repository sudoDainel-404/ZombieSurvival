using UnityEngine;

public enum ZType { Walker, Volatile, Runner, Brute }

// A zombie built from primitives. Four kinds:
//  - walker:   slow shambler, faster at night
//  - volatile: fast night hunter. Sun-sensitive: at dawn it runs into a building and hides until dusk
//  - runner:   thin and fast, but weak
//  - brute:    huge, slow, hits very hard, hard to knock back
// Nobody can enter the purple UV light around the safe house.
public class Zombie : MonoBehaviour
{
    public ZType type;
    public bool isVolatile;
    public bool dead;

    float hp;
    float damage;
    float attackCd;
    float velY;
    float animT;
    float flash;
    float fallT;
    float wanderTimer;
    bool aggro;
    float sideSign;
    Vector3 wanderDir;
    Vector3 knock;
    float speedDay, speedNight, detectDay, detectNight, attackRange, attackDelay, knockResist = 1f;
    float moanTimer;
    World.BuildingInfo shelter;
    bool passedDoor;
    AudioSource voice;

    CharacterController cc;
    Transform visual, armL, armR, legL, legR;
    float walkT;
    Renderer[] rends;
    Color[] baseColors;

    public static Zombie Create(Vector3 pos, bool vol)
    {
        return Create(pos, vol ? ZType.Volatile : ZType.Walker);
    }

    public static Zombie Create(Vector3 pos, ZType type)
    {
        GameObject go = new GameObject(type.ToString());
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        CharacterController c = go.AddComponent<CharacterController>();
        c.height = 1.8f;
        c.radius = 0.38f;
        c.center = new Vector3(0f, 0.9f, 0f);
        c.stepOffset = 0.3f;

        Zombie z = go.AddComponent<Zombie>();
        z.type = type;
        z.Build(type, c);
        return z;
    }

    void Build(ZType zt, CharacterController controller)
    {
        cc = controller;
        bool vol = zt == ZType.Volatile;
        bool runner = zt == ZType.Runner;
        bool brute = zt == ZType.Brute;
        isVolatile = vol;

        // stats per kind
        switch (zt)
        {
            case ZType.Volatile: hp = 140f; damage = 22f; speedDay = 7.2f; speedNight = 7.2f; detectDay = 90f; detectNight = 90f; attackRange = 1.9f; attackDelay = 0.9f; break;
            case ZType.Runner:   hp = 55f;  damage = 9f;  speedDay = 5.0f; speedNight = 5.8f; detectDay = 30f; detectNight = 50f; attackRange = 1.8f; attackDelay = 0.7f; break;
            case ZType.Brute:    hp = 380f; damage = 35f; speedDay = 1.9f; speedNight = 2.7f; detectDay = 25f; detectNight = 45f; attackRange = 2.4f; attackDelay = 1.8f; knockResist = 0.2f; break;
            default:             hp = 90f;  damage = 12f; speedDay = 2.2f; speedNight = 3.4f; detectDay = 20f; detectNight = 40f; attackRange = 1.9f; attackDelay = 1.3f; break;
        }
        moanTimer = Random.Range(1f, 6f);

        voice = gameObject.AddComponent<AudioSource>();
        Sfx.Setup3D(voice, 3f, 40f);
        voice.volume = 0.8f;
        sideSign = Random.value < 0.5f ? 1f : -1f;
        wanderTimer = Random.Range(0f, 3f);

        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);

        float v = Random.Range(-0.06f, 0.06f);
        Color skin = vol ? new Color(0.55f + v, 0.6f + v, 0.68f + v) : new Color(0.38f + v, 0.52f + v, 0.3f + v);
        if (runner) skin = new Color(0.62f + v, 0.6f + v, 0.38f + v);
        if (brute) skin = new Color(0.5f + v, 0.32f + v, 0.26f + v);
        Color[] shirts =
        {
            new Color(0.35f, 0.15f, 0.15f), new Color(0.2f, 0.25f, 0.38f),
            new Color(0.3f, 0.3f, 0.28f), new Color(0.15f, 0.3f, 0.18f)
        };
        Color shirt = vol ? new Color(0.12f, 0.12f, 0.14f) : shirts[Random.Range(0, shirts.Length)];
        if (runner) shirt = new Color(0.2f, 0.2f, 0.18f);
        if (brute) shirt = new Color(0.16f, 0.1f, 0.08f);
        Color pants = new Color(0.12f, 0.13f, 0.18f);
        Color eyes = vol ? new Color(1f, 0.55f, 0.1f) : new Color(1f, 0.1f, 0.1f);
        if (runner) eyes = new Color(1f, 1f, 0.4f);
        if (brute) eyes = new Color(1f, 0.3f, 0.05f);

        // random build: height and width vary between zombies
        float height = Random.Range(0.92f, 1.1f);
        float wide = vol ? 0.85f : Random.Range(0.95f, 1.15f);
        if (runner) { wide = 0.78f; height = 1.08f; }
        if (brute) { wide = 1.55f; height = 1.3f; }
        visual.localScale = new Vector3(wide, height, wide);
        if (brute) { cc.radius = 0.6f; cc.height = 2.4f; cc.center = new Vector3(0f, 1.2f, 0f); }

        Color blood = new Color(0.45f, 0.03f, 0.03f);
        Color dark = new Color(0.05f, 0.04f, 0.04f);

        // torso, torn hem, blood stains
        Util.Prim(PrimitiveType.Cube, "Torso", visual, new Vector3(0f, 1.15f, 0f), new Vector3(0.6f, 0.8f, 0.35f), shirt, false);
        Util.Prim(PrimitiveType.Cube, "Hem", visual, new Vector3(0f, 0.72f, 0f), new Vector3(0.62f, 0.1f, 0.37f), shirt * 0.6f, false);
        Util.Prim(PrimitiveType.Cube, "Shoulders", visual, new Vector3(0f, 1.52f, 0f), new Vector3(0.72f, 0.14f, 0.34f), shirt * 0.85f, false);
        Util.Prim(PrimitiveType.Cube, "BloodChest", visual, new Vector3(Random.Range(-0.12f, 0.12f), 1.2f, 0.18f), new Vector3(0.28f, 0.3f, 0.02f), blood, false);
        Util.Prim(PrimitiveType.Cube, "BloodSide", visual, new Vector3(0.31f, 1.0f, 0.04f), new Vector3(0.02f, 0.35f, 0.2f), blood, false);
        Util.Prim(PrimitiveType.Cube, "Belt", visual, new Vector3(0f, 0.8f, 0f), new Vector3(0.62f, 0.06f, 0.37f), dark, false);

        // neck and head with jaw, hair and glowing eyes
        Util.Prim(PrimitiveType.Cube, "Neck", visual, new Vector3(0f, 1.6f, 0.02f), new Vector3(0.14f, 0.12f, 0.14f), skin * 0.9f, false);
        Util.Prim(PrimitiveType.Sphere, "Head", visual, new Vector3(0f, 1.74f, 0.04f), new Vector3(0.34f, 0.38f, 0.34f), skin, false);
        Util.Prim(PrimitiveType.Cube, "Jaw", visual, new Vector3(0f, 1.6f, 0.11f), new Vector3(0.2f, 0.08f, 0.16f), blood, false);
        Util.Prim(PrimitiveType.Cube, "Hair", visual, new Vector3(0f, 1.9f, -0.03f), new Vector3(0.3f, 0.1f, 0.3f), new Color(0.08f, 0.06f, 0.05f), false);
        Util.GlowPrim(PrimitiveType.Cube, "EyeL", visual, new Vector3(-0.08f, 1.77f, 0.19f), new Vector3(0.07f, 0.05f, 0.04f), eyes);
        Util.GlowPrim(PrimitiveType.Cube, "EyeR", visual, new Vector3(0.08f, 1.77f, 0.19f), new Vector3(0.07f, 0.05f, 0.04f), eyes);

        // legs on pivots so they can swing when walking
        legL = new GameObject("LegL").transform;
        legL.SetParent(visual, false);
        legL.localPosition = new Vector3(-0.15f, 0.8f, 0f);
        Util.Prim(PrimitiveType.Cube, "Leg", legL, new Vector3(0f, -0.4f, 0f), new Vector3(0.22f, 0.8f, 0.24f), pants, false);
        Util.Prim(PrimitiveType.Cube, "Shoe", legL, new Vector3(0f, -0.75f, 0.06f), new Vector3(0.24f, 0.1f, 0.34f), dark, false);

        legR = new GameObject("LegR").transform;
        legR.SetParent(visual, false);
        legR.localPosition = new Vector3(0.15f, 0.8f, 0f);
        Util.Prim(PrimitiveType.Cube, "Leg", legR, new Vector3(0f, -0.4f, 0f), new Vector3(0.22f, 0.8f, 0.24f), pants * 1.2f, false);
        Util.Prim(PrimitiveType.Cube, "Shoe", legR, new Vector3(0f, -0.75f, 0.06f), new Vector3(0.24f, 0.1f, 0.34f), dark, false);

        // arms stretched forward, with hands and bloody forearms
        float armLen = (vol || runner) ? 0.78f : (brute ? 0.7f : 0.6f);
        armL = MakeArm("ArmL", -0.4f, armLen, skin, blood, dark, vol);
        armR = MakeArm("ArmR", 0.4f, armLen, skin, blood, dark, vol);

        // volatile: hunched, glowing orange veins on the chest
        if (vol)
        {
            Util.GlowPrim(PrimitiveType.Cube, "Vein", visual, new Vector3(0f, 1.25f, 0.18f), new Vector3(0.05f, 0.45f, 0.02f), new Color(1f, 0.45f, 0.05f));
            Util.GlowPrim(PrimitiveType.Cube, "Vein", visual, new Vector3(-0.15f, 1.15f, 0.18f), new Vector3(0.04f, 0.3f, 0.02f), new Color(1f, 0.45f, 0.05f));
            Util.GlowPrim(PrimitiveType.Cube, "Vein", visual, new Vector3(0.15f, 1.3f, 0.18f), new Vector3(0.04f, 0.3f, 0.02f), new Color(1f, 0.45f, 0.05f));
        }

        // brute: spikes on the shoulders and a bloated, bruised belly
        if (brute)
        {
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    GameObject sp = Util.Prim(PrimitiveType.Cube, "Spike", visual, new Vector3(s * (0.3f + k * 0.08f), 1.64f + k * 0.04f, -0.05f), new Vector3(0.06f, 0.2f, 0.06f), new Color(0.55f, 0.55f, 0.5f), false);
                    sp.transform.localRotation = Quaternion.Euler(0f, 0f, -s * (20f + k * 10f));
                }
            Util.Prim(PrimitiveType.Sphere, "Belly", visual, new Vector3(0f, 0.95f, 0.1f), new Vector3(0.62f, 0.5f, 0.45f), skin * 0.85f, false);
        }
        // runner: torn clothes, exposed ribs
        if (runner)
            for (int k = 0; k < 4; k++)
                Util.Prim(PrimitiveType.Cube, "Rib", visual, new Vector3(0f, 1.0f + k * 0.12f, 0.18f), new Vector3(0.4f, 0.03f, 0.02f), skin * 0.7f, false);

        rends = GetComponentsInChildren<Renderer>();
        baseColors = new Color[rends.Length];
        for (int i = 0; i < rends.Length; i++)
            baseColors[i] = rends[i].material.color;
    }

    Transform MakeArm(string name, float x, float len, Color skin, Color blood, Color dark, bool claws)
    {
        Transform pivot = new GameObject(name).transform;
        pivot.SetParent(visual, false);
        pivot.localPosition = new Vector3(x, 1.5f, 0f);
        Util.Prim(PrimitiveType.Cube, "Upper", pivot, new Vector3(0f, 0f, len * 0.25f), new Vector3(0.14f, 0.14f, len * 0.5f), skin, false);
        Util.Prim(PrimitiveType.Cube, "Fore", pivot, new Vector3(0f, 0f, len * 0.75f), new Vector3(0.12f, 0.12f, len * 0.5f), blood, false);
        Util.Prim(PrimitiveType.Cube, "Hand", pivot, new Vector3(0f, 0f, len + 0.05f), new Vector3(0.14f, 0.08f, 0.14f), skin * 0.9f, false);
        if (claws)
            Util.Prim(PrimitiveType.Cube, "Claws", pivot, new Vector3(0f, 0f, len + 0.17f), new Vector3(0.1f, 0.03f, 0.12f), dark, false);
        return pivot;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.player == null) return;
        float dt = Time.deltaTime;

        UpdateFlash(dt);

        if (dead)
        {
            fallT += dt;
            float k = Mathf.Clamp01(fallT * 2.5f);
            visual.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -88f, k), 0f, 0f);
            if (fallT > 6f) Destroy(gameObject);
            return;
        }

        Player player = gm.player;
        Vector3 to = player.transform.position - transform.position;
        float dy = Mathf.Abs(to.y);
        to.y = 0f;
        float dist = to.magnitude;

        if (dist > 100f)   // too far away, remove
        {
            Destroy(gameObject);
            return;
        }

        Vector3 dir = Vector3.zero;
        float speed = 0f;
        bool chase = false;
        bool night = gm.IsNight;
        bool sunUp = gm.Dayness > 0.3f;

        if (isVolatile && sunUp)
        {
            // ---- sun-sensitive: run into the nearest building and wait for dusk ----
            World.BuildingInfo here = World.BuildingAt(transform.position);
            if (here != null && shelter == null) shelter = here;
            if (shelter == null) shelter = World.NearestShelter(transform.position);

            if (here == null && gm.Dayness > 0.55f)
            {
                TakeDamage(dt * 14f, Vector3.zero, false);   // burning in the sun
                if (dead) return;
            }

            Vector2 pp = new Vector2(player.transform.position.x, player.transform.position.z);
            bool playerInside = here != null && here.rect.Contains(pp);
            if (here != null && playerInside && !gm.gameOver)
            {
                // someone entered its hiding place
                chase = true;
                if (dist > 1.4f) { dir = Avoid(to.normalized); speed = 5.5f; }
                Face(to, dt);
            }
            else if (shelter != null)
            {
                Vector3 goal;
                if (here != null) goal = shelter.inside;
                else
                {
                    if ((shelter.doorOut - transform.position).magnitude < 1.5f) passedDoor = true;
                    goal = passedDoor ? shelter.inside : shelter.doorOut;
                }
                Vector3 g = goal - transform.position;
                g.y = 0f;
                if (g.magnitude > 1.8f)
                {
                    dir = Avoid(g.normalized);
                    speed = 7.2f;
                    Face(g, dt);
                }
            }
        }
        else
        {
            shelter = null;
            passedDoor = false;

            float detect = night ? detectNight : detectDay;
            if (aggro) detect = Mathf.Max(detect, 40f);
            chase = !gm.gameOver && dist < detect;

            if (chase)
            {
                if (dist > attackRange - 0.5f)
                {
                    dir = Avoid(to.normalized);
                    speed = night ? speedNight : speedDay;
                }
                Face(to, dt);
            }
            else
            {
                wanderTimer -= dt;
                if (wanderTimer <= 0f)
                {
                    wanderTimer = Random.Range(2f, 5f);
                    Vector2 r = Random.insideUnitCircle;
                    wanderDir = Random.value < 0.4f ? Vector3.zero : new Vector3(r.x, 0f, r.y).normalized;
                }
                dir = wanderDir;
                speed = 0.9f;
                if (dir.sqrMagnitude > 0.01f) Face(dir, dt);
            }
        }

        // the purple UV light: slide along its edge, never step in
        if (World.SafeRadius > 0f && dir.sqrMagnitude > 0.01f)
        {
            Vector3 ahead = transform.position + dir * Mathf.Max(speed, 1f) * 0.5f;
            if (World.InSafeZone(ahead))
            {
                Vector3 rad = transform.position - World.NearestSafe(transform.position);
                rad.y = 0f;
                rad.Normalize();
                float inward = Vector3.Dot(dir, -rad);
                if (inward > 0f) dir += rad * inward;
            }
        }

        // voice
        moanTimer -= dt;
        if (moanTimer <= 0f)
        {
            moanTimer = Random.Range(4f, 9f);
            if (dist < 45f && voice != null && !voice.isPlaying)
            {
                AudioClip[] set = Sfx.Walker;
                if (type == ZType.Brute) set = Sfx.Brute;
                else if (type == ZType.Runner) set = Sfx.Runner;
                else if (type == ZType.Volatile) set = Sfx.Screech;
                if (set != null && set.Length > 0)
                {
                    voice.clip = set[Random.Range(0, set.Length)];
                    voice.pitch = Random.Range(0.9f, 1.1f);
                    voice.Play();
                }
            }
        }

        // gravity + knockback
        if (cc.isGrounded && velY < 0f) velY = -1f;
        velY -= 20f * dt;
        knock = Vector3.Lerp(knock, Vector3.zero, 8f * dt);
        cc.Move((dir * speed + knock + Vector3.up * velY) * dt);

        // pushed out if it ended up inside the UV light (spawn or knockback)
        if (World.InSafeZone(transform.position))
        {
            Vector3 o = transform.position - World.NearestSafe(transform.position);
            o.y = 0f;
            cc.Move(o.normalized * 9f * dt);
        }

        // attack
        attackCd -= dt;
        if (chase && dist < attackRange && dy < 1.8f && attackCd <= 0f && !World.InSafeZone(player.transform.position))
        {
            attackCd = attackDelay;
            animT = -1f;   // lunge animation
            player.TakeDamage(damage);
            Sfx.Play3D(Sfx.Hit, transform.position, 0.6f, type == ZType.Brute ? 0.6f : 1f);
        }

        // simple animation
        float rate = isVolatile || type == ZType.Runner ? 14f : (type == ZType.Brute ? 4f : 6f);
        float sway = Mathf.Sin(Time.time * rate + GetInstanceID());
        // attack: arms rise, slam down, the body lunges forward and recovers
        float lunge = 0f;
        if (animT < 0f)
        {
            float ap = 1f + animT;                                   // 0 -> 1 during the attack
            if (ap < 0.2f) lunge = -ap / 0.2f;                       // raise
            else if (ap < 0.45f) lunge = Mathf.Lerp(-1f, 1f, Mathf.SmoothStep(0f, 1f, (ap - 0.2f) / 0.25f));   // slam
            else lunge = 1f - Mathf.SmoothStep(0f, 1f, (ap - 0.45f) / 0.55f);   // recover
            animT += dt * 3f;
        }
        else animT = 0f;
        float lean = Mathf.Max(lunge, 0f);
        float armAngle = -80f + sway * 10f + lunge * 40f;
        armL.localRotation = Quaternion.Euler(armAngle, 0f, 0f);
        armR.localRotation = Quaternion.Euler(armAngle + 5f, 0f, 0f);
        // legs swing while walking, volatiles run hunched forward
        walkT += dt * speed * 2.2f;
        float legSwing = speed > 0.1f ? Mathf.Sin(walkT) * (isVolatile || type == ZType.Runner ? 45f : 28f) : 0f;
        legL.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
        legR.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
        visual.localRotation = Quaternion.Euler((isVolatile ? 14f : (type == ZType.Runner ? 10f : 4f)) + lean * 16f - Mathf.Max(-lunge, 0f) * 6f, 0f, speed > 0.1f ? sway * 4f : 0f);
        visual.localPosition = new Vector3(0f, 0f, lean * 0.28f);
    }

    public void Alert() { aggro = true; }

    void Face(Vector3 v, float dt)
    {
        v.y = 0f;
        if (v.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v.normalized), 6f * dt);
    }

    // sidestep obstacles (cars, crates, buildings)
    float nextAvoidCheck;
    bool blockedAhead;

    Vector3 Avoid(Vector3 dir)
    {
        // the obstacle test runs 8 times a second (random phase per zombie), not every frame
        if (Time.time >= nextAvoidCheck)
        {
            nextAvoidCheck = Time.time + 0.12f + Random.value * 0.02f;
            blockedAhead = false;
            Vector3 origin = transform.position + Vector3.up * 0.8f;
            RaycastHit hit;
            if (Physics.SphereCast(origin, 0.3f, dir, out hit, 1.8f))
            {
                bool other = hit.collider.GetComponentInParent<Zombie>() != null ||
                             hit.collider.GetComponentInParent<Player>() != null;
                blockedAhead = !other;
            }
        }
        if (blockedAhead)
        {
            Vector3 side = Vector3.Cross(Vector3.up, dir) * sideSign;
            return (dir * 0.2f + side).normalized;
        }
        return dir;
    }

    void UpdateFlash(float dt)
    {
        if (flash <= 0f) return;
        flash -= dt;
        float k = Mathf.Clamp01(flash / 0.15f);
        for (int i = 0; i < rends.Length; i++)
            rends[i].material.color = Color.Lerp(baseColors[i], Color.white, k);
    }

    public void TakeDamage(float d, Vector3 knockDir, bool counts, float knockForce = 6f)
    {
        if (dead) return;
        hp -= d;
        flash = 0.15f;
        if (counts)
        {
            aggro = true;
            if (knockDir.sqrMagnitude > 0.001f)
            {
                knockDir.y = 0f;
                knock = knockDir.normalized * knockForce * knockResist;
            }
        }
        if (hp <= 0f) Die(counts);
    }

    void Die(bool counts)
    {
        dead = true;
        cc.enabled = false;
        if (counts)
        {
            GameManager.Instance.kills++;
            Pickup.Drop(transform.position, isVolatile || type == ZType.Brute);
            Effects.Pool(transform.position);
        }
        Sfx.Play3D(Sfx.Death, transform.position, 0.8f, type == ZType.Brute ? 0.7f : (type == ZType.Runner ? 1.3f : 1f));
    }
}
