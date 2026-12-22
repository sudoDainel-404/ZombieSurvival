using System.Collections.Generic;
using UnityEngine;

// Builds the city: ground, roads, buildings, stairs to roofs, cars, crates, lamps.
public static class World
{
    public const float Half = 100f;   // map is 200 x 200

    public static List<Light> Lamps = new List<Light>();
    public class Ladder
    {
        public Vector3 pos;       // base of the ladder on the wall
        public Vector3 normal;    // points away from the wall
        public float height;      // roof level to climb to
    }

    // trapdoor from the roof into the room below (with a ladder inside)
    public class Hatch
    {
        public Vector3 roofPoint, roofLand;     // on the roof
        public Vector3 innerPoint, innerLand;   // inside the building
    }
    public static List<Hatch> Hatches = new List<Hatch>();

    // a planned neighbor building plus how it connects to the first one
    class Cand
    {
        public float x, z, w, d;
        public float xa, za, wa, da, ha, lza;   // the first building
        public int axis;                        // 0 = neighbor is east, 1 = neighbor is north
    }
    static Queue<Cand> queue = new Queue<Cand>();

    public static List<Ladder> Ladders = new List<Ladder>();
    public static List<Light> InteriorLights = new List<Light>();   // inside buildings
    public static List<Vector3> InteriorSpots = new List<Vector3>(); // where zombies wait indoors
    public static List<Renderer> LampBulbs = new List<Renderer>();     // glow only at night
    public static List<Renderer> LitWindows = new List<Renderer>();   // switched on at night
    public class BuildingInfo
    {
        public Rect rect;          // inside floor area (x, z)
        public Vector3 doorOut;    // just outside the doorway
        public Vector3 inside;     // a spot inside the room
        public bool safe;          // the UV safe house
        public int storeys = 1;    // number of floors
        public float height;       // roof height
    }
    public static List<BuildingInfo> Buildings = new List<BuildingInfo>();
    public static List<Vector3> Beds = new List<Vector3>();     // beds in the safe houses
    public static List<Vector3> Benches = new List<Vector3>();  // workbenches in the safe houses
    public static List<Vector3> Safes = new List<Vector3>();   // the four UV safe houses
    public static float SafeRadius;   // zombies cannot enter this circle

    public static bool InSafeZone(Vector3 p)
    {
        if (SafeRadius <= 0f) return false;
        foreach (Vector3 c in Safes)
        {
            float dx = p.x - c.x, dz = p.z - c.z;
            if (dx * dx + dz * dz < SafeRadius * SafeRadius) return true;
        }
        return false;
    }

    public static Vector3 NearestSafe(Vector3 p)
    {
        Vector3 best = Vector3.zero;
        float bd = float.MaxValue;
        foreach (Vector3 c in Safes)
        {
            float d = new Vector2(p.x - c.x, p.z - c.z).sqrMagnitude;
            if (d < bd) { bd = d; best = c; }
        }
        return best;
    }

    // the (normal) building whose room contains p, or null
    public static BuildingInfo BuildingAt(Vector3 p)
    {
        foreach (BuildingInfo b in Buildings)
            if (!b.safe && b.rect.Contains(new Vector2(p.x, p.z))) return b;
        return null;
    }

    public static BuildingInfo NearestShelter(Vector3 p)
    {
        BuildingInfo best = null;
        float bd = float.MaxValue;
        foreach (BuildingInfo b in Buildings)
        {
            if (b.safe) continue;
            float d = (b.doorOut - p).sqrMagnitude;
            if (d < bd) { bd = d; best = b; }
        }
        return best;
    }

    static List<Rect> blocks = new List<Rect>();   // footprints (x,z) of solid objects

    public static bool IsBlocked(Vector3 p, float margin)
    {
        foreach (Rect r in blocks)
        {
            if (p.x > r.xMin - margin && p.x < r.xMax + margin &&
                p.z > r.yMin - margin && p.z < r.yMax + margin)
                return true;
        }
        return false;
    }

    // Is the player standing at a ladder and facing the wall?
    public static Ladder FindLadder(Vector3 p, Vector3 forward)
    {
        foreach (Ladder l in Ladders)
        {
            Vector3 d = p - (l.pos + l.normal * 0.55f);
            d.y = 0f;
            if (d.magnitude < 0.9f && p.y < l.height && Vector3.Dot(forward, -l.normal) > 0.2f)
                return l;
        }
        return null;
    }

    public static void AddBlock(float x, float z, float w, float d)
    {
        blocks.Add(new Rect(x - w / 2f, z - d / 2f, w, d));
    }

    public static void Build()
    {
        blocks.Clear();
        Buildings.Clear();
        Hatches.Clear();
        queue.Clear();
        SafeRadius = 0f;
        Safes.Clear();
        Beds.Clear();
        Benches.Clear();
        Lamps.Clear();
        LitWindows.Clear();
        LampBulbs.Clear();
        Ladders.Clear();
        InteriorLights.Clear();
        InteriorSpots.Clear();
        LootChest.All.Clear();
        Transform root = new GameObject("World").transform;

        Util.BeginBatch();
        BuildGround(root);
        BuildBuildings(root);
        BuildCars(root);
        BuildCrates(root);
        BuildLamps(root);
        BuildDecor(root);
        Details.Streets(root);
        Details.Ground(root);
        Parkour.Build(root);
        Scenery.Build(root);
        Details.ScatterLoot();
        Util.EndBatch();
    }

