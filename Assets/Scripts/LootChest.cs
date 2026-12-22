using System.Collections.Generic;
using UnityEngine;

// A searchable chest inside buildings. Press E (or the USE button) next to it.
public class LootChest : MonoBehaviour
{
    public static List<LootChest> All = new List<LootChest>();

    Transform lid;
    bool opened;
    public bool Opened { get { return opened; } }

    public static LootChest Create(Transform parent, Vector3 pos, float yaw)
    {
        GameObject root = new GameObject("LootChest");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Color wood = new Color(0.34f, 0.2f, 0.09f);
        Color metal = new Color(0.55f, 0.5f, 0.35f);
        Util.Prim(PrimitiveType.Cube, "Base", root.transform, new Vector3(0f, 0.25f, 0f), new Vector3(1.0f, 0.5f, 0.6f), wood, true);
        Util.SharedPrim(PrimitiveType.Cube, "Band", root.transform, new Vector3(-0.3f, 0.25f, 0f), new Vector3(0.08f, 0.52f, 0.62f), metal, false);
        Util.SharedPrim(PrimitiveType.Cube, "Band", root.transform, new Vector3(0.3f, 0.25f, 0f), new Vector3(0.08f, 0.52f, 0.62f), metal, false);

        // lid hinges at the back edge
        Transform pivot = new GameObject("LidPivot").transform;
        pivot.SetParent(root.transform, false);
        pivot.localPosition = new Vector3(0f, 0.5f, -0.3f);
        Util.Prim(PrimitiveType.Cube, "Lid", pivot, new Vector3(0f, 0.06f, 0.3f), new Vector3(1.02f, 0.12f, 0.62f), wood * 1.15f, false);
        Util.GlowPrim(PrimitiveType.Cube, "Lock", pivot, new Vector3(0f, 0.02f, 0.62f), new Vector3(0.1f, 0.12f, 0.04f), new Color(1f, 0.8f, 0.2f));

        LootChest chest = root.AddComponent<LootChest>();
        chest.lid = pivot;
        All.Add(chest);
        return chest;
    }

    // Gives random loot straight to the player and returns a short description.
    public string Open(Player p)
    {
        if (opened) return "Empty";
        opened = true;
        lid.localRotation = Quaternion.Euler(-100f, 0f, 0f);

        List<string> found = new List<string>();
        int rolls = Random.value < 0.25f ? 3 : 2;
        for (int i = 0; i < rolls; i++)
        {
            PickupKind k;
            int amt;
            if (Pickup.Roll(out k, out amt))
            {
                found.Add(p.Collect(k, amt, WeaponType.Bat));
            }
            else
            {
                // a weapon the player does not have yet; otherwise ammo
                List<WeaponType> missing = new List<WeaponType>();
                for (int w = 1; w < p.inv.owned.Length; w++)
                    if (!p.inv.owned[w]) missing.Add((WeaponType)w);

                if (missing.Count > 0)
                    found.Add(p.Collect(PickupKind.Weapon, 1, missing[Random.Range(0, missing.Count)]));
                else
                    found.Add(p.Collect(PickupKind.PistolAmmo, 10, WeaponType.Bat));
            }
        }
        // now and then a chest holds a weapon upgrade part
        if (Random.value < 0.12f)
            found.Add(p.Collect((PickupKind)Random.Range((int)PickupKind.Suppressor, (int)PickupKind.ExtMag + 1), 1, WeaponType.Bat));
        return "Found: " + string.Join(", ", found.ToArray());
    }
}
