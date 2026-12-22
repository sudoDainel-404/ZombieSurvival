using UnityEngine;

// Extra detail for buildings, streets and the ground: signs, props, furniture, bodies, weeds.
public static class Details
{
    static readonly string[] Shops =
        { "PHARMACY", "HOTEL", "BAR", "MARKET", "DINER", "CLINIC", "GARAGE", "BANK", "PAWN SHOP", "24H STORE" };
    static readonly string[] Scrawl =
        { "HELP", "DAY 47", "STAY OUT", "DEAD INSIDE", "RUN AT NIGHT", "NO EXIT", "THEY COME AT DUSK", "GOD HELP US" };

    static Color Pick(params Color[] c) { return c[Random.Range(0, c.Length)]; }

    // ------------------------------------------------------------------ building outside
    public static void Exterior(Transform b, float x, float z, float w, float d, float h, float dx, float gap)
    {
        Color trim = new Color(0.5f, 0.49f, 0.46f);
        Color dark = new Color(0.14f, 0.14f, 0.14f);

        // base plinth (back, east, west, and front left/right of the door)
        float py = 0.3f;
        Util.SharedPrim(PrimitiveType.Cube, "Plinth", b, new Vector3(x, py, z + d / 2f + 0.04f), new Vector3(w + 0.1f, 0.6f, 0.12f), dark, false);
        Util.SharedPrim(PrimitiveType.Cube, "Plinth", b, new Vector3(x + w / 2f + 0.04f, py, z), new Vector3(0.12f, 0.6f, d), dark, false);
        Util.SharedPrim(PrimitiveType.Cube, "Plinth", b, new Vector3(x - w / 2f - 0.04f, py, z), new Vector3(0.12f, 0.6f, d), dark, false);
        float fl = (dx - gap / 2f) - (x - w / 2f), fr = (x + w / 2f) - (dx + gap / 2f);
        Util.SharedPrim(PrimitiveType.Cube, "Plinth", b, new Vector3(x - w / 2f + fl / 2f, py, z - d / 2f - 0.04f), new Vector3(fl, 0.6f, 0.12f), dark, false);
        Util.SharedPrim(PrimitiveType.Cube, "Plinth", b, new Vector3(x + w / 2f - fr / 2f, py, z - d / 2f - 0.04f), new Vector3(fr, 0.6f, 0.12f), dark, false);

        // cornice under the roof and corner pilasters
        Util.SharedPrim(PrimitiveType.Cube, "Cornice", b, new Vector3(x, h - 0.15f, z - d / 2f - 0.12f), new Vector3(w + 0.5f, 0.3f, 0.3f), trim, false);
        Util.SharedPrim(PrimitiveType.Cube, "Cornice", b, new Vector3(x, h - 0.15f, z + d / 2f + 0.12f), new Vector3(w + 0.5f, 0.3f, 0.3f), trim, false);
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Util.SharedPrim(PrimitiveType.Cube, "Pilaster", b, new Vector3(x + sx * (w / 2f + 0.02f), h / 2f, z + sz * (d / 2f + 0.02f)), new Vector3(0.45f, h, 0.45f), trim * 0.9f, false);

        // door left ajar, awning and shop sign over the doorway
        float fz = z - d / 2f;
        GameObject door = Util.SharedPrim(PrimitiveType.Cube, "Door", b, new Vector3(dx - gap / 2f + 0.45f, 1.2f, fz + 0.35f), new Vector3(0.95f, 2.3f, 0.07f), new Color(0.25f, 0.16f, 0.1f), false);
        door.transform.rotation = Quaternion.Euler(0f, 62f, 0f);
        door.transform.position = new Vector3(dx - gap / 2f + 0.45f, 1.2f, fz + 0.45f);

        Color awning = Pick(new Color(0.55f, 0.12f, 0.1f), new Color(0.12f, 0.3f, 0.2f), new Color(0.15f, 0.2f, 0.4f), new Color(0.5f, 0.4f, 0.1f));
        GameObject aw = Util.SharedPrim(PrimitiveType.Cube, "Awning", b, new Vector3(dx, 2.85f, fz - 0.6f), new Vector3(gap + 1.2f, 0.06f, 1.3f), awning, false);
        aw.transform.rotation = Quaternion.Euler(14f, 0f, 0f);
        Util.SharedPrim(PrimitiveType.Cube, "SignBoard", b, new Vector3(dx, 3.35f, fz - 0.1f), new Vector3(gap + 1.6f, 0.6f, 0.1f), new Color(0.06f, 0.06f, 0.07f), false);
        Util.Text(Shops[Random.Range(0, Shops.Length)], b, new Vector3(dx, 3.35f, fz - 0.17f), Vector3.back, 0.075f, new Color(0.9f, 0.85f, 0.6f));

        // drain pipe
        Util.SharedPrim(PrimitiveType.Cylinder, "Pipe", b, new Vector3(x - w / 2f - 0.12f, h / 2f, z - d / 2f - 0.12f), new Vector3(0.12f, h / 2f, 0.12f), new Color(0.2f, 0.2f, 0.22f), false);

        // graffiti on the west wall
        if (Random.value < 0.7f)
        {
            Util.Text(Scrawl[Random.Range(0, Scrawl.Length)], b, new Vector3(x - w / 2f - 0.05f, Random.Range(1.6f, 2.6f), z + Random.Range(-d / 4f, d / 4f)),
                      Vector3.left, 0.11f, new Color(0.7f, 0.08f, 0.05f));
        }

        // faded poster on the back wall
        Util.SharedPrim(PrimitiveType.Cube, "Poster", b, new Vector3(x + Random.Range(-w / 3f, w / 3f), 2.2f, z + d / 2f + 0.06f), new Vector3(0.8f, 1.1f, 0.02f), Pick(new Color(0.65f, 0.6f, 0.45f), new Color(0.4f, 0.5f, 0.55f)), false);

        // ----- roof -----
        float rx = x + Random.Range(-w / 4f, w / 4f), rz = z + Random.Range(-d / 4f, d / 4f);
        if (Random.value < 0.55f)   // water tank on legs
        {
            Util.SharedPrim(PrimitiveType.Cylinder, "Tank", b, new Vector3(rx, h + 2.2f, rz), new Vector3(1.8f, 0.9f, 1.8f), new Color(0.3f, 0.2f, 0.14f), false);
            Util.SharedPrim(PrimitiveType.Cylinder, "TankLid", b, new Vector3(rx, h + 3.15f, rz), new Vector3(1.9f, 0.06f, 1.9f), new Color(0.15f, 0.15f, 0.15f), false);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f * Mathf.Deg2Rad;
                Util.SharedPrim(PrimitiveType.Cube, "TankLeg", b, new Vector3(rx + Mathf.Cos(a) * 0.7f, h + 0.65f, rz + Mathf.Sin(a) * 0.7f), new Vector3(0.1f, 1.3f, 0.1f), new Color(0.18f, 0.18f, 0.2f), false);
            }
        }
        else                         // chimney and antenna
        {
            Util.SharedPrim(PrimitiveType.Cube, "Chimney", b, new Vector3(rx, h + 1.0f, rz), new Vector3(0.9f, 2f, 0.9f), new Color(0.3f, 0.15f, 0.12f), false);
            Util.SharedPrim(PrimitiveType.Cylinder, "Antenna", b, new Vector3(rx + 2f, h + 1.6f, rz), new Vector3(0.05f, 1.6f, 0.05f), new Color(0.6f, 0.6f, 0.6f), false);
            Util.SharedPrim(PrimitiveType.Cube, "AntennaBar", b, new Vector3(rx + 2f, h + 2.4f, rz), new Vector3(0.05f, 0.05f, 1.0f), new Color(0.6f, 0.6f, 0.6f), false);
            Util.SharedPrim(PrimitiveType.Cube, "AntennaBar", b, new Vector3(rx + 2f, h + 2.9f, rz), new Vector3(0.05f, 0.05f, 0.7f), new Color(0.6f, 0.6f, 0.6f), false);
        }
        // roof hatch: a way down into the building (and a ladder up inside)
        float hx = x + w / 2f - 1.0f, hz = z + d / 2f - 1.0f;
        Util.SharedPrim(PrimitiveType.Cube, "HatchFrame", b, new Vector3(hx, h + 0.25f, hz), new Vector3(1.3f, 0.2f, 1.3f), new Color(0.2f, 0.2f, 0.21f), false);
        Util.SharedPrim(PrimitiveType.Cube, "Hatch", b, new Vector3(hx, h + 0.38f, hz), new Vector3(1.0f, 0.1f, 1.0f), new Color(0.3f, 0.22f, 0.1f), false);
        Util.SharedPrim(PrimitiveType.Cube, "HatchMark", b, new Vector3(hx, h + 0.45f, hz), new Vector3(0.25f, 0.04f, 0.25f), new Color(1f, 0.6f, 0.1f), true);
        World.Hatch ht = new World.Hatch();
        ht.roofPoint = new Vector3(hx, h + 0.16f, hz);
        ht.roofLand = new Vector3(x + w / 2f - 2.6f, h + 0.4f, z + d / 2f - 2.6f);
        ht.innerPoint = new Vector3(x + w / 2f - 1.0f, 0.1f, hz);
        ht.innerLand = new Vector3(x + w / 2f - 2.0f, 0.15f, hz - 1.0f);
        World.Hatches.Add(ht);

