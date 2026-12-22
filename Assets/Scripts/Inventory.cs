using UnityEngine;

// What the player carries: owned weapons, consumables, throwables and ammo.
public class Inventory
{
    public bool[] owned = new bool[Weapons.All.Length];
    public int medkits = 1;
    public int bandages = 2;
    public int energy;       // energy drinks
    public int vests;        // armor vests
    public int grenades;
    public int molotovs;
    public int pistolAmmo;   // also used by the SMG
    public int shells;
    public int rifleAmmo;

    // magazines: rounds in the gun, spare full magazines, spare empty magazines (per weapon)
    // workbench upgrades: parts you carry and what is installed on each weapon
    public int suppressors, scopes, extKits;
    public bool[] hasSup = new bool[Weapons.All.Length];
    public bool[] hasScope = new bool[Weapons.All.Length];
    public bool[] hasExt = new bool[Weapons.All.Length];

    public const int PartSuppressor = 0, PartScope = 1, PartExtMag = 2;

    public static bool CanFit(WeaponType t, int part)
    {
        if (!Weapons.Get(t).ranged) return false;
        if (part == PartExtMag) return true;
        return t != WeaponType.Shotgun;   // no suppressor or scope for the shotgun
    }

    public int PartCount(int part)
    {
        return part == PartSuppressor ? suppressors : (part == PartScope ? scopes : extKits);
    }

    public bool Installed(WeaponType t, int part)
    {
        int i = (int)t;
        return part == PartSuppressor ? hasSup[i] : (part == PartScope ? hasScope[i] : hasExt[i]);
    }

    // uses up one part and fits it. false when it is not possible
    public bool Install(WeaponType t, int part)
    {
        if (!CanFit(t, part) || Installed(t, part) || PartCount(part) <= 0) return false;
        int i = (int)t;
        if (part == PartSuppressor) { suppressors--; hasSup[i] = true; }
        else if (part == PartScope) { scopes--; hasScope[i] = true; }
        else { extKits--; hasExt[i] = true; }
        return true;
    }

    // rounds one magazine holds (an extended magazine adds 50%)
    public int MagSize(WeaponType t)
    {
        int m = Weapons.Get(t).mag;
        return hasExt[(int)t] ? m + Mathf.CeilToInt(m * 0.5f) : m;
    }

    public int[] loaded = new int[Weapons.All.Length];
    public int[] fullMags = new int[Weapons.All.Length];
    public int[] emptyMags = new int[Weapons.All.Length];

    public static bool UsesMags(WeaponType t)
    {
        WeaponDef d = Weapons.Get(t);
        return d.ranged && d.mag > 0 && !d.tube;
    }

    // one round out of the gun. false = the gun is empty
    public bool Fire(WeaponType t)
    {
        if (!Weapons.Get(t).ranged) return true;
        if (loaded[(int)t] <= 0) return false;
        loaded[(int)t]--;
        return true;
    }

    // fills every empty spare magazine that matches the ammo type from the ammo box.
    // returns how many were filled (a magazine needs a full set of rounds)
    public int FillMags(AmmoType a)
    {
        int n = 0;
        for (int i = 0; i < Weapons.All.Length; i++)
        {
            WeaponDef d = Weapons.All[i];
            if (!UsesMags((WeaponType)i) || d.ammo != a) continue;
            int size = MagSize((WeaponType)i);
            while (emptyMags[i] > 0 && AmmoFor(a) >= size)
            {
                AddAmmo(a, -size);
                emptyMags[i]--;
                fullMags[i]++;
                n++;
            }
        }
        return n;
    }

    public Inventory()
    {
        owned[(int)WeaponType.Bat] = true;   // everyone starts with the bat
    }

    public bool Has(WeaponType t)
    {
        return owned[(int)t];
    }

    public int AmmoFor(AmmoType a)
    {
        if (a == AmmoType.Pistol) return pistolAmmo;
        if (a == AmmoType.Shells) return shells;
        if (a == AmmoType.Rifle) return rifleAmmo;
        return 0;
    }

    public void AddAmmo(AmmoType a, int n)
    {
        if (a == AmmoType.Pistol) pistolAmmo += n;
        else if (a == AmmoType.Shells) shells += n;
        else if (a == AmmoType.Rifle) rifleAmmo += n;
    }

    // next owned weapon in the given direction (+1 / -1)
    public WeaponType NextOwned(WeaponType current, int dir)
    {
        int i = (int)current;
        for (int step = 0; step < owned.Length; step++)
        {
            i = (i + dir + owned.Length) % owned.Length;
            if (owned[i]) return (WeaponType)i;
        }
        return current;
    }
}
