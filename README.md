# 🧟 Zombie Survival

A small 3D first-person survival game in the style of Dying Light, built with Unity 2022.3 LTS. No external assets: the whole world is generated from code.

## 🎨 Visuals

- Procedural textures (asphalt, concrete, brick, wood, bark) generated in code, no external assets
- Roads with lane markings and curbs, buildings with roofs, parapets, doors and rows of windows
- Windows and street lamps light up at night; flashlight, fog and screen vignette add atmosphere
- Detailed cars, crates, barrels, dead trees, blood splats and trash
- Zombies with random builds, torn clothes, wounds, swinging legs and glowing eyes; volatiles are hunched with glowing veins
- HUD with health and stamina bars and a day/night strip
- Procedural sky with sun, moon, stars and drifting clouds; floating dust; soft shadows and anti-aliasing
- Screen effect: color grading, light bloom, film grain, vignette (cold nights, warm days)
- Brick, concrete, plank and siding textures with generated normal maps (real depth under light)
- Buildings with cornices, window frames, boards, curtains, awnings, shop signs, graffiti, water tanks and antennas
- Furnished interiors: couch, bed, TV, rug, exit sign, debris, blood and bodies
- Streets with crosswalks, traffic lights, stop signs, hydrants, dumpsters, power lines, a burned bus, a checkpoint and a billboard
- Weapons held with hands, head bob, weapon sway, muzzle flash, tracers, bullet holes, sparks, blood and pools

## 🎮 Gameplay

- Survive in a ruined city. You start with a baseball bat and a flashlight.
- **Day:** slow zombies wander the streets.
- **Night:** zombies speed up and fast **volatiles** hunt you from far away. They burn up at dawn.
- Kill zombies to get medkits and ammo. Survive as many nights as you can.
- **Long days and nights:** a full cycle takes 12 minutes.
- **Zombie types:** Walker (slow), Runner (fast, weak), Brute (huge, slow, hits hard), Volatile (fast night hunter).
- **Volatiles hate the sun:** at dawn they run into the nearest building and hide until dusk. Entering their building wakes them up.
- **Safe houses:** there are exactly four, one in each corner of the city (follow the purple arrow to the nearest). Eight UV floodlights surround each and no zombie can step into the light. You heal slowly inside the zone.
- **Workbench:** every safe house has a workbench (press E / USE next to it). Fit upgrade parts to your guns: a suppressor (quiet shots), a scope (more zoom, tighter aim) and an extended magazine kit (+50% rounds). The parts are rare: look in chests and on the streets.
- **Beds:** each safe house has a bed. At night press E (USE) next to it to sleep and wake up in the morning with full health.
- **Sound:** all sounds are generated in code: guns, melee, footsteps, zombie voices, wind, crickets at night, UV hum.
- **Weapons (9):** Baseball Bat, Machete, Fire Axe, Crowbar (melee) and Pistol, SMG (automatic), Shotgun, Hunting Rifle, SVD Dragunov sniper rifle (ranged, need ammo, headshots deal double damage).
- **Combat animation:** melee swings wind up, strike and follow through, alternating sides (the machete slashes sideways, the axe is heavier), with a small camera thud on every hit. Guns kick back with a sharp recoil, and the shotgun and rifles cycle the action after each shot. Zombies raise both arms, slam them down and lunge forward when they attack.
- **Aiming:** hold the right mouse button (AIM button on Android) to zoom in, shoot more accurately and walk slower. The SVD has a real scope view with a reticle.
- **Reload and magazines:** press R (RELOAD button on Android). Pistol (12), SMG (30), Hunting Rifle (6) and SVD (10) use magazines; the shotgun loads shells one by one. A reload swaps in a spare full magazine. With no spare magazine it loads the rounds straight from the ammo box. Empty magazines are refilled from an ammo box in the backpack (FILL / FILL MAGS). An empty gun reloads automatically.
- **Inventory:** a backpack grid in the style of Last Day on Earth (Tab / BAG button) with tabs (All, Weapons, Ammo, Aid, Gear). Pick a slot to see details and weapon stat bars (damage, DPS, range), then equip, use or drop the item. Hotbar with 9 slots at the bottom of the screen.
- **Items:** Medkit (+40 HP), Bandage (+20 HP), Energy drink (25 s faster, no stamina loss), Armor vest (absorbs 60% of damage), Grenade (explodes after 2 s), Molotov (burning ground), ammo boxes for pistol/SMG, shotgun and rifle, and spare magazines.
- **Loot:** supplies are scarce. A few items lie around the streets and on rooftops, chests give 2-3 random items, and zombies rarely drop anything.
- **Buildings:** walk in through the doorway. Inside you find loot chests, weapons on tables, and some zombies.
- **Multi-storey buildings:** the bigger buildings have 2-4 floors. Stairs lead from floor to floor (they switch between the west and east wall), every upper floor has its own light, furniture and loot chest, and the roof hatch leads down to the top floor. The HUD shows your current floor.
- **Flashlight and compass:** F switches the flashlight (it also lights up the inside of buildings). A compass strip at the top shows N/E/S/W and the nearest safe house. Q swaps back to the previous weapon.
- **Parkour:** press Space in front of a ledge (0.6-2.4 m high) to climb or vault it; you also grab ledges automatically while jumping. Running jumps carry further, and landing while moving makes a roll that cuts fall damage. Press X / Ctrl (KICK button) to kick a zombie; kick in mid-air for a **drop kick** that dives onto a target with heavy damage.
- **Parkour map:** many single-storey buildings have crate stairs on their east wall (marked with orange strips): mantle from crate to crate up to the roof, so you do not need the ladder. Four lookout towers (climb, loot, drop-kick from the top), lines of low walls to vault and rows of stepping-stone pillars to jump across are spread around the city. Zombies cannot climb any of this.
- **Scenery:** trees, bushes, grass and flowers, vines on walls, sandbag nests, concrete barriers, tire stacks, burning barrels, pallets, carts and wooden barricades. **Barbed wire** fences can be climbed over, but razor-wire coils on the ground hurt and slow you down: jump over them.
- **Dense city:** about 50 buildings on a 200 x 200 map. Many stand close together.
- **Rooftop routes:** some close buildings are linked by a plank or a ladder laid across the gap, so you can cross from roof to roof.
- **Roof hatches:** every building has a trapdoor in the north-east corner of its roof. Press E (USE) at the hatch to go down into the building, and use the ladder inside the same corner to climb back up.
- **Rooftops:** climb the ladder on the east wall of each building. Zombies cannot follow. Falling from a roof hurts.

