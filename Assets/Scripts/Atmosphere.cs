using UnityEngine;

// Sky, sun/moon, stars, clouds, floating dust and the final screen grading.
// Everything is generated in code.
public class Atmosphere : MonoBehaviour
{
    Camera cam;
    Light sun;
    Grade grade;
    Material skyMat, starMat, moonMat, cloudMat, dustMat;
    ParticleSystem stars, dust;
    Transform moon, clouds;
    float cloudSpin;
    AudioSource windSrc, cricketSrc, droneSrc;

    static Texture2D SoftDot(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        t.Apply();
        return t;
    }

    static Texture2D MoonTexture()
    {
        int size = 128;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float disc = r < 0.5f ? 1f : 0f;
                float halo = Mathf.Clamp01(1f - r) * 0.35f;
                float crater = Mathf.PerlinNoise(x * 0.12f, y * 0.12f);
                float v = disc * Mathf.Lerp(0.72f, 1f, crater);
                t.SetPixel(x, y, new Color(0.92f * v + 0.1f, 0.94f * v + 0.12f, 1f, Mathf.Max(disc, halo * halo)));
            }
        t.Apply();
        return t;
    }

    static Texture2D CloudTexture()
    {
        int size = 256;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float n = Mathf.PerlinNoise(u * 5f + 3f, v * 5f + 7f) * 0.55f
                        + Mathf.PerlinNoise(u * 12f + 9f, v * 12f + 1f) * 0.3f
                        + Mathf.PerlinNoise(u * 28f, v * 28f + 5f) * 0.15f;
                float dx = u * 2f - 1f, dy = v * 2f - 1f;
                float edge = Mathf.Clamp01(1.15f - Mathf.Sqrt(dx * dx + dy * dy));
                float a = Mathf.Clamp01((n - 0.46f) * 3.2f) * edge;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * 0.9f));
            }
        t.Apply();
        return t;
    }

    static Material Sprite(Texture2D tex)
    {
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) return null;
        Material m = new Material(sh);
        m.mainTexture = tex;
        return m;
    }

    public void Init(Camera camera, Light sunLight)
    {
        cam = camera;
        sun = sunLight;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.farClipPlane = 500f;
        cam.allowHDR = false;
        grade = cam.gameObject.AddComponent<Grade>();

        // quality: soft shadows, anti-aliasing, sharp textures
        QualitySettings.antiAliasing = 4;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.shadowCascades = Application.isMobilePlatform ? 2 : 4;   // cheaper on phones
        QualitySettings.shadowDistance = 70f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;

        // sky
        Shader sky = Shader.Find("Skybox/Procedural");
        if (sky != null)
        {
            skyMat = new Material(sky);
            skyMat.SetColor("_SkyTint", new Color(0.5f, 0.55f, 0.62f));
            skyMat.SetColor("_GroundColor", new Color(0.18f, 0.18f, 0.17f));
            skyMat.SetFloat("_SunSize", 0.05f);
            skyMat.SetFloat("_AtmosphereThickness", 1.15f);
            RenderSettings.skybox = skyMat;
        }
        RenderSettings.sun = sun;

        // stars (billboard particles that stay still in the sky)
        GameObject sg = new GameObject("Stars");
        sg.transform.SetParent(transform, false);
        stars = sg.AddComponent<ParticleSystem>();
        var sm = stars.main;
        sm.loop = false;
        sm.playOnAwake = false;
        sm.maxParticles = 600;
        sm.simulationSpace = ParticleSystemSimulationSpace.Local;
        var se = stars.emission; se.enabled = false;
        var ss = stars.shape; ss.enabled = false;
        starMat = Sprite(SoftDot(32));
        ParticleSystemRenderer sr = sg.GetComponent<ParticleSystemRenderer>();
        if (starMat != null) sr.sharedMaterial = starMat;
        stars.Play();
        for (int i = 0; i < 450; i++)
        {
            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y);
            if (dir.y < 0.05f) continue;
            ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
            ep.position = dir * 200f;
            ep.startSize = Random.Range(0.8f, 2.2f);
            ep.startLifetime = 1e7f;
            ep.velocity = Vector3.zero;
            float b = Random.Range(0.5f, 1f);
            ep.startColor = new Color(b, b, Mathf.Min(1f, b + 0.1f), 1f);
            stars.Emit(ep, 1);
        }

        // moon
        moonMat = Sprite(MoonTexture());
        GameObject mg = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(mg.GetComponent<Collider>());
        mg.name = "Moon";
        mg.transform.SetParent(transform, false);
        mg.transform.localScale = Vector3.one * 34f;
        if (moonMat != null) mg.GetComponent<Renderer>().sharedMaterial = moonMat;
        moon = mg.transform;

        // clouds: one big sheet that slowly turns above the city
        cloudMat = Sprite(CloudTexture());
        GameObject cg = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(cg.GetComponent<Collider>());
        cg.name = "Clouds";
        cg.transform.SetParent(transform, false);
        cg.transform.localScale = new Vector3(900f, 900f, 1f);
        if (cloudMat != null) cg.GetComponent<Renderer>().sharedMaterial = cloudMat;
        clouds = cg.transform;

        // floating dust
        GameObject dg = new GameObject("Dust");
        dg.transform.SetParent(transform, false);
        dust = dg.AddComponent<ParticleSystem>();
        var dm = dust.main;
        dm.startLifetime = 9f;
        dm.startSpeed = 0f;
        dm.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
        dm.maxParticles = 260;
        dm.simulationSpace = ParticleSystemSimulationSpace.World;
        var de = dust.emission; de.rateOverTime = 30f;
        var dsh = dust.shape;
        dsh.shapeType = ParticleSystemShapeType.Box;
        dsh.scale = new Vector3(30f, 9f, 30f);
        var dn = dust.noise;
        dn.enabled = true;
        dn.strength = 0.5f;
        dn.frequency = 0.25f;
        dustMat = Sprite(SoftDot(32));
        if (dustMat != null) dg.GetComponent<ParticleSystemRenderer>().sharedMaterial = dustMat;
        dust.Play();

        // ambient sound beds
        windSrc = Sfx.Loop(transform, Sfx.Wind, 0.3f);
        cricketSrc = Sfx.Loop(transform, Sfx.Crickets, 0f);
        droneSrc = Sfx.Loop(transform, Sfx.Drone, 0f);
    }

    // dayness: 1 = day, 0 = night; clock as in GameManager (0 = sunrise)
    public void Tick(float dayness, float clock)
    {
        if (cam == null) return;
        float s = Mathf.Sin(clock * Mathf.PI * 2f);   // sun height
        float warm = 1f - Mathf.Clamp01(Mathf.Abs(s) * 3.5f);   // 1 at sunrise / sunset

        if (skyMat != null)
        {
            skyMat.SetFloat("_Exposure", Mathf.Lerp(0.25f, 1.2f, dayness));
            skyMat.SetColor("_SkyTint", Color.Lerp(new Color(0.5f, 0.55f, 0.62f), new Color(0.75f, 0.5f, 0.4f), warm));
        }

        float night = 1f - dayness;
        if (starMat != null) starMat.color = new Color(1f, 1f, 1f, Mathf.Clamp01(night * night * 1.6f));
        if (moonMat != null) moonMat.color = new Color(1f, 1f, 1f, Mathf.Clamp01(night * 2.2f));
        if (cloudMat != null)
        {
            Color day = Color.Lerp(new Color(0.9f, 0.92f, 0.95f), new Color(1f, 0.65f, 0.45f), warm);
            Color nightC = new Color(0.08f, 0.1f, 0.16f);
            Color c = Color.Lerp(nightC, day, dayness);
            c.a = Mathf.Lerp(0.55f, 0.85f, dayness);
            cloudMat.color = c;
        }
        if (dustMat != null) dustMat.color = new Color(0.9f, 0.88f, 0.8f, Mathf.Lerp(0.15f, 0.4f, dayness));

        grade.Tune(dayness);

        // wind is always there, crickets at night, a low drone grows when it is dark
        if (windSrc != null) windSrc.volume = 0.22f + 0.1f * Mathf.Sin(Time.time * 0.2f);
        if (cricketSrc != null) cricketSrc.volume = Mathf.Clamp01(night * 1.6f - 0.2f) * 0.5f;
        if (droneSrc != null) droneSrc.volume = Mathf.Clamp01(night * 1.4f) * 0.35f;
    }

    void LateUpdate()
    {
        if (cam == null) return;
        Vector3 p = cam.transform.position;
        stars.transform.position = p;
        if (sun != null) moon.position = p + sun.transform.forward * 220f;
        moon.rotation = Quaternion.LookRotation(moon.position - p);

        cloudSpin += Time.deltaTime * 0.15f;
        clouds.position = p + Vector3.up * 140f;
        clouds.rotation = Quaternion.Euler(90f, cloudSpin, 0f);

        dust.transform.position = p + Vector3.up * 2.5f;
    }
}

