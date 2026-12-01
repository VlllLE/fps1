# Dome map

Missile-silo take on a small arena built around a large geodesic dome (original geometry, generated
materials/textures only): a smoked-glass hex-panel dome with steel struts, ground-level interior with a
raised core, a ring catwalk reached by four ramps, four dome doorways leading to outer corridors, two
elevated towers and a cargo gantry for long sightlines, vehicle/crate/container cover in the corner yards,
and control-room holo displays. The look is muted mid-tone so bots and team markers stand out:
concrete slab floors, treadplate floor discs and lanes, riveted steel wall plating with a painted conduit and cable
run, hazard-striped skirting, grating catwalk decks, khaki crates and olive corrugated containers, amber and
cool-white warning lights, a neutral overcast skybox and dusty exponential fog. There is no saturated blue or
purple, which keeps clear of the blue friend and red enemy markers.

Wall dressing (hazard skirt, cable tray, bracket clamps and caged amber lamps) is added by
`DomeMapBuilder.BuildSiloDetails` and has no colliders, so the layout, nav and line of sight are unchanged.

## Tactical layout (outer ring)

The dome arena is the middle of a larger map (±72 m, about 3.2x the old floor area). The old ±40 m walls became a
ring wall with four 16 m gates and two side doors, so the dome interior, corridors, towers and gantry play as before.
Around it sit two team yards and two bomb sites, following the Bazaar pattern (layout data class, builder, plant
zone component, selector entry, tests):

```
 z=+72  +--------------------------------------------------------+
        |        DEFENDER YARD (Spawn_D01..06, yaw 180)           |
 z=+48  +-------------+--------------------+---------------------+
        |  B SITE     |   north band       |    A SITE           |
        |  heaven     |   (rotate lane)    |    heaven           |
 z=+10  +--- B Short / B Long gaps ---------- A Short / A Long ---+
        |  B Long     |   ring wall        |    A Long           |
        |  B Short    |   dome arena       |    A Short          |
 z=-52  +-------------+   gates N/S/E/W    +---------------------+
        |        ATTACKER YARD (Spawn_A01..06, PlayerSpawn)       |
 z=-72  +--------------------------------------------------------+
      x=-72                    x=0                           x=+72
```

- **Sites**: A is east (plant zone centred at x=56, z=24) and B is west, an exact mirror (`x` becomes `-x`). Each is a
  courtyard with crate stacks, a container, a pillar, low barriers and a raised "heaven" deck with a ramp.
- **Routes into a site**: Long (outer lane at x ≥ 57), Short (middle lane at x ≤ 55), the door from the dome arena, and
  the north entrance for defenders rotating along the north band. A Long wall (5 m) separates Long from Short.
- **Spawns**: attackers in the south yard (`Spawn_A01..06`, and `PlayerSpawn`), defenders in the north yard
  (`Spawn_D01..06`); the older neutral `Spawn_01..09` points stay for the practice mode.
- **Code**: `Scripts/DomeTacticalLayout.cs` (pure data: blocks, ramps, zones, spawns, waypoints, named routes, gates),
  `Scripts/DomePlantZone.cs` (the `ITacticalZone` component), `Assets/Editor/DomeMapBuilder.cs` (`BuildOuterRing`).
  Tests: `Tests/Editor/DomeTacticalLayoutTests.cs` (symmetry, clear spawns, routes and gates) and
  `Assets/Tactical/Tests/PlayMode/DomeTacticalPlayTests.cs` (NavMesh paths, flank routes, bots planting).
- The map plays the tactical mode automatically; set `FPS_TACTICAL=off` to get the practice map back.

![Dome overview](../../../docs/screenshots/map-dome-tactical-overview.jpg)
![Dome site A](../../../docs/screenshots/map-dome-tactical-site-a.jpg)

## Build the scene

The scene file is generated, not hand-authored:

- Unity menu: `Tools > Maps > Build Dome` (then `Tools > Maps > Open Dome` / `Enter Dome Play Mode`)
- CLI: `Unity -batchmode -projectPath . -executeMethod FpsMaps.Dome.EditorTools.DomeMapBuilder.BuildBatch -quit`

The builder writes `Assets/Scenes/Dome.unity`, generates textures, materials and meshes under
`Assets/Maps/Dome/Textures`, `Materials` and `Meshes`, spawns the `PlayerCharacter` prefab at `PlayerSpawn`
(via `TestRangePlayerSetup`) and adds the scene to Build Settings. Re-running it regenerates everything.

## Layout

- `Scripts/DomeLayout.cs`: dimensions shared by the builder and tests (origin at the dome centre, floor top at y = 0).
- `Scripts/DomeGeometry.cs`: procedural geodesic dome (icosphere dual hex/pentagon panels, glass, struts, collision shell, prism).
- `Scripts/DomeHoloFloat.cs`: bob/spin for holo displays (never adds colliders).
- `Shaders/`: `Dome/EnergyGlass` (fresnel + hex lattice + pulse), `Dome/HoloDisplay` (additive scanlines),
  `Dome/WorldTiled` (world-space triplanar tiling with emissive pulse).
- `Assets/Editor/DomeMapBuilder.cs`, `DomeMapAssets.cs`: scene and asset generation.
- `Tests/Editor`: geometry contract tests. `Tests/PlayMode`: loads the generated scene (ignored until it exists)
  and checks player, spawns, dome structure, lighting and wall layers.

Compass: azimuth 0 is +Z, 90 is +X. Spawns are tagged `Respawn`; `PlayerSpawn` is the south doorway.

## Movement notes

Every world collider is on the `Default` layer, which is included in every `MovementConfig.wallLayers`
(Everything), so wall bounce / slide / bhop see all geometry. Decor (glass, trim, holo
displays, floor circuitry) has no colliders so it can never block wall-bounce or ground raycasts. Ramps are
about 22 degrees, walls and drums are vertical (wall bounce needs 70+ degrees), the dome shell is a double-sided
mesh collider that keeps players inside, and the perimeter walls keep the arena closed.
