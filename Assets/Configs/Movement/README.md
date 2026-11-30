# Character Movement Config + Juice

## One movement config

Everyone moves with the same `MovementConfig`: `../DefaultMovementConfig.asset`. It carries the numbers that used to be the
Acrobat archetype (walk 6.4, sprint x1.55, jump 9, long slides, bunny-hop cap 14, dive 16, wall bounce 12, mantle 0.25 s,
coyote 0.16 s). There is no movement picker any more: the old Scout, Heavy, Acrobat and Marksman configs, the archetype
catalog and the MOVEMENT tab of the `L` / `Esc` menu are gone.

Class loadouts still set `MovementController.ClassSpeedMultiplier` (Assault 1.00, SMG 1.08, Sniper 0.94, Hybrid 1.00), which
multiplies walk, sprint and bunny-hop speeds.

To tune movement, edit `DefaultMovementConfig.asset`. In the editor, **Tools > Movement > Apply Movement Config To Scene Player**
re-assigns it to the player in the open scene.
## Feedback (VFX / camera / SFX)

`MovementFeedback` listens to controller events (jump, land, slide, wall bounce, dive, bhop, slide cancel) and:

- Spawns runtime particle systems (slide dust, jump/land bursts, wall sparks)
- Applies camera shake + roll tilt on the **MainCamera** transform (does not touch `FirstPersonCamera` pitch)
- Plays procedural placeholder clips under `Assets/Audio/Movement/`

`MovementFeedback` is on `PlayerCharacter.prefab` (and re-applied by
**Tools → Sync Test Range Player** / **Tools → Movement → Add Feedback To Scene Player**).

Clips also load from `Resources/Audio/Movement/` if inspector refs are missing.

**Drift note:** WASD wish direction uses the player root yaw only (not pitched
`CameraHolder` / camera forward). Idle damping snaps grounded micro-slides to zero.

**Crouch/slide:** eye height (`CameraHolder`) lowers with stance — hold `C`/`Ctrl`
to crouch; `Shift+W` then tap crouch to slide. `Esc` opens the loadout menu.

Physics defaults on `DefaultMovementConfig` are unchanged aside from serializing existing crouch fields.

## Events added on `MovementController`

`StateChanged`, `Jumped`, `Landed`, `SlideStarted`, `SlideCancelled`, `WallBounced`, `Dived`, `BunnyHopped`, plus `SetConfig`, `Config`, `LastWallNormal`.
