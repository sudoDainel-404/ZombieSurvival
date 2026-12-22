using UnityEngine;

// Makes the ruined city prettier and more dangerous: trees, bushes, tall grass, flowers, vines on walls,
// barbed wire fences and coils, sandbag nests, concrete barriers, tires, burning barrels, pallets and carts.
public static class Scenery
{
    static Transform sc;

    static readonly Color[] leafColors =
    {
        new Color(0.14f, 0.3f, 0.1f), new Color(0.19f, 0.36f, 0.12f), new Color(0.24f, 0.4f, 0.14f), new Color(0.45f, 0.36f, 0.1f)   // the last one: autumn
    };
    static readonly Color[] grassColors =
    {
        new Color(0.25f, 0.38f, 0.13f), new Color(0.33f, 0.45f, 0.16f), new Color(0.4f, 0.4f, 0.17f)
    };
    static readonly Color[] flowerColors =
    {
        new Color(0.9f, 0.85f, 0.25f), new Color(0.85f, 0.85f, 0.88f), new Color(0.75f, 0.25f, 0.5f), new Color(0.5f, 0.4f, 0.85f)
    };

    public static void Build(Transform root)
    {
        sc = new GameObject("Scenery").transform;
        sc.SetParent(root, false);

        for (int i = 0; i < 40; i++) Tree(false);
        for (int i = 0; i < 12; i++) Tree(true);
        for (int i = 0; i < 60; i++) Bush();
        for (int i = 0; i < 90; i++) GrassPatch();
        RoadsideWeeds();
        BuildingGreenery();

        for (int i = 0; i < 12; i++) Fence();
        for (int i = 0; i < 16; i++) Coil();
        for (int i = 0; i < 7; i++) SandbagNest();
        for (int i = 0; i < 10; i++) Jersey();
        for (int i = 0; i < 12; i++) TireStack();
        for (int i = 0; i < 8; i++) BurnBarrel();
        for (int i = 0; i < 10; i++) Pallets();
        for (int i = 0; i < 6; i++) Cart();
        for (int i = 0; i < 5; i++) CrossBarricade();
    }

    // ------------------------------------------------------------------ placement
    // a free spot in the city (off the roads, out of buildings and the UV zones)
    static bool Spot(out Vector3 p, float margin)
    {
        for (int t = 0; t < 40; t++)
        {
            p = new Vector3(Random.Range(-World.Half + 3f, World.Half - 3f), 0f, Random.Range(-World.Half + 3f, World.Half - 3f));
            if (Mathf.Abs(p.x) < 7f || Mathf.Abs(p.z) < 7f) continue;
            if (World.IsBlocked(p, margin) || World.InSafeZone(p)) continue;
            return true;
        }
        p = Vector3.zero;
        return false;
    }

    static T Pick<T>(T[] a) { return a[Random.Range(0, a.Length)]; }

    // ------------------------------------------------------------------ plants
    static void Tree(bool dead)
    {
        Vector3 p;
        if (!Spot(out p, 2.2f)) return;
        float h = Random.Range(3.2f, 5.5f);
        Transform t = new GameObject(dead ? "DeadTree" : "Tree").transform;
        t.SetParent(sc, false);
        t.position = p;
        t.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        Color bark = dead ? new Color(0.28f, 0.24f, 0.2f) : new Color(0.3f, 0.2f, 0.12f);
        World.AddBlock(p.x, p.z, 1.4f, 1.4f);
        GameObject trunk = Util.Prim(PrimitiveType.Cylinder, "Trunk", t, new Vector3(0f, h / 2f, 0f), new Vector3(0.5f, h / 2f, 0.5f), bark, true);
        trunk.transform.localScale = new Vector3(dead ? 0.38f : 0.5f, h / 2f, dead ? 0.38f : 0.5f);

        if (dead)
        {
            // bare branches
            for (int i = 0; i < 5; i++)
            {
                float yy = h * Random.Range(0.55f, 0.95f);
                float len = Random.Range(1.2f, 2.2f);
                GameObject br = Util.SharedPrim(PrimitiveType.Cube, "Branch", t, new Vector3(0f, yy, 0f), new Vector3(0.1f, 0.1f, len), bark, false);
                br.transform.localRotation = Quaternion.Euler(Random.Range(-55f, -20f), i * 72f + Random.Range(-15f, 15f), 0f);
                br.transform.localPosition += t.InverseTransformDirection(br.transform.forward) * len * 0.4f;
            }
            return;
        }
        Color leaf = Pick(leafColors);
        Util.SharedPrim(PrimitiveType.Sphere, "Leaves", t, new Vector3(0f, h + 0.7f, 0f), new Vector3(3.6f, 3.0f, 3.6f), leaf, false);
        Util.SharedPrim(PrimitiveType.Sphere, "Leaves", t, new Vector3(1.0f, h - 0.1f, 0.5f), new Vector3(2.6f, 2.2f, 2.6f), leaf, false);
        Util.SharedPrim(PrimitiveType.Sphere, "Leaves", t, new Vector3(-0.9f, h + 0.1f, -0.6f), new Vector3(2.8f, 2.3f, 2.8f), leaf, false);
        // roots
        Util.SharedPrim(PrimitiveType.Cube, "Root", t, new Vector3(0.35f, 0.1f, 0f), new Vector3(0.7f, 0.2f, 0.18f), bark, false);
        Util.SharedPrim(PrimitiveType.Cube, "Root", t, new Vector3(-0.2f, 0.1f, 0.3f), new Vector3(0.18f, 0.2f, 0.6f), bark, false);
    }

