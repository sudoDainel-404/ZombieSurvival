using UnityEngine;

// Multi-storey buildings: floor slabs with a stairwell hole, ramps with steps between the
// floors (the flights alternate west / east), furniture, a light and a loot chest on every
// upper floor, and the ladder up to the roof hatch on the top floor.
public static class Storeys
{
    public const float FloorH = 3.5f;

    // walking height of floor k (0 = ground floor)
    public static float LevelY(int k)
    {
        return FloorH * k + 0.1f;
    }

    public static void Build(Transform b, float x, float z, float w, float d, int n, float t, Texture2D floorTex)
    {
        float run = Mathf.Min(6.5f, d - 4.8f);   // length of one flight
        float zs = z - d / 2f + 1.6f;            // the flights start near the front wall
        float fw = 1.5f;
        float westX = x - w / 2f + t + fw / 2f + 0.05f;
        float eastX = x + w / 2f - t - fw / 2f - 0.05f;
        Color cloth = new Color(0.25f, 0.18f, 0.12f);

        for (int k = 1; k < n; k++)
        {
            bool west = (k - 1) % 2 == 0;        // flight k-1 climbs from floor k-1 to floor k
            float fx = west ? westX : eastX;
            float slabY = FloorH * k;

            Slab(b, x, z, w, d, slabY, fx - fw / 2f, fx + fw / 2f, zs, zs + run, floorTex);
            Flight(b, fx, zs, run, LevelY(k - 1), FloorH, fw, west);
            Guard(b, fx, zs, run, slabY + 0.1f, fw, west);

            // floor number painted on the wall next to the top of the flight
            Util.Text("FLOOR " + (k + 1), b, new Vector3(west ? x - w / 2f + t + 0.03f : x + w / 2f - t - 0.03f, slabY + 1.9f, zs + run + 0.9f),
                      west ? Vector3.right : Vector3.left, 0.09f, new Color(0.9f, 0.85f, 0.6f));

            Level(b, x, z, w, d, t, LevelY(k), cloth);
        }

        // ladder from the top floor up to the roof hatch (north-east corner)
        float top = LevelY(n - 1);
        float lx = x + w / 2f - 0.55f, lz = z + d / 2f - 1.0f;
        Color rail = new Color(0.5f, 0.42f, 0.22f);
        float lh = FloorH * n - top;
        Util.SharedPrim(PrimitiveType.Cube, "InRail", b, new Vector3(lx, top + lh / 2f, lz - 0.3f), new Vector3(0.06f, lh, 0.06f), rail, false);
        Util.SharedPrim(PrimitiveType.Cube, "InRail", b, new Vector3(lx, top + lh / 2f, lz + 0.3f), new Vector3(0.06f, lh, 0.06f), rail, false);
        for (float ry = 0.4f; ry < lh - 0.1f; ry += 0.4f)
            Util.SharedPrim(PrimitiveType.Cube, "InRung", b, new Vector3(lx, top + ry, lz), new Vector3(0.05f, 0.05f, 0.62f), rail, false);
        Util.SharedPrim(PrimitiveType.Cube, "Opening", b, new Vector3(x + w / 2f - 1.0f, FloorH * n - 0.02f, lz), new Vector3(1.1f, 0.02f, 1.1f), new Color(0.01f, 0.01f, 0.01f), false);
    }

    // a floor slab with a rectangular hole (hx0..hx1, hz0..hz1) for the stairwell
    static void Slab(Transform b, float x, float z, float w, float d, float y, float hx0, float hx1, float hz0, float hz1, Texture2D tex)
    {
        float x0 = x - w / 2f + 0.1f, x1 = x + w / 2f - 0.1f;
        float z0 = z - d / 2f + 0.1f, z1 = z + d / 2f - 0.1f;
        SlabPiece(b, x0, hx0, z0, z1, y, tex);   // west of the hole
        SlabPiece(b, hx1, x1, z0, z1, y, tex);   // east of the hole
        SlabPiece(b, hx0, hx1, z0, hz0, y, tex); // in front of the hole
        SlabPiece(b, hx0, hx1, hz1, z1, y, tex); // behind the hole
    }

    static void SlabPiece(Transform b, float xa, float xb, float za, float zb, float y, Texture2D tex)
    {
        float sx = xb - xa, sz = zb - za;
        if (sx < 0.05f || sz < 0.05f) return;
        GameObject s = Util.Prim(PrimitiveType.Cube, "Slab", b, new Vector3((xa + xb) / 2f, y, (za + zb) / 2f), new Vector3(sx, 0.2f, sz), Color.white, true);
        Util.Texture(s, tex, Mathf.Max(1f, sx / 3f), Mathf.Max(1f, sz / 3f), 1.5f);
    }

