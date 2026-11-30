# Moon map

Tactical map on a grey regolith moon of an imaginary gas giant: a habitat base, a solar farm, a comms compound, a radar
gantry and a crashed spaceship you can walk through, under a black starry sky with a huge ringed planet. Original
geometry, generated materials and textures only. Hotkey in the map selector: `Delete` (or cycle with PgUp/PgDn).

![Moon overview](../../../docs/screenshots/map-moon-overview.jpg)

## Look

- Custom skybox (`Shaders/MoonSky.shader`): layered starfield, a faint milky-way band, a banded gas giant with an
  atmosphere rim and a ring system (gaps, planet shadow, correct depth order), and a small sun disc. The sky and the
  directional light read the same sun and planet directions from `MoonLayout`, so the lit side of the giant matches the
  light on the ground. The sun sits opposite the planet, so the planet shows its day side.
- Low-gravity look is visual only: slow drifting dust particles (`Drifting Dust`, non-colliding) and low, wide crater
  rims; movement and physics are unchanged.
- Comets (`Scripts/MoonSkyComets.cs`): a pool of three additive streaks placed on a sky sphere that cross the sky now and
  then (7 to 20 s apart, 1.6 to 2.6 s each, always above the horizon). They have no colliders and are pooled, never
  instantiated at runtime. `MoonCometPlanner` is the pure random model that is unit tested.
- Distant mesa peaks outside the play area are non-solid, and the ground fades to black below the horizon.

## Layout (top view, +Z up)

```
 z=+70  +-----------------------------------------------------------+
        |                   DEFENDER YARD  (team B)                  |
 z=+54  +----[gate]-----------[gate]-------------------[gate]-------+
        |  SITE A (-32,36)   COMMS COMPOUND          SITE B (32,36) |
        |  lander pad        dish tower              crash bow      |
        |  RADAR GANTRY      (x +-9, z +-8)                         |
        | MOONBASE + solar   MINING RIG              CRASHED SHIP   |
        | habitat, 2 doors   crater ring             x 29..43       |
 z=-54  +----[gate]-----------[gate]-------------------[gate]-------+
        |                   ATTACKER YARD  (team A)                  |
 z=-70  +-----------------------------------------------------------+
       x=-50              x=0                                x=+50
```

Three routes, each with its own landmark:

| Route | Landmark | Notes |
| --- | --- | --- |
| West: **Moonbase** | Habitat with door gaps, partitions, a hall and a solar farm outside | A ramp climbs to the radar gantry deck (y 3.4), which overlooks site A |
| Middle: **Comms Crater** | Walled comms compound with a dish tower, a mining rig and a crater ring | Five-metre gaps on every side, open to both yards |
| East: **Crash Site** | Crashed ship, 14 x 52 m: hull breaches, engine bay, cargo hold, corridors, cabins and a bridge | Bridge viewport overlooks site B; tail and breach gaps let you pass through or around |

## Tactical setup

- **Sites**: A (west, plant spot x -32, z 36) beside a lander pad with a cargo canopy; B (east, plant spot x 32, z 36)
  beside the ship's bow and wreckage. The shared explosives dump (`BombSiteProps`) and the tall glowing A or B letter mark
  both sites, with painted plant rings and ground letters.
- **Yards**: south yard for attackers (`BuyZone_Attack`), north yard for defenders (`BuyZone_Defend`). Spawns are
  `Spawn_A##` / `Spawn_D##` plus `PlayerSpawn`. No buying; the class select shows in freeze time.
- **Bots**: waypoints per area (`BS_*` base, `GA_*` gantry, `Comms_*`, `Ship_*` including the interior corridors and the
  bridge, `CF_*` crash field, `SiteA_*`, `SiteB_*`) feed the role-aware bots. Named routes `Moonbase`, `BaseEast`,
  `Gantry`, `Crater`, `Ship`, `ShipCabin`, `CrashField`, `SiteA`, `SiteB`, `Rotate` and `Muster` are walk-tested on the
  NavMesh.
- **Round UI and bomb markers** are the shared tactical HUD.

![Sky](../../../docs/screenshots/map-moon-sky.jpg)
![Crashed ship](../../../docs/screenshots/map-moon-ship.jpg)
![Inside the ship](../../../docs/screenshots/map-moon-ship-interior.jpg)
![Site A](../../../docs/screenshots/map-moon-site-a.jpg)
![Site B](../../../docs/screenshots/map-moon-site-b.jpg)
![Round start](../../../docs/screenshots/map-moon-round.jpg)

## Build the scene

The scene file is generated, not hand-authored:

- Unity menu: `Tools > Maps > Build Moon` (then `Tools > Maps > Open Moon` / `Enter Moon Play Mode`)
- CLI: `Unity -batchmode -projectPath . -executeMethod FpsMaps.Moon.EditorTools.MoonMapBuilder.BuildBatch -quit`

The builder writes `Assets/Scenes/Moon.unity`, generates textures, materials and the sky under `Assets/Maps/Moon`,
spawns the `PlayerCharacter` prefab at `PlayerSpawn` and adds the scene to Build Settings.

## Code

- `Scripts/MoonLayout.cs`: the whole layout as pure `TacticalMapData` (blocks, lights, spawns, waypoints, areas, routes,
  zones) plus the sky directions, built with the shared `TacticalLayoutKit` in `Assets/Scripts/Tactical/TacticalMapData.cs`.
- `Scripts/MoonSkyComets.cs`: comet planner and pooled comet component.
- `Shaders/MoonSky.shader`, `MoonCometAdditive.shader`, `MoonWorldTiled.shader`: sky, comet streaks, triplanar tiling.
- `Assets/Editor/MoonMapBuilder.cs`, `MoonMapAssets.cs`: scene and asset generation on top of the shared
  `TacticalSceneBuilder` and `MapAssetKit`.
- Tests: `Assets/Tactical/Tests/Editor/MoonTacticalLayoutTests.cs` (shared layout contract in
  `TacticalMapLayoutTestBase`, ship breaches and interior waypoints, sky directions, comet planner) and
  `Assets/Tactical/Tests/PlayMode/MoonTacticalPlayTests.cs` (shared NavMesh and bot plant checks, pooled comets, dust;
  build the scene first).

Every world collider is on the `Default` layer. Peaks, lamps, dust and comets have no colliders. Bots cannot jump, so
every height change is a ramp and every door is wide enough for them.