    static void Bush()
    {
        Vector3 p;
        if (!Spot(out p, 1.0f)) return;
        Color c = Pick(leafColors);
        int n = Random.Range(2, 4);
        for (int i = 0; i < n; i++)
        {
            float s = Random.Range(0.9f, 1.5f);
            Util.SharedPrim(PrimitiveType.Sphere, "Bush", sc, p + new Vector3(Random.Range(-0.5f, 0.5f), s * 0.3f, Random.Range(-0.5f, 0.5f)), new Vector3(s, s * 0.75f, s), c * 0.9f, false);
        }
    }

    static void GrassPatch()
    {
        Vector3 p;
        if (!Spot(out p, 0.5f)) return;
        int n = Random.Range(2, 5);
        for (int i = 0; i < n; i++)
            Tuft(p + new Vector3(Random.Range(-1.2f, 1.2f), 0f, Random.Range(-1.2f, 1.2f)), Random.value < 0.25f);
    }

    // one clump of grass blades (sometimes with a flower)
    static void Tuft(Vector3 p, bool flower)
    {
        Color c = Pick(grassColors);
        float hgt = Random.Range(0.35f, 0.8f);
        for (int i = 0; i < 4; i++)
        {
            GameObject blade = Util.SharedPrim(PrimitiveType.Cube, "Grass", sc, p + new Vector3(Random.Range(-0.12f, 0.12f), hgt / 2f, Random.Range(-0.12f, 0.12f)),
                                               new Vector3(0.05f, hgt * Random.Range(0.8f, 1.2f), 0.02f), c, false);
            blade.transform.rotation = Quaternion.Euler(Random.Range(-14f, 14f), Random.Range(0f, 180f), Random.Range(-14f, 14f));
        }
        if (flower)
            Util.SharedPrim(PrimitiveType.Sphere, "Flower", sc, p + new Vector3(0f, hgt + 0.02f, 0f), new Vector3(0.12f, 0.1f, 0.12f), Pick(flowerColors), false);
    }

    // weeds pushing up along the edges of the roads
    static void RoadsideWeeds()
    {
        for (int i = 0; i < 36; i++)
        {
            float a = Random.Range(-World.Half + 4f, World.Half - 4f);
            float edge = (Random.value < 0.5f ? -1f : 1f) * Random.Range(4.9f, 5.6f);
            Vector3 p = Random.value < 0.5f ? new Vector3(a, 0f, edge) : new Vector3(edge, 0f, a);
            if (Mathf.Abs(a) < 8f || World.IsBlocked(p, 0.4f)) continue;
            Tuft(p, Random.value < 0.2f);
        }
    }