    // one flight: an invisible ramp you walk on, drawn as solid steps, with a balustrade on the room side
    static void Flight(Transform b, float fx, float zs, float run, float y0, float rise, float fw, bool west)
    {
        float a = Mathf.Atan2(rise, run);
        float deg = a * Mathf.Rad2Deg;
        float len = Mathf.Sqrt(run * run + rise * rise);
        int steps = 16;
        float sh = rise / steps, sd = run / steps;
        float lift = sh * 0.5f;   // the walking surface runs through the middle of the treads
        Vector3 normal = new Vector3(0f, Mathf.Cos(a), -Mathf.Sin(a));
        Color wood = new Color(0.33f, 0.22f, 0.13f);

        Vector3 surfMid = new Vector3(fx, y0 + rise / 2f + lift, zs + run / 2f);
        GameObject ramp = Util.Prim(PrimitiveType.Cube, "StairRamp", b, surfMid - normal * 0.1f, new Vector3(fw, 0.2f, len), wood, true);
        ramp.transform.rotation = Quaternion.Euler(-deg, 0f, 0f);
        ramp.GetComponent<Renderer>().enabled = false;

        for (int i = 0; i < steps; i++)
        {
            float top = (i + 1) * sh;
            Util.SharedPrim(PrimitiveType.Cube, "Step", b, new Vector3(fx, y0 + top / 2f, zs + (i + 0.5f) * sd), new Vector3(fw, top, sd * 0.98f),
                            (i % 2 == 0) ? wood : wood * 0.85f, false);
        }

        // balustrade (solid) and hand rail on the room side
        float edge = west ? fx + fw / 2f - 0.03f : fx - fw / 2f + 0.03f;
        Vector3 pm = new Vector3(edge, surfMid.y, surfMid.z) + normal * 0.45f;
        GameObject panel = Util.Prim(PrimitiveType.Cube, "Balustrade", b, pm, new Vector3(0.06f, 0.9f, len), new Color(0.2f, 0.14f, 0.1f), true);
        panel.transform.rotation = Quaternion.Euler(-deg, 0f, 0f);
        GameObject hand = Util.SharedPrim(PrimitiveType.Cube, "HandRail", b, new Vector3(edge, surfMid.y, surfMid.z) + normal * 0.93f, new Vector3(0.1f, 0.06f, len), new Color(0.45f, 0.32f, 0.18f), false);
        hand.transform.rotation = Quaternion.Euler(-deg, 0f, 0f);
    }

    // railing around the stairwell hole on the upper floor (room side and front end; the back end is open)
    static void Guard(Transform b, float fx, float zs, float run, float floorTop, float fw, bool west)
    {
        float edge = west ? fx + fw / 2f : fx - fw / 2f;
        Color c = new Color(0.2f, 0.14f, 0.1f);
        Util.Prim(PrimitiveType.Cube, "HoleRail", b, new Vector3(edge, floorTop + 0.5f, zs + run / 2f), new Vector3(0.07f, 1.0f, run), c, true);
        Util.Prim(PrimitiveType.Cube, "HoleRail", b, new Vector3(fx, floorTop + 0.5f, zs), new Vector3(fw, 1.0f, 0.07f), c, true);
        Util.SharedPrim(PrimitiveType.Cube, "HoleCap", b, new Vector3(edge, floorTop + 1.0f, zs + run / 2f), new Vector3(0.12f, 0.06f, run), new Color(0.45f, 0.32f, 0.18f), false);
    }

