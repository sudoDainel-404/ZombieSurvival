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

    // returns false when there is no ammo left
    public bool UseAmmo(AmmoType a)
    {
        if (a == AmmoType.Pistol) { if (pistolAmmo <= 0) return false; pistolAmmo--; return true; }
        if (a == AmmoType.Shells) { if (shells <= 0) return false; shells--; return true; }
        if (a == AmmoType.Rifle) { if (rifleAmmo <= 0) return false; rifleAmmo--; return true; }
        return true;   // melee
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
