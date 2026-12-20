using System.Collections.Generic;
using UnityEngine;

// A thrown grenade (explodes after a short fuse) or molotov (bursts into fire on impact).
public class Thrown : MonoBehaviour
{
    bool molotov;
    Vector3 vel;
    float fuse = 2.2f;

    public static void Throw(Vector3 pos, Vector3 dir, bool isMolotov)
    {
        GameObject g = Util.Prim(PrimitiveType.Sphere, isMolotov ? "Molotov" : "Grenade", null, pos,
                                 Vector3.one * (isMolotov ? 0.17f : 0.14f),
                                 isMolotov ? new Color(0.35f, 0.25f, 0.1f) : new Color(0.15f, 0.3f, 0.15f), false);
        if (isMolotov)
            Util.GlowPrim(PrimitiveType.Sphere, "Flame", g.transform, new Vector3(0f, 0.8f, 0f), new Vector3(0.6f, 0.7f, 0.6f), new Color(1f, 0.55f, 0.1f));
        Thrown t = g.AddComponent<Thrown>();
        t.molotov = isMolotov;
        t.vel = dir.normalized * 15f + Vector3.up * 3.5f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        vel.y -= 20f * dt;
        Vector3 step = vel * dt;
        float len = step.magnitude;

        RaycastHit hit;
        if (len > 0.001f && Physics.SphereCast(transform.position, 0.08f, step.normalized, out hit, len + 0.02f, ~0, QueryTriggerInteraction.Ignore)
            && hit.collider.GetComponentInParent<Player>() == null)
        {
            if (molotov || hit.collider.GetComponentInParent<Zombie>() != null)
            {
                if (molotov) { Burst(hit.point + hit.normal * 0.1f); return; }
            }
            vel = Vector3.Reflect(vel, hit.normal) * 0.35f;   // grenades bounce
            transform.position = hit.point + hit.normal * 0.1f;
        }
        else
        {
            transform.position += step;
        }

        transform.Rotate(300f * dt, 200f * dt, 0f);

        if (transform.position.y < 0.1f)
        {
            Vector3 p = transform.position;
            p.y = 0.1f;
            transform.position = p;
            if (molotov) { Burst(p); return; }
            vel.y = Mathf.Abs(vel.y) * 0.3f;
            vel.x *= 0.7f; vel.z *= 0.7f;
        }

        if (!molotov)
        {
            fuse -= dt;
            if (fuse <= 0f) Boom(transform.position);
        }
    }

    void Boom(Vector3 p)
    {
        GameManager gm = GameManager.Instance;
        Effects.Explosion(p);
        Sfx.Play3D(Sfx.Shotgun, p, 1f, 0.45f);
        if (gm != null) gm.AlertNoise(p, 70f);

        float radius = 7f;
        HashSet<Zombie> done = new HashSet<Zombie>();
        foreach (Collider c in Physics.OverlapSphere(p, radius))
        {
            Zombie z = c.GetComponentInParent<Zombie>();
            if (z == null || z.dead || !done.Add(z)) continue;
            Vector3 d = z.transform.position + Vector3.up - p;
            float k = 1f - Mathf.Clamp01(d.magnitude / radius);
            z.TakeDamage(170f * k + 20f, d, true, 14f * k + 3f);
        }
        if (gm != null && gm.player != null)
        {
            float dist = (gm.player.transform.position + Vector3.up - p).magnitude;
            if (dist < radius) gm.player.TakeDamage(70f * (1f - dist / radius));
        }
        Destroy(gameObject);
    }

    void Burst(Vector3 p)
    {
        Sfx.Play3D(Sfx.Hit, p, 0.9f, 0.5f);
        FireZone.Create(p);
        Destroy(gameObject);
    }
}

// Burning ground after a molotov: hurts zombies (and you) standing in it.
public class FireZone : MonoBehaviour
{
    const float Life = 9f;
    const float Radius = 3.2f;
    float t, tick;
    Transform[] flames = new Transform[12];
    Light glow;

    public static void Create(Vector3 p)
    {
        GameObject g = new GameObject("Fire");
        g.transform.position = new Vector3(p.x, 0.05f, p.z);
        g.AddComponent<FireZone>();
    }

    void Start()
    {
        for (int i = 0; i < flames.Length; i++)
        {
            Vector2 r = Random.insideUnitCircle * (Radius - 0.4f);
            Color c = i % 2 == 0 ? new Color(1f, 0.5f, 0.1f) : new Color(1f, 0.8f, 0.2f);
            flames[i] = Util.SharedPrim(PrimitiveType.Cube, "Flame", transform, new Vector3(r.x, 0.3f, r.y), new Vector3(0.35f, 0.6f, 0.35f), c, true).transform;
        }
        GameObject lg = new GameObject("FireLight");
        lg.transform.SetParent(transform, false);
        lg.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        glow = lg.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.55f, 0.2f);
        glow.range = 11f;
        glow.shadows = LightShadows.None;
    }

    void Update()
    {
        t += Time.deltaTime;
        float fade = Mathf.Clamp01((Life - t) / 2f);
        for (int i = 0; i < flames.Length; i++)
        {
            if (flames[i] == null) continue;
            float h = (0.4f + 0.9f * Mathf.PerlinNoise(Time.time * 6f + i * 3.1f, i)) * fade;
            flames[i].localScale = new Vector3(0.35f, h, 0.35f);
            Vector3 lp = flames[i].localPosition;
            lp.y = h / 2f;
            flames[i].localPosition = lp;
        }
        if (glow != null) glow.intensity = (2.2f + Mathf.PerlinNoise(Time.time * 8f, 0f)) * fade;

        tick -= Time.deltaTime;
        if (tick <= 0f)
        {
            tick = 0.4f;
            GameManager gm = GameManager.Instance;
            foreach (Collider c in Physics.OverlapSphere(transform.position, Radius))
            {
                Zombie z = c.GetComponentInParent<Zombie>();
                if (z != null && !z.dead && z.gameObject.activeInHierarchy && Mathf.Abs(z.transform.position.y - transform.position.y) < 2.5f)
                    z.TakeDamage(14f, Vector3.zero, true, 0f);
            }
            if (gm != null && gm.player != null && !gm.gameOver)
            {
                Vector3 d = gm.player.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude < Radius - 0.3f) gm.player.TakeDamage(5f);
            }
        }
        if (t >= Life) Destroy(gameObject);
    }
}
