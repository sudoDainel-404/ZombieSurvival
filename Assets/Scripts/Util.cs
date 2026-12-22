using System.Collections.Generic;
using UnityEngine;

public static class Util
{
    // Creates a colored primitive. All models in this game are built from these.
    public static GameObject Prim(PrimitiveType type, string name, Transform parent,
                                  Vector3 localPos, Vector3 scale, Color color, bool collider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        // one shared material per color (batching friendly). Code that changes a single
        // object later uses renderer.material, which makes a private copy first.
        go.GetComponent<Renderer>().sharedMaterial = SharedMat(go.GetComponent<Renderer>(), color, false);
        if (!collider)
            Object.Destroy(go.GetComponent<Collider>());
        if (batch != null) batch.Add(go);
        return go;
    }

    // Same, but the surface is a glowing (unlit) color: windows, eyes, bulbs.
    public static GameObject GlowPrim(PrimitiveType type, string name, Transform parent,
                                      Vector3 localPos, Vector3 scale, Color color)
    {
        GameObject go = Prim(type, name, parent, localPos, scale, color, false);
        Shader sh = Shader.Find("Unlit/Color");
        if (sh != null)
        {
            Material m = new Material(sh);
            m.color = color;
            go.GetComponent<Renderer>().material = m;
        }
        return go;
    }

    // ---------------------------------------------------------------- shared materials
    // Many small decorations (windows, doors, parapets) share ONE material per color,
    // so Unity can batch them and the game stays fast on phones.
    static readonly Dictionary<string, Material> shared = new Dictionary<string, Material>();

    static Material SharedMat(Renderer r, Color color, bool glow)
    {
        string key = color.ToString() + (glow ? "g" : "l");
        Material m;
        if (!shared.TryGetValue(key, out m) || m == null)
        {
            Material template = r.sharedMaterial;
            Shader unlit = glow ? Shader.Find("Unlit/Color") : null;
            m = unlit != null ? new Material(unlit) : new Material(template);
            m.color = color;
            m.SetFloat("_Glossiness", 0.12f);
            shared[key] = m;
        }
        return m;
    }

    // ---------------------------------------------------------------- static batching
    // While the world is being built, every plain primitive is remembered. At the end they are
    // merged into a few big meshes per map cell (far fewer draw calls). Pickups and chests move,
    // so they are left out.
    static List<GameObject> batch;

    public static void BeginBatch() { batch = new List<GameObject>(); }

    public static void EndBatch()
    {
        List<GameObject> list = batch;
        batch = null;
        if (list == null) return;

        Dictionary<int, List<GameObject>> cells = new Dictionary<int, List<GameObject>>();
        foreach (GameObject go in list)
        {
            if (go == null) continue;
            Renderer r = go.GetComponent<Renderer>();
            MeshFilter mf = go.GetComponent<MeshFilter>();
            if (r == null || !r.enabled || mf == null || mf.sharedMesh == null) continue;
            if (go.GetComponentInParent<Pickup>() != null || go.GetComponentInParent<LootChest>() != null ||
                go.GetComponentInParent<FireFlicker>() != null) continue;
            Vector3 p = go.transform.position;
            int key = Mathf.FloorToInt((p.x + 500f) / 40f) * 1000 + Mathf.FloorToInt((p.z + 500f) / 40f);
            List<GameObject> l;
            if (!cells.TryGetValue(key, out l)) { l = new List<GameObject>(); cells[key] = l; }
            l.Add(go);
        }
        foreach (KeyValuePair<int, List<GameObject>> kv in cells)
        {
            GameObject cellRoot = new GameObject("Batch" + kv.Key);
            StaticBatchingUtility.Combine(kv.Value.ToArray(), cellRoot);
        }
    }