        // a reward for climbing up
        if (Random.value < 0.3f)
            Pickup.SpawnRandom(new Vector3(x + Random.Range(-w / 3f, w / 3f), h + 0.7f, z + Random.Range(-d / 3f, d / 3f)), 0f);
    }

    // items lying around the streets and lots
    public static void ScatterLoot()
    {
        int n = 0, tries = 0;
        while (n < 22 && tries++ < 400)
        {
            Vector3 p = new Vector3(Random.Range(-World.Half + 4f, World.Half - 4f), 0.5f, Random.Range(-World.Half + 4f, World.Half - 4f));
            if (p.magnitude < 6f || World.IsBlocked(p, 0.8f) || World.InSafeZone(p)) continue;
            Pickup.SpawnRandom(p, 0f);
            n++;
        }

        // a few rare upgrade parts for the workbench: 2 suppressors, 2 scopes, 2 extended magazines
        PickupKind[] parts = { PickupKind.Suppressor, PickupKind.Scope, PickupKind.ExtMag };
        for (int k = 0; k < 6; k++)
        {
            for (int t = 0; t < 60; t++)
            {
                Vector3 p = new Vector3(Random.Range(-World.Half + 4f, World.Half - 4f), 0.5f, Random.Range(-World.Half + 4f, World.Half - 4f));
                if (p.magnitude < 6f || World.IsBlocked(p, 0.8f) || World.InSafeZone(p)) continue;
                Pickup.Spawn(p, parts[k % 3], 1, WeaponType.Bat, 0f);
                break;
            }
        }
    }

    // frame, cross bars and damage for one window
    public static void WindowFrame(Transform b, Vector3 p, int face)
    {
        Color frame = new Color(0.55f, 0.54f, 0.5f);
        float zf = p.z + face * 0.03f;
        Util.SharedPrim(PrimitiveType.Cube, "FrameT", b, new Vector3(p.x, p.y + 0.78f, zf), new Vector3(1.5f, 0.1f, 0.1f), frame, false);
        Util.SharedPrim(PrimitiveType.Cube, "FrameB", b, new Vector3(p.x, p.y - 0.78f, zf), new Vector3(1.5f, 0.1f, 0.1f), frame, false);
        Util.SharedPrim(PrimitiveType.Cube, "FrameL", b, new Vector3(p.x - 0.7f, p.y, zf), new Vector3(0.1f, 1.6f, 0.1f), frame, false);
        Util.SharedPrim(PrimitiveType.Cube, "FrameR", b, new Vector3(p.x + 0.7f, p.y, zf), new Vector3(0.1f, 1.6f, 0.1f), frame, false);

        float r = Random.value;
        if (r < 0.22f)   // boarded up
        {
            for (int i = 0; i < 3; i++)
            {
                GameObject board = Util.SharedPrim(PrimitiveType.Cube, "Board", b, new Vector3(p.x, p.y - 0.45f + i * 0.45f, zf + face * 0.06f), new Vector3(1.55f, 0.18f, 0.05f), new Color(0.32f, 0.21f, 0.12f), false);
                board.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-8f, 8f));
            }
        }
        else if (r < 0.4f)   // curtain
        {
            Util.SharedPrim(PrimitiveType.Cube, "Curtain", b, new Vector3(p.x - 0.35f, p.y, zf - face * 0.05f), new Vector3(0.55f, 1.4f, 0.03f), Pick(new Color(0.35f, 0.15f, 0.15f), new Color(0.3f, 0.3f, 0.22f)), false);
        }
    }

    // ------------------------------------------------------------------ inside
    public static void Interior(Transform b, float x, float z, float w, float d, float dx, bool safe, bool multi)
    {
        Color cloth = Pick(new Color(0.25f, 0.18f, 0.12f), new Color(0.14f, 0.2f, 0.25f), new Color(0.3f, 0.12f, 0.1f));

        // rug in the middle of the room
        GameObject rug = Util.SharedPrim(PrimitiveType.Cube, "Rug", b, new Vector3(x, 0.11f, z), new Vector3(Mathf.Min(4f, w - 3f), 0.02f, Mathf.Min(3f, d - 3f)), new Color(0.35f, 0.1f, 0.1f), false);
        rug.transform.rotation = Quaternion.Euler(0f, Random.Range(-10f, 10f), 0f);

        // couch against the east wall (solid); multi-storey buildings keep the walls free for the stairs
        if (!multi)
        {
        float cx = x + w / 2f - 0.4f - 0.6f, cz = z + d * 0.18f;
        Transform couch = new GameObject("Couch").transform;
        couch.SetParent(b, false);
        couch.position = new Vector3(cx, 0f, cz);
        Util.Prim(PrimitiveType.Cube, "Seat", couch, new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.4f, 2.1f), cloth, true);
        Util.Prim(PrimitiveType.Cube, "Back", couch, new Vector3(0.38f, 0.65f, 0f), new Vector3(0.2f, 0.7f, 2.1f), cloth * 0.85f, false);
        Util.Prim(PrimitiveType.Cube, "ArmA", couch, new Vector3(0f, 0.45f, 1.0f), new Vector3(0.9f, 0.5f, 0.18f), cloth * 0.85f, false);
        Util.Prim(PrimitiveType.Cube, "ArmB", couch, new Vector3(0f, 0.45f, -1.0f), new Vector3(0.9f, 0.5f, 0.18f), cloth * 0.85f, false);
        }

        // bed in the west part of the room (safe houses get a proper sleeping bed instead)
        if (!safe && !multi)
        {
            float bz = z + d * Random.Range(-0.1f, 0.3f);
            Util.SharedPrim(PrimitiveType.Cube, "BedFrame", b, new Vector3(x - w / 2f + 1.5f, 0.3f, bz), new Vector3(2.0f, 0.3f, 1.2f), new Color(0.2f, 0.14f, 0.1f), false);
            Util.SharedPrim(PrimitiveType.Cube, "Mattress", b, new Vector3(x - w / 2f + 1.5f, 0.5f, bz), new Vector3(1.9f, 0.18f, 1.1f), new Color(0.6f, 0.6f, 0.55f), false);
            Util.SharedPrim(PrimitiveType.Cube, "Pillow", b, new Vector3(x - w / 2f + 0.7f, 0.64f, bz), new Vector3(0.4f, 0.12f, 0.8f), new Color(0.75f, 0.75f, 0.7f), false);
        }

        // TV on a stand, tipped chair, hanging lamp
        float tz = z + d / 2f - 1.2f;
        Util.SharedPrim(PrimitiveType.Cube, "Stand", b, new Vector3(x + w * 0.28f, 0.35f, tz), new Vector3(1.2f, 0.7f, 0.5f), new Color(0.2f, 0.14f, 0.1f), false);
        Util.SharedPrim(PrimitiveType.Cube, "TV", b, new Vector3(x + w * 0.28f, 1.0f, tz), new Vector3(0.9f, 0.55f, 0.08f), new Color(0.03f, 0.03f, 0.04f), false);
        GameObject chair = Util.SharedPrim(PrimitiveType.Cube, "Chair", b, new Vector3(x + 1.6f, 0.3f, z - 0.6f), new Vector3(0.5f, 0.1f, 0.5f), new Color(0.3f, 0.2f, 0.12f), false);
        chair.transform.rotation = Quaternion.Euler(70f, 20f, 0f);
        Util.SharedPrim(PrimitiveType.Cylinder, "LampCable", b, new Vector3(x, 3.2f, z), new Vector3(0.02f, 0.3f, 0.02f), new Color(0.1f, 0.1f, 0.1f), false);
        Util.SharedPrim(PrimitiveType.Sphere, "LampBulb", b, new Vector3(x, 2.85f, z), new Vector3(0.3f, 0.3f, 0.3f), new Color(1f, 0.9f, 0.65f), true);

        if (!multi)
        {
        // ladder up to the roof hatch (north-east corner) and the dark opening in the ceiling
        float lx = x + w / 2f - 0.55f, lzz = z + d / 2f - 1.0f;
        Color rail = new Color(0.5f, 0.42f, 0.22f);
        Util.SharedPrim(PrimitiveType.Cube, "InRail", b, new Vector3(lx, 1.75f, lzz - 0.3f), new Vector3(0.06f, 3.5f, 0.06f), rail, false);
        Util.SharedPrim(PrimitiveType.Cube, "InRail", b, new Vector3(lx, 1.75f, lzz + 0.3f), new Vector3(0.06f, 3.5f, 0.06f), rail, false);
        for (float ry = 0.4f; ry < 3.4f; ry += 0.4f)
            Util.SharedPrim(PrimitiveType.Cube, "InRung", b, new Vector3(lx, ry, lzz), new Vector3(0.05f, 0.05f, 0.62f), rail, false);
        Util.SharedPrim(PrimitiveType.Cube, "Opening", b, new Vector3(x + w / 2f - 1.0f, 3.39f, lzz), new Vector3(1.1f, 0.02f, 1.1f), new Color(0.01f, 0.01f, 0.01f), false);
        }

        // green exit sign by the door
        Util.SharedPrim(PrimitiveType.Cube, "ExitBox", b, new Vector3(dx, 3.15f, z - d / 2f + 0.5f), new Vector3(0.7f, 0.22f, 0.05f), new Color(0.1f, 0.6f, 0.2f), true);

        // debris and blood on the floor, sometimes a body
        for (int i = 0; i < 5; i++)
        {
            GameObject junk = Util.SharedPrim(PrimitiveType.Cube, "Debris", b, new Vector3(x + Random.Range(-w / 2.6f, w / 2.6f), 0.15f, z + Random.Range(-d / 2.6f, d / 2.6f)), new Vector3(Random.Range(0.2f, 0.6f), 0.08f, Random.Range(0.2f, 0.6f)), new Color(0.3f, 0.28f, 0.25f), false);
            junk.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 180f), 0f);
        }
        Util.SharedPrim(PrimitiveType.Cylinder, "Blood", b, new Vector3(x + Random.Range(-w / 4f, w / 4f), 0.115f, z + Random.Range(-d / 4f, d / 4f)), new Vector3(1.3f, 0.005f, 1.0f), new Color(0.25f, 0.02f, 0.02f), false);
        if (Random.value < 0.55f)
            Corpse(b, new Vector3(x + Random.Range(-w / 4f, w / 4f), 0.1f, z - d / 4f + Random.Range(-0.5f, 0.5f)), Random.Range(0f, 360f));
    }

    // a lifeless body lying on the floor
    public static void Corpse(Transform parent, Vector3 p, float yaw)
    {
        Transform c = new GameObject("Corpse").transform;
        c.SetParent(parent, false);
        c.position = p;
        c.rotation = Quaternion.Euler(0f, yaw, 0f);
        Color shirt = Pick(new Color(0.25f, 0.3f, 0.2f), new Color(0.3f, 0.12f, 0.12f), new Color(0.2f, 0.22f, 0.35f));
        Color skin = new Color(0.55f, 0.45f, 0.38f);
        Color pants = new Color(0.12f, 0.13f, 0.18f);
        Util.SharedPrim(PrimitiveType.Cube, "Torso", c, new Vector3(0f, 0.14f, 0f), new Vector3(0.5f, 0.25f, 0.7f), shirt, false);
        Util.SharedPrim(PrimitiveType.Sphere, "Head", c, new Vector3(0f, 0.15f, 0.55f), new Vector3(0.28f, 0.26f, 0.3f), skin, false);
        Util.SharedPrim(PrimitiveType.Cube, "LegA", c, new Vector3(-0.14f, 0.1f, -0.8f), new Vector3(0.2f, 0.18f, 0.9f), pants, false);
        Util.SharedPrim(PrimitiveType.Cube, "LegB", c, new Vector3(0.16f, 0.1f, -0.75f), new Vector3(0.2f, 0.18f, 0.85f), pants, false);
        GameObject a1 = Util.SharedPrim(PrimitiveType.Cube, "ArmA", c, new Vector3(-0.45f, 0.1f, 0.2f), new Vector3(0.14f, 0.14f, 0.7f), shirt, false);
        a1.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
        GameObject a2 = Util.SharedPrim(PrimitiveType.Cube, "ArmB", c, new Vector3(0.5f, 0.1f, 0.0f), new Vector3(0.14f, 0.14f, 0.7f), shirt, false);
        a2.transform.localRotation = Quaternion.Euler(0f, -35f, 0f);
        Util.SharedPrim(PrimitiveType.Cylinder, "Pool", c, new Vector3(0f, 0.015f, 0.1f), new Vector3(1.4f, 0.005f, 1.2f), new Color(0.22f, 0.02f, 0.02f), false);
    }

    // ------------------------------------------------------------------ streets
    public static void Streets(Transform root)
    {
        Color metal = new Color(0.12f, 0.12f, 0.13f);
        Color white = new Color(0.8f, 0.8f, 0.78f);

        // crosswalks on the four arms of the crossing
        for (int i = 0; i < 8; i++)
        {
            float o = -3.5f + i;
            Util.SharedPrim(PrimitiveType.Cube, "Zebra", root, new Vector3(o, 0.03f, 7.2f), new Vector3(0.5f, 0.01f, 2f), white, false);
            Util.SharedPrim(PrimitiveType.Cube, "Zebra", root, new Vector3(o, 0.03f, -7.2f), new Vector3(0.5f, 0.01f, 2f), white, false);
            Util.SharedPrim(PrimitiveType.Cube, "Zebra", root, new Vector3(7.2f, 0.03f, o), new Vector3(2f, 0.01f, 0.5f), white, false);
            Util.SharedPrim(PrimitiveType.Cube, "Zebra", root, new Vector3(-7.2f, 0.03f, o), new Vector3(2f, 0.01f, 0.5f), white, false);
        }
        // solid edge lines along both roads
        float len = World.Half * 2f;
        foreach (float s in new[] { -4.6f, 4.6f })
        {
            Util.SharedPrim(PrimitiveType.Cube, "Edge", root, new Vector3(0f, 0.026f, s), new Vector3(len, 0.01f, 0.12f), white * 0.8f, false);
            Util.SharedPrim(PrimitiveType.Cube, "Edge", root, new Vector3(s, 0.026f, 0f), new Vector3(0.12f, 0.01f, len), white * 0.8f, false);
        }

        // traffic lights at the crossing (dead, one still red)
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 p = new Vector3(sx * 6.6f, 0f, sz * 6.6f);
                Util.SharedPrim(PrimitiveType.Cylinder, "TLPole", root, new Vector3(p.x, 2f, p.z), new Vector3(0.14f, 2f, 0.14f), metal, false);
                Util.SharedPrim(PrimitiveType.Cube, "TLBox", root, new Vector3(p.x, 4.2f, p.z), new Vector3(0.4f, 1.1f, 0.35f), new Color(0.07f, 0.07f, 0.07f), false);
                bool red = (sx + sz) == 0;
                Util.SharedPrim(PrimitiveType.Sphere, "TLRed", root, new Vector3(p.x, 4.5f, p.z - 0.2f), new Vector3(0.22f, 0.22f, 0.12f), red ? new Color(1f, 0.1f, 0.05f) : new Color(0.25f, 0.05f, 0.04f), red);
                Util.SharedPrim(PrimitiveType.Sphere, "TLYellow", root, new Vector3(p.x, 4.2f, p.z - 0.2f), new Vector3(0.22f, 0.22f, 0.12f), new Color(0.3f, 0.25f, 0.05f), false);
                Util.SharedPrim(PrimitiveType.Sphere, "TLGreen", root, new Vector3(p.x, 3.9f, p.z - 0.2f), new Vector3(0.22f, 0.22f, 0.12f), new Color(0.05f, 0.25f, 0.08f), false);
            }

        // stop signs
        Vector3[] stops = { new Vector3(6.6f, 0f, -9.5f), new Vector3(-6.6f, 0f, 9.5f), new Vector3(9.5f, 0f, 6.6f), new Vector3(-9.5f, 0f, -6.6f) };
        foreach (Vector3 p in stops)
        {
            Util.SharedPrim(PrimitiveType.Cylinder, "SignPole", root, new Vector3(p.x, 1.2f, p.z), new Vector3(0.07f, 1.2f, 0.07f), metal, false);
            GameObject sign = Util.SharedPrim(PrimitiveType.Cylinder, "StopSign", root, new Vector3(p.x, 2.55f, p.z), new Vector3(0.75f, 0.03f, 0.75f), new Color(0.7f, 0.08f, 0.06f), false);
            sign.transform.rotation = Quaternion.Euler(90f, 22.5f, 0f);
            Util.Text("STOP", root, new Vector3(p.x, 2.55f, p.z - 0.03f), Vector3.back, 0.04f, Color.white);
        }

        // fire hydrants, dumpsters, benches and traffic cones along the sidewalks
        for (int i = 0; i < 8; i++)
        {
            float t = Random.Range(-World.Half + 6f, World.Half - 6f);
            if (Mathf.Abs(t) < 10f) continue;
            bool alongX = Random.value < 0.5f;
            float side = Random.value < 0.5f ? 6.5f : -6.5f;
            Vector3 p = alongX ? new Vector3(t, 0f, side) : new Vector3(side, 0f, t);
            float r = Random.value;
            if (r < 0.35f)
            {
                Util.SharedPrim(PrimitiveType.Cylinder, "Hydrant", root, p + Vector3.up * 0.4f, new Vector3(0.28f, 0.4f, 0.28f), new Color(0.65f, 0.1f, 0.08f), false);
                Util.SharedPrim(PrimitiveType.Sphere, "HydrantTop", root, p + Vector3.up * 0.82f, new Vector3(0.3f, 0.2f, 0.3f), new Color(0.65f, 0.1f, 0.08f), false);
            }
            else if (r < 0.7f)
            {
                GameObject dump = Util.Prim(PrimitiveType.Cube, "Dumpster", root, p + Vector3.up * 0.7f, alongX ? new Vector3(2.4f, 1.3f, 1.2f) : new Vector3(1.2f, 1.3f, 2.4f), new Color(0.12f, 0.3f, 0.18f), true);
                Util.SharedPrim(PrimitiveType.Cube, "Lid", root, p + Vector3.up * 1.4f + (alongX ? Vector3.back : Vector3.left) * 0.1f, alongX ? new Vector3(2.5f, 0.1f, 1.3f) : new Vector3(1.3f, 0.1f, 2.5f), new Color(0.08f, 0.2f, 0.12f), false);
            }
            else
            {
                Util.SharedPrim(PrimitiveType.Cube, "BenchSeat", root, p + Vector3.up * 0.5f, alongX ? new Vector3(1.8f, 0.08f, 0.5f) : new Vector3(0.5f, 0.08f, 1.8f), new Color(0.35f, 0.22f, 0.12f), false);
                Util.SharedPrim(PrimitiveType.Cube, "BenchBack", root, p + Vector3.up * 0.85f + (alongX ? Vector3.forward : Vector3.right) * 0.22f, alongX ? new Vector3(1.8f, 0.4f, 0.06f) : new Vector3(0.06f, 0.4f, 1.8f), new Color(0.35f, 0.22f, 0.12f), false);
                Util.SharedPrim(PrimitiveType.Cube, "BenchLeg", root, p + Vector3.up * 0.25f + (alongX ? Vector3.left : Vector3.back) * 0.8f, new Vector3(0.1f, 0.5f, 0.45f), metal, false);
                Util.SharedPrim(PrimitiveType.Cube, "BenchLeg", root, p + Vector3.up * 0.25f + (alongX ? Vector3.right : Vector3.forward) * 0.8f, new Vector3(0.1f, 0.5f, 0.45f), metal, false);
            }
        }
        for (int i = 0; i < 10; i++)
        {
            Vector3 p = new Vector3(Random.Range(-20f, 20f), 0f, Random.Range(-20f, 20f));
            if (Mathf.Abs(p.x) > 4.2f && Mathf.Abs(p.z) > 4.2f) continue;
            if (p.magnitude < 5f) continue;
            GameObject cone = Util.SharedPrim(PrimitiveType.Cylinder, "Cone", root, p + Vector3.up * 0.25f, new Vector3(0.3f, 0.25f, 0.3f), new Color(0.9f, 0.4f, 0.05f), false);
            cone.transform.rotation = Quaternion.Euler(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f));
            Util.SharedPrim(PrimitiveType.Cylinder, "ConeBand", root, p + Vector3.up * 0.3f, new Vector3(0.31f, 0.03f, 0.31f), Color.white, false);
        }

        // manholes
        for (int i = 0; i < 8; i++)
        {
            Vector3 p = i % 2 == 0 ? new Vector3(Random.Range(-70f, 70f), 0.03f, Random.Range(-2.5f, 2.5f)) : new Vector3(Random.Range(-2.5f, 2.5f), 0.03f, Random.Range(-70f, 70f));
            if (p.magnitude < 6f) continue;
            Util.SharedPrim(PrimitiveType.Cylinder, "Manhole", root, p, new Vector3(0.9f, 0.01f, 0.9f), new Color(0.07f, 0.07f, 0.08f), false);
        }

        // power poles with wires along the north-south road
        float[] zs = { -60f, -35f, -10f, 15f, 40f, 65f };
        for (int i = 0; i < zs.Length; i++)
        {
            Util.SharedPrim(PrimitiveType.Cylinder, "Pole", root, new Vector3(7.8f, 4.5f, zs[i]), new Vector3(0.28f, 4.5f, 0.28f), new Color(0.22f, 0.15f, 0.1f), false);
            Util.SharedPrim(PrimitiveType.Cube, "Crossarm", root, new Vector3(7.8f, 8.3f, zs[i]), new Vector3(2.2f, 0.12f, 0.12f), new Color(0.2f, 0.14f, 0.09f), false);
            if (i < zs.Length - 1)
            {
                float mid = (zs[i] + zs[i + 1]) / 2f;
                for (int k = -1; k <= 1; k++)
                {
                    GameObject wire = Util.SharedPrim(PrimitiveType.Cube, "Wire", root, new Vector3(7.8f + k * 0.9f, 8.1f, mid), new Vector3(0.025f, 0.025f, zs[i + 1] - zs[i]), new Color(0.03f, 0.03f, 0.03f), false);
                }
            }
        }

        // checkpoint: concrete barriers and sandbags across the south end of the road
        for (int i = -2; i <= 2; i++)
        {
            if (i == 0) continue;   // gap to squeeze through
            Util.Prim(PrimitiveType.Cube, "Barrier", root, new Vector3(i * 2.0f, 0.5f, -45f), new Vector3(1.8f, 1.0f, 0.5f), new Color(0.5f, 0.5f, 0.48f), true);
            Util.SharedPrim(PrimitiveType.Cube, "BarrierBase", root, new Vector3(i * 2.0f, 0.08f, -45f), new Vector3(1.9f, 0.16f, 0.9f), new Color(0.45f, 0.45f, 0.43f), false);
        }
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 6 - row; i++)
                Util.SharedPrim(PrimitiveType.Sphere, "Sandbag", root, new Vector3(-8f + i * 0.75f + row * 0.35f, 0.2f + row * 0.32f, -47f), new Vector3(0.8f, 0.34f, 0.5f), new Color(0.45f, 0.4f, 0.28f), false);

        // a burned-out bus blocking the road
        Transform bus = new GameObject("Bus").transform;
        bus.SetParent(root, false);
        bus.position = new Vector3(-1.5f, 0f, 28f);
        bus.rotation = Quaternion.Euler(0f, 8f, 0f);
        Color char1 = new Color(0.1f, 0.09f, 0.08f);
        Util.Prim(PrimitiveType.Cube, "Body", bus, new Vector3(0f, 1.6f, 0f), new Vector3(2.6f, 2.5f, 10f), char1, true);
        Util.SharedPrim(PrimitiveType.Cube, "Stripe", bus, new Vector3(0f, 1.0f, 0f), new Vector3(2.62f, 0.3f, 10.02f), new Color(0.35f, 0.25f, 0.05f), false);
        Util.SharedPrim(PrimitiveType.Cube, "WindowsA", bus, new Vector3(1.31f, 2.2f, 0f), new Vector3(0.04f, 0.7f, 8.6f), new Color(0.02f, 0.02f, 0.03f), false);
        Util.SharedPrim(PrimitiveType.Cube, "WindowsB", bus, new Vector3(-1.31f, 2.2f, 0f), new Vector3(0.04f, 0.7f, 8.6f), new Color(0.02f, 0.02f, 0.03f), false);
        Util.SharedPrim(PrimitiveType.Cube, "Windshield", bus, new Vector3(0f, 2.1f, -5.02f), new Vector3(2.2f, 0.9f, 0.04f), new Color(0.02f, 0.02f, 0.03f), false);
        for (int i = 0; i < 4; i++)
        {
            float wz = i < 2 ? -3.2f : 3.2f;
            float wx = i % 2 == 0 ? -1.3f : 1.3f;
            GameObject wh = Util.SharedPrim(PrimitiveType.Cylinder, "Wheel", bus, new Vector3(wx, 0.5f, wz), new Vector3(1.0f, 0.15f, 1.0f), new Color(0.03f, 0.03f, 0.03f), false);
            wh.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
        Util.Text("CITY BUS 12", bus, bus.position + bus.right * 1.33f + Vector3.up * 1.4f, bus.right, 0.1f, new Color(0.6f, 0.5f, 0.2f));

        // billboard
        Util.SharedPrim(PrimitiveType.Cylinder, "BillPole", root, new Vector3(-12f, 3.5f, -30f), new Vector3(0.3f, 3.5f, 0.3f), metal, false);
        Util.SharedPrim(PrimitiveType.Cube, "Billboard", root, new Vector3(-12f, 8f, -30f), new Vector3(8f, 3.2f, 0.25f), new Color(0.08f, 0.12f, 0.18f), false);
        Util.Text("SAFE ZONE 5 KM", root, new Vector3(-12f, 8.4f, -30.2f), Vector3.back, 0.2f, new Color(0.9f, 0.9f, 0.85f));
        Util.Text("EVACUATE NOW", root, new Vector3(-12f, 7.5f, -30.2f), Vector3.back, 0.12f, new Color(0.85f, 0.2f, 0.1f));

        // bodies in the street
        for (int i = 0; i < 6; i++)
        {
            Vector3 p = new Vector3(Random.Range(-60f, 60f), 0.04f, Random.Range(-2.5f, 2.5f));
            if (i % 2 == 1) p = new Vector3(Random.Range(-2.5f, 2.5f), 0.04f, Random.Range(-60f, 60f));
            if (p.magnitude < 8f) continue;
            Corpse(root, p, Random.Range(0f, 360f));
        }
    }

    // ------------------------------------------------------------------ ground
    public static void Ground(Transform root)
    {
        Texture2D grass = Util.Noise("grass", new Color(0.12f, 0.2f, 0.07f), new Color(0.3f, 0.36f, 0.14f), 7f, 0.2f, 61);
        Color weed = new Color(0.2f, 0.3f, 0.1f);

        for (int i = 0; i < 60; i++)
        {
            Vector3 p = new Vector3(Random.Range(-World.Half + 4f, World.Half - 4f), 0.025f, Random.Range(-World.Half + 4f, World.Half - 4f));
            if (Mathf.Abs(p.x) < 8f || Mathf.Abs(p.z) < 8f || World.IsBlocked(p, 0.5f)) continue;
            float r = Random.Range(1.5f, 4f);
            GameObject g = Util.Prim(PrimitiveType.Cylinder, "Grass", root, p, new Vector3(r, 0.02f, r * Random.Range(0.6f, 1f)), Color.white, false);
            g.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 180f), 0f);
            Util.Texture(g, grass, 2f, 2f);

            for (int k = 0; k < 4; k++)
            {
                Vector3 o = p + new Vector3(Random.Range(-r / 2f, r / 2f), 0.15f, Random.Range(-r / 2f, r / 2f));
                GameObject w = Util.SharedPrim(PrimitiveType.Cube, "Weed", root, o, new Vector3(0.04f, Random.Range(0.3f, 0.6f), 0.04f), weed * Random.Range(0.8f, 1.2f), false);
                w.transform.rotation = Quaternion.Euler(Random.Range(-18f, 18f), Random.Range(0f, 180f), Random.Range(-18f, 18f));
            }
        }

        // puddles that catch the lamp light
        for (int i = 0; i < 14; i++)
        {
            Vector3 p = new Vector3(Random.Range(-World.Half + 4f, World.Half - 4f), 0.032f, Random.Range(-World.Half + 4f, World.Half - 4f));
            if (World.IsBlocked(p, 0f)) continue;
            float r = Random.Range(0.8f, 2.2f);
            GameObject pud = Util.Prim(PrimitiveType.Cylinder, "Puddle", root, p, new Vector3(r, 0.004f, r * Random.Range(0.6f, 1f)), new Color(0.03f, 0.04f, 0.05f), false);
            Material m = pud.GetComponent<Renderer>().material;
            m.SetFloat("_Glossiness", 0.96f);
            m.SetFloat("_Metallic", 0.2f);
        }

        // skid marks and cracks on the roads
        for (int i = 0; i < 8; i++)
        {
            bool alongX = i % 2 == 0;
            float t = Random.Range(-60f, 60f), o = Random.Range(-3f, 3f);
            if (Mathf.Abs(t) < 9f) continue;
            Util.SharedPrim(PrimitiveType.Cube, "Skid", root, alongX ? new Vector3(t, 0.03f, o) : new Vector3(o, 0.03f, t), alongX ? new Vector3(Random.Range(5f, 10f), 0.005f, 0.25f) : new Vector3(0.25f, 0.005f, Random.Range(5f, 10f)), new Color(0.04f, 0.04f, 0.04f), false);
        }

        // rubble piles
        for (int i = 0; i < 22; i++)
        {
            Vector3 p = new Vector3(Random.Range(-World.Half + 4f, World.Half - 4f), 0f, Random.Range(-World.Half + 4f, World.Half - 4f));
            if (p.magnitude < 7f || World.IsBlocked(p, 1f)) continue;
            for (int k = 0; k < 6; k++)
            {
                float s = Random.Range(0.15f, 0.5f);
                GameObject r = Util.SharedPrim(PrimitiveType.Cube, "Rubble", root, p + new Vector3(Random.Range(-0.7f, 0.7f), s / 2f, Random.Range(-0.7f, 0.7f)), new Vector3(s, s * 0.7f, s * 1.2f), Color.Lerp(new Color(0.3f, 0.29f, 0.27f), new Color(0.5f, 0.45f, 0.4f), Random.value), false);
                r.transform.rotation = Quaternion.Euler(Random.Range(0f, 40f), Random.Range(0f, 180f), Random.Range(0f, 40f));
            }
        }

        // a few bodies lying around the lots
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = new Vector3(Random.Range(-World.Half + 6f, World.Half - 6f), 0.03f, Random.Range(-World.Half + 6f, World.Half - 6f));
            if (p.magnitude < 12f || World.IsBlocked(p, 1.5f)) continue;
            Corpse(root, p, Random.Range(0f, 360f));
        }
    }

    // ------------------------------------------------------------------ safe house
    // A ring of purple UV floodlights. Zombies cannot step into the light.
    public static void SafeHouse(Transform root, Transform b, float x, float z, float w, float d)
    {
        float lampR = Mathf.Max(w, d) / 2f + 5f;
        World.Safes.Add(new Vector3(x, 0f, z));
        World.SafeRadius = lampR + 2.5f;

        Color uv = new Color(0.62f, 0.2f, 1f);
        Color metal = new Color(0.1f, 0.1f, 0.12f);

        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 p = new Vector3(x, 0f, z) + dir * lampR;

            Util.SharedPrim(PrimitiveType.Cylinder, "UVPole", root, p + Vector3.up * 2.5f, new Vector3(0.2f, 2.5f, 0.2f), metal, false);
            Util.SharedPrim(PrimitiveType.Cube, "UVBase", root, p + Vector3.up * 0.25f, new Vector3(0.7f, 0.5f, 0.7f), metal, false);
            Vector3 head = p + Vector3.up * 5.1f - dir * 0.6f;
            Util.SharedPrim(PrimitiveType.Cube, "UVArm", root, p + Vector3.up * 5.05f - dir * 0.3f, new Vector3(0.15f, 0.12f, 0.15f) + new Vector3(Mathf.Abs(dir.x), 0f, Mathf.Abs(dir.z)) * 0.6f, metal, false);
            GameObject lamp = Util.SharedPrim(PrimitiveType.Cube, "UVLamp", root, head, new Vector3(1.1f, 0.14f, 0.5f), uv, true);
            lamp.transform.rotation = Quaternion.LookRotation(new Vector3(-dir.z, 0f, dir.x));
            Util.SharedPrim(PrimitiveType.Cube, "UVHood", root, head + Vector3.up * 0.14f, new Vector3(1.2f, 0.06f, 0.6f), metal, false).transform.rotation = lamp.transform.rotation;

            GameObject lg = new GameObject("UVLight");
            lg.transform.SetParent(root, false);
            lg.transform.position = head - Vector3.up * 0.2f;
            lg.transform.rotation = Quaternion.LookRotation(Vector3.down + dir * 0.5f);
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = uv;
            l.range = 17f;
            l.spotAngle = 120f;
            l.intensity = 4.5f;
            l.shadows = LightShadows.None;
            lg.AddComponent<UVLight>().baseIntensity = 4.5f;
        }

        // glowing line on the ground marking the edge of the safe zone
        float ringR = World.SafeRadius - 1f;
        for (int i = 0; i < 64; i++)
        {
            float a = i / 64f * Mathf.PI * 2f;
            Vector3 p = new Vector3(x + Mathf.Cos(a) * ringR, 0.04f, z + Mathf.Sin(a) * ringR);
            GameObject seg = Util.SharedPrim(PrimitiveType.Cube, "UVLine", root, p, new Vector3(1.4f, 0.02f, 0.22f), uv, true);
            seg.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
        }

        // the bed: sleep here at night to skip to the morning
        float bx = x - w / 2f + 1.6f, bzz = z - d / 6f;
        Util.Prim(PrimitiveType.Cube, "BedFrame", b, new Vector3(bx, 0.3f, bzz), new Vector3(2.3f, 0.35f, 1.4f), new Color(0.22f, 0.15f, 0.1f), true);
        Util.SharedPrim(PrimitiveType.Cube, "Mattress", b, new Vector3(bx, 0.55f, bzz), new Vector3(2.2f, 0.2f, 1.3f), new Color(0.75f, 0.75f, 0.72f), false);
        Util.SharedPrim(PrimitiveType.Cube, "Blanket", b, new Vector3(bx + 0.35f, 0.68f, bzz), new Vector3(1.5f, 0.1f, 1.32f), new Color(0.15f, 0.25f, 0.5f), false);
        Util.SharedPrim(PrimitiveType.Cube, "Pillow", b, new Vector3(bx - 0.85f, 0.72f, bzz), new Vector3(0.5f, 0.14f, 0.9f), new Color(0.9f, 0.9f, 0.88f), false);
        Util.SharedPrim(PrimitiveType.Cube, "Headboard", b, new Vector3(bx - 1.17f, 0.75f, bzz), new Vector3(0.1f, 0.9f, 1.4f), new Color(0.22f, 0.15f, 0.1f), false);
        Util.Text("BED", b, new Vector3(bx - 0.4f, 2.2f, bzz), Vector3.right, 0.1f, uv);
        World.Beds.Add(new Vector3(bx, 0f, bzz));

        // workbench against the east wall: fit suppressors, scopes and bigger magazines to your guns
        float wbx = x + w / 2f - 1.5f, wbz = z - d / 4f;
        Color benchWood = new Color(0.32f, 0.22f, 0.13f);
        Util.Prim(PrimitiveType.Cube, "BenchTop", b, new Vector3(wbx, 0.95f, wbz), new Vector3(0.95f, 0.12f, 2.1f), benchWood, true);
        Util.SharedPrim(PrimitiveType.Cube, "BenchShelf", b, new Vector3(wbx, 0.35f, wbz), new Vector3(0.85f, 0.08f, 1.9f), benchWood * 0.8f, false);
        for (int lx = -1; lx <= 1; lx += 2)
            for (int lz = -1; lz <= 1; lz += 2)
                Util.SharedPrim(PrimitiveType.Cube, "BenchLeg", b, new Vector3(wbx + lx * 0.4f, 0.45f, wbz + lz * 0.95f), new Vector3(0.09f, 0.9f, 0.09f), metal * 1.5f, false);
        Util.SharedPrim(PrimitiveType.Cube, "PegBoard", b, new Vector3(wbx + 0.6f, 1.7f, wbz), new Vector3(0.05f, 1.1f, 2.1f), new Color(0.2f, 0.17f, 0.12f), false);
        // tools hanging on the board
        for (int i = 0; i < 5; i++)
        {
            float tzz = wbz - 0.8f + i * 0.4f;
            Util.SharedPrim(PrimitiveType.Cube, "Tool", b, new Vector3(wbx + 0.55f, 1.75f + (i % 2) * 0.15f, tzz), new Vector3(0.03f, 0.5f - (i % 3) * 0.08f, 0.06f), new Color(0.65f, 0.66f, 0.7f), false);
            Util.SharedPrim(PrimitiveType.Cube, "ToolGrip", b, new Vector3(wbx + 0.55f, 1.55f + (i % 2) * 0.15f, tzz), new Vector3(0.04f, 0.18f, 0.07f), new Color(0.75f, 0.2f, 0.1f), false);
        }
        // vise, parts and a work lamp on the table
        Util.SharedPrim(PrimitiveType.Cube, "Vise", b, new Vector3(wbx + 0.15f, 1.08f, wbz + 0.7f), new Vector3(0.3f, 0.16f, 0.25f), metal * 2f, false);
        Util.SharedPrim(PrimitiveType.Cube, "PartsBox", b, new Vector3(wbx - 0.1f, 1.06f, wbz - 0.5f), new Vector3(0.4f, 0.12f, 0.3f), new Color(0.4f, 0.12f, 0.1f), false);
        Util.SharedPrim(PrimitiveType.Cylinder, "SuppressorDisplay", b, new Vector3(wbx, 1.06f, wbz + 0.1f), new Vector3(0.06f, 0.15f, 0.06f), new Color(0.08f, 0.08f, 0.09f), false).transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        Util.SharedPrim(PrimitiveType.Cylinder, "LampPole", b, new Vector3(wbx + 0.35f, 1.3f, wbz - 0.8f), new Vector3(0.03f, 0.35f, 0.03f), metal * 2f, false);
        Util.SharedPrim(PrimitiveType.Sphere, "LampHead", b, new Vector3(wbx + 0.25f, 1.7f, wbz - 0.8f), new Vector3(0.18f, 0.14f, 0.18f), new Color(1f, 0.9f, 0.6f), true);
        Util.Text("WORKBENCH", b, new Vector3(wbx + 0.57f, 2.45f, wbz), Vector3.left, 0.08f, uv);
        World.Benches.Add(new Vector3(wbx, 0f, wbz));

        // sign above the door and some supplies inside
        float fz = z - d / 2f;
        Util.SharedPrim(PrimitiveType.Cube, "SafeBoard", b, new Vector3(x, 4.5f, fz - 0.1f), new Vector3(5.2f, 0.9f, 0.12f), new Color(0.07f, 0.03f, 0.12f), false);
        Util.Text("SAFE HOUSE", b, new Vector3(x, 4.5f, fz - 0.19f), Vector3.back, 0.12f, uv);
        Pickup.Spawn(new Vector3(x + 2f, 0.6f, z + d / 4f), PickupKind.Medkit, 1, WeaponType.Bat, 0f);
        Pickup.Spawn(new Vector3(x - 2f, 0.6f, z + d / 4f), PickupKind.PistolAmmo, 12, WeaponType.Bat, 0f);

        // low electric hum you can hear from far away
        GameObject hum = new GameObject("UVHum");
        hum.transform.SetParent(root, false);
        hum.transform.position = new Vector3(x, 3f, z);
        AudioSource src = hum.AddComponent<AudioSource>();
        src.clip = Sfx.Hum;
        src.loop = true;
        src.volume = 0.35f;
        Sfx.Setup3D(src, 6f, 45f);
        src.Play();
    }
}

// Slight flicker of the UV floodlights.
public class UVLight : MonoBehaviour
{
    public float baseIntensity = 4f;
    Light l;
    float seed;

    void Start() { l = GetComponent<Light>(); seed = Random.value * 100f; }

    void Update()
    {
        if (l == null) return;
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.player != null &&
            (gm.player.transform.position - transform.position).sqrMagnitude > 8100f) return;   // > 90 m away: nobody sees the flicker
        float f = 0.92f + 0.08f * Mathf.Sin(Time.time * 9f + seed);
        if (Mathf.PerlinNoise(Time.time * 3f, seed) > 0.93f) f *= 0.5f;   // short stutter
        l.intensity = baseIntensity * f;
    }
}
