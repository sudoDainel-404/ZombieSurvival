// Weapon definitions. Melee weapons use stamina, guns use ammo.
public enum WeaponType { Bat = 0, Machete = 1, Axe = 2, Pistol = 3, Shotgun = 4, Crowbar = 5, Smg = 6, Rifle = 7, Svd = 8 }

public enum AmmoType { None, Pistol, Shells, Rifle }

public class WeaponDef
{
    public string name;
    public string shortName;
    public bool ranged;
    public float damage;
    public float cooldown;     // seconds between attacks
    public float range;        // melee reach or bullet distance
    public float stamina;      // melee stamina cost
    public int pellets = 1;    // shotgun fires several
    public float spread;       // degrees
    public float knock = 6f;   // knockback force on zombies
    public AmmoType ammo = AmmoType.None;
    public bool semiAuto;      // one shot per click
    public int mag;            // rounds per magazine (shotgun: tube size)
    public float reload;       // seconds to reload (shotgun: per shell)
    public bool tube;          // loaded shell by shell, no magazines
}

public static class Weapons
{
    public static readonly WeaponDef[] All =
    {
        new WeaponDef { name = "Baseball Bat", shortName = "BAT", damage = 38f, cooldown = 0.6f,  range = 2.9f, stamina = 8f,  knock = 6f },
        new WeaponDef { name = "Machete",      shortName = "MACH", damage = 28f, cooldown = 0.38f, range = 2.7f, stamina = 5f,  knock = 4f },
        new WeaponDef { name = "Fire Axe",     shortName = "AXE", damage = 75f, cooldown = 0.95f, range = 2.8f, stamina = 16f, knock = 9f },
        new WeaponDef { name = "Pistol",       shortName = "9MM", ranged = true, damage = 40f, cooldown = 0.3f, range = 70f, pellets = 1, spread = 0.4f, knock = 3f, ammo = AmmoType.Pistol, semiAuto = true, mag = 12, reload = 1.3f },
        new WeaponDef { name = "Shotgun",      shortName = "SG",  ranged = true, damage = 18f, cooldown = 0.9f, range = 25f, pellets = 8, spread = 5f,   knock = 5f, ammo = AmmoType.Shells, semiAuto = true, mag = 6, reload = 0.55f, tube = true },
        new WeaponDef { name = "Crowbar",      shortName = "BAR", damage = 46f, cooldown = 0.5f,  range = 2.8f, stamina = 7f,  knock = 7f },
        new WeaponDef { name = "SMG",          shortName = "SMG", ranged = true, damage = 17f, cooldown = 0.085f, range = 55f, pellets = 1, spread = 2.2f, knock = 1.5f, ammo = AmmoType.Pistol, mag = 30, reload = 1.8f },
        new WeaponDef { name = "Hunting Rifle", shortName = "RIFLE", ranged = true, damage = 105f, cooldown = 1.1f, range = 130f, pellets = 1, spread = 0.1f, knock = 6f, ammo = AmmoType.Rifle, semiAuto = true, mag = 6, reload = 2.2f },
        new WeaponDef { name = "SVD Dragunov", shortName = "SVD", ranged = true, damage = 135f, cooldown = 0.55f, range = 220f, pellets = 1, spread = 0.05f, knock = 7f, ammo = AmmoType.Rifle, semiAuto = true, mag = 10, reload = 2.6f }
    };

    public static WeaponDef Get(WeaponType t)
    {
        return All[(int)t];
    }
}