## ⚡ Performance

- The world is built from shared materials (one per color) and merged with static batching into a few meshes per map cell, so the number of draw calls stays low.
- Zombie obstacle checks run about 8 times a second, flickering lights and hazards sleep when you are far away, and the UI no longer creates styles every frame.
- On phones the sun shadow uses 2 cascades instead of 4.

## ⌨️ Controls

| Action | PC | Android |
| --- | --- | --- |
| Move | W A S D | Left joystick |
| Look | Mouse | Drag on right side |
| Run | Shift | RUN button |
| Jump | Space | JUMP button |
| Kick / drop kick | X / Ctrl | KICK button |
| Climb ledge | Space at a ledge | JUMP at a ledge |
| Attack | Left click | ATTACK button |
| Aim | Hold right-click | AIM button (toggle) |
| Reload | R | RELOAD button |
| Flashlight | F | LIGHT button |
| Last weapon | Q | - |
| Select weapon | 1-9 / mouse wheel | SWAP button |
| Search chest / workbench / bed | E | USE button |
| Use medkit / bandage | H / B | HEAL button |
| Energy drink / vest | V / C | Inventory |
| Throw grenade or molotov | G | THROW button |
| Inventory | Tab / I | BAG button |
| Climb ladder | Push W at the ladder | Push joystick up |
| Let go of ladder | Space / S | JUMP |

## 🚀 Getting Started

1. Install **Unity 2022.3.62f1** (add Android Build Support, OpenJDK and Android SDK & NDK modules for phones).
2. In Unity Hub: **Add → Add project from disk** and select this folder.
3. Wait for the first import. `Assets/Scenes/Main.unity` and Android settings are created automatically (or use **Zombie → Setup Project**).
4. Open `Assets/Scenes/Main.unity` and press **Play**.

## 📦 Build an APK

Menu **Zombie → Build APK**. The file is created at `Builds/ZombieSurvival.apk`.

## 🗂 Structure

```
Assets/
  Editor/ProjectSetup.cs   Scene + Android setup, APK build menu
  Resources/ZGrade.shader  Screen effect shader
  Scripts/
    Bootstrap.cs           Starts the game in any scene
    GameManager.cs         Day/night cycle, spawner, HUD, game over
    World.cs               City, hollow buildings, ladders
    Player.cs              Controller, weapons, ladder climbing
    Weapons.cs             Weapon definitions
    Storeys.cs             Floors, stairs and upper-floor rooms
    Parkour.cs             Crate stairs, towers, vault lines, stepping stones
    Scenery.cs             Plants, barbed wire, sandbags, barrels and other props
    Projectiles.cs         Grenades, molotovs, fire
    Inventory.cs           Weapons, medkits, ammo
    LootChest.cs           Searchable chests
    Zombie.cs              Zombie and volatile AI
    Pickup.cs              Medkits, ammo, weapons
    TouchInput.cs          Android touch controls
    Atmosphere.cs          Sky, moon, stars, clouds, dust, screen effect
    Details.cs             Signs, props, furniture, bodies, ground detail
    Effects.cs             Blood, sparks, tracers, bullet holes
    Sfx.cs                 Generated sound effects and ambience
    Util.cs                Primitives, procedural textures, normal maps
```

## ⚠️ Notes

- Graphics are simple primitives on purpose, to keep the project small.
- Sounds are generated in code, so there are no audio files.