// Full-screen effect on the player camera (uses Resources/ZGrade.shader).
[RequireComponent(typeof(Camera))]
public class Grade : MonoBehaviour
{
    public float hurt;
    Material mat;
    float sat = 0.85f, contrast = 1.08f, vig = 0.55f;
    Color tint = Color.white;

    void Awake()
    {
        Shader sh = Resources.Load<Shader>("ZGrade");
        if (sh == null) sh = Shader.Find("Hidden/ZGrade");
        if (sh != null && sh.isSupported) mat = new Material(sh);
    }

    public void Tune(float dayness)
    {
        sat = Mathf.Lerp(0.7f, 0.88f, dayness);
        contrast = Mathf.Lerp(1.15f, 1.06f, dayness);
        vig = Mathf.Lerp(0.8f, 0.5f, dayness);
        tint = Color.Lerp(new Color(0.88f, 0.96f, 1.08f), new Color(1.04f, 1.0f, 0.93f), dayness);   // cold night, warm day
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (mat == null) { Graphics.Blit(src, dst); return; }
        mat.SetFloat("_Sat", sat);
        mat.SetFloat("_Contrast", contrast);
        mat.SetFloat("_Vig", vig);
        mat.SetFloat("_Grain", 0.05f);
        mat.SetFloat("_Seed", Random.value * 100f);
        mat.SetFloat("_Hurt", hurt);
        mat.SetFloat("_Bloom", Application.isMobilePlatform ? 0f : 0.9f);
        mat.SetColor("_Tint", tint);
        Graphics.Blit(src, dst, mat);
    }
}