    static void BuildGround(Transform root)
    {
        // textured ground
        Texture2D dirt = Util.Noise("dirt", new Color(0.16f, 0.17f, 0.12f), new Color(0.32f, 0.3f, 0.2f), 6f, 0.12f, 1);
        GameObject ground = Util.Prim(PrimitiveType.Cube, "Ground", root, new Vector3(0, -0.5f, 0),
                                      new Vector3(Half * 2f + 20f, 1f, Half * 2f + 20f), Color.white, true);
        Util.Texture(ground, dirt, 32f, 32f);

        // asphalt roads
        Texture2D asphalt = Util.Pattern("asphalt", 4, new Color(0.08f, 0.08f, 0.09f), new Color(0.22f, 0.22f, 0.23f), new Color(0.02f, 0.02f, 0.02f), 2);
        GameObject rx = Util.Prim(PrimitiveType.Cube, "RoadX", root, new Vector3(0, 0.01f, 0), new Vector3(Half * 2f, 0.02f, 10f), Color.white, false);
        Util.Texture(rx, asphalt, 28f, 2.5f, 2f);
        GameObject rz = Util.Prim(PrimitiveType.Cube, "RoadZ", root, new Vector3(0, 0.012f, 0), new Vector3(10f, 0.02f, Half * 2f), Color.white, false);
        Util.Texture(rz, asphalt, 2.5f, 28f, 2f);

        // dashed lane markings
        Color paint = new Color(0.8f, 0.72f, 0.3f);
        for (float t = -Half + 4f; t < Half - 2f; t += 8f)
        {
            if (Mathf.Abs(t) < 6f) continue;
            Util.Prim(PrimitiveType.Cube, "Mark", root, new Vector3(t, 0.025f, 0f), new Vector3(3f, 0.01f, 0.2f), paint, false);
            Util.Prim(PrimitiveType.Cube, "Mark", root, new Vector3(0f, 0.027f, t), new Vector3(0.2f, 0.01f, 3f), paint, false);
        }

        // curbs / sidewalks along both roads (low enough to step onto)
        Texture2D concrete = Util.Pattern("sidewalk", 1, new Color(0.36f, 0.36f, 0.34f), new Color(0.58f, 0.57f, 0.53f), new Color(0.15f, 0.15f, 0.14f), 3);
        float len = Half * 2f;
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject a = Util.Prim(PrimitiveType.Cube, "CurbX", root, new Vector3(0f, 0.075f, side * 5.6f), new Vector3(len, 0.15f, 1.2f), Color.white, false);
            Util.Texture(a, concrete, 40f, 0.3f, 1.5f);
            GameObject b = Util.Prim(PrimitiveType.Cube, "CurbZ", root, new Vector3(side * 5.6f, 0.075f, 0f), new Vector3(1.2f, 0.15f, len), Color.white, false);
            Util.Texture(b, concrete, 0.3f, 40f, 1.5f);
        }

