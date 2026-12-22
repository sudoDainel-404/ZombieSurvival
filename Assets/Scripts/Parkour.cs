using UnityEngine;

// Parkour routes built into the map:
//  - crate stairs on the east wall of many single-storey buildings, so you can climb to the roof (mantle step by step)
//  - lookout towers you can climb and drop-kick from
//  - vault lines: rows of low walls of growing height
//  - stepping stones: pillars to jump from one to the next
// Every step stays within the player's mantle range (0.6-2.4 m) and is marked with a glowing orange strip.
public static class Parkour
{
    static Transform pk;

    static readonly Color wood = new Color(0.42f, 0.3f, 0.17f);
    static readonly Color woodDark = new Color(0.27f, 0.18f, 0.1f);
    static readonly Color concrete = new Color(0.5f, 0.5f, 0.48f);
    static readonly Color concreteDark = new Color(0.34f, 0.34f, 0.33f);
    static readonly Color rust = new Color(0.5f, 0.22f, 0.13f);
    static readonly Color mark = new Color(1f, 0.6f, 0.1f);

    public static void Build(Transform root)
    {
        pk = new GameObject("Parkour").transform;
        pk.SetParent(root, false);

        RoofAccess();
        for (int i = 0; i < 4; i++) Tower();
        for (int i = 0; i < 6; i++) VaultLine();
        for (int i = 0; i < 5; i++) StonesLine();
    }

    // ------------------------------------------------------------------ helpers
    static bool Free(float x, float z, float margin)
    {
        if (Mathf.Abs(x) < 8f || Mathf.Abs(z) < 8f) return false;                       // keep the roads open
        if (Mathf.Abs(x) > World.Half - 3f || Mathf.Abs(z) > World.Half - 3f) return false;
        Vector3 p = new Vector3(x, 0f, z);
        return !World.IsBlocked(p, margin) && !World.InSafeZone(p);
    }

    // a solid block standing on the ground. style 0 = wooden crate stack, 1 = concrete, 2 = rusty container
    static void Block(float cx, float cz, float sx, float sy, float sz, int style)
    {
        Color body = style == 0 ? wood : (style == 1 ? concrete : rust);
        Color trim = style == 0 ? woodDark : (style == 1 ? concreteDark : woodDark);
        Util.Prim(PrimitiveType.Cube, "ParkourBlock", pk, new Vector3(cx, sy / 2f, cz), new Vector3(sx, sy, sz), body, true);
        World.AddBlock(cx, cz, sx, sz);

        // corner posts
        for (int a = -1; a <= 1; a += 2)
            for (int b = -1; b <= 1; b += 2)
                Util.SharedPrim(PrimitiveType.Cube, "Post", pk, new Vector3(cx + a * (sx / 2f), sy / 2f, cz + b * (sz / 2f)), new Vector3(0.14f, sy + 0.02f, 0.14f), trim, false);
        // bands every metre (crates) or every 1.5 m
        float gap = style == 0 ? 1f : 1.5f;
        for (float y = gap; y < sy - 0.2f; y += gap)
            Util.SharedPrim(PrimitiveType.Cube, "Band", pk, new Vector3(cx, y, cz), new Vector3(sx + 0.05f, 0.09f, sz + 0.05f), trim, false);
        // glowing strip on top: shows where you can climb
        Util.SharedPrim(PrimitiveType.Cube, "Mark", pk, new Vector3(cx, sy + 0.015f, cz), new Vector3(Mathf.Min(sx, sz) * 0.5f, 0.03f, Mathf.Min(sx, sz) * 0.5f), mark, true);
    }