    // furniture, a light and loot on one upper floor
    static void Level(Transform b, float x, float z, float w, float d, float t, float y0, Color cloth)
    {
        // room light
        GameObject lg = new GameObject("RoomLight");
        lg.transform.SetParent(b, false);
        lg.transform.position = new Vector3(x, y0 + 2.5f, z);
        Light rl = lg.AddComponent<Light>();
        rl.type = LightType.Point;
        rl.color = new Color(1f, 0.85f, 0.6f);
        rl.range = Mathf.Max(w, d) * 0.9f;
        rl.intensity = 1f;
        rl.shadows = LightShadows.None;
        World.InteriorLights.Add(rl);
        Util.SharedPrim(PrimitiveType.Sphere, "LampBulb", b, new Vector3(x, y0 + 2.7f, z), new Vector3(0.3f, 0.3f, 0.3f), new Color(1f, 0.9f, 0.65f), true);

        // loot chest and a shelf against the back wall
        LootChest.Create(b, new Vector3(x + Random.Range(-w / 5f, w / 5f), y0, z + d / 2f - t - 0.5f), 180f);
        Util.Prim(PrimitiveType.Cube, "Shelf", b, new Vector3(x - w * 0.3f, y0 + 1.0f, z + d / 2f - t - 0.3f), new Vector3(2.2f, 2.0f, 0.5f), new Color(0.24f, 0.16f, 0.1f), true);

        float cx = x + Random.Range(-w / 10f, w / 10f);
        float cz = z + Random.Range(-d / 10f, d / 10f);
        int theme = Random.Range(0, 3);
        if (theme == 0)          // office: two desks and chairs
        {
            for (int i = -1; i <= 1; i += 2)
            {
                Util.Prim(PrimitiveType.Cube, "Desk", b, new Vector3(cx + i * 1.1f, y0 + 0.4f, cz), new Vector3(1.4f, 0.8f, 0.8f), new Color(0.35f, 0.25f, 0.15f), true);
                GameObject chair = Util.SharedPrim(PrimitiveType.Cube, "Chair", b, new Vector3(cx + i * 1.1f, y0 + 0.3f, cz - 0.9f), new Vector3(0.5f, 0.1f, 0.5f), new Color(0.15f, 0.15f, 0.17f), false);
                chair.transform.rotation = Quaternion.Euler(0f, Random.Range(-30f, 30f), 0f);
                Util.SharedPrim(PrimitiveType.Cube, "Papers", b, new Vector3(cx + i * 1.1f, y0 + 0.82f, cz), new Vector3(0.5f, 0.02f, 0.4f), new Color(0.8f, 0.78f, 0.7f), false);
            }
            if (Random.value < 0.3f) Pickup.SpawnRandom(new Vector3(cx + 1.1f, y0 + 1.4f, cz), 0f);
        }
        else if (theme == 1)     // bedroom
        {
            Util.SharedPrim(PrimitiveType.Cube, "BedFrame", b, new Vector3(cx, y0 + 0.3f, cz), new Vector3(2.0f, 0.3f, 1.2f), new Color(0.2f, 0.14f, 0.1f), false);
            Util.SharedPrim(PrimitiveType.Cube, "Mattress", b, new Vector3(cx, y0 + 0.5f, cz), new Vector3(1.9f, 0.18f, 1.1f), cloth * 2f, false);
            Util.SharedPrim(PrimitiveType.Cube, "Pillow", b, new Vector3(cx - 0.8f, y0 + 0.64f, cz), new Vector3(0.4f, 0.12f, 0.8f), new Color(0.75f, 0.75f, 0.7f), false);
            Util.Prim(PrimitiveType.Cube, "Nightstand", b, new Vector3(cx, y0 + 0.3f, cz + 1.1f), new Vector3(0.6f, 0.6f, 0.5f), new Color(0.3f, 0.2f, 0.12f), true);
            if (Random.value < 0.3f) Pickup.SpawnRandom(new Vector3(cx, y0 + 1.0f, cz + 1.1f), 0f);
        }
        else                     // storeroom: crates and a barrel
        {
            for (int i = 0; i < 4; i++)
            {
                float s = Random.Range(0.7f, 1.1f);
                Vector3 p = new Vector3(cx + Random.Range(-1.4f, 1.4f), y0 + s / 2f, cz + Random.Range(-0.9f, 0.9f));
                GameObject crate = Util.Prim(PrimitiveType.Cube, "Crate", b, p, new Vector3(s, s, s), new Color(0.4f, 0.3f, 0.17f), true);
                crate.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 90f), 0f);
            }
            Util.Prim(PrimitiveType.Cylinder, "Barrel", b, new Vector3(cx + 1.6f, y0 + 0.6f, cz - 1.0f), new Vector3(0.7f, 0.5f, 0.7f), new Color(0.4f, 0.12f, 0.1f), true);
            if (Random.value < 0.25f)
                Pickup.Spawn(new Vector3(cx, y0 + 2.0f, cz), PickupKind.Weapon, 1, (WeaponType)Random.Range(1, Weapons.All.Length), 0f);
        }

        // dirt and an occasional body
        Util.SharedPrim(PrimitiveType.Cylinder, "Blood", b, new Vector3(x + Random.Range(-w / 4f, w / 4f), y0 + 0.015f, z + Random.Range(-d / 4f, d / 4f)), new Vector3(1.3f, 0.005f, 1.0f), new Color(0.25f, 0.02f, 0.02f), false);
        if (Random.value < 0.4f)
            Details.Corpse(b, new Vector3(x + Random.Range(-w / 5f, w / 5f), y0, z - d / 4f), Random.Range(0f, 360f));
    }
}
