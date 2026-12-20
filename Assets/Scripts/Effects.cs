using System.Collections.Generic;
using UnityEngine;

// A small flying piece (blood drop, spark, dust). Falls, lands, shrinks and disappears.
public class Debris : MonoBehaviour
{
    public Vector3 vel;
    public float life = 1f;
    public float gravity = 12f;
    float t;
    Vector3 s0;
    bool landed;

    void Start() { s0 = transform.localScale; }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        if (!landed)
        {
            vel.y -= gravity * dt;
            transform.position += vel * dt;
            if (transform.position.y < 0.03f)
            {
                Vector3 p = transform.position;
                p.y = 0.03f;
                transform.position = p;
                landed = true;
            }
        }
        float k = Mathf.Clamp01((life - t) / (life * 0.3f));
        transform.localScale = s0 * k;
        if (t >= life) Destroy(gameObject);
    }
}

// Blood, sparks, bullet holes, tracers and pools.
public static class Effects
{
    static readonly Queue<GameObject> marks = new Queue<GameObject>();
    static readonly Color blood = new Color(0.45f, 0.03f, 0.03f);

    static void Remember(GameObject go, int max)
    {
        marks.Enqueue(go);
        while (marks.Count > max)
        {
            GameObject old = marks.Dequeue();
            if (old != null) Object.Destroy(old);
        }
    }

    static void Fly(Vector3 p, Vector3 dir, Color c, bool glow, float size, float speed, float life)
    {
        GameObject g = Util.SharedPrim(PrimitiveType.Cube, "Bit", null, p, Vector3.one * size, c, glow);
        Debris d = g.AddComponent<Debris>();
        d.vel = (dir.normalized + Random.insideUnitSphere * 0.7f) * Random.Range(speed * 0.4f, speed);
        d.life = life;
    }

    public static void Blood(Vector3 p, Vector3 dir)
    {
        for (int i = 0; i < 9; i++)
            Fly(p, dir + Vector3.up * 0.3f, blood, false, Random.Range(0.04f, 0.1f), 5f, Random.Range(0.8f, 1.6f));
    }

    public static void Impact(Vector3 p, Vector3 normal)
    {
        for (int i = 0; i < 4; i++)
            Fly(p, normal, new Color(1f, 0.85f, 0.4f), true, 0.03f, 6f, 0.4f);
        for (int i = 0; i < 3; i++)
            Fly(p, normal + Vector3.up * 0.5f, new Color(0.5f, 0.48f, 0.44f), false, 0.06f, 2.5f, 0.9f);

        // bullet hole
        GameObject hole = Util.SharedPrim(PrimitiveType.Cube, "Hole", null, p + normal * 0.012f, new Vector3(0.09f, 0.09f, 0.01f), new Color(0.03f, 0.03f, 0.03f), false);
        hole.transform.rotation = Quaternion.LookRotation(normal);
        Remember(hole, 50);
    }

    // fireball, sparks and smoke
    public static void Explosion(Vector3 p)
    {
        for (int i = 0; i < 22; i++)
            Fly(p + Vector3.up * 0.3f, Random.onUnitSphere + Vector3.up * 0.6f, Random.value < 0.5f ? new Color(1f, 0.55f, 0.1f) : new Color(1f, 0.85f, 0.3f), true, Random.Range(0.12f, 0.3f), 9f, Random.Range(0.4f, 0.9f));
        for (int i = 0; i < 12; i++)
            Fly(p + Vector3.up * 0.3f, Random.onUnitSphere + Vector3.up, new Color(0.12f, 0.12f, 0.12f), false, Random.Range(0.2f, 0.45f), 5f, Random.Range(1f, 2f));

        GameObject l = new GameObject("BoomLight");
        l.transform.position = p + Vector3.up;
        Light lt = l.AddComponent<Light>();
        lt.color = new Color(1f, 0.7f, 0.3f);
        lt.range = 22f;
        lt.intensity = 8f;
        lt.shadows = LightShadows.None;
        Object.Destroy(l, 0.18f);

        // scorch mark
        GameObject scorch = Util.SharedPrim(PrimitiveType.Cylinder, "Scorch", null, new Vector3(p.x, 0.035f, p.z), new Vector3(3.2f, 0.005f, 3.2f), new Color(0.03f, 0.03f, 0.03f), false);
        Remember(scorch, 50);
    }

    public static void Tracer(Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        float len = d.magnitude;
        if (len < 0.5f) return;
        GameObject t = Util.SharedPrim(PrimitiveType.Cube, "Tracer", null, a + d / 2f, new Vector3(0.015f, 0.015f, len), new Color(1f, 0.9f, 0.55f), true);
        t.transform.rotation = Quaternion.LookRotation(d);
        Object.Destroy(t, 0.05f);
    }

    // dark pool that spreads under a dead zombie
    public static void Pool(Vector3 p)
    {
        float r = Random.Range(0.9f, 1.5f);
        GameObject g = Util.SharedPrim(PrimitiveType.Cylinder, "Pool", null, new Vector3(p.x, 0.04f, p.z), new Vector3(r, 0.005f, r * Random.Range(0.7f, 1f)), new Color(0.22f, 0.02f, 0.02f), false);
        g.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 180f), 0f);
        Remember(g, 50);
    }
}