    // vines on some walls and weeds at the foot of the buildings
    static void BuildingGreenery()
    {
        foreach (World.BuildingInfo b in World.Buildings)
        {
            if (b.safe) continue;
            Rect r = b.rect;
            float t = 0.4f;
            for (int k = 0; k < 2; k++)
                Tuft(new Vector3(Random.Range(r.xMin, r.xMax), 0f, r.yMin - t - 0.5f + Random.Range(-0.3f, 0.3f)), Random.value < 0.3f);

            if (Random.value < 0.6f)
            {
                bool west = Random.value < 0.5f;
                float vh = Mathf.Min(b.height - 0.5f, Random.Range(2.5f, 6f));
                float along = west ? Random.Range(r.yMin + 1f, r.yMax - 1f) : Random.Range(r.xMin + 1f, r.xMax - 1f);
                Vine(west ? new Vector3(r.xMin - t - 0.04f, 0f, along) : new Vector3(along, 0f, r.yMax + t + 0.04f),
                     west ? Vector3.left : Vector3.forward, vh);
            }
        }
    }

    // strands and leaves climbing a wall; out = direction the wall faces
    static void Vine(Vector3 basePos, Vector3 outward, float height)
    {
        Color stem = new Color(0.12f, 0.2f, 0.08f);
        Vector3 side = Vector3.Cross(Vector3.up, outward);
        for (int s = -1; s <= 1; s++)
        {
            float hh = height * Random.Range(0.6f, 1f);
            Vector3 root = basePos + side * (s * 0.35f);
            GameObject v = Util.SharedPrim(PrimitiveType.Cube, "Vine", sc, root + Vector3.up * hh / 2f, new Vector3(0.05f, hh, 0.05f), stem, false);
            v.transform.rotation = Quaternion.LookRotation(outward);
            for (float y = 0.4f; y < hh; y += Random.Range(0.35f, 0.6f))
            {
                float sz = Random.Range(0.22f, 0.4f);
                GameObject leaf = Util.SharedPrim(PrimitiveType.Sphere, "VineLeaf", sc, root + Vector3.up * y + side * Random.Range(-0.15f, 0.15f) + outward * 0.03f,
                                                  new Vector3(sz, sz * 0.8f, 0.06f), Pick(leafColors), false);
                leaf.transform.rotation = Quaternion.LookRotation(outward) * Quaternion.Euler(0f, 0f, Random.Range(0f, 180f));
            }
        }
    }

    // ------------------------------------------------------------------ barbed wire
    static readonly Color wire = new Color(0.55f, 0.55f, 0.58f);
    static readonly Color postColor = new Color(0.2f, 0.17f, 0.14f);

    static void Fence()
    {
        Vector3 c;
        if (!Spot(out c, 2f)) return;
        float len = Random.Range(7f, 13f);
        float yaw = Random.value < 0.5f ? 0f : 90f;
        if (Random.value < 0.25f) yaw = 45f;
        Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Vector3 a = c - dir * len / 2f, b = c + dir * len / 2f;
        // all points must be free
        for (int i = 0; i <= 4; i++)
        {
            Vector3 q = Vector3.Lerp(a, b, i / 4f);
            if (World.IsBlocked(q, 1.2f) || World.InSafeZone(q) || Mathf.Abs(q.x) < 6.5f || Mathf.Abs(q.z) < 6.5f) return;
        }
        // two sections with a gap so there is a way through (or climb over)
        Vector3 gapA = Vector3.Lerp(a, b, 0.45f), gapB = Vector3.Lerp(a, b, 0.55f);
        FenceSection(a, gapA);
        FenceSection(gapB, b);
        if (Random.value < 0.6f) CoilAt(gapA + dir * 0.6f, yaw);
    }

    static void FenceSection(Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        float len = d.magnitude;
        if (len < 1f) return;
        d /= len;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);

