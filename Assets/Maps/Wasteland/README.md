# Wasteland map

Nuclear blast-zone tactical map: a ruined city street and desert crater under an orange-brown dust sky, with rusted
vehicles, collapsed buildings, irradiated green glow pools, a cooling tower and reactor ruin, and two bunkers to walk
into. Original geometry, generated materials and textures only. Hotkey in the map selector: `Insert` (or cycle with
PgUp/PgDn).

![Wasteland overview](../../../docs/screenshots/map-wasteland-overview.jpg)

## Look

- Custom gradient sky (`Shaders/WastelandSky.shader`): orange-brown zenith and horizon, dust bands and a hazy sun
  disc that follows the scene's directional light.
- Exponential-squared fog in the same orange-brown for the dust haze, a low orange sun with soft shadows, trilight ambient.
- Irradiated pools are emissive green discs with green point lights and hazard barrels around them.
- Rusted cars, buses, a tanker and an APC are built from boxes and cylinders in five rust paints.
- A ring of non-solid ruined skyline towers and stacks (fogged) closes the horizon.

## Layout (top view, +Z up)

```
 z=+70  +-----------------------------------------------------------+
        |                   DEFENDER YARD  (team B)                  |
 z=+54  +----[gate]-----------[gate]-------------------[gate]-------+
        |  SITE A (-32,36)   RUINED BLOCK          SITE B (32,36)   |
        |  gas station      (x +-9, z 26..40)      reactor ruin     |
        |                                                           |
        | HIGHWAY      COOLING TOWER (r 12)       BUNKER LINE       |
        | overpass     openings N and S           bunker 1 and 2    |
        |                                                           |
 z=-54  +----[gate]-----------[gate]-------------------[gate]-------+
        |                   ATTACKER YARD  (team A)                  |
 z=-70  +-----------------------------------------------------------+
       x=-50              x=0                                x=+50
```

Three routes, each with its own landmark:

| Route | Landmark | Notes |
| --- | --- | --- |
| West: **Highway** | Overpass deck at y = 4 with a ramp up at each end, a bus, tanker and car pile-up | Deck overlooks site A; the low side runs under the overpass |
| Middle: **Cooling Tower** | 24 m wide cooling tower with openings north and south and a glowing reactor stub inside | Leads to the ruined block hub, whose rubble ramp (east side) climbs to a roof overlook of site B |
| East: **Bunker Line** | Two bunkers with door gaps, partitions, crates and lights | Walk through them or round them to reach site B |

## Tactical setup

- **Sites**: A (west, plant spot x -32, z 36) is a ruined gas station with a canopy; B (east, plant spot x 32, z 36) sits
  beside a reactor ruin. They are mirror images in distance from both yards. Each 16 x 14 m plant zone is painted with a
  yellow ring and a ground letter, and holds the shared explosives dump (`BombSiteProps`: hazard crates with a red
  explosives crate, a TNT bundle, red barrels, a warning sign and a tall glowing A or B letter with a beacon mast).
- **Yards**: south yard for attackers (`BuyZone_Attack`, orange line), north yard for defenders (`BuyZone_Defend`, blue line).
  Spawns are `Spawn_A##` / `Spawn_D##` plus `PlayerSpawn`. There is no buying, the class select shows in freeze time.
- **Bots**: waypoints per route (`HW_*`, `Tower_*`, `Hub_*`, `B1_*`, `B2_*`, `BL_*`) and per site (`SiteX_Gate`, `_Back`,
  `_Plant`, `_Crates`, `_Side`, plus `SiteA_Canopy`, `SiteB_Reactor`) feed the role-aware bots; named routes `Highway`,
  `HighwayLow`, `Tower`, `Overlook`, `Bunkers`, `SiteA`, `SiteB`, `Rotate` and `Muster` are walk-tested on the NavMesh.
- **Round UI and bomb markers** are the shared tactical HUD.

![Cooling tower](../../../docs/screenshots/map-wasteland-tower.jpg)
![Highway](../../../docs/screenshots/map-wasteland-highway.jpg)
![Site A](../../../docs/screenshots/map-wasteland-site-a.jpg)
![Site B and the reactor ruin](../../../docs/screenshots/map-wasteland-site-b.jpg)
![Bunkers](../../../docs/screenshots/map-wasteland-bunkers.jpg)
![Round start](../../../docs/screenshots/map-wasteland-round.jpg)

## Build the scene

The scene file is generated, not hand-authored:

- Unity menu: `Tools > Maps > Build Wasteland` (then `Tools > Maps > Open Wasteland` / `Enter Wasteland Play Mode`)
- CLI: `Unity -batchmode -projectPath . -executeMethod FpsMaps.Wasteland.EditorTools.WastelandMapBuilder.BuildBatch -quit`

The builder writes `Assets/Scenes/Wasteland.unity`, generates textures and materials under `Assets/Maps/Wasteland`,
spawns the `PlayerCharacter` prefab at `PlayerSpawn` and adds the scene to Build Settings.

## Code

- `Scripts/WastelandLayout.cs`: the whole layout as pure `TacticalMapData` (blocks, lights, spawns, waypoints, areas,
  routes, zones), built with the shared `TacticalLayoutKit` in `Assets/Scripts/Tactical/TacticalMapData.cs`.
- `Shaders/WastelandWorldTiled.shader`, `Shaders/WastelandSky.shader`: world-space triplanar tiling and the sky.
- `Assets/Editor/WastelandMapBuilder.cs`, `WastelandMapAssets.cs`: scene and asset generation on top of the shared
  `TacticalSceneBuilder` and `MapAssetKit`.
- Tests: `Assets/Tactical/Tests/Editor/WastelandTacticalLayoutTests.cs` (shared layout contract in
  `TacticalMapLayoutTestBase`) and `Assets/Tactical/Tests/PlayMode/WastelandTacticalPlayTests.cs` (shared
  NavMesh and bot plant checks in `TacticalMapPlayTestBase`; build the scene first).

Every world collider is on the `Default` layer. Skyline, lamps and glow pools have no colliders. Bots cannot jump, so
every height change is a ramp and every door is wide enough for them.
