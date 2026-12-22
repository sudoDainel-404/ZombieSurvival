using UnityEngine;

public enum PickupKind { Medkit, PistolAmmo, Shells, Weapon, Bandage, Energy, Grenade, Molotov, Vest, RifleAmmo, MagPistol, MagSmg, MagRifle, MagSvd, Suppressor, Scope, ExtMag }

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

            case PickupKind.MagPistol:
            case PickupKind.MagSmg:
            case PickupKind.MagRifle:
            case PickupKind.MagSvd:
            {
                glow = new Color(1f, 0.9f, 0.4f);
                float ml = kind == PickupKind.MagPistol ? 0.16f : (kind == PickupKind.MagSmg ? 0.3f : 0.26f);
                Util.Prim(PrimitiveType.Cube, "Mag", root.transform, Vector3.zero, new Vector3(0.1f, ml, 0.2f), new Color(0.16f, 0.17f, 0.19f), false);
                Util.Prim(PrimitiveType.Cube, "MagTop", root.transform, new Vector3(0f, ml / 2f, 0f), new Vector3(0.1f, 0.03f, 0.22f), new Color(0.75f, 0.6f, 0.2f), false);
                break;
            }

            case PickupKind.Suppressor:
            {
                glow = new Color(0.6f, 0.8f, 1f);
                GameObject tube = Util.Prim(PrimitiveType.Cylinder, "Tube", root.transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.1f, 0.2f, 0.1f), new Color(0.1f, 0.1f, 0.12f), false);
                tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Util.Prim(PrimitiveType.Cylinder, "Ring", root.transform, new Vector3(0f, 0.08f, 0.2f), new Vector3(0.11f, 0.01f, 0.11f), new Color(0.5f, 0.5f, 0.55f), false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                break;
            }

            case PickupKind.Scope:
            {
                glow = new Color(0.4f, 0.6f, 1f);
                GameObject tube = Util.Prim(PrimitiveType.Cylinder, "Tube", root.transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.09f, 0.17f, 0.09f), new Color(0.07f, 0.07f, 0.08f), false);
                tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Util.GlowPrim(PrimitiveType.Cube, "Lens", root.transform, new Vector3(0f, 0.08f, 0.18f), new Vector3(0.08f, 0.08f, 0.02f), new Color(0.3f, 0.5f, 1f));
                break;
            }

            case PickupKind.ExtMag:
            {
                glow = new Color(1f, 0.75f, 0.2f);
                Util.Prim(PrimitiveType.Cube, "Mag", root.transform, Vector3.zero, new Vector3(0.1f, 0.36f, 0.2f), new Color(0.16f, 0.17f, 0.19f), false);
                Util.Prim(PrimitiveType.Cube, "Band", root.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.105f, 0.05f, 0.21f), new Color(0.9f, 0.65f, 0.1f), false);
                break;
            }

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
        if (r < 11f) k = PickupKind.Medkit;
        else if (r < 22f) { k = PickupKind.Bandage; amt = Random.Range(1, 3); }
        else if (r < 34f) { k = PickupKind.PistolAmmo; amt = Random.Range(8, 21); }    // ammo box
        else if (r < 41f) { k = PickupKind.Shells; amt = Random.Range(3, 7); }
        else if (r < 48f) { k = PickupKind.RifleAmmo; amt = Random.Range(6, 15); }
        else if (r < 54f) k = PickupKind.Energy;
        else if (r < 60f) k = PickupKind.Grenade;
        else if (r < 66f) { k = PickupKind.Molotov; amt = Random.Range(1, 3); }
        else if (r < 71f) k = PickupKind.Vest;
        else if (r < 83f) k = MagKind((WeaponType)new int[] { 3, 3, 6, 6, 7, 8 }[Random.Range(0, 6)]);   // spare full magazine
        else { k = PickupKind.Weapon; return false; }
        return true;
    }

    // magazine item <-> the weapon it fits
    public static PickupKind MagKind(WeaponType t)
    {
        if (t == WeaponType.Smg) return PickupKind.MagSmg;
        if (t == WeaponType.Rifle) return PickupKind.MagRifle;
        if (t == WeaponType.Svd) return PickupKind.MagSvd;
        return PickupKind.MagPistol;
    }

    public static bool IsMag(PickupKind k) { return k >= PickupKind.MagPistol && k <= PickupKind.MagSvd; }

    public static WeaponType MagWeapon(PickupKind k)
    {
        if (k == PickupKind.MagSmg) return WeaponType.Smg;
        if (k == PickupKind.MagRifle) return WeaponType.Rifle;
        if (k == PickupKind.MagSvd) return WeaponType.Svd;
        return WeaponType.Pistol;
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
        if (Random.value > (strong ? 0.3f : 0.12f)) return;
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
        if (d.sqrMagnitude < 2.25f && dy < 2.5f)
        {
            string text = gm.player.Collect(kind, amount, weapon);
            gm.ShowBanner("Picked up: " + text);
            Destroy(gameObject);
        }
    }
}