    // ------------------------------------------------------------------ stairs to the roof
    static void RoofAccess()
    {
        const float t = 0.4f;   // wall thickness used by World
        int made = 0;
        foreach (World.BuildingInfo b in World.Buildings)
        {
            if (made >= 22) break;
            if (b.safe || b.storeys > 1 || b.height < 4.5f || b.height > 9.6f) continue;
            if (Random.value > 0.7f) continue;

            float h = b.height;
            int n = Mathf.CeilToInt((h - 1.6f) / 2f);
            float s = (h - 1.6f) / n;                  // height of one step (about 1.1 - 2.0 m)
            float xe = b.rect.xMax + t;                // outer face of the east wall
            float zLo = b.rect.yMin + 0.4f;
            float zHi = b.rect.yMax + t - 0.2f;
            float len = n * 1.6f;

            // the roof ladder on this wall: the stairs must not cover it
            float lz = -9999f;
            foreach (World.Ladder l in World.Ladders)
                if (Mathf.Abs(l.pos.x - xe) < 0.1f && l.pos.z > b.rect.yMin - 0.3f && l.pos.z < b.rect.yMax + t + 0.3f) { lz = l.pos.z; break; }

            float z0 = 0f, dir = 0f;
            if (zLo + len <= zHi && (lz < -9000f || lz - 1.1f > zLo + len || lz + 1.1f < zLo)) { z0 = zLo; dir = 1f; }
            else if (zHi - len >= zLo && (lz < -9000f || lz + 1.1f < zHi - len || lz - 1.1f > zHi)) { z0 = zHi; dir = -1f; }
            else continue;

            float cx = xe + 0.8f;
            bool ok = true;
            for (int i = 0; i < n && ok; i++)
            {
                float cz = z0 + dir * (i * 1.6f + 0.8f);
                if (!Free(cx, cz, 0f) || !Free(cx + 1.4f, cz, 0f)) ok = false;
            }
            if (!ok) continue;

            for (int i = 0; i < n; i++)
            {
                float cz = z0 + dir * (i * 1.6f + 0.8f);
                Block(cx, cz, 1.6f, s * (i + 1), 1.6f, 0);
            }
            made++;
        }
    }

    // ------------------------------------------------------------------ lookout tower
    static void Tower()
    {
        for (int tries = 0; tries < 40; tries++)
        {
            float px = Random.Range(-World.Half + 8f, World.Half - 14f);
            float pz = Random.Range(-World.Half + 8f, World.Half - 8f);
            bool ok = true;
            for (int k = 0; k <= 8 && ok; k++)
                for (int zz = -1; zz <= 1 && ok; zz++)
                    if (!Free(px + k * 1.2f, pz + zz * 1.9f, 1.2f)) ok = false;
            if (!ok) continue;

            // two steps and a platform
            Block(px + 0.85f, pz, 1.7f, 1.5f, 1.7f, 0);
            Block(px + 2.55f, pz, 1.7f, 3.0f, 1.7f, 0);
            Block(px + 5.0f, pz, 3.2f, 4.5f, 3.2f, 2);
            // cover on the platform and sometimes a reward
            Util.Prim(PrimitiveType.Cube, "Cover", pk, new Vector3(px + 5.6f, 4.5f + 0.45f, pz + 0.9f), new Vector3(0.9f, 0.9f, 0.9f), wood, true);
            if (Random.value < 0.5f)
                Pickup.SpawnRandom(new Vector3(px + 4.6f, 4.5f + 0.7f, pz - 0.5f), 0f);
            return;
        }
    }

    // ------------------------------------------------------------------ vault line
    static void VaultLine()
    {
        float[] hs = { 0.9f, 1.2f, 1.5f, 1.8f };
        for (int tries = 0; tries < 40; tries++)
        {
            float px = Random.Range(-World.Half + 8f, World.Half - 8f);
            float pz = Random.Range(-World.Half + 8f, World.Half - 8f);
            bool alongX = Random.value < 0.5f;
            bool ok = true;
            for (int i = 0; i < 4 && ok; i++)
            {
                float x = alongX ? px + i * 3.6f : px;
                float z = alongX ? pz : pz + i * 3.6f;
                if (!Free(x, z, 1.8f)) ok = false;
            }
            if (!ok) continue;

            for (int i = 0; i < 4; i++)
            {
                float x = alongX ? px + i * 3.6f : px;
                float z = alongX ? pz : pz + i * 3.6f;
                // low wall across the line of travel
                float sx = alongX ? 0.5f : 2.6f;
                float sz = alongX ? 2.6f : 0.5f;
                Block(x, z, sx, hs[i], sz, 1);
            }
            return;
        }
    }

    // ------------------------------------------------------------------ stepping stones
    static void StonesLine()
    {
        float[] hs = { 1.0f, 1.3f, 1.6f, 1.3f, 1.0f };
        for (int tries = 0; tries < 40; tries++)
        {
            float px = Random.Range(-World.Half + 8f, World.Half - 8f);
            float pz = Random.Range(-World.Half + 8f, World.Half - 8f);
            bool alongX = Random.value < 0.5f;
            bool ok = true;
            for (int i = 0; i < 5 && ok; i++)
            {
                float x = alongX ? px + i * 3.2f : px;
                float z = alongX ? pz : pz + i * 3.2f;
                if (!Free(x, z, 1.5f)) ok = false;
            }
            if (!ok) continue;

            for (int i = 0; i < 5; i++)
            {
                float x = alongX ? px + i * 3.2f : px;
                float z = alongX ? pz : pz + i * 3.2f;
                Block(x, z, 1.3f, hs[i], 1.3f, i % 2 == 0 ? 0 : 1);
            }
            return;
        }
    }
}