        int posts = Mathf.CeilToInt(len / 2.4f) + 1;
        for (int i = 0; i < posts; i++)
        {
            Vector3 p = a + d * (len * i / (posts - 1));
            World.AddBlock(p.x, p.z, 1.4f, 1.4f);
            Util.SharedPrim(PrimitiveType.Cube, "Post", sc, p + Vector3.up * 0.85f, new Vector3(0.1f, 1.7f, 0.1f), postColor, false);
            // slanted top bracket
            GameObject br = Util.SharedPrim(PrimitiveType.Cube, "Bracket", sc, p + Vector3.up * 1.75f, new Vector3(0.05f, 0.05f, 0.5f), postColor, false);
            br.transform.rotation = rot * Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-35f, 0f, 0f);
        }
        float[] ys = { 0.35f, 0.7f, 1.05f, 1.4f, 1.72f };
        foreach (float y in ys)
        {
            GameObject w = Util.SharedPrim(PrimitiveType.Cube, "Wire", sc, a + d * len / 2f + Vector3.up * y, new Vector3(0.018f, 0.018f, len), wire, false);
            w.transform.rotation = rot;
            if (y > 1f)   // barbs on the top strands
                for (float s = 0.3f; s < len; s += 0.55f)
                {
                    GameObject barb = Util.SharedPrim(PrimitiveType.Cube, "Barb", sc, a + d * s + Vector3.up * y, new Vector3(0.07f, 0.07f, 0.012f), wire, false);
                    barb.transform.rotation = rot * Quaternion.Euler(0f, 0f, 45f);
                }
        }
        // solid, climbable (1.6 m) barrier
        GameObject col = Util.Prim(PrimitiveType.Cube, "FenceBody", sc, a + d * len / 2f + Vector3.up * 0.8f, new Vector3(0.15f, 1.6f, len), Color.white, true);
        col.transform.rotation = rot;
        col.GetComponent<Renderer>().enabled = false;
    }

    static void Coil()
    {
        Vector3 p;
        if (!Spot(out p, 1.2f)) return;
        CoilAt(p, Random.Range(0f, 180f));
    }

    // a stack of razor-wire rolls on the ground; walking through it hurts and slows you down
    static void CoilAt(Vector3 p, float yaw)
    {
        World.AddBlock(p.x, p.z, 3.4f, 3.4f);
        Transform t = new GameObject("WireCoils").transform;
        t.SetParent(sc, false);
        t.position = p;
        t.rotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3[] spots = { new Vector3(-0.5f, 0.45f, 0f), new Vector3(0.5f, 0.45f, 0f), new Vector3(0f, 1.2f, 0f) };
        for (int s = 0; s < spots.Length; s++)
        {
            GameObject roll = Util.SharedPrim(PrimitiveType.Cylinder, "Roll", t, spots[s], new Vector3(0.9f, 1.0f, 0.9f), new Color(0.3f, 0.3f, 0.32f), false);
            roll.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // the roll lies along the z axis
            for (int r = 0; r < 6; r++)
            {
                GameObject ring = Util.SharedPrim(PrimitiveType.Cylinder, "Ring", t, spots[s] + new Vector3(0f, 0f, -0.9f + r * 0.36f), new Vector3(0.96f, 0.012f, 0.96f), wire, false);
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            for (int k = 0; k < 8; k++)
            {
                GameObject barb = Util.SharedPrim(PrimitiveType.Cube, "Barb", t, spots[s] + new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(-0.1f, 0.45f), Random.Range(-0.9f, 0.9f)), new Vector3(0.08f, 0.08f, 0.012f), wire, false);
                barb.transform.localRotation = Random.rotation;
            }
        }
        BarbedHazard h = t.gameObject.AddComponent<BarbedHazard>();
        h.half = new Vector3(1.25f, 0f, 1.0f);
    }

    // ------------------------------------------------------------------ barricades and junk
    static void SandbagNest()
    {
        Vector3 c;
        if (!Spot(out c, 2.5f)) return;
        float yaw = Random.Range(0f, 360f);
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        World.AddBlock(c.x, c.z, 6.5f, 6.5f);
        Transform t = new GameObject("Sandbags").transform;
        t.SetParent(sc, false);
        t.position = c;
        t.rotation = rot;
        Color[] tans = { new Color(0.62f, 0.55f, 0.36f), new Color(0.55f, 0.5f, 0.34f), new Color(0.5f, 0.46f, 0.32f) };
        // a back wall and two short side walls: a firing position
        Wall(t, new Vector3(0f, 0f, 0f), 0f, 5f, tans);
        Wall(t, new Vector3(-2.3f, 0f, 1.2f), 90f, 2.4f, tans);
        Wall(t, new Vector3(2.3f, 0f, 1.2f), 90f, 2.4f, tans);
        // an ammo crate and a dead soldier behind the wall
        Util.Prim(PrimitiveType.Cube, "AmmoCrate", t, new Vector3(1.0f, 0.25f, 1.4f), new Vector3(0.7f, 0.5f, 0.4f), new Color(0.25f, 0.3f, 0.18f), true);
        if (Random.value < 0.6f) Details.Corpse(t, c + rot * new Vector3(-0.5f, 0.02f, 1.3f), yaw + 100f);
    }

    static void Wall(Transform t, Vector3 local, float yawLocal, float len, Color[] tans)
    {
        Transform w = new GameObject("SandWall").transform;
        w.SetParent(t, false);
        w.localPosition = local;
        w.localRotation = Quaternion.Euler(0f, yawLocal, 0f);
        for (int layer = 0; layer < 3; layer++)
        {
            float off = (layer % 2) * 0.35f;
            for (float x = -len / 2f + off + 0.35f; x < len / 2f - 0.2f; x += 0.7f)
                Util.SharedPrim(PrimitiveType.Sphere, "Bag", w, new Vector3(x, 0.15f + layer * 0.28f, 0f), new Vector3(0.72f, 0.3f, 0.44f), tans[(layer + Mathf.RoundToInt(x * 3f) + 9) % 3], false);
        }
        GameObject col = Util.Prim(PrimitiveType.Cube, "SandBody", w, new Vector3(0f, 0.45f, 0f), new Vector3(len, 0.9f, 0.5f), Color.white, true);
        col.GetComponent<Renderer>().enabled = false;   // climbable, 0.9 m
    }

    static void Jersey()
    {
        Vector3 c;
        if (!Spot(out c, 1.5f)) return;
        float yaw = Random.Range(0f, 180f);
        int n = Random.Range(1, 4);
        for (int i = 0; i < n; i++)
        {
            Vector3 p = c + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, i * 2.7f);
            if (World.IsBlocked(p, 0.6f)) continue;
            Transform t = new GameObject("JerseyBarrier").transform;
            t.SetParent(sc, false);
            t.position = p;
            t.rotation = Quaternion.Euler(0f, yaw + 90f, 0f);
            Color conc = new Color(0.55f, 0.55f, 0.52f);
            Util.SharedPrim(PrimitiveType.Cube, "Base", t, new Vector3(0f, 0.2f, 0f), new Vector3(0.8f, 0.4f, 2.4f), conc, false);
            GameObject jbody = Util.Prim(PrimitiveType.Cube, "JerseyBody", t, new Vector3(0f, 0.475f, 0f), new Vector3(0.7f, 0.95f, 2.4f), Color.white, true);
            jbody.GetComponent<Renderer>().enabled = false;
            World.AddBlock(p.x, p.z, 3f, 3f);
            Util.SharedPrim(PrimitiveType.Cube, "Top", t, new Vector3(0f, 0.65f, 0f), new Vector3(0.45f, 0.5f, 2.4f), conc * 0.95f, false);
            Util.SharedPrim(PrimitiveType.Cube, "Stripe", t, new Vector3(0f, 0.5f, 1.21f), new Vector3(0.6f, 0.2f, 0.02f), new Color(0.8f, 0.45f, 0.1f), false);
        }
    }

    static void TireStack()
    {
        Vector3 c;
        if (!Spot(out c, 1.0f)) return;
        int n = Random.Range(2, 5);
        World.AddBlock(c.x, c.z, 1.6f, 1.6f);
        for (int i = 0; i < n; i++)
        {
            Transform t = new GameObject("Tire").transform;
            t.SetParent(sc, false);
            t.position = c + new Vector3(Random.Range(-0.06f, 0.06f), 0f, Random.Range(-0.06f, 0.06f));
            Util.SharedPrim(PrimitiveType.Cylinder, "Tire", t, new Vector3(0f, 0.12f + i * 0.24f, 0f), new Vector3(0.85f, 0.12f, 0.85f), new Color(0.05f, 0.05f, 0.055f), false);
            Util.SharedPrim(PrimitiveType.Cylinder, "Rim", t, new Vector3(0f, 0.12f + i * 0.24f + 0.02f, 0f), new Vector3(0.45f, 0.12f, 0.45f), new Color(0.12f, 0.12f, 0.13f), false);
        }
        GameObject col = Util.Prim(PrimitiveType.Cylinder, "TireBody", sc, c + new Vector3(0f, n * 0.12f, 0f), new Vector3(0.85f, n * 0.12f, 0.85f), Color.white, true);
        col.GetComponent<Renderer>().enabled = false;
    }

    static void BurnBarrel()
    {
        Vector3 c;
        if (!Spot(out c, 1.5f)) return;
        World.AddBlock(c.x, c.z, 1.8f, 1.8f);
        Transform t = new GameObject("BurnBarrel").transform;
        t.SetParent(sc, false);
        t.position = c;
        Util.Prim(PrimitiveType.Cylinder, "Barrel", t, new Vector3(0f, 0.55f, 0f), new Vector3(0.7f, 0.55f, 0.7f), new Color(0.3f, 0.14f, 0.1f), true);
        Util.SharedPrim(PrimitiveType.Cylinder, "Rim", t, new Vector3(0f, 1.08f, 0f), new Vector3(0.74f, 0.03f, 0.74f), new Color(0.12f, 0.1f, 0.09f), false);
        GameObject f1 = Util.GlowPrim(PrimitiveType.Sphere, "Flame", t, new Vector3(0f, 1.3f, 0f), new Vector3(0.45f, 0.6f, 0.45f), new Color(1f, 0.5f, 0.1f));
        GameObject f2 = Util.GlowPrim(PrimitiveType.Sphere, "FlameCore", t, new Vector3(0f, 1.25f, 0f), new Vector3(0.25f, 0.4f, 0.25f), new Color(1f, 0.85f, 0.35f));
        GameObject lg = new GameObject("FireLight");
        lg.transform.SetParent(t, false);
        lg.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        Light l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.6f, 0.25f);
        l.range = 10f;
        l.intensity = 1.8f;
        l.shadows = LightShadows.None;
        FireFlicker ff = t.gameObject.AddComponent<FireFlicker>();
        ff.flameA = f1.transform;
        ff.flameB = f2.transform;
        ff.fireLight = l;
    }

    static void Pallets()
    {
        Vector3 c;
        if (!Spot(out c, 1.2f)) return;
        int n = Random.Range(1, 4);
        float yaw = Random.Range(0f, 180f);
        World.AddBlock(c.x, c.z, 1.8f, 1.8f);
        Transform t = new GameObject("Pallets").transform;
        t.SetParent(sc, false);
        t.position = c;
        t.rotation = Quaternion.Euler(0f, yaw, 0f);
        Color wood = new Color(0.42f, 0.31f, 0.18f);
        for (int i = 0; i < n; i++)
        {
            float y = i * 0.16f;
            Util.SharedPrim(PrimitiveType.Cube, "Deck", t, new Vector3(0f, y + 0.12f, 0f), new Vector3(1.2f, 0.03f, 1.0f), wood, false);
            for (int s = -1; s <= 1; s++)
                Util.SharedPrim(PrimitiveType.Cube, "Beam", t, new Vector3(s * 0.5f, y + 0.05f, 0f), new Vector3(0.1f, 0.08f, 1.0f), wood * 0.85f, false);
        }
        GameObject col = Util.Prim(PrimitiveType.Cube, "PalletBody", t, new Vector3(0f, n * 0.08f + 0.04f, 0f), new Vector3(1.2f, n * 0.16f, 1.0f), Color.white, true);
        col.GetComponent<Renderer>().enabled = false;
    }

    static void Cart()
    {
        Vector3 c;
        if (!Spot(out c, 1.0f)) return;
        World.AddBlock(c.x, c.z, 1.6f, 1.6f);
        Transform t = new GameObject("ShoppingCart").transform;
        t.SetParent(sc, false);
        t.position = c;
        t.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), Random.value < 0.4f ? 80f : 0f);   // some are tipped over
        Color metal = new Color(0.55f, 0.56f, 0.6f);
        Util.SharedPrim(PrimitiveType.Cube, "Floor", t, new Vector3(0f, 0.4f, 0f), new Vector3(0.55f, 0.03f, 0.9f), metal, false);
        for (int s = -1; s <= 1; s += 2)
        {
            Util.SharedPrim(PrimitiveType.Cube, "Side", t, new Vector3(s * 0.27f, 0.65f, 0f), new Vector3(0.03f, 0.5f, 0.9f), metal * 0.8f, false);
            Util.SharedPrim(PrimitiveType.Cube, "Wheel", t, new Vector3(s * 0.22f, 0.1f, 0.35f), new Vector3(0.08f, 0.2f, 0.2f), new Color(0.06f, 0.06f, 0.07f), false);
            Util.SharedPrim(PrimitiveType.Cube, "Wheel", t, new Vector3(s * 0.22f, 0.1f, -0.35f), new Vector3(0.08f, 0.2f, 0.2f), new Color(0.06f, 0.06f, 0.07f), false);
        }
        Util.SharedPrim(PrimitiveType.Cube, "Back", t, new Vector3(0f, 0.65f, -0.45f), new Vector3(0.55f, 0.5f, 0.03f), metal * 0.8f, false);
        Util.SharedPrim(PrimitiveType.Cube, "Handle", t, new Vector3(0f, 1.0f, -0.5f), new Vector3(0.55f, 0.04f, 0.04f), new Color(0.7f, 0.15f, 0.1f), false);
        GameObject col = Util.Prim(PrimitiveType.Cube, "CartBody", t, new Vector3(0f, 0.55f, 0f), new Vector3(0.6f, 0.9f, 1.0f), Color.white, true);
        col.GetComponent<Renderer>().enabled = false;
    }

    // two planks nailed in an X: an old road block
    static void CrossBarricade()
    {
        Vector3 c;
        if (!Spot(out c, 1.5f)) return;
        World.AddBlock(c.x, c.z, 3f, 2f);
        Transform t = new GameObject("WoodBarricade").transform;
        t.SetParent(sc, false);
        t.position = c;
        t.rotation = Quaternion.Euler(0f, Random.Range(0f, 180f), 0f);
        Color wood = new Color(0.4f, 0.28f, 0.16f);
        for (int s = -1; s <= 1; s += 2)
        {
            GameObject leg = Util.SharedPrim(PrimitiveType.Cube, "Leg", t, new Vector3(s * 1.0f, 0.55f, 0f), new Vector3(0.12f, 1.1f, 0.12f), wood, false);
        }
        for (int i = 0; i < 2; i++)
        {
            GameObject plank = Util.SharedPrim(PrimitiveType.Cube, "Plank", t, new Vector3(0f, 0.6f, 0f), new Vector3(2.5f, 0.18f, 0.05f), wood * 1.1f, false);
            plank.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 22f : -22f);
        }
        Util.SharedPrim(PrimitiveType.Cube, "Top", t, new Vector3(0f, 1.05f, 0f), new Vector3(2.4f, 0.14f, 0.05f), wood, false);
        GameObject col = Util.Prim(PrimitiveType.Cube, "BarricadeBody", t, new Vector3(0f, 0.55f, 0f), new Vector3(2.4f, 1.1f, 0.2f), Color.white, true);
        col.GetComponent<Renderer>().enabled = false;
    }
}