        // boundary walls with a darker cap
        Texture2D wallTex = Util.Noise("wall", new Color(0.18f, 0.18f, 0.18f), new Color(0.34f, 0.33f, 0.31f), 4f, 0.2f, 4);
        float e = Half + 1f;
        float l = Half * 2f + 4f;
        MakeWall(root, new Vector3(0, 2.5f, e), new Vector3(l, 5f, 2f), wallTex);
        MakeWall(root, new Vector3(0, 2.5f, -e), new Vector3(l, 5f, 2f), wallTex);
        MakeWall(root, new Vector3(e, 2.5f, 0), new Vector3(2f, 5f, l), wallTex);
        MakeWall(root, new Vector3(-e, 2.5f, 0), new Vector3(2f, 5f, l), wallTex);
    }

    static void MakeWall(Transform root, Vector3 pos, Vector3 size, Texture2D tex)
    {
        GameObject w = Util.Prim(PrimitiveType.Cube, "Wall", root, pos, size, Color.white, true);
        Util.Texture(w, tex, Mathf.Max(size.x, size.z) / 5f, 1f);
        Util.Prim(PrimitiveType.Cube, "WallCap", root, pos + new Vector3(0f, size.y / 2f + 0.15f, 0f),
                  new Vector3(size.x + 0.3f, 0.3f, size.z + 0.3f), new Color(0.08f, 0.08f, 0.08f), false);
    }

    // one wall piece of a building (textured, solid)
    static void WallPart(Transform b, Vector3 pos, Vector3 size, Texture2D tex, float tint)
    {
        GameObject w = Util.Prim(PrimitiveType.Cube, "Wall", b, pos, size, new Color(tint, tint, tint), true);
        Util.Texture(w, tex, Mathf.Max(size.x, size.z) / 4f, size.y / 4f, 2.5f);
    }

    static void BuildBuildings(Transform root)
    {
        Texture2D[] wallTex =
        {
            Util.Pattern("bwall1", 1, new Color(0.3f, 0.29f, 0.27f), new Color(0.55f, 0.53f, 0.48f), new Color(0.12f, 0.12f, 0.12f), 10),
            Util.Pattern("bwall2", 0, new Color(0.36f, 0.14f, 0.1f), new Color(0.62f, 0.3f, 0.2f), new Color(0.45f, 0.43f, 0.4f), 11),
            Util.Pattern("bwall3", 0, new Color(0.45f, 0.38f, 0.26f), new Color(0.7f, 0.6f, 0.42f), new Color(0.4f, 0.38f, 0.35f), 12),
            Util.Pattern("bwall4", 5, new Color(0.25f, 0.3f, 0.32f), new Color(0.45f, 0.5f, 0.5f), new Color(0.1f, 0.12f, 0.12f), 13)
        };
        Texture2D floorTex = Util.Pattern("floor", 2, new Color(0.14f, 0.1f, 0.07f), new Color(0.36f, 0.26f, 0.16f), new Color(0.04f, 0.03f, 0.02f), 50);
        Color roofColor = new Color(0.1f, 0.1f, 0.11f);
        Color glass = new Color(0.05f, 0.07f, 0.1f);
        Color sill = new Color(0.55f, 0.55f, 0.52f);
        Color litColor = new Color(1f, 0.78f, 0.35f);
        Color ladderColor = new Color(0.62f, 0.5f, 0.2f);
        Color furniture = new Color(0.3f, 0.2f, 0.12f);

        int placed = 0;
        int tries = 0;
        int multiCount = 0;   // buildings with several floors
        while (placed < 52 && tries++ < 2500)
        {
            bool safe = placed < 4;   // the first four buildings are the UV safe houses, one per corner
            Cand cand = null;
            if (!safe && queue.Count > 0) cand = queue.Dequeue();   // a planned neighbor

            float w, d, x, z;
            if (cand != null)
            {
                w = cand.w; d = cand.d; x = cand.x; z = cand.z;
            }
            else
            {
                w = Random.Range(8f, 14f);
                d = Random.Range(8f, 14f);
                x = Random.Range(-Half + w / 2f + 3f, Half - w / 2f - 3f);
                z = Random.Range(-Half + d / 2f + 3f, Half - d / 2f - 3f);
            }
            if (safe)
            {
                w = 12f; d = 12f;
                x = (placed % 2 == 0 ? 1f : -1f) * 50f;
                z = (placed < 2 ? 1f : -1f) * 50f;
            }
            if (Mathf.Abs(x) > Half - w / 2f - 3f || Mathf.Abs(z) > Half - d / 2f - 3f) continue;

            // keep the roads and the spawn area free
            if (Mathf.Abs(x) < 8f + w / 2f || Mathf.Abs(z) < 8f + d / 2f) continue;

            float mar = cand != null ? 1.5f : 2.5f;   // dense city: buildings can stand close together
            Rect area = new Rect(x - w / 2f - mar, z - d / 2f - mar, w + 2f * mar, d + 2f * mar);
            bool free = true;
            foreach (Rect r in blocks)
            {
                if (area.Overlaps(r)) { free = false; break; }
            }
            if (!free) continue;

            // some big buildings have 2-4 floors joined by stairs
            int storeys = 1;
            bool multi = !safe && w >= 10f && d >= 10f && multiCount < 18 && (cand != null ? cand.ha > 8f : Random.value < 0.5f);
            float h;
            if (multi)
            {
                storeys = cand != null ? Mathf.Clamp(Mathf.RoundToInt(cand.ha / Storeys.FloorH), 2, 4) : Random.Range(2, 5);
                h = Storeys.FloorH * storeys;
                multiCount++;
            }
            else h = safe ? 6.5f : (cand != null ? Mathf.Clamp(cand.ha + Random.Range(-1f, 1f), 5f, 14.5f) : Random.Range(5f, 12f));
            float t = 0.4f;                                  // wall thickness
            float tint = Random.Range(0.8f, 1.1f);
            Texture2D tex = wallTex[Random.Range(0, wallTex.Length)];
            Transform b = new GameObject("Building").transform;
            b.SetParent(root, false);
            AddBlock(x, z, w, d);

            // floor
            GameObject floor = Util.Prim(PrimitiveType.Cube, "Floor", b, new Vector3(x, 0.05f, z), new Vector3(w - 0.2f, 0.1f, d - 0.2f), Color.white, true);
            Util.Texture(floor, floorTex, w / 3f, d / 3f, 1.5f);

            // walls: back (+z), east (+x), west (-x)
            WallPart(b, new Vector3(x, h / 2f, z + d / 2f - t / 2f), new Vector3(w, h, t), tex, tint);
            WallPart(b, new Vector3(x + w / 2f - t / 2f, h / 2f, z), new Vector3(t, h, d - 2f * t), tex, tint);
            WallPart(b, new Vector3(x - w / 2f + t / 2f, h / 2f, z), new Vector3(t, h, d - 2f * t), tex, tint);

            // front wall (-z) with a doorway you can walk through
            float dx = safe ? x : x + Random.Range(-w / 4f, w / 4f);
            float gap = 2.2f;
            float left = (dx - gap / 2f) - (x - w / 2f);
            float right = (x + w / 2f) - (dx + gap / 2f);
            float fz = z - d / 2f + t / 2f;
            WallPart(b, new Vector3(x - w / 2f + left / 2f, h / 2f, fz), new Vector3(left, h, t), tex, tint);
            WallPart(b, new Vector3(x + w / 2f - right / 2f, h / 2f, fz), new Vector3(right, h, t), tex, tint);
            float lintel = h - 2.6f;
            WallPart(b, new Vector3(dx, 2.6f + lintel / 2f, fz), new Vector3(gap, lintel, t), tex, tint);
            Util.SharedPrim(PrimitiveType.Cube, "DoorPost", b, new Vector3(dx - gap / 2f, 1.3f, z - d / 2f - 0.05f), new Vector3(0.18f, 2.6f, 0.5f), sill, false);
            Util.SharedPrim(PrimitiveType.Cube, "DoorPost", b, new Vector3(dx + gap / 2f, 1.3f, z - d / 2f - 0.05f), new Vector3(0.18f, 2.6f, 0.5f), sill, false);

            // ceiling over the room, and the walkable roof on top
            if (h > 3.8f && !multi)
                Util.Prim(PrimitiveType.Cube, "Ceiling", b, new Vector3(x, 3.5f, z), new Vector3(w - 0.2f, 0.2f, d - 0.2f), new Color(0.12f, 0.12f, 0.12f), true);
            Util.Prim(PrimitiveType.Cube, "Roof", b, new Vector3(x, h + 0.08f, z), new Vector3(w + 0.3f, 0.16f, d + 0.3f), roofColor, true);

            // parapet on three sides; the east side is open where the ladder arrives
            float ph = 0.7f;
            Util.SharedPrim(PrimitiveType.Cube, "Parapet", b, new Vector3(x, h + ph / 2f, z + d / 2f), new Vector3(w + 0.3f, ph, 0.25f), sill, false);
            Util.SharedPrim(PrimitiveType.Cube, "Parapet", b, new Vector3(x, h + ph / 2f, z - d / 2f), new Vector3(w + 0.3f, ph, 0.25f), sill, false);
            Util.SharedPrim(PrimitiveType.Cube, "Parapet", b, new Vector3(x - w / 2f, h + ph / 2f, z), new Vector3(0.25f, ph, d), sill, false);
            Util.SharedPrim(PrimitiveType.Cube, "AC", b, new Vector3(x - w / 4f, h + 0.7f, z + Random.Range(-d / 4f, d / 4f)), new Vector3(1.6f, 1.0f, 1.2f), new Color(0.3f, 0.32f, 0.33f), false);

            // rooftop ladder on the east wall
            float lz = z + Random.Range(-d / 4f, d / 4f);
            float lx = x + w / 2f + 0.1f;
            Util.SharedPrim(PrimitiveType.Cube, "Rail", b, new Vector3(lx, (h + 0.4f) / 2f, lz - 0.32f), new Vector3(0.07f, h + 0.4f, 0.07f), ladderColor, false);
            Util.SharedPrim(PrimitiveType.Cube, "Rail", b, new Vector3(lx, (h + 0.4f) / 2f, lz + 0.32f), new Vector3(0.07f, h + 0.4f, 0.07f), ladderColor, false);
            for (float ry = 0.5f; ry < h + 0.3f; ry += 0.5f)
                Util.SharedPrim(PrimitiveType.Cube, "Rung", b, new Vector3(lx, ry, lz), new Vector3(0.05f, 0.05f, 0.68f), ladderColor, false);
            Ladder lad = new Ladder();
            lad.pos = new Vector3(x + w / 2f, 0f, lz);
            lad.normal = new Vector3(1f, 0f, 0f);
            lad.height = h + 0.2f;
            Ladders.Add(lad);

            // rows of windows on the front and back faces, a few lit at night
            int floors = multi ? storeys : Mathf.Max(1, Mathf.FloorToInt((h - 1f) / 3.2f));
            float floorStep = multi ? Storeys.FloorH : 3.2f;
            for (int f = 0; f < floors; f++)
            {
                float wy = 2.6f + f * floorStep;
                if (wy > h - 1f) break;
                for (int i = -1; i <= 1; i++)
                {
                    float wx = x + i * (w / 3.4f);
                    for (int face = -1; face <= 1; face += 2)
                    {
                        if (face == -1 && Mathf.Abs(wx - dx) < 1.8f) continue;   // keep the doorway clear
                        float wz = z + face * (d / 2f + 0.03f);
                        bool lit = Random.value < 0.2f;
                        GameObject win = Util.SharedPrim(PrimitiveType.Cube, "Window", b, new Vector3(wx, wy, wz),
                                                         new Vector3(1.3f, 1.5f, 0.06f), lit ? litColor : glass, lit);
                        if (lit) LitWindows.Add(win.GetComponent<Renderer>());
                        Util.SharedPrim(PrimitiveType.Cube, "Sill", b, new Vector3(wx, wy - 0.85f, wz + face * 0.06f),
                                        new Vector3(1.6f, 0.12f, 0.2f), sill, false);
                        Details.WindowFrame(b, new Vector3(wx, wy, wz), face);
                    }
                }
            }

            // ----- inside: light, loot chest, furniture -----
            GameObject lightGo = new GameObject("RoomLight");
            lightGo.transform.SetParent(b, false);
            lightGo.transform.position = new Vector3(x, 2.8f, z);
            Light rl = lightGo.AddComponent<Light>();
            rl.type = LightType.Point;
            rl.color = new Color(1f, 0.85f, 0.6f);
            rl.range = Mathf.Max(w, d) * 0.9f;
            rl.intensity = 1f;
            rl.shadows = LightShadows.None;
            InteriorLights.Add(rl);

            LootChest.Create(b, new Vector3(x + Random.Range(-w / 3f, w / 3f), 0.1f, z + d / 2f - t - 0.5f), 180f);

            float tx = x + Random.Range(-w / 5f, w / 5f);
            float tz = z + Random.Range(-d / 8f, d / 8f);
            Util.Prim(PrimitiveType.Cube, "Table", b, new Vector3(tx, 0.55f, tz), new Vector3(1.7f, 0.9f, 0.9f), furniture, true);
            if (Random.value < 0.2f)   // a weapon waiting on the table
            {
                WeaponType wt = (WeaponType)Random.Range(1, Weapons.All.Length);
                Pickup.Spawn(new Vector3(tx, 1.35f, tz), PickupKind.Weapon, 1, wt, 0f);
            }

            if (!multi)   // (the stairs take the side walls of multi-storey buildings)
            {
                Util.Prim(PrimitiveType.Cube, "Shelf", b, new Vector3(x - w / 2f + t + 0.3f, 1.1f, z + Random.Range(-d / 4f, d / 4f)), new Vector3(0.5f, 2.0f, 2.4f), furniture * 0.8f, true);
                Util.Prim(PrimitiveType.Cylinder, "Barrel", b, new Vector3(x + w / 2f - t - 0.6f, 0.6f, z - d / 2f + t + 1.0f), new Vector3(0.7f, 0.5f, 0.7f), new Color(0.4f, 0.12f, 0.1f), true);
            }

            Details.Exterior(b, x, z, w, d, h, dx, gap);
            Details.Interior(b, x, z, w, d, dx, safe, multi);
            if (multi)
            {
                // the roof hatch now leads to the top floor
                Hatch ht = Hatches[Hatches.Count - 1];
                float topY = Storeys.LevelY(storeys - 1);
                ht.innerPoint = new Vector3(ht.innerPoint.x, topY, ht.innerPoint.z);
                ht.innerLand = new Vector3(ht.innerLand.x, topY + 0.05f, ht.innerLand.z);
                Storeys.Build(b, x, z, w, d, storeys, t, floorTex);
            }

            BuildingInfo info = new BuildingInfo();
            info.rect = new Rect(x - w / 2f + t, z - d / 2f + 0.1f, w - 2f * t, d - t - 0.1f);
            info.doorOut = new Vector3(dx, 0.1f, z - d / 2f - 1.3f);
            info.inside = new Vector3(x, 0.1f, z - d / 4f);
            info.safe = safe;
            info.storeys = storeys;
            info.height = h;
            Buildings.Add(info);
            if (safe)
            {
                Details.SafeHouse(root, b, x, z, w, d);
                AddBlock(x, z, 29f, 29f);   // keep the UV circle free of other buildings
            }

            // zombies may wait inside near the front corners
            if (!safe && !multi)
            {
                InteriorSpots.Add(new Vector3(x - w / 3f, 0.2f, z - d / 3f));
                InteriorSpots.Add(new Vector3(x + w / 3f, 0.2f, z - d / 3f));
            }
            else if (multi)   // the side walls are taken by the stairs
            {
                InteriorSpots.Add(new Vector3(x - w / 6f, 0.2f, z - d / 4f));
                InteriorSpots.Add(new Vector3(x + w / 6f, 0.2f, z + d / 8f));
            }

            // rooftop bridge to the building this one was planned next to
            if (cand != null) MakeBridge(b, cand, x, z, w, d, h);

            // maybe plan a close neighbor (east or north) that can be linked by a bridge
            if (!safe && Random.value < 0.7f)
            {
                Cand n = new Cand();
                n.w = Random.Range(8f, 14f);
                n.d = Random.Range(8f, 14f);
                n.axis = Random.value < 0.5f ? 0 : 1;
                float g = Random.Range(3.2f, 5f);
                if (n.axis == 0)
                {
                    n.x = x + w / 2f + g + n.w / 2f;
                    n.z = z + Random.Range(-d / 3f, d / 3f);
                }
                else
                {
                    n.z = z + d / 2f + g + n.d / 2f;
                    n.x = x + Random.Range(-w / 3f, w / 3f);
                }
                n.xa = x; n.za = z; n.wa = w; n.da = d; n.ha = h; n.lza = lz;
                queue.Enqueue(n);
            }
            placed++;
        }
    }

    // a plank or a ladder laid between two close rooftops
    static void MakeBridge(Transform b, Cand c, float x, float z, float w, float d, float h)
    {
        float y1 = c.ha + 0.16f, y2 = h + 0.16f;
        Vector3 p1, p2;
        if (c.axis == 0)
        {
            float lo = Mathf.Max(c.za - c.da / 2f, z - d / 2f) + 1.3f;
            float hi = Mathf.Min(c.za + c.da / 2f, z + d / 2f) - 1.3f;
            if (hi < lo) return;
            float zc = Random.Range(lo, hi);
            if (Mathf.Abs(zc - c.lza) < 1.1f) zc = (c.lza + 1.5f <= hi) ? c.lza + 1.5f : c.lza - 1.5f;   // keep clear of the ladder
            if (zc < lo || zc > hi) return;
            p1 = new Vector3(c.xa + c.wa / 2f - 0.8f, y1, zc);
            p2 = new Vector3(x - w / 2f + 0.8f, y2, zc);
        }
        else
        {
            float lo = Mathf.Max(c.xa - c.wa / 2f, x - w / 2f) + 1.3f;
            float hi = Mathf.Min(c.xa + c.wa / 2f, x + w / 2f) - 2.4f;   // stay away from the east edge (ladders, hatch)
            if (hi < lo) return;
            float xc = Random.Range(lo, hi);
            p1 = new Vector3(xc, y1, c.za + c.da / 2f - 0.8f);
            p2 = new Vector3(xc, y2, z - d / 2f + 0.8f);
        }

        Vector3 dir = p2 - p1;
        float len = dir.magnitude;
        Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
        Vector3 mid = (p1 + p2) / 2f;
        Color wood = new Color(0.36f, 0.24f, 0.14f);
        Color metal = new Color(0.55f, 0.5f, 0.3f);

        bool ladder = Random.value < 0.4f;
        GameObject deck = Util.Prim(PrimitiveType.Cube, "Bridge", b, mid, new Vector3(ladder ? 0.9f : 1.1f, 0.1f, len), wood, true);
        deck.transform.rotation = rot;

        if (!ladder)
        {
            // cross battens on the plank
            for (float s = 0.3f; s < len - 0.2f; s += 0.7f)
            {
                GameObject bat = Util.SharedPrim(PrimitiveType.Cube, "Batten", b, p1 + dir.normalized * s + Vector3.up * 0.07f, new Vector3(1.2f, 0.04f, 0.1f), wood * 0.7f, false);
                bat.transform.rotation = rot;
            }
        }
        else
        {
            // a ladder laid flat across the gap
            deck.GetComponent<MeshRenderer>().enabled = false;
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject rail = Util.SharedPrim(PrimitiveType.Cube, "Rail", b, mid + rot * Vector3.right * (side * 0.38f) + Vector3.up * 0.04f, new Vector3(0.07f, 0.07f, len), metal, false);
                rail.transform.rotation = rot;
            }
            for (float s = 0.2f; s < len - 0.1f; s += 0.4f)
            {
                GameObject rung = Util.SharedPrim(PrimitiveType.Cube, "Rung", b, p1 + dir.normalized * s + Vector3.up * 0.05f, new Vector3(0.8f, 0.05f, 0.05f), metal, false);
                rung.transform.rotation = rot;
            }
        }
    }

    static void BuildCars(Transform root)
    {
        Color[] colors =
        {
            new Color(0.5f, 0.1f, 0.1f), new Color(0.15f, 0.2f, 0.4f),
            new Color(0.35f, 0.35f, 0.37f), new Color(0.3f, 0.3f, 0.12f)
        };
        Color glass = new Color(0.05f, 0.07f, 0.1f);
        Color tire = new Color(0.04f, 0.04f, 0.04f);
        Texture2D rust = Util.Noise("rust", new Color(0.55f, 0.5f, 0.45f), new Color(1f, 0.9f, 0.8f), 6f, 0.3f, 20);

        int placed = 0;
        int tries = 0;
        while (placed < 26 && tries++ < 500)
        {
            Vector3 p = new Vector3(Random.Range(-Half + 6f, Half - 6f), 0f, Random.Range(-Half + 6f, Half - 6f));
            if (p.magnitude < 8f || IsBlocked(p, 3.5f)) continue;

            Transform car = new GameObject("Car").transform;
            car.SetParent(root, false);
            car.position = p;
            car.rotation = Quaternion.Euler(0, Random.value < 0.5f ? 0f : 90f, 0);
            Color c = colors[Random.Range(0, colors.Length)];

            GameObject body = Util.Prim(PrimitiveType.Cube, "Body", car, new Vector3(0, 0.75f, 0), new Vector3(1.9f, 0.7f, 4.2f), c, true);
            Util.Texture(body, rust, 1f, 2f);
            GameObject cab = Util.Prim(PrimitiveType.Cube, "Cab", car, new Vector3(0, 1.36f, -0.2f), new Vector3(1.7f, 0.6f, 2.0f), c * 0.85f, true);
            Util.Texture(cab, rust, 1f, 1f);

            // windows, lights, bumpers
            Util.SharedPrim(PrimitiveType.Cube, "WindowSide", car, new Vector3(0f, 1.38f, -0.2f), new Vector3(1.74f, 0.42f, 1.6f), glass, false);
            Util.SharedPrim(PrimitiveType.Cube, "WindowFront", car, new Vector3(0f, 1.36f, 0.78f), new Vector3(1.5f, 0.45f, 0.06f), glass, false);
            Util.SharedPrim(PrimitiveType.Cube, "Head", car, new Vector3(-0.65f, 0.8f, 2.11f), new Vector3(0.4f, 0.18f, 0.05f), new Color(0.9f, 0.9f, 0.75f), false);
            Util.SharedPrim(PrimitiveType.Cube, "Head", car, new Vector3(0.65f, 0.8f, 2.11f), new Vector3(0.4f, 0.18f, 0.05f), new Color(0.9f, 0.9f, 0.75f), false);
            Util.SharedPrim(PrimitiveType.Cube, "Tail", car, new Vector3(-0.65f, 0.8f, -2.11f), new Vector3(0.4f, 0.18f, 0.05f), new Color(0.6f, 0.05f, 0.05f), false);
            Util.SharedPrim(PrimitiveType.Cube, "Tail", car, new Vector3(0.65f, 0.8f, -2.11f), new Vector3(0.4f, 0.18f, 0.05f), new Color(0.6f, 0.05f, 0.05f), false);
            Util.SharedPrim(PrimitiveType.Cube, "Bumper", car, new Vector3(0f, 0.5f, 2.12f), new Vector3(1.95f, 0.18f, 0.12f), new Color(0.15f, 0.15f, 0.15f), false);
            Util.SharedPrim(PrimitiveType.Cube, "Bumper", car, new Vector3(0f, 0.5f, -2.12f), new Vector3(1.95f, 0.18f, 0.12f), new Color(0.15f, 0.15f, 0.15f), false);

            // four wheels
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    GameObject wheel = Util.SharedPrim(PrimitiveType.Cylinder, "Wheel", car, new Vector3(sx * 0.95f, 0.34f, sz * 1.35f), new Vector3(0.68f, 0.12f, 0.68f), tire, false);
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
            }

            AddBlock(p.x, p.z, 4.6f, 4.6f);
            placed++;
        }
    }

    static void BuildCrates(Transform root)
    {
        Texture2D wood = Util.Noise("wood", new Color(0.2f, 0.12f, 0.06f), new Color(0.48f, 0.32f, 0.16f), 3f, 0.25f, 30);
        Color strap = new Color(0.12f, 0.08f, 0.05f);
        int placed = 0;
        int tries = 0;
        while (placed < 50 && tries++ < 500)
        {
            Vector3 p = new Vector3(Random.Range(-Half + 4f, Half - 4f), 0f, Random.Range(-Half + 4f, Half - 4f));
            if (p.magnitude < 7f || IsBlocked(p, 1.5f)) continue;

            float h = Random.value < 0.5f ? 1f : 1.5f;
            Transform crate = new GameObject("Crate").transform;
            crate.SetParent(root, false);
            crate.position = new Vector3(p.x, 0f, p.z);
            crate.rotation = Quaternion.Euler(0f, Random.Range(0f, 90f), 0f);

            GameObject box = Util.Prim(PrimitiveType.Cube, "Box", crate, new Vector3(0f, h / 2f, 0f), new Vector3(1.2f, h, 1.2f), Color.white, true);
            Util.Texture(box, wood, 1f, 1f);
            // dark straps on the edges
            Util.SharedPrim(PrimitiveType.Cube, "Strap", crate, new Vector3(0f, h / 2f, 0f), new Vector3(1.24f, 0.12f, 1.24f), strap, false);
            Util.SharedPrim(PrimitiveType.Cube, "Strap", crate, new Vector3(0f, h * 0.15f, 0f), new Vector3(1.24f, 0.1f, 1.24f), strap, false);
            AddBlock(p.x, p.z, 1.4f, 1.4f);
            placed++;
        }
    }

    // barrels, dead trees, blood and trash to make the streets feel abandoned
    static void BuildDecor(Transform root)
    {
        Color[] barrelColors = { new Color(0.5f, 0.12f, 0.1f), new Color(0.12f, 0.25f, 0.45f), new Color(0.3f, 0.3f, 0.12f) };
        Texture2D bark = Util.Noise("bark", new Color(0.08f, 0.06f, 0.05f), new Color(0.22f, 0.17f, 0.13f), 3f, 0.25f, 40);

        // barrels
        int n = 0, tries = 0;
        while (n < 30 && tries++ < 500)
        {
            Vector3 p = new Vector3(Random.Range(-Half + 4f, Half - 4f), 0f, Random.Range(-Half + 4f, Half - 4f));
            if (p.magnitude < 7f || IsBlocked(p, 1f)) continue;
            Color c = barrelColors[Random.Range(0, barrelColors.Length)];
            GameObject barrel = Util.Prim(PrimitiveType.Cylinder, "Barrel", root, new Vector3(p.x, 0.5f, p.z), new Vector3(0.7f, 0.5f, 0.7f), c, true);
            Util.SharedPrim(PrimitiveType.Cylinder, "Band", root, new Vector3(p.x, 0.75f, p.z), new Vector3(0.74f, 0.04f, 0.74f), new Color(0.1f, 0.1f, 0.1f), false);
            Util.SharedPrim(PrimitiveType.Cylinder, "Band", root, new Vector3(p.x, 0.25f, p.z), new Vector3(0.74f, 0.04f, 0.74f), new Color(0.1f, 0.1f, 0.1f), false);
            AddBlock(p.x, p.z, 0.8f, 0.8f);
            n++;
        }

        // dead trees
        n = 0; tries = 0;
        while (n < 26 && tries++ < 500)
        {
            Vector3 p = new Vector3(Random.Range(-Half + 4f, Half - 4f), 0f, Random.Range(-Half + 4f, Half - 4f));
            if (p.magnitude < 9f || IsBlocked(p, 2f)) continue;
            float h = Random.Range(3.5f, 6f);
            GameObject trunk = Util.Prim(PrimitiveType.Cylinder, "Trunk", root, new Vector3(p.x, h / 2f, p.z), new Vector3(0.35f, h / 2f, 0.35f), Color.white, true);
            Util.Texture(trunk, bark, 1f, 2f);
            for (int i = 0; i < 4; i++)
            {
                float y = h * Random.Range(0.55f, 0.95f);
                float yaw = Random.Range(0f, 360f);
                GameObject br = Util.SharedPrim(PrimitiveType.Cylinder, "Branch", root, new Vector3(p.x, y, p.z), new Vector3(0.12f, 1.1f, 0.12f), new Color(0.13f, 0.1f, 0.08f), false);
                br.transform.rotation = Quaternion.Euler(0f, yaw, 55f) ;
                br.transform.position = new Vector3(p.x, y, p.z) + br.transform.up * 0.8f;
            }
            AddBlock(p.x, p.z, 0.8f, 0.8f);
            n++;
        }

        // blood splats on the ground (flat dark red discs, no collider)
        for (int i = 0; i < 70; i++)
        {
            Vector3 p = new Vector3(Random.Range(-Half + 3f, Half - 3f), 0.035f, Random.Range(-Half + 3f, Half - 3f));
            if (p.magnitude < 5f || IsBlocked(p, 0f)) continue;
            float r = Random.Range(0.5f, 1.6f);
            Color blood = new Color(Random.Range(0.25f, 0.4f), 0.02f, 0.02f);
            Util.SharedPrim(PrimitiveType.Cylinder, "Blood", root, p, new Vector3(r, 0.005f, r * Random.Range(0.6f, 1f)), blood, false);
        }

        // trash piles
        for (int i = 0; i < 45; i++)
        {
            Vector3 p = new Vector3(Random.Range(-Half + 3f, Half - 3f), 0f, Random.Range(-Half + 3f, Half - 3f));
            if (p.magnitude < 6f || IsBlocked(p, 0.5f)) continue;
            float g = Random.Range(0.1f, 0.3f);
            GameObject t = Util.SharedPrim(PrimitiveType.Cube, "Trash", root, new Vector3(p.x, 0.12f, p.z), new Vector3(Random.Range(0.4f, 1f), 0.25f, Random.Range(0.4f, 1f)), new Color(g, g, g * 0.9f), false);
            t.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 180f), 0f);
        }
    }

    static void BuildLamps(Transform root)
    {
        float[] spots = { -90f, -60f, -30f, 30f, 60f, 90f };
        foreach (float s in spots)
        {
            MakeLamp(root, new Vector3(6.8f, 0f, s), -1f);
            MakeLamp(root, new Vector3(s, 0f, -6.8f), 0f);
        }
    }

    static void MakeLamp(Transform root, Vector3 p, float armDir)
    {
        Color metal = new Color(0.1f, 0.1f, 0.11f);
        Util.Prim(PrimitiveType.Cylinder, "LampPost", root, new Vector3(p.x, 2.6f, p.z), new Vector3(0.16f, 2.6f, 0.16f), metal, true);
        Util.SharedPrim(PrimitiveType.Cylinder, "LampBase", root, new Vector3(p.x, 0.2f, p.z), new Vector3(0.4f, 0.2f, 0.4f), metal, false);
        Vector3 head = new Vector3(p.x + armDir * 0.6f, 5.25f, p.z + (armDir == 0f ? 0.6f : 0f));
        Util.SharedPrim(PrimitiveType.Cube, "LampArm", root, new Vector3((p.x + head.x) / 2f, 5.25f, (p.z + head.z) / 2f),
                        new Vector3(armDir == 0f ? 0.1f : 0.8f, 0.1f, armDir == 0f ? 0.8f : 0.1f), metal, false);
        GameObject bulb = Util.SharedPrim(PrimitiveType.Sphere, "LampBulb", root, head + Vector3.down * 0.15f, new Vector3(0.5f, 0.3f, 0.5f), new Color(1f, 0.9f, 0.6f), true);

        Light l = bulb.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.82f, 0.5f);
        l.range = 16f;
        l.intensity = 0f;
        l.shadows = LightShadows.None;
        Lamps.Add(l);
        LampBulbs.Add(bulb.GetComponent<Renderer>());
        AddBlock(p.x, p.z, 0.4f, 0.4f);
    }
}
