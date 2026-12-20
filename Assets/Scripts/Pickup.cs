using UnityEngine;

public enum PickupKind { Medkit, PistolAmmo, Shells, Weapon, Bandage, Energy, Grenade, Molotov, Vest, RifleAmmo }

// Items lying on the ground. Walk over them to add them to the inventory.
public class Pickup : MonoBehaviour
{
    public PickupKind kind;
    public int amount;
    public WeaponType weapon;

    // life = seconds before it disappears (0 = never)
    public static void Spawn(Vector3 pos, PickupKind kind, int amount, WeaponType weapon, float life)
    {
        GameObject root = new GameObject(kind.ToString());
        root.transform.position = pos;
        Color glow = new Color(0.3f, 1f, 0.4f);

        switch (kind)
        {
            case PickupKind.Medkit:
                Util.Prim(PrimitiveType.Cube, "Box", root.transform, Vector3.zero, new Vector3(0.5f, 0.35f, 0.35f), Color.white, false);
                Util.Prim(PrimitiveType.Cube, "CrossA", root.transform, new Vector3(0, 0.19f, 0), new Vector3(0.3f, 0.03f, 0.1f), Color.red, false);
                Util.Prim(PrimitiveType.Cube, "CrossB", root.transform, new Vector3(0, 0.19f, 0), new Vector3(0.1f, 0.03f, 0.3f), Color.red, false);
                break;

            case PickupKind.PistolAmmo:
                glow = new Color(1f, 0.85f, 0.3f);
                Util.Prim(PrimitiveType.Cube, "Box", root.transform, Vector3.zero, new Vector3(0.35f, 0.18f, 0.25f), new Color(0.75f, 0.6f, 0.2f), false);
                Util.Prim(PrimitiveType.Cube, "Label", root.transform, new Vector3(0, 0.1f, 0), new Vector3(0.2f, 0.02f, 0.15f), new Color(0.15f, 0.15f, 0.15f), false);
                break;

            case PickupKind.Shells:
                glow = new Color(1f, 0.5f, 0.3f);
                Util.Prim(PrimitiveType.Cube, "Box", root.transform, Vector3.zero, new Vector3(0.38f, 0.2f, 0.26f), new Color(0.6f, 0.15f, 0.12f), false);
                Util.Prim(PrimitiveType.Cylinder, "Shell", root.transform, new Vector3(-0.08f, 0.14f, 0f), new Vector3(0.08f, 0.06f, 0.08f), new Color(0.85f, 0.7f, 0.3f), false);
                Util.Prim(PrimitiveType.Cylinder, "Shell", root.transform, new Vector3(0.08f, 0.14f, 0f), new Vector3(0.08f, 0.06f, 0.08f), new Color(0.85f, 0.7f, 0.3f), false);
                break;

            case PickupKind.Bandage:
                glow = new Color(1f, 1f, 1f);
                Util.Prim(PrimitiveType.Cylinder, "Roll", root.transform, Vector3.zero, new Vector3(0.28f, 0.1f, 0.28f), new Color(0.92f, 0.92f, 0.88f), false);
                Util.Prim(PrimitiveType.Cube, "Stripe", root.transform, new Vector3(0f, 0.11f, 0f), new Vector3(0.1f, 0.02f, 0.3f), new Color(0.8f, 0.1f, 0.1f), false);
                break;

            case PickupKind.Energy:
                glow = new Color(0.4f, 1f, 0.3f);
                Util.Prim(PrimitiveType.Cylinder, "Can", root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.18f, 0.14f, 0.18f), new Color(0.7f, 0.72f, 0.75f), false);
                Util.GlowPrim(PrimitiveType.Cylinder, "Band", root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.19f, 0.05f, 0.19f), new Color(0.3f, 1f, 0.2f));
                break;