    public static GameObject SharedPrim(PrimitiveType type, string name, Transform parent,
                                        Vector3 localPos, Vector3 scale, Color color, bool glow)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        Object.Destroy(go.GetComponent<Collider>());

        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = SharedMat(r, color, glow);
        if (batch != null) batch.Add(go);
        return go;
    }

    // ---------------------------------------------------------------- textures
    static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

    // Soft procedural noise texture between two colors (concrete, asphalt, dirt...).
    // grain = amount of fine speckle, blotch = size of large stains.
    public static Texture2D Noise(string key, Color a, Color b, float blotch, float grain, int seed)
    {
        Texture2D t;
        if (cache.TryGetValue(key, out t) && t != null) return t;

        const int size = 128;
        t = new Texture2D(size, size, TextureFormat.RGB24, true);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Bilinear;
        System.Random rnd = new System.Random(seed);
        float ox = seed * 13.7f, oy = seed * 7.3f;

        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size, v = (float)y / size;
                // tileable value: blend of perlin samples wrapped around the edges
                float n = Tileable(u, v, blotch, ox, oy) * 0.65f + Tileable(u, v, blotch * 3f, ox + 40f, oy + 40f) * 0.35f;
                float speck = ((float)rnd.NextDouble() - 0.5f) * grain;
                px[y * size + x] = Color.Lerp(a, b, Mathf.Clamp01(n + speck));
            }
        }
        t.SetPixels(px);
        t.Apply(true);
        cache[key] = t;
        return t;
    }

    static float Tileable(float u, float v, float freq, float ox, float oy)
    {
        float f = Mathf.Max(1f, Mathf.Round(freq));
        float p00 = Mathf.PerlinNoise(ox + u * f, oy + v * f);
        float p10 = Mathf.PerlinNoise(ox + (u - 1f) * f, oy + v * f);
        float p01 = Mathf.PerlinNoise(ox + u * f, oy + (v - 1f) * f);
        float p11 = Mathf.PerlinNoise(ox + (u - 1f) * f, oy + (v - 1f) * f);
        return Mathf.Lerp(Mathf.Lerp(p00, p10, u), Mathf.Lerp(p01, p11, u), v);
    }

    // Puts a texture on an object and repeats it tx x ty times.
    public static void Texture(GameObject go, Texture2D tex, float tx, float ty)
    {
        Material m = go.GetComponent<Renderer>().material;
        m.mainTexture = tex;
        m.mainTextureScale = new Vector2(tx, ty);
    }

    // ---------------------------------------------------------------- structured textures
    // 0 brick, 1 concrete panels, 2 planks, 3 floor tiles, 4 cracked asphalt, 5 siding
    public static Texture2D Pattern(string key, int kind, Color a, Color b, Color line, int seed)
    {
        Texture2D t;
        if (cache.TryGetValue(key, out t) && t != null) return t;

        const int size = 256;
        t = new Texture2D(size, size, TextureFormat.RGB24, true);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Bilinear;
        t.anisoLevel = 4;
        System.Random rnd = new System.Random(seed);
        float ox = seed * 11.3f, oy = seed * 5.7f;
        Color[] px = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size, v = (float)y / size;
                float n = Tile2(u, v, 6, 6, ox, oy) * 0.6f + Tile2(u, v, 18, 18, ox + 30f, oy + 30f) * 0.4f;
                float speck = ((float)rnd.NextDouble() - 0.5f) * 0.12f;
                Color c;

                if (kind == 0)          // brick: 16 per row, 32 rows
                {
                    int row = y / 8;
                    int xo = (x + (row % 2) * 8) % size;
                    int bx = xo % 16, by = y % 8;
                    int id = (xo / 16) * 37 + row * 101;
                    float tone = (Mathf.Abs(Mathf.Sin(id * 12.9898f) * 43758.5f) % 1f);
                    bool mortar = bx < 1 || by < 1;
                    if (mortar) c = line * (0.8f + 0.3f * n);
                    else
                    {
                        c = Color.Lerp(a, b, Mathf.Clamp01(tone * 0.7f + n * 0.3f + speck));
                        if (by == 1 || bx == 1) c *= 1.12f;   // lit edge
                        if (by == 7) c *= 0.85f;              // shaded edge
                    }
                }
                else if (kind == 1)     // concrete panels with seams and rain streaks
                {
                    float streak = Tile2(u, v, 24, 2, ox + 9f, oy + 9f);
                    c = Color.Lerp(a, b, Mathf.Clamp01(n * 0.7f + streak * 0.35f + speck));
                    bool seam = (x % 128) < 2 || (y % 128) < 2;
                    if (seam) c = Color.Lerp(c, line, 0.7f);
                }
                else if (kind == 2)     // vertical planks
                {
                    int pl = x / 32, px2 = x % 32;
                    float tone = (Mathf.Abs(Mathf.Sin(pl * 78.233f + seed) * 43758.5f) % 1f);
                    float grain = Tile2(u, v, 96, 2, ox + 3f, oy + 3f);
                    c = Color.Lerp(a, b, Mathf.Clamp01(tone * 0.5f + grain * 0.5f + speck));
                    if (px2 < 1 || (y + pl * 53) % 256 < 1) c = line;
                }
                else if (kind == 3)     // floor tiles
                {
                    int tx = x / 32, ty = y / 32;
                    float tone = ((tx + ty) % 2 == 0) ? 0.35f : 0.65f;
                    c = Color.Lerp(a, b, Mathf.Clamp01(tone + (n - 0.5f) * 0.6f + speck));
                    if (x % 32 < 1 || y % 32 < 1) c = line;
                }
                else if (kind == 4)     // asphalt (cracks added below)
                {
                    c = Color.Lerp(a, b, Mathf.Clamp01(n * 0.8f + speck * 2.5f));
                }
                else                    // horizontal siding
                {
                    int bd = y / 16, by = y % 16;
                    float tone = (Mathf.Abs(Mathf.Sin(bd * 31.7f + seed) * 43758.5f) % 1f);
                    c = Color.Lerp(a, b, Mathf.Clamp01(tone * 0.4f + n * 0.6f + speck));
                    if (by < 2) c = Color.Lerp(c, line, 0.8f);
                    else if (by > 13) c *= 0.88f;
                }
                px[y * size + x] = c;
            }
        }

        if (kind == 4)   // random-walk cracks that wrap around the edges
        {
            for (int k = 0; k < 7; k++)
            {
                float cx = rnd.Next(size), cy = rnd.Next(size), ang = (float)rnd.NextDouble() * 6.28f;
                for (int step = 0; step < 90; step++)
                {
                    ang += ((float)rnd.NextDouble() - 0.5f) * 0.9f;
                    cx += Mathf.Cos(ang) * 2f; cy += Mathf.Sin(ang) * 2f;
                    int ix = ((int)cx % size + size) % size, iy = ((int)cy % size + size) % size;
                    px[iy * size + ix] = line;
                }
            }
        }

        t.SetPixels(px);
        t.Apply(true);
        cache[key] = t;
        return t;
    }

    static float Tile2(float u, float v, int fx, int fy, float ox, float oy)
    {
        float p00 = Mathf.PerlinNoise(ox + u * fx, oy + v * fy);
        float p10 = Mathf.PerlinNoise(ox + (u - 1f) * fx, oy + v * fy);
        float p01 = Mathf.PerlinNoise(ox + u * fx, oy + (v - 1f) * fy);
        float p11 = Mathf.PerlinNoise(ox + (u - 1f) * fx, oy + (v - 1f) * fy);
        return Mathf.Lerp(Mathf.Lerp(p00, p10, u), Mathf.Lerp(p01, p11, u), v);
    }

    // ---------------------------------------------------------------- normal maps
    static readonly Dictionary<int, Texture2D> normals = new Dictionary<int, Texture2D>();

    // Builds a normal map from the brightness of a texture, so bricks, seams and cracks get depth.
    public static void Bump(GameObject go, Texture2D src, float strength)
    {
        Texture2D nm;
        int key = src.GetInstanceID() * 31 + Mathf.RoundToInt(strength * 10f);
        if (!normals.TryGetValue(key, out nm) || nm == null)
        {
            int w = src.width, h = src.height;
            Color[] s = src.GetPixels();
            float[] lum = new float[w * h];
            for (int i = 0; i < lum.Length; i++) lum[i] = s[i].grayscale;

            Color[] o = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float l = lum[y * w + (x + w - 1) % w], r = lum[y * w + (x + 1) % w];
                    float d = lum[((y + h - 1) % h) * w + x], u = lum[((y + 1) % h) * w + x];
                    Vector3 n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                    float nx = n.x * 0.5f + 0.5f, ny = n.y * 0.5f + 0.5f, nz = n.z * 0.5f + 0.5f;
                    o[y * w + x] = new Color(nx, ny, nz, nx);   // alpha = x so it works with DXT5nm decoding too
                }
            }
            nm = new Texture2D(w, h, TextureFormat.RGBA32, true, true);
            nm.wrapMode = TextureWrapMode.Repeat;
            nm.SetPixels(o);
            nm.Apply(true);
            normals[key] = nm;
        }
        Material m = go.GetComponent<Renderer>().material;
        m.SetTexture("_BumpMap", nm);
        m.SetFloat("_BumpScale", 1f);
        m.EnableKeyword("_NORMALMAP");
        m.mainTextureScale = m.mainTextureScale;   // keep tiling; bump uses the same scale
    }

    // Texture + normal map in one call.
    public static void Texture(GameObject go, Texture2D tex, float tx, float ty, float bump)
    {
        Texture(go, tex, tx, ty);
        if (bump > 0f) Bump(go, tex, bump);
    }

    // ---------------------------------------------------------------- text signs
    static Font font;

    // Text that stands on a wall. 'outward' is the direction the wall faces.
    public static TextMesh Text(string text, Transform parent, Vector3 pos, Vector3 outward, float size, Color color)
    {
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) return null;
        GameObject go = new GameObject("Sign");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(-outward, Vector3.up);
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = font;
        tm.fontSize = 64;
        tm.characterSize = size;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        return tm;
    }
}
