using UnityEngine;

// All sounds are synthesized in code at startup (no audio files needed).
public static class Sfx
{
    const int SR = 22050;
    static bool ready;
    static System.Random rnd = new System.Random(7);

    public static AudioClip Pistol, Shotgun, Swing, Hit, Step, Pickup, Hurt, Click, Heart;
    public static AudioClip Wind, Crickets, Hum, Drone, Death;
    public static AudioClip[] Walker, Brute, Runner, Screech;

    static float R() { return (float)rnd.NextDouble() * 2f - 1f; }

    static AudioClip Make(string name, float[] d)
    {
        AudioClip c = AudioClip.Create(name, d.Length, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    static float[] Buf(float sec) { return new float[Mathf.CeilToInt(sec * SR)]; }

    // crossfade the end into the start so a loop has no click
    static float[] Loopify(float[] b, int fade)
    {
        int n = b.Length - fade;
        float[] o = new float[n];
        for (int i = 0; i < n; i++)
            o[i] = i < fade ? Mathf.Lerp(b[n + i], b[i], i / (float)fade) : b[i];
        return o;
    }

    public static void Init()
    {
        if (ready) return;
        ready = true;

        Pistol = Gun("pistol", 0.4f, 38f, 12f, 0.9f);
        Shotgun = Gun("shotgun", 0.7f, 26f, 8f, 1.3f);
        Swing = MakeSwing();
        Hit = MakeHit("hit", 150f, 0.2f);
        Hurt = MakeHit("hurt", 95f, 0.32f);
        Step = MakeStep();
        Pickup = MakePickup();
        Click = MakeClick();
        Heart = MakeHeart();
        Death = MakeGroan("death", 70f, 1.4f, 3.5f, 0.15f, 0.9f, false);

        Walker = new AudioClip[]
        {
            MakeGroan("w1", 105f, 1.0f, 5f, 0.25f, 0.7f, false),
            MakeGroan("w2", 130f, 0.8f, 6f, 0.3f, 0.7f, false),
            MakeGroan("w3", 90f, 1.2f, 4f, 0.2f, 0.7f, false)
        };
        Brute = new AudioClip[]
        {
            MakeGroan("b1", 55f, 1.3f, 3f, 0.3f, 0.9f, false),
            MakeGroan("b2", 62f, 1.1f, 3.5f, 0.35f, 0.9f, false)
        };
        Runner = new AudioClip[]
        {
            MakeGroan("r1", 190f, 0.6f, 9f, 0.5f, 0.8f, false),
            MakeGroan("r2", 220f, 0.5f, 10f, 0.55f, 0.8f, false)
        };
        Screech = new AudioClip[]
        {
            MakeGroan("s1", 420f, 0.8f, 14f, 0.8f, 0.9f, true),
            MakeGroan("s2", 520f, 0.7f, 16f, 0.8f, 0.9f, true)
        };

        Wind = MakeWind();
        Crickets = MakeCrickets();
        Hum = MakeHum();
        Drone = MakeDrone();
    }

    // ------------------------------------------------------------------ one-shot synthesis
    static AudioClip Gun(string name, float sec, float noiseDecay, float bodyDecay, float boom)
    {
        float[] d = Buf(sec);
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float n = R();
            lp += 0.12f * (n - lp);
            lp2 += 0.03f * (n - lp2);
            float crack = n * Mathf.Exp(-t * noiseDecay * 2.2f);
            float body = lp * Mathf.Exp(-t * noiseDecay * 0.5f) * 1.6f;
            float thump = Mathf.Sin(2f * Mathf.PI * (60f + 90f * Mathf.Exp(-t * 25f)) * t) * Mathf.Exp(-t * bodyDecay) * boom;
            float tail = lp2 * Mathf.Exp(-t * 5f) * 2.5f;   // room echo
            d[i] = Mathf.Clamp((crack * 0.7f + body + thump + tail) * 0.9f, -1f, 1f);
        }
        return Make(name, d);
    }

    static AudioClip MakeSwing()
    {
        float[] d = Buf(0.3f);
        float lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)d.Length;
            float a = 0.03f + 0.25f * Mathf.Sin(Mathf.PI * t);
            lp += a * (R() - lp);
            d[i] = lp * Mathf.Pow(Mathf.Sin(Mathf.PI * t), 2f) * 2.2f;
        }
        return Make("swing", d);
    }

    static AudioClip MakeHit(string name, float f, float sec)
    {
        float[] d = Buf(sec);
        float lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            lp += 0.15f * (R() - lp);
            float body = Mathf.Sin(2f * Mathf.PI * (f * Mathf.Exp(-t * 8f) + 40f) * t) * Mathf.Exp(-t * 18f);
            d[i] = Mathf.Clamp(body * 0.9f + lp * Mathf.Exp(-t * 30f) * 1.5f, -1f, 1f);
        }
        return Make(name, d);
    }

    static AudioClip MakeStep()
    {
        float[] d = Buf(0.16f);
        float lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            lp += 0.08f * (R() - lp);
            d[i] = lp * Mathf.Exp(-t * 32f) * 2.5f + Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-t * 40f) * 0.5f;
        }
        return Make("step", d);
    }

    static AudioClip MakePickup()
    {
        float[] d = Buf(0.3f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float f = t < 0.1f ? 880f : 1320f;
            float tt = t < 0.1f ? t : t - 0.1f;
            d[i] = Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-tt * 18f) * 0.5f;
        }
        return Make("pickup", d);
    }

    static AudioClip MakeClick()
    {
        float[] d = Buf(0.06f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            d[i] = R() * Mathf.Exp(-t * 120f) * 0.5f;
        }
        return Make("click", d);
    }

    static AudioClip MakeHeart()
    {
        float[] d = Buf(1.0f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float a = Mathf.Sin(2f * Mathf.PI * 52f * t) * Mathf.Exp(-t * 14f);
            float t2 = t - 0.22f;
            float b = t2 > 0f ? Mathf.Sin(2f * Mathf.PI * 46f * t2) * Mathf.Exp(-t2 * 14f) * 0.8f : 0f;
            d[i] = (a + b) * 0.9f;
        }
        return Make("heart", d);
    }

    // zombie voice: buzzing harmonics with vibrato, a throat formant and breath noise
    static AudioClip MakeGroan(string name, float f0, float sec, float vibRate, float noiseAmt, float vol, bool screech)
    {
        float[] d = Buf(sec);
        float phase = 0f, lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float u = t / sec;
            float env = Mathf.Clamp01(u * 8f) * Mathf.Pow(1f - u, screech ? 0.8f : 1.4f);
            float f = f0 * (screech ? (0.8f + 0.6f * u) : (1.1f - 0.35f * u)) * (1f + 0.06f * Mathf.Sin(2f * Mathf.PI * vibRate * t));
            phase += f / SR;
            float s = 0f;
            for (int k = 1; k <= 7; k++)
            {
                float amp = 1f / k;
                if (k == 2 || k == 3) amp *= 1.8f;   // vowel-like emphasis
                s += Mathf.Sin(2f * Mathf.PI * phase * k) * amp;
            }
            lp += 0.2f * (R() - lp);
            s = s * 0.28f + lp * noiseAmt;
            d[i] = Mathf.Clamp(s * env * vol, -1f, 1f);
        }
        return Make(name, d);
    }

    // ------------------------------------------------------------------ loops
    static AudioClip MakeWind()
    {
        int fade = SR;
        float[] b = Buf(9f);
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)SR;
            float gust = 0.55f + 0.3f * Mathf.Sin(t * 0.7f) + 0.15f * Mathf.Sin(t * 2.3f + 1f);
            lp += 0.03f * (R() - lp);
            lp2 += 0.008f * (R() - lp2);
            b[i] = (lp * 1.4f + lp2 * 3f) * gust * 0.8f;
        }
        return Make("wind", Loopify(b, fade));
    }

    static AudioClip MakeCrickets()
    {
        float[] d = Buf(6f);
        float[] freqs = { 4100f, 4450f, 3900f };
        float[] period = { 0.37f, 0.43f, 0.53f };
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float s = 0f;
            for (int v = 0; v < 3; v++)
            {
                float ph = (t + v * 0.11f) % period[v];
                // three quick chirps, then silence
                for (int c = 0; c < 3; c++)
                {
                    float tc = ph - c * 0.045f;
                    if (tc > 0f && tc < 0.03f)
                        s += Mathf.Sin(2f * Mathf.PI * freqs[v] * t) * Mathf.Sin(Mathf.PI * tc / 0.03f) * 0.06f;
                }
            }
            d[i] = s;
        }
        return Make("crickets", d);
    }

    static AudioClip MakeHum()
    {
        float[] d = Buf(1f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            d[i] = (Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 200f * t) * 0.25f +
                    Mathf.Sin(2f * Mathf.PI * 300f * t) * 0.12f + Mathf.Sin(2f * Mathf.PI * 50f * t) * 0.3f) * 0.6f;
        }
        return Make("hum", d);
    }

    static AudioClip MakeDrone()
    {
        float[] d = Buf(8f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float m = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * t / 8f);
            d[i] = (Mathf.Sin(2f * Mathf.PI * 55f * t) + Mathf.Sin(2f * Mathf.PI * 55.5f * t) * 0.8f +
                    Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.4f) * 0.25f * m;
        }
        return Make("drone", d);
    }

    // ------------------------------------------------------------------ playing
    public static void Play2D(AudioClip c, float vol, float pitch)
    {
        if (c == null) return;
        GameObject go = new GameObject("Sfx");
        AudioSource a = go.AddComponent<AudioSource>();
        a.clip = c;
        a.volume = vol;
        a.pitch = pitch;
        a.spatialBlend = 0f;
        a.Play();
        Object.Destroy(go, c.length / Mathf.Max(0.1f, pitch) + 0.1f);
    }

    public static void Play3D(AudioClip c, Vector3 pos, float vol, float pitch)
    {
        if (c == null) return;
        GameObject go = new GameObject("Sfx");
        go.transform.position = pos;
        AudioSource a = go.AddComponent<AudioSource>();
        Setup3D(a, 4f, 55f);
        a.clip = c;
        a.volume = vol;
        a.pitch = pitch;
        a.Play();
        Object.Destroy(go, c.length / Mathf.Max(0.1f, pitch) + 0.1f);
    }

    public static void Setup3D(AudioSource a, float min, float max)
    {
        a.spatialBlend = 1f;
        a.rolloffMode = AudioRolloffMode.Linear;
        a.minDistance = min;
        a.maxDistance = max;
        a.dopplerLevel = 0f;
    }

    public static AudioSource Loop(Transform parent, AudioClip c, float vol)
    {
        AudioSource a = parent.gameObject.AddComponent<AudioSource>();
        a.clip = c;
        a.loop = true;
        a.volume = vol;
        a.spatialBlend = 0f;
        a.Play();
        return a;
    }
}
