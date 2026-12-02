#movement shooter

A first-person shooter prototype built in **Unity 6 (6000.6.10f1)** around tight, skill-based movement
(slide cancelling, bunny hopping, dolphin dives, air strafing, wall bounces) and a small set of arenas,
weapons and cosmetics to try it all out. Guns, maps and skins are generated from code or scripts in this repo. The body you see is one of three character looks (Soldier, Operator/SWAT, Ghillie), chosen by weapon class: Sniper and DMR use Ghillie, SMG and shotgun use Operator, rifles and the LMG use Soldier (bots with assault rifles are mixed). Those looks are downloaded models. Guns are Blender-built, with a procedural fallback, and a generated soldier body is used only when a look is missing.

![First-person view with the map selector label](docs/screenshots/ui-map-selector-v2.jpg)

## Contents

- [Features](#features)
- [Screenshots](#screenshots)
- [Controls](#controls)
- [Getting started](#getting-started)
- [Project layout](#project-layout)
- [Tests](#tests)
- [Blender models and tooling](#blender-models-and-tooling)
- [More documentation](#more-documentation)

## Features

### Movement

Tuned through `MovementConfig` assets (`Assets/Configs`), implemented in `Assets/Scripts/Movement`.

- **Slide and slide cancel**: crouch while sprinting to slide, press Space mid-slide to cancel into a jump with a horizontal boost.
- **Bunny hop**: hold Space through landings (or tap it just before touching down) to chain hops and keep speed.
- **Dolphin dive**: dive forward out of a sprint; short cooldown.
- **Air strafing**: hold A or D in the air to build speed.
- **Wall bounce**: jump into a wall at speed and press Space to bounce off it.
- **One movement set**: everyone moves with the same tuned values (fast walk, long slide, high bunny-hop cap, wall bounce, mantle and dive). Classes only add a small speed multiplier.
- **Movement feedback**: slide dust, landing and wall sparks, camera shake and roll, procedural placeholder sounds.

### Weapons and attachments

Gun prefabs live in `Assets/Weapons/Prefabs`, stats in `Assets/Configs/Weapons`. Every visible gun model is a
detailed model generated headless in Blender (`Assets/Weapons/Models`), with the original primitive-built parts kept
in each prefab as an automatic fallback (see [Blender models and tooling](#blender-models-and-tooling)).

| Weapon | Type | Notes |
| --- | --- | --- |
| M4A1 | Assault rifle | Carbine with rail handguard and charging handle |
| SCAR-H | Assault rifle | Heavier battle rifle |
| UMP45 | SMG | Compact, angled magazine |
| Bolt-Action Sniper | Sniper | Scope on a rail, bipod mounted on a fore-end |
| DMR | Semi-auto marksman rifle | Rail-mounted optic, quad-rail handguard |
| Pump Shotgun | Shotgun | Fires 9 pellets per shot, per-shell reload that can be cancelled by firing |
| LMG | Light machine gun | Belt-fed, 100-round box, folded bipod, slow reload |
| Karambit | Melee knife | Secondary on every class |

The eight weapons above are what the loadout menu offers. A pistol (Blender model, animated slide) is also on the player
prefab as the test sidearm, but it is not in the loadout catalog.

Attachments are modelled as parts of the weapon models: scopes with mounting rings and rails on both snipers, a bipod
on the bolt-action sniper and the LMG. The karambit swings through `MeleeAttackResolver` (five short rays per slash)
and plays an alternating forehand and backhand slash. Details are in [`Assets/Weapons/README.md`](Assets/Weapons/README.md).

**Bullets and firing animation.** Every hitscan shot draws a pooled tracer streak from the muzzle to the hit point (or max range), one per shotgun pellet, plus a muzzle flash with a short light, ejected shell casings that fall and fade, and impact effects: sparks, dust and a bullet-hole decal on the world, a small non-gory hit puff on targets. The effects are visual only, so hit detection and the damage-only hitmarker are unchanged. They work from the first-person gun and from the held gun of bots and the player's own body (`Assets/Scripts/Weapons/Fx`, `ShotEffects`). Each gun kicks procedurally when fired (rifle, SMG, LMG, shotgun pump, bolt cycle on the bolt-action sniper, DMR, pistol), and the third-person soldier recoils and works the bolt or pump with the same fire event; the karambit swings the body's torso and arm.

**Bolt-action rechamber.** Every shot of the bolt-action sniper kicks the whole rifle back into the shoulder with the muzzle climbing, then the rifle rolls toward the working hand while the bolt handle is lifted, drawn back (the empty case is thrown out at that moment, from where the ejection port is then), pushed home and locked, with three procedural bolt sounds (open, back, close; `GunSounds.PlayBoltLocal`). The next shot is refused until the bolt is locked (about 0.95 s, `BoltCycle`), and neither releasing aim nor swapping weapons away and back skips it. A scoped shooter drops out of the scope shortly after the shot so the bolt is visible, and goes back in when it locks if still aiming. Bots wait out the cycle too and their bolt is heard in 3D. The DMR and every other gun are unaffected.

**Inspect (`F`).** The karambit flips; every firearm rolls and yaws into view, checks the magazine, works the bolt, slide or pump (the bolt-action cycles fully), then settles back (`GunInspect`, `WeaponController.TryInspect`). The pose and length depend on the weapon type, and the third-person body mirrors it. Firing, aiming, reloading, sprinting and switching weapons cancel it, and it will not start during a reload or right after a shot.

### Weapon skins

20 skins that work on any gun mesh through object-space triplanar projection (Built-in Render Pipeline shaders):

- **Static (12):** Woodland Camo, Arctic Digital, Honeycomb, Prism, Halftone Pop, Damascus, Desert Tiger, Urban Hex,
  Carbon Fiber, Copper Patina, Kryptek Fracture, Night Viper.
- **Animated (8):** Scrolling Energy, Pulsing Emissive, Holographic, Flowing Lava, Neon Rain, Chromatic Shift, Storm Arc, Ember Ash.

`WeaponSkinApplier` sits on every weapon prefab. In Play Mode, `[` and `]` run the **skin cycler**
(`TestRangeSkinCycler`) through the whole skin catalog for the active weapon. See [`Assets/Skins/README.md`](Assets/Skins/README.md).

### Loadout menu and classes

- Press `Esc` (pause menu) or `L` (straight to the Loadout tab) to pick a class and a primary on the **Primary** tab, and a camo and attachments for it on the **Camo & Attachments** tab, with a live rotating preview. The secondary is always the Karambit: there is no way to pick a second gun (an old saved loadout with a gun secondary loads as the Karambit, `WeaponLoadoutCatalog.Normalize`; bots carry only their primary), but the Camo & Attachments tab has a **Primary / Karambit** switch under the preview, so the same camo list (with its swatch tiles) paints either weapon. The karambit camo (`WeaponLoadoutService.SelectSidearmSkin`, stored like any other per-weapon skin pick) applies to the first-person knife including the draw, swings and inspect flourish, the third-person held knife and its drop, and shows in the preview; the Attachments section is hidden for the karambit, an old save without a karambit pick loads with the default skin, and bots keep the default knife.

![Karambit camo on the Camo & Attachments tab](docs/screenshots/camo-tab-karambit.jpg) Each camo in the list has a small swatch tile next to its name (its own texture for static camos, a colour gradient for animated ones, `CamoSwatch`). Choices apply immediately and persist in `PlayerPrefs`. The menu is resolution-scaled (`GuiScale`) and folds to one camo column and short attachment labels on narrow/portrait windows.
- **Attachments** (for the equipped primary, on the Camo & Attachments tab, shown on the preview): **Extended Mag** (+20 rounds in the magazine, so 30 becomes 50 and the LMG 100 becomes 120; the bolt sniper and DMR scale x1.5 instead, 5 to 8 and 10 to 15; reload 12% slower. The mode is per weapon: `WeaponConfig.extendedMagMode` = Flat Bonus (`extendedMagBonus`) or Proportional (`extendedMagMultiplier`, rounded up)), **Red Dot Sight** (a visible reticle when aiming, 12% faster ADS, 20% tighter aimed spread), a **Holographic Sight** (bigger, softer reticle, 10% faster ADS, 8% tighter aimed spread), a **2x Scope** and a **4x Scope** on assault rifles and LMGs (reuse the sniper scope picture and sway; ADS 10%/20% slower; not on weapons that already have a built-in scope), and a **Thermal Sight** (green view that marks enemies through walls for 4 s while aiming, then an 8 s cooldown; ADS 5% slower). One optic at a time. **Suppressor** (much quieter, small muzzle flash and faint tracer, damage -8%, range -15%). The scoped bolt sniper and DMR take no optic attachments, and the shotgun's tube and the knife take no extended mag. A gun has one attachment per slot (`AttachmentSlot`: Muzzle, Magazine, Optic, Grip, Barrel, Stock, with more to come), and the Muzzle slot takes one of four devices that exclude one another: the **Suppressor**, a **Compensator** (recoil -15%, shots +12% louder), a **Flash Hider** (muzzle flash almost gone, shots -15% volume and heard 20% less far) and a **Muzzle Brake** (recoil -30%, big flash, +35% volume, full volume reaches 1.5x further out for nearby players). Every firearm takes them; the knife and launchers take none. The Magazine slot is shared by the magazines and the ammo, so only one of **Extended Mag**, **Fast Mag**, **Drum Mag** and **Armour Piercing Rounds** can be fitted at a time: fitting one displaces the other (an old save that holds a conflicting combination loads as one, keeping the magazine over AP). It takes an Extended Mag, a **Fast Mag** (reload -30%, same capacity; orange magazine shell that takes the gun camo) and a **Drum Mag** (capacity +2x the extended mag bonus, so M4A1 30 to 70 and DMR 10 to 20; reload +25% slower, weapon switch +35% slower via `WeaponConfig.switchTimeMultiplier`), and **Armour Piercing Rounds** (the game has no armour system, so they pierce thin cover: up to 0.6 m of non-player geometry, up to 3 layers, 70% damage kept per layer, `WeaponConfig.coverPierceDepth`/`coverPierceRetention`; range -15%; red magazine band that takes the gun camo). Fast and drum mags need a box magazine (not a tube), AP is not offered on shotguns. The Grip slot takes a **Vertical Grip** (spread growth while firing -45%) or an **Angled Grip** (aims 15% faster; one grip at a time, not on pistols), the Barrel slot a **Long Barrel** (range +25% so damage falls off later, aims 15% slower; any firearm, it stacks with a muzzle device which rides on its end) and the Stock slot a **Stock** (weapon sway -40%, walking bob -50%; not on pistols). The menu shows them as four rows: Muzzle, Mag/Ammo, Handling and Optic. There is no prone stance, so no bipod attachment. Attachment metal, tape and bands take the same gun camo as the rest of the weapon (`WeaponGlass` only keeps optical glass clear; the old `…Accent` name opt-out is gone). Bots roll attachments by class (`WeaponAttachments.RollForBot`, `BotLoadouts`): snipers lean on optics (and a stock / suppressor when the optic is already built into the gun), assault and SMG bots lean on grips and magazines (one of extended / fast / drum / AP), hybrids mix both. They are stored with the loadout (`LoadoutSelection.attachments`), applied as a cached config copy (`WeaponAttachments.Apply`, the asset is never touched), modelled on the first-person gun and on the third-person and bot guns (`AttachmentVisuals`), and bots roll random ones (`BotLoadout`, `WeaponAttachments.RollForBot`).

- **Gun shot sounds** (`GunSounds`): every firearm fires a procedurally generated shot per class (pistol, SMG, rifle, LMG, shotgun, DMR, sniper; three variants each, no audio assets), and a fitted suppressor swaps in a distinct quiet, dull puff. Bot shots are pooled 3D sources with a custom distance falloff (range per class, a suppressed gun is only heard from close by) and a low-pass that darkens them with distance. The Loadout/Options menu has a **Gun volume** slider (saved in PlayerPrefs `GunSoundVolume`). A weapon with an explicit `fireSound` clip still uses it when unsuppressed.
- Classes switch on the fly with `F1` to `F4`:

| Key | Class | Primary | Secondary | Speed |
| --- | --- | --- | --- | --- |
| `F1` | Assault | M4A1 | Karambit | x1.00 |
| `F2` | SMG | UMP | Karambit | x1.08 |
| `F3` | Sniper | Bolt-Action Sniper | Karambit | x0.94 |
| `F4` | Hybrid | DMR | Karambit | x1.00 |

The menu can override the primary (including the shotgun and LMG), so the class is just a starting point.

### Maps

| Map | Scene | Hotkey | Description |
| --- | --- | --- | --- |
| **TestRange** | `Assets/Scenes/TestRange.unity` | `F5` | Open grey range with walls, ramps and bots, built for practising movement and shooting |
| **Gangway** | `Assets/Scenes/Shipment.unity` | `F6` | Tiny futuristic reskin of the classic container yard (scene id still `Shipment`): neon-lit stacks, open centre lane, jumpable container tops; one practice bot |
| **Dome** | `Assets/Scenes/Dome.unity` | `F7` | Large missile-silo arena (144 m across) around a smoked-glass geodesic dome with a ring catwalk, towers and holo displays, inside a gated ring wall, in muted concrete, riveted steel, hazard striping and amber warning lights. An outer ring adds attacker and defender yards and two mirrored bomb sites (A east, B west, each with a Long and a Short lane, a dome door and a heaven deck). Plays the [tactical mode](#tactical-mode) automatically |
| **Triad** | `Assets/Scenes/Triad.unity` | `Home` | Dusk city grey-box: 3 lanes x 3 height tiers x 3 enterable buildings (Warehouse, Office, Depot), with NavMesh bot routes through every lane and building. The west and east lane ends are the two bomb sites (A west, B east, each with an explosives dump, a roof overlook and a side alley), with attacker and defender yards and role-aware bot routes. Plays the [tactical mode](#tactical-mode) automatically |
| **Bazaar** | `Assets/Scenes/Bazaar.unity` | `End` | Daylight desert-town tactical map in the Valorant/CS style: two bomb sites (A, B) with painted markers and plant-zone triggers, three routes (A Long and A Short, Mid, B Tunnels and Window), attacker and defender yards with buy zones, one long sightline, rotate paths and heaven/hell rooms. Plays the [tactical mode](#tactical-mode) automatically |
| **Wasteland** | `Assets/Scenes/Wasteland.unity` | `Insert` | Nuclear blast-zone tactical map: ruined city street and desert crater under an orange-brown dust sky with fog, rusted vehicles, collapsed buildings, irradiated green glow pools, a cooling tower, a reactor ruin, bunkers and a highway overpass. Two bomb sites (A gas station, B reactor), three routes (Highway, Cooling Tower, Bunker Line), attacker and defender yards and role-aware bot routes. Plays the [tactical mode](#tactical-mode) automatically |
| **Moon** | `Assets/Scenes/Moon.unity` | `Delete` | Tactical map on a grey moon of a gas giant: habitat base with solar farm, comms compound, radar gantry and an enterable crashed spaceship (hull breaches, corridors, bridge), under a starfield with a huge ringed planet and occasional pooled comets. Two bomb sites (A lander pad, B crash bow), three routes (Moonbase, Comms Crater, Crash Site), yards and role-aware bot routes. Plays the [tactical mode](#tactical-mode) automatically |

The **map selector** switches maps at runtime with `F5`/`F6`/`F7`/`Home`/`End`, cycles with `PgUp`/`PgDn`, and shows the current map in the top-right corner.
There is also a **MAP** tab in the `Esc` menu (it works on every map and over the tactical class select): a scrollable grid of cards, each with a screenshot thumbnail, the map name, its hotkey and a kind tag (Tactical, 1v1 Practice or Training). The current map is outlined in green, and clicking another card loads that map. The grid reflows to the window, so it is two cards per row on a phone and scrolls when needed. Thumbnails are `Assets/Resources/MapThumbs/<SceneName>.jpg` (480x270), and a tinted placeholder is shown for a map without one. The maps are generated by editor tools (see [Getting started](#getting-started)).

### Tactical mode

Bazaar, Dome, Triad and Wasteland and Moon (and any map that has plant zones plus attacker and defender spawns) run a round-based bomb mode, with no buying or economy. Your usual create-a-class loadout is what you carry. Gangway stays a 1v1 practice map and never starts it.

- **Squads**: 4 attackers (you and three bots) against 4 defenders (bots). Friendly fire is off by default (`TacticalRules.friendlyFire`).
- **Round loop**: 15 s freeze phase (class select, nobody can move or shoot), a 100 s live round, a 5 s round-end pause, first squad to 4 rounds wins. Sides swap after 3 rounds. Nobody respawns inside a round, everyone is revived and re-placed at the start of the next one, and your weapons are refilled when the round goes live.
- **Bomb**: one attacker (random, possibly you) carries it. Inside plant zone A or B, hold `E` for 3.2 s to plant it (the carrier has to stand still and the hold must not be interrupted). The fuse then burns for 40 s and the round clock stops. A defender holds `E` next to the bomb for 7 s to defuse it. A dead carrier drops the bomb and any living attacker walking over it picks it up.
- **Win conditions**: eliminate the defenders, eliminate the attackers before a plant, the bomb explodes (attackers), the bomb is defused (defenders), or time runs out with no plant (defenders). If the defenders are wiped after the plant the attackers win. If the attackers are wiped after the plant the round plays on until the bomb goes off or is defused.
- **Bots**: attacking bots pick a target site, the carrier trails its entries to the site and plants while the others ring around it, then guard the bomb. Defending bots hold posts at the sites (using the map's waypoints), rotate when a mate makes contact and retake after a plant. See [Bot tactics](#bot-tactics).
- **HUD**: a top bar with the score, alive pips per side (you on the left), side names and the round timer (freeze time, round clock, or the fuse once the bomb is planted); a bomb chip ("YOU HAVE THE BOMB", "BOMB DROPPED", "BOMB PLANTED A 0:32", defused, exploded) with a fuse bar; a plant / defuse progress bar plus a "HOLD E TO PLANT / DEFUSE" prompt; ROUND n / GO / ROUND WON / ROUND LOST / SIDES SWAPPED / VICTORY / DEFEAT banners; a kill feed; and a big gold **ACED** popup (with a short rising sting, `TacticalAcedSting`) for about three seconds when the player personally killed every enemy of the round (all 4 in a 4v4; `TacticalAceTracker`). Only the player's own enemy kills count, per round (reset at every round start and side swap); team kills, kills a teammate made, deaths without a killer and a player who died before a teammate finished do not make an ace, and it also shows when the last kill ends the round. Hold `Tab` for the scoreboard (kills, deaths, alive, bomb carrier); it also stays up when the match ends. The layout scales with the screen (`TacticalHudText.ResolveScale`) so it stays readable on a portrait phone-sized window.
- **Bomb marker**: a yellow chevron with a label, drawn with the same code as the team markers (distance scaling, drop shadow, visible through walls, TacticalBombMarker). Attackers see it over the carrier (hidden on yourself), on the ground where a dead carrier dropped the bomb (defenders see a dropped bomb only with a clear line of sight), and both sides see it over the planted bomb with the fuse countdown (`BOMB A  0:32`).
- **Plant sites**: every plant zone holds an explosives dump so the sites are obvious from far away: hazard-striped crates with a red explosives crate on top, a TNT bundle, a row of red barrels with hazard bands, a warning sign, and a tall glowing A or B letter on two posts with a beacon mast. The pieces are boxes and cylinders built from the layout data (Assets/Scripts/Tactical/BombSiteProps.cs, used by the Bazaar, Dome, Triad, Wasteland and Moon layouts), kept clear of the plant spot and the routes, with the cover solid and the letter and bands non-solid. The painted zone outlines and ground letters stay.
- **Class select**: during freeze time the loadout menu opens as a panel on screen (class, primary, camo and attachments, including the karambit camo through the same Primary / Karambit switch). Pick a class, then click the big green **READY - START ROUND [ENTER]** button (also in the Escape menu) or press `Enter` to start early; a green chip under the score bar says so, and the round starts by itself when the freeze timer ends even if you never press anything (15 s; set `FPS_TACTICAL_FREEZE=<seconds>`, 3 to 300, to change it). The panel shows **BOTS SPAWNED: 7 READY** once every bot is in the world; while the match waits for the bots a yellow "PREPARING MATCH - SPAWNING BOTS" bar is up, and if the map cannot host a round (no bomb sites or spawns) a red "TACTICAL MATCH NOT STARTED: <reason>" bar and a console warning say why. Weapons are refilled when the round goes live. `Esc` opens the normal menu on top of the class select without changing the panel, and closing it returns to the class select (cursor stays free). The Escape menu uses the same resolution-scaled GUI (`GuiScale`) as the HUD, so it stays readable at any window size.
- **Spectating**: after you die the view stays on your body for about two seconds, then a third-person camera follows a living teammate (or an enemy once your squad is gone). Left click, `Space` or the right arrow picks the next player, right click or the left arrow the previous one, and the camera moves on by itself when the watched player dies.
- **Code**: `Assets/Tactical` (`TacticalMatch` scene driver, `TacticalMatchModel` and `TacticalBombModel` pure rules, `TacticalBotDirector`, `TacticalBombProp`, `TacticalHud`, `TacticalHudText`, `TacticalStats`, `TacticalSpectator`), shared team types in `Assets/Scripts/Tactical` (`CombatTeam`, `ITacticalZone`). A map opts in by providing `ITacticalZone` plant zones, `Respawn` tagged spawns (`Spawn_A##` attackers, `Spawn_D##` defenders) and `BotWaypoint` markers. Set the environment variable `FPS_TACTICAL=off` to disable the automatic start. Plant zones exist on Dome, Bazaar, Triad, Wasteland and Moon (TestRange and Gangway are practice maps with the ordinary bots). `TacticalMapZone` (`Assets/Scripts/Tactical/TacticalMapZone.cs`) is the shared zone component and data class for maps that are built from pure layout data. The bots and the tactical match are switched off only while a Unity test run is really in progress; a leftover `Code-based tests runner` object or `Assets/InitTestScene*.unity` from an aborted run is ignored (`TestRunnerGuard`, tracked by `TestRunStateTracker` in the Editor) with a one-time console warning.

### Bot tactics

Bots on every map (and in the tactical mode) fight and move with a few human habits. All of it is tuned per difficulty (`F10` cycles Easy, Normal, Hard, Veteran) through `BotSettings` presets, and every number is a public field.

- **Cover and peeking**: after a bot has been exposed to its target for a few seconds (`peekExposeMin/Max`) it steps behind the nearest cover, waits there (`peekHideMin/Max`, counted from arrival) and peeks back out. Exposure is paid back at half speed while out of sight. Easy bots never peek (`usePeek` is off) and keep the old health and reload cover behaviour.
- **Stay out of the open**: a bot that holds a position (a post, a guard spot) walks to a nearby NavMesh edge, so it stands against a wall instead of in the middle of the floor (`preferWalls`).
- **Aim and reaction**: getting hit makes the aim flinch (`flinchError`, fading over `flinchTime`). Each new engagement rolls a reaction time between the base value and `reactionTime * (1 + reactionJitter)`, so bots no longer all react on the same frame. Easy bots flinch hard and react slowly, Veteran bots barely flinch.
- **Teamwork**: `teamwork` (0 Easy, 0.4 Normal, 0.7 Hard, 1 Veteran) scales the squad behaviour below. At 0 the squads behave as in the first tactical version.
- **Attackers**: roles are Carrier, Entry (on the site ring), Support (outer ring), Flanker, PostPlant and, for a dropped bomb, Picker. Flankers take an alternate route: the director picks a map waypoint that lies at least 8 m off the direct line and 8 m from both ends, with at most a 1.9x detour (`TacticalRoutePlanner`), walks there, then approaches the site from that side. The carrier stages about 11 m short of the site until the entries arrive (or 14 s pass). After the plant, bots hold spots with a clear line of sight to the bomb and rush it when someone starts a defuse.
- **Defenders**: Anchors hold posts at their site. When a mate reports contact at a site the nearest anchor of the other site rotates there (once per contact, at most twice a round, never leaving a site empty). After a plant one bot defuses and the others take cover spots, some via side routes. The defuser waits short of the bomb while attackers are on it and there is slack in the fuse, and nobody tries a defuse that cannot finish (`DefuseHopeless`).
- **Code**: `Assets/Bots/Scripts` (`BotPeekTimer`, `BotAimModel`, `BotBrain`, `BotController`, `BotNavigation.TryFindWallPoint`), `Assets/Tactical/Scripts` (`TacticalBotDirector`, `TacticalBotRole`, `TacticalRoutePlanner`). Tests: `BotTacticsTests`, `BotTacticsPlayModeTests`, `TacticalRoutePlannerTests`, `TacticalTeamPlayTests`.

### Characters

- **Character looks**: Soldier, Operator/SWAT and Ghillie, skinned at runtime onto the 19-bone humanoid rig. Sniper and DMR use Ghillie, SMG and shotgun use Operator, rifles and the LMG use Soldier. Bots with assault rifles are a mix of all three. The generated body in `Assets/Characters/Models/Soldier.fbx` is the fallback when a look is missing or fails validation. Credits: [`Assets/Characters/Looks/CREDITS.md`](Assets/Characters/Looks/CREDITS.md). The static training dummies on TestRange and Dome wear a mix of the three looks (faced towards the player spawn, with a subtle hue pull for the old target colour), keeping their hit zones, damage and respawn.
- **Code-driven animation**: idle, walk and strafe, crouch, slide, airborne and dive poses with two-bone IK, no animation clips needed.
- **Gun holding**: bots and the player's own body hold their actual weapon with both hands (shoulder-stocked when aiming, lowered when patrolling, aim pitch over the spine, recoil and reload hand motion).
- **Death animations**: procedural, direction-aware deaths (fall back, forward collapse, headshot snap-back, side fall, kneel), a dropped gun, and a third-person death camera for the player.
- **First-person arms** (`SoldierArmsFP.fbx`) that follow the weapon holder and grip each gun.
- **Procedural fallback**: if the soldier model is missing or fails validation, the older primitive-built procedural humanoid and arms are used instead.

## Screenshots

### Maps

TestRange, Shipment, Dome, Triad, Bazaar, Wasteland and Moon from several sides.

| | |
| --- | --- |
| ![TestRange overview](docs/screenshots/map-testrange-overview-v4.jpg) | ![TestRange from the spawn](docs/screenshots/map-testrange-spawn-v4.jpg) |
| ![Shipment overview](docs/screenshots/map-shipment-overview.jpg) | ![Shipment from the west](docs/screenshots/map-shipment-west.jpg) |
| ![Shipment at the west spawn](docs/screenshots/map-shipment-spawn.jpg) | ![Dome overview with the outer ring](docs/screenshots/map-dome-tactical-overview.jpg) |
| ![Dome bomb site A](docs/screenshots/map-dome-tactical-site-a.jpg) | ![Dome A Long](docs/screenshots/map-dome-tactical-a-long.jpg) |
| ![Dome centre and the dome door](docs/screenshots/map-dome-tactical-centre.jpg) | ![Bots in the Dome attacker yard](docs/screenshots/map-dome-tactical-bots.jpg) |
| ![Triad overview](docs/screenshots/map-triad-overview.jpg) | ![Triad middle lane](docs/screenshots/map-triad-lane.jpg) |
| ![Triad Warehouse interior](docs/screenshots/map-triad-interior.jpg) | ![Bots in Triad](docs/screenshots/map-triad-bots.jpg) |
| ![Bazaar overview](docs/screenshots/map-bazaar-overview.jpg) | ![Bazaar top view](docs/screenshots/map-bazaar-top.jpg) |
| ![Bazaar A Long](docs/screenshots/map-bazaar-a-long.jpg) | ![Bazaar Mid](docs/screenshots/map-bazaar-mid.jpg) |
| ![Bazaar A site with its explosives dump and glowing letter](docs/screenshots/map-bazaar-site-a.jpg) | ![Bazaar B site](docs/screenshots/map-bazaar-site-b.jpg) |
| ![The glowing A letter seen from far down A Long](docs/screenshots/bomb-site-letter-far.jpg) | ![Yellow bomb marker over an attacker carrying the bomb](docs/screenshots/bomb-marker-carried.jpg) |
| ![Planted bomb marker with the countdown](docs/screenshots/bomb-marker-planted.jpg) | |
| ![Bazaar B Tunnels](docs/screenshots/map-bazaar-tunnels.jpg) | |
| ![Wasteland overview](docs/screenshots/map-wasteland-overview.jpg) | ![Wasteland cooling tower](docs/screenshots/map-wasteland-tower.jpg) |
| ![Wasteland highway overpass](docs/screenshots/map-wasteland-highway.jpg) | ![Wasteland site A](docs/screenshots/map-wasteland-site-a.jpg) |
| ![Wasteland site B and reactor ruin](docs/screenshots/map-wasteland-site-b.jpg) | ![Wasteland round start](docs/screenshots/map-wasteland-round.jpg) |
| ![Moon overview](docs/screenshots/map-moon-overview.jpg) | ![Moon sky](docs/screenshots/map-moon-sky.jpg) |
| ![Moon crashed ship](docs/screenshots/map-moon-ship.jpg) | ![Moon inside the ship](docs/screenshots/map-moon-ship-interior.jpg) |
| ![Moon site A](docs/screenshots/map-moon-site-a.jpg) | ![Moon site B](docs/screenshots/map-moon-site-b.jpg) |
| ![Moon round start](docs/screenshots/map-moon-round.jpg) | |

### Menus

The loadout menu (`L` or `Esc`), with the map label shown top right. The map selector label is the first image on this page.

![Loadout menu with the weapon preview](docs/screenshots/ui-loadout-menu-v2.jpg)

The MAP tab: one card per map, the current map highlighted, click to load (landscape, then a phone-sized window scrolled to the end).

![MAP tab with the map cards](docs/screenshots/ui-map-cards.jpg)

![MAP tab on a phone-sized window](docs/screenshots/ui-map-cards-phone.jpg)

### Characters

The Soldier look on TestRange: a target bot, the player from a three-quarter view, and a side view in the ready stance.

| | | |
| --- | --- | --- |
| ![Target bot - Soldier look, SCAR (red team tint), as spawned by the bot system.](docs/screenshots/soldier-target-v3.jpg) | ![Player body, three-quarter view - Soldier look, M4A1 with Woodland skin.](docs/screenshots/soldier-player-v3.jpg) | ![Side view - Soldier look holding the M4A1 (Woodland), ready stance.](docs/screenshots/soldier-side-v3.jpg) |

### Character looks

Three looks, chosen by weapon class: Sniper and DMR use Ghillie, SMG and shotgun use Operator, rifles and the LMG use Soldier. Bots with assault rifles are a mix of all three.

| | | |
| --- | --- | --- |
| ![Operator (SWAT) - UMP, Kryptek Fracture](docs/screenshots/look-swat-v3.jpg) | ![Ghillie - Bolt-Action Sniper, Damascus](docs/screenshots/look-ghillie-v3.jpg) | ![The three looks: Soldier, Operator, Ghillie](docs/screenshots/looks-lineup-v3.jpg) |

### Weapons in engine

Blender-built guns in Play Mode on the Shipment map, wearing weapon skins, against its dark neon purple and blue backdrop. The M4A1, shotgun and DMR are first person (arms only). The other shots are the third-person body, with the skin on the held gun and the look for that weapon: Soldier for the SCAR and LMG, Operator (SWAT) for the UMP and shotgun, Ghillie for the bolt sniper and DMR.

| | |
| --- | --- |
| ![M4A1 with the Woodland Camo skin, first person](docs/screenshots/model-m4a1.jpg) | ![SCAR - Desert Tiger (Soldier look)](docs/screenshots/model-scar-v3.jpg) |
| ![UMP - Kryptek Fracture (Operator / SWAT look)](docs/screenshots/model-ump-v3.jpg) | ![Pump shotgun with the Copper Patina skin, first person](docs/screenshots/model-shotgun.jpg) |
| ![LMG - Arctic Digital (Soldier look)](docs/screenshots/model-lmg-v3.jpg) | ![Bolt-Action Sniper - Damascus (Ghillie look)](docs/screenshots/model-sniper-v3.jpg) |
| ![DMR with the Night Viper skin, first person](docs/screenshots/model-dmr.jpg) | ![Shotgun - Copper Patina (Operator / SWAT look)](docs/screenshots/model-shotgun-tp-v3.jpg) |

The DMR in third person, on the Ghillie look:

![DMR - Night Viper (Ghillie look)](docs/screenshots/model-dmr-tp-v3.jpg)

The Damascus-skinned karambit in first person:

![Karambit in hand](docs/screenshots/fp-karambit.jpg)

### Blender renders

Studio renders written by the generators (M4A1, shotgun, LMG, DMR, bolt sniper, pistol), plus the karambit:

![Blender renders of the weapon models](docs/screenshots/blender-weapon-renders.jpg)

![Karambit Blender render](docs/screenshots/fp-karambit-model.jpg)

### Skins

Static skin textures (one tile each):

![Static skin textures](docs/screenshots/skins-static-textures.jpg)

Animated skins on the Blender models (DMR, bolt sniper, shotgun, karambit). These are still frames of shaders that animate in game:

![Animated skins](docs/screenshots/skins-animated.png)

## Controls

Legacy Input Manager. Source of truth: [`Assets/Scenes/TestRange_Controls.md`](Assets/Scenes/TestRange_Controls.md) and the input code in `Assets/Scripts`.

### Movement and combat

| Action | Keys |
| --- | --- |
| Move | `W` `A` `S` `D` or arrow keys |
| Look | Mouse (cursor is locked in play; `Esc` opens the menu and unlocks it) |
| Jump | `Space` |
| Sprint | `Left Shift` |
| Crouch / slide | `C` or `Left Ctrl` |
| Dolphin dive | `V` while sprinting |
| Fire | Left mouse |
| Aim down sights | Right mouse |
| Reload | `R` |
| Inspect weapon | `F` |
| Primary / secondary | `1` / `2` |
| Cycle weapons | Mouse wheel |
| Last weapon | `Q` |
| Plant / defuse the bomb (tactical mode) | Hold `E` inside a plant zone (carrier) or next to the planted bomb (defender) |
| Scoreboard (tactical mode) | Hold `Tab` |
| Ready up during class select (tactical mode) | `Enter` or the READY button |
| Switch spectated player after dying (tactical mode) | Left / right click, `Space`, left / right arrow |

### Menus and cosmetics

| Action | Keys |
| --- | --- |
| Loadout menu | `L` (Loadout tab) or `Esc` (pause menu) |
| Class | `F1` Assault, `F2` SMG, `F3` Sniper, `F4` Hybrid |
| Map | `F5` TestRange, `F6` Gangway, `F7` Dome, `Home` Triad, `End` Bazaar, `Insert` Wasteland, `Delete` Moon, `PgUp` / `PgDn` to cycle |
| Cycle skin | `[` previous, `]` next (active weapon) |
| Bots | `F8` spawn, `F9` freeze, `F10` difficulty, `F11` debug overlay, `\` or `F12` remove / restore (see `TestRange_Controls.md`) |

### Movement techniques

| Technique | How |
| --- | --- |
| Slide | Sprint (`Shift` + `W`) to roughly 4 m/s or more, then tap `C` / `Ctrl` |
| Slide cancel | Press `Space` while sliding for a horizontal boost jump |
| Bunny hop | Hold `Space` through landings, or tap it within about 0.15 s of landing |
| Dolphin dive | Sprint, then `V` (cooldown about 1.2 s) |
| Air strafe | Hold `A` or `D` in the air while moving; gains come from the air control values in `MovementConfig` |
| Wall bounce | Jump toward a wall at about 6 m/s or faster, then `Space` near it |

Walls need a collider on the `Default` layer to be bounceable. If jumps or slides never register but `WASD` works,
run **Tools > Sync Test Range Player (Character + Classes)**.

## Getting started

1. Install **Unity 6000.6.10f1** (pinned in `ProjectSettings/ProjectVersion.txt`). The project uses the Built-in Render Pipeline and the legacy Input Manager.
2. Open the repository root as a project in Unity Hub and let it import.
3. Open a scene from `Assets/Scenes` (`TestRange`, `Shipment`, `Dome`, `Triad`, `Bazaar`, `Wasteland` or `Moon`) and press Play. Maps can also be switched in play with `F5`/`F6`/`F7`/`Home`/`End`/`Insert`/`Delete`.

The `Tools` menu holds the editor utilities:

| Menu item | What it does |
| --- | --- |
| `Tools > Build Test Range`, `Open Test Range Scene`, `Enter Test Range Play Mode` | Rebuild, open or play the TestRange scene |
| `Tools > Maps > Build Shipment` / `Open Shipment` / `Enter Shipment Play Mode` | Regenerate, open or play Shipment |
| `Tools > Maps > Build Dome` / `Open Dome` / `Enter Dome Play Mode` | Regenerate, open or play Dome |
| `Tools > Maps > Build Triad` / `Open Triad` / `Enter Triad Play Mode` | Regenerate, open or play Triad |
| `Tools > Maps > Build Bazaar` / `Open Bazaar` / `Enter Bazaar Play Mode` | Regenerate, open or play Bazaar |
| `Tools > Maps > Build Wasteland` / `Open Wasteland` / `Enter Wasteland Play Mode` | Regenerate, open or play Wasteland |
| `Tools > Maps > Build Moon` / `Open Moon` / `Enter Moon Play Mode` | Regenerate, open or play Moon |
| `Tools > Sync Test Range Player (Character + Classes)` | Re-sync the scene player (character, ground check, camera refs, classes) |
| `Tools > Sync Test Range Weapon Loadout` | Put the weapon prefabs into the TestRange weapon switcher |
| `Tools > Loadout > Rebuild Weapon Catalog` | Regenerate `Assets/Resources/WeaponLoadoutCatalog.asset` after adding weapons, skins or classes |
| `Tools > Skins > Rebuild Weapon Skin Catalog` | Regenerate the skin catalog used by the skin cycler (an EditMode test fails if it is stale) |
| `Tools > Classes > ...` | Create the default class definitions, add the class applier, apply a class to the scene player |
| `Tools > Movement > ...` | Add feedback to the scene player and apply the shared movement config to it |
| `Tools > Build Player Character Prefab` | Regenerate the `PlayerCharacter` prefab |
| `Tools > Run Play Mode Smoke Check` | Quick play-mode sanity run |

Map scenes can also be built headless, for example
`Unity -batchmode -projectPath . -executeMethod ShipmentMapBuilder.BuildBatch -quit`
(Dome: `FpsMaps.Dome.EditorTools.DomeMapBuilder.BuildBatch`, Triad: `FpsMaps.Triad.EditorTools.TriadMapBuilder.BuildBatch`, Bazaar: `FpsMaps.Bazaar.EditorTools.BazaarMapBuilder.BuildBatch`, Wasteland: `FpsMaps.Wasteland.EditorTools.WastelandMapBuilder.BuildBatch`, Moon: `FpsMaps.Moon.EditorTools.MoonMapBuilder.BuildBatch`).

## Project layout

```
Assets/
  Scenes/          TestRange, Shipment, Dome, Triad, Bazaar, Wasteland, Moon scenes + TestRange_Controls.md
  Scripts/         Movement, Player, Weapons, Characters (humanoid rig, soldier binder, fallback), Classes, Maps, Targets
  Loadout/         Loadout menu, catalog, selection store, preview rig
  Tactical/        Round-based bomb mode: match driver, rules models, bot director, bomb prop and tests
  Weapons/         Gun prefabs, materials, Blender-built models (Models/<Gun>/*.fbx), weapon README
  Skins/           Skin shaders, textures, materials, definitions, applier; Tools~ has the Python texture generators
  Classes/         Class definition assets (Assault, SMG, Sniper, Hybrid)
  Configs/         The shared MovementConfig and per-weapon WeaponConfig assets
  Characters/      PlayerCharacter prefab and notes; Looks/ holds Soldier, Operator and Ghillie; Models/ holds the fallback body and first-person arms
  Maps/            Shipment, Dome, Triad, Bazaar, Wasteland and Moon scripts, shaders, materials, textures and tests
  Resources/       Weapon loadout catalog, runtime-loaded audio
  Editor/          Map builders, scene sync tools and the Tools menu items
  Tests/           EditMode (Editor) and PlayMode test assemblies
Tools/
  Blender/         Headless Blender 4.2.3 generators for every gun, the karambit and the soldier, plus wire_weapon_models.py
  WeaponGen/       Python generator for the shotgun and LMG primitive prefabs
  Weapons/         Python scripts that mount sniper scopes/bipods and wire imported models into prefabs
docs/
  screenshots/     Images used by this README
```

## Tests

Unity Test Framework (`com.unity.test-framework` 1.4.5). Open **Window > General > Test Runner**
and pick EditMode or PlayMode, or run them headless:

```bash
# EditMode
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults EditModeResults.xml

# PlayMode
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults PlayModeResults.xml
```

- **EditMode** (`Assets/Tests/Editor`, plus `Assets/Maps/*/Tests`): movement logic, hit detection, class and loadout selection, skin catalog and applier, humanoid body, melee, shotgun and LMG configs, sniper mounting, map catalog, and map layout and geometry contracts.
- **PlayMode** (`Assets/Tests/PlayMode`, plus `Assets/Maps/*/Tests`): TestRange smoke tests, movement techniques such as bunny hop, humanoid bodies in scene, map selector, loadout menu, melee, shotgun and LMG, and the Shipment, Dome, Triad and Bazaar scenes plus the tactical round loop on Bazaar and the Dome, Triad, Wasteland and Moon layouts, routes and bot plants in `Assets/Tactical/Tests` (the generated scene has to exist first, so build the map before running its PlayMode tests).

## Blender models and tooling

The guns, the karambit and the fallback body are authored as code and exported into the Unity project, so they can be rebuilt without
opening a DCC tool. The three in-game looks are downloaded models in `Assets/Characters/Looks`. Each generator is a headless **Blender 4.2.3** script that writes an `.fbx`
(plus a `.glb` copy) with the muzzle on +Z, metre units and identity rotation, so the prefabs' anchor points line up.

| Where | What |
| --- | --- |
| `Tools/Blender/` | Generators: `build_m4a1.py`, `build_scar.py`, `build_ump.py` (shared `assault_kit.py`), `build_shotgun.py`, `build_lmg.py`, `build_pistol.py` (shared `weapon_lib.py`), `build_bolt_sniper.py`, `build_dmr.py` (shared `gunlib.py`, `gunparts.py`), `build_karambit.py`, and `build_soldier.py` (with `soldier_lib/`). `preview_*_held.py` and `render_gun.py` render studio and held-pose mock images. |
| `Assets/Weapons/Models/<Gun>/` | Exported gun models (`.fbx`, `.glb`, and `.anchors.json` for the snipers). |
| `Assets/Characters/Models/` | `Soldier.fbx` (fallback third-person body), `SoldierArmsFP.fbx` (first-person arms), baked AO maps and soldier materials. |

Run a generator from the repository root, for example:

```bash
blender -b --factory-startup --python Tools/Blender/build_m4a1.py -- \
    --out Assets/Weapons/Models/M4A1 [--renders <dir>]
blender -b --factory-startup --python Tools/Blender/build_soldier.py -- \
    --out Assets/Characters/Models [--renders <dir>] [--no-render]
```

Each script documents its own options at the top of the file, so new generators only need a docstring.
Keep the `.meta` files next to the FBXs when overwriting them: they hold the importer settings, GUIDs and material remaps.

### FBX with a procedural fallback

The original primitive-built parts are never deleted. Small loader components on each prefab (`AssaultWeaponModel`,
`ImportedGunModel`, `WeaponModelLoader`, `KarambitModel`) instantiate the FBX at runtime, validate it, and only then hide
the primitive parts. If the FBX is missing, empty or fails validation, the primitives stay visible and the game keeps
working. The soldier works the same way: `SoldierModelBinder` skins the FBX onto the runtime bones, and
`HumanoidBody.UsesImportedModel` / `ImportFallbackReason` report which body is active.

**Third-person hands.** The imported mesh's blocky stacked-finger hands are collapsed away (a `HandHideL/R` blend shape on the vertices that belong to the hand and forearm only; wrist-twist skin is re-weighted to the forearm) and each wrist carries one procedural gloved hand instead (`GloveHandRig`, `GloveHandMesh`, `GloveHandPose`): a rounded palm, four tapered fingers of three smooth segments, a three-segment thumb that closes over the grip, and a forearm-parented cuff tube that closes the sleeve opening. The finger curl from `HumanoidAnimator.GetFingerCurl` (karambit fist 1.0, rifle grip about 0.88, idle 0.30) drives the joints, the karambit sits in the closed palm, and the weapon camo only paints the knife, never the glove (dark gloves per look, `GloveHandRig.GloveColor`).

### Wiring scripts

Plain Python, no Unity or Blender needed, and safe to re-run:

- `python3 Tools/Blender/wire_weapon_models.py` wires the shotgun, LMG and pistol models into their prefabs and writes the `.fbx.meta` files and `Mat_GunAccent`.
  **Re-run it after `Tools/WeaponGen/build_shotgun_lmg.py`**, because that primitive builder regenerates `Shotgun.prefab` and `LMG.prefab` from scratch and drops the wiring.
- `Tools/Weapons/wire_assault_models.py` (M4A1, SCAR, UMP) and `Tools/Weapons/wire_imported_gun_models.py` (bolt sniper, DMR) do the same for those prefabs.
- `python3 Tools/Blender/write_gun_meta.py <model folder> <Gun>` writes the `.meta` files (importer settings, material remaps, pinned GUIDs) for a generated sniper model folder.
- `Tools/Weapons/mount_sniper_parts.py` rebuilds the scope and bipod hierarchy of the primitive sniper prefabs.

Per-model details (triangle counts, object names, material slots, held poses) are in
[`Assets/Weapons/README.md`](Assets/Weapons/README.md) and [`Assets/Characters/Player/README.md`](Assets/Characters/Player/README.md).

## More documentation

- [`Assets/Scenes/TestRange_Controls.md`](Assets/Scenes/TestRange_Controls.md): keys, movement tech, loadout menu
- [`Assets/Weapons/README.md`](Assets/Weapons/README.md): weapon prefabs and Blender models, shotgun and LMG, karambit, sniper mounting
- [`Assets/Skins/README.md`](Assets/Skins/README.md): skin system and how to add skins
- [`Assets/Classes/README.md`](Assets/Classes/README.md): classes and the loadout menu service
- [`Assets/Configs/Movement/README.md`](Assets/Configs/Movement/README.md): movement config and feedback
- [`Assets/Characters/Player/README.md`](Assets/Characters/Player/README.md): character looks, fallback body, player prefab
- [`Assets/Maps/Shipment/README.md`](Assets/Maps/Shipment/README.md), [`Assets/Maps/Dome/README.md`](Assets/Maps/Dome/README.md), [`Assets/Maps/Triad/README.md`](Assets/Maps/Triad/README.md), [`Assets/Maps/Bazaar/README.md`](Assets/Maps/Bazaar/README.md), [`Assets/Maps/Wasteland/README.md`](Assets/Maps/Wasteland/README.md), [`Assets/Maps/Moon/README.md`](Assets/Maps/Moon/README.md): map layouts and build steps