            case PickupKind.Grenade:
                glow = new Color(1f, 0.4f, 0.2f);
                Util.Prim(PrimitiveType.Sphere, "Body", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.22f, 0.26f, 0.22f), new Color(0.2f, 0.32f, 0.15f), false);
                Util.Prim(PrimitiveType.Cube, "Lever", root.transform, new Vector3(0.07f, 0.26f, 0f), new Vector3(0.04f, 0.1f, 0.03f), new Color(0.6f, 0.6f, 0.55f), false);
                break;

            case PickupKind.Molotov:
                glow = new Color(1f, 0.6f, 0.2f);
                Util.Prim(PrimitiveType.Cylinder, "Bottle", root.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.14f, 0.18f, 0.14f), new Color(0.25f, 0.4f, 0.2f), false);
                Util.GlowPrim(PrimitiveType.Sphere, "Wick", root.transform, new Vector3(0f, 0.38f, 0f), new Vector3(0.1f, 0.14f, 0.1f), new Color(1f, 0.6f, 0.15f));
                break;

            case PickupKind.Vest:
                glow = new Color(0.4f, 0.6f, 1f);
                Util.Prim(PrimitiveType.Cube, "Vest", root.transform, Vector3.zero, new Vector3(0.5f, 0.1f, 0.55f), new Color(0.2f, 0.25f, 0.3f), false);
                Util.Prim(PrimitiveType.Cube, "Plate", root.transform, new Vector3(0f, 0.07f, 0f), new Vector3(0.3f, 0.03f, 0.35f), new Color(0.35f, 0.38f, 0.4f), false);
                break;

            case PickupKind.RifleAmmo:
                glow = new Color(0.8f, 1f, 0.4f);
                Util.Prim(PrimitiveType.Cube, "Box", root.transform, Vector3.zero, new Vector3(0.4f, 0.16f, 0.24f), new Color(0.3f, 0.35f, 0.2f), false);
                Util.Prim(PrimitiveType.Cube, "Label", root.transform, new Vector3(0f, 0.09f, 0f), new Vector3(0.24f, 0.02f, 0.14f), new Color(0.85f, 0.8f, 0.5f), false);
                break;

            default:   // a weapon
            {
                glow = new Color(0.4f, 0.8f, 1f);
                WeaponDef wd = Weapons.Get(weapon);
                if (wd.ranged)
                {
                    float len = weapon == WeaponType.Pistol ? 0.4f : (weapon == WeaponType.Rifle ? 1.0f : (weapon == WeaponType.Svd ? 1.15f : 0.8f));
                    Util.Prim(PrimitiveType.Cube, "Weapon", root.transform, Vector3.zero, new Vector3(0.12f, 0.1f, len), new Color(0.2f, 0.2f, 0.22f), false);
                    Util.Prim(PrimitiveType.Cube, "WeaponGrip", root.transform, new Vector3(0f, -0.08f, -len * 0.28f), new Vector3(0.1f, 0.18f, 0.12f), new Color(0.35f, 0.22f, 0.1f), false);
                }
                else
                {
                    Color c = weapon == WeaponType.Bat ? new Color(0.5f, 0.33f, 0.16f) : (weapon == WeaponType.Axe ? new Color(0.45f, 0.3f, 0.15f) : new Color(0.65f, 0.66f, 0.7f));
                    Util.Prim(PrimitiveType.Cube, "Weapon", root.transform, Vector3.zero, new Vector3(0.09f, 0.09f, 0.95f), c, false);
                    if (weapon == WeaponType.Axe)
                        Util.Prim(PrimitiveType.Cube, "Head", root.transform, new Vector3(0f, 0.05f, 0.4f), new Vector3(0.06f, 0.22f, 0.2f), new Color(0.2f, 0.2f, 0.22f), false);
                }
                break;
            }
        }

        Light l = root.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = glow;
        l.range = 4f;
        l.intensity = 1.1f;
        l.shadows = LightShadows.None;

        Pickup p = root.AddComponent<Pickup>();
        p.kind = kind;
        p.amount = amount;
        p.weapon = weapon;
        if (life > 0f) Destroy(root, life);
    }

    // picks a random item (false = a weapon should be given instead)
    public static bool Roll(out PickupKind k, out int amt)
    {
        float r = Random.value * 100f;
        amt = 1;
        if (r < 13f) k = PickupKind.Medkit;
        else if (r < 27f) { k = PickupKind.Bandage; amt = Random.Range(1, 3); }
        else if (r < 41f) { k = PickupKind.PistolAmmo; amt = Random.Range(6, 13); }
        else if (r < 50f) { k = PickupKind.Shells; amt = Random.Range(3, 7); }
        else if (r < 58f) { k = PickupKind.RifleAmmo; amt = Random.Range(4, 9); }
        else if (r < 65f) k = PickupKind.Energy;
        else if (r < 72f) k = PickupKind.Grenade;
        else if (r < 79f) { k = PickupKind.Molotov; amt = Random.Range(1, 3); }
        else if (r < 85f) k = PickupKind.Vest;
        else { k = PickupKind.Weapon; return false; }
        return true;
    }

    // a random item or weapon lying at pos
    public static void SpawnRandom(Vector3 pos, float life)
    {
        PickupKind k;
        int amt;
        if (Roll(out k, out amt))
            Spawn(pos, k, amt, WeaponType.Bat, life);
        else
            Spawn(pos, PickupKind.Weapon, 1, (WeaponType)Random.Range(1, Weapons.All.Length), life);
    }

    // what a zombie leaves behind (sometimes)
    public static void Drop(Vector3 pos, bool strong)
    {
        if (Random.value > (strong ? 0.5f : 0.24f)) return;
        Vector3 p = new Vector3(pos.x, 0.5f, pos.z);
        PickupKind k;
        int amt;
        if (!Roll(out k, out amt)) { k = PickupKind.Bandage; amt = 1; }   // zombies do not carry weapons
        Spawn(p, k, amt, WeaponType.Bat, 90f);
    }

    void Update()
    {
        transform.Rotate(0f, 90f * Time.deltaTime, 0f);

        GameManager gm = GameManager.Instance;
        if (gm == null || gm.player == null) return;

        Vector3 d = gm.player.transform.position - transform.position;
        float dy = Mathf.Abs(d.y - 0.5f);
        d.y = 0f;
        if (d.magnitude < 1.5f && dy < 2.5f)
        {
            string text = gm.player.Collect(kind, amount, weapon);
            gm.ShowBanner("Picked up: " + text);
            Destroy(gameObject);
        }
    }
}