// Razor wire on the ground: hurts and slows the player while he walks through it. Jump over it to be safe.
public class BarbedHazard : MonoBehaviour
{
    public Vector3 half = new Vector3(1.2f, 0f, 1f);   // half size in x and z, local to this object
    float cd;

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.player == null || gm.gameOver) return;
        if ((gm.player.transform.position - transform.position).sqrMagnitude > 25f) return;   // far away
        Vector3 lp = transform.InverseTransformPoint(gm.player.transform.position);
        bool inside = Mathf.Abs(lp.x) < half.x && Mathf.Abs(lp.z) < half.z && lp.y < 1.0f && lp.y > -1f;
        cd -= Time.deltaTime;
        if (!inside) return;
        gm.player.slowT = 0.25f;
        if (cd <= 0f)
        {
            cd = 0.6f;
            gm.player.TakeDamage(4f);
            gm.ShowBanner("Barbed wire!");
        }
    }
}

// Flickering flame and light of a burning barrel.
public class FireFlicker : MonoBehaviour
{
    public Transform flameA, flameB;
    public Light fireLight;
    float seed;

    void Start() { seed = Random.value * 50f; }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.player != null &&
            (gm.player.transform.position - transform.position).sqrMagnitude > 6400f) return;   // > 80 m away
        float n = Mathf.PerlinNoise(Time.time * 6f, seed);
        if (fireLight != null) fireLight.intensity = 1.3f + n * 1.2f;
        if (flameA != null) flameA.localScale = new Vector3(0.4f + n * 0.12f, 0.5f + n * 0.3f, 0.4f + n * 0.12f);
        if (flameB != null) flameB.localScale = new Vector3(0.22f + n * 0.08f, 0.35f + n * 0.25f, 0.22f + n * 0.08f);
    }
}
