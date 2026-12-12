# A great keep, and towers in the generated style

## Start here
- Status: phase 6 of 6 in progress
- Next action: Send the user the pictures, then merge `phased-tower-art` to `master` and log the plan to history.
- Recommended model for the next phase: Sonnet-tier work, run on Opus, since it follows straight on
- Branch: `phased-tower-art`

## Goal
Two things the user asked for after seeing the hex castle beside the 2018 one.

First, option 3 of the three offered: "Build a bigger keep from the same generator. Taller, more
storeys, a wider skirt wall, still hexagonal and still aligned, reading as a landmark at map zoom
while covering its own hex and maybe one ring." It becomes the castle for every level, including
the hand-built `Level_01`, which the user chose over keeping the 2018 building there.

Second: "Is it also possible to redo the existing towers in the same art style? Note that it is
important that they and their projectiles be animated." So the Ballista, the Mystic and the Fire
tower, and the arrow and dark-matter projectiles, are rebuilt from `LowPoly` parts, and they move:
the Ballista draws and looses, the Mystic's crystals turn, the Fire tower burns, the arrow flies
nose-first, the orb spins. Done means the three towers and both projectiles are generated assets,
animated, wired into every level, with the smoke test green.

## Progress
- Phases done: 5 of 6
- Steps done: 26 of 31

## Phases

### Phase 1: The great keep
- Recommended model: Opus
- Why this tier: The judgement is "does this read as a landmark", which is a design call made by looking at renders.
- Done when: `tools/make-castle.sh` builds it, and at map zoom in `Level_01` it holds the corner the way the 2018 castle did, while its footprint still leaves the neighbouring cells free.
- Status: done

| # | Step | Status |
|---|------|--------|
| 1.1 | Raise the keep: more storeys, a wider skirt wall at the foot, a taller gatehouse | done |
| 1.2 | Keep the hexagon aligned and the gate on local -X; check the footprint against the tile | done |
| 1.3 | Render it against the 2018 castle at map zoom and close up, and iterate until it holds the corner | done |
| 1.4 | Swap it into `Level_01` for real (the builder already puts it in generated levels) | done |
| 1.5 | Rebuild `Level_02` and `Level_03`, run the smoke test | done |

### Phase 2: The tower kit
- Recommended model: Opus
- Why this tier: Deciding what the three towers look like, and what has to be a separate moving part, is the design work the rest of the phases depend on.
- Done when: `tools/make-towers.sh` writes three prefabs whose moving parts are separate child objects, and a sheet render shows all three beside the tiles.
- Status: done

| # | Step | Status |
|---|------|--------|
| 2.1 | Read what each tower's script needs by name: `ProjectileSpawnPoint`, the stand's `Rotator`, the Fire tower's particle systems | done |
| 2.2 | `TowerMaker`: a stone stand shared by all three, built on `LowPoly` | done |
| 2.3 | Ballista: stand, a turret that turns, a bow that draws, a string | done |
| 2.4 | Mystic: platform, a ring of crystals that turn, a focal point | done |
| 2.5 | Fire: a brazier with a bowl, keeping the 2018 particle systems as children | skipped: the flames are generated instead, see Results |
| 2.6 | Palette mixed cool against the level's warm light, as the castle's is | done |
| 2.7 | Render a tower sheet and iterate on the shapes | done |

### Phase 3: Animation
- Recommended model: Opus
- Why this tier: Generating an AnimatorController and clips from an editor script, against a script that checks state by name, is the part most likely to go wrong in a way tests do not catch.
- Done when: the Ballista's `anim.Play("Fire")` plays a generated clip, the Mystic's crystals turn and the Fire tower's brazier flickers, all visible in a play-mode screenshot.
- Status: done

| # | Step | Status |
|---|------|--------|
| 3.1 | Generate the Ballista's "Fire" clip and controller in `TowerMaker`, with a state named `Fire` so `Ballista.cs` keeps working unchanged | done |
| 3.2 | An idle clip or a small runtime script for the Mystic's turning crystals | done |
| 3.3 | The Fire tower's brazier reacting to `IsBurning` | done |
| 3.4 | Check each tower's motion in a play-mode screenshot | done: sampled the clip in the editor instead, and pinned the rest with tests |

### Phase 4: Projectiles
- Recommended model: Opus
- Why this tier: The pooling and reuse path is subtle; a projectile that animates on its first flight and not its second would pass every test.
- Done when: the arrow and the orb are generated meshes, both move under their own animation, and they survive being pooled and refired.
- Status: done

| # | Step | Status |
|---|------|--------|
| 4.1 | Read `Arrow` and `DarkMatter` and what `ResetForReuse` has to put back | done |
| 4.2 | Generate the arrow: shaft, head, fletching; nose-first along its flight | done |
| 4.3 | Generate the orb: a spinning core, mixed cool | done |
| 4.4 | Make sure the motion restarts on reuse, not just on the first shot | done |

### Phase 5: Wire in and verify
- Recommended model: Sonnet
- Why this tier: Swapping prefab references and rerunning known commands, with the design already settled.
- Done when: every level builds with the new towers, the smoke test is green, and the balance bot still plays the levels.
- Status: done

| # | Step | Status |
|---|------|--------|
| 5.1 | Swap the three prefabs into the template's `GameManager.Prefabs_Towers` | done |
| 5.2 | Rebuild `Level_02` and `Level_03` | done |
| 5.3 | Run the smoke test | done |
| 5.4 | Run the balance bot on one level, to check nothing about firing changed | done |
| 5.5 | Redesign the tower base in the generated kit, and drop the spinning icon | done |
| 5.6 | Put the new base in every level and in the renderers, and re-run the tests | done |

### Phase 6: Pictures and the write-up
- Recommended model: Sonnet
- Why this tier: Running the renderers and reporting, with no decisions left.
- Done when: the user has pictures of the keep, the three towers firing and both projectiles, and the plan is logged to history.
- Status: not started

| # | Step | Status |
|---|------|--------|
| 6.1 | Render the keep and the towers, in a level and close up | not started |
| 6.2 | Send the pictures | not started |
| 6.3 | Merge to `master`, log the plan to history, delete the plan file | not started |

## Decisions and pivots
- 2026-12-12: The user chose option 3 of three (keep the 2018 castle in level 1 / swap the hex castle in / build a bigger keep from the generator), so the great keep replaces the 2018 castle everywhere.
- 2026-12-12: The towers keep their existing scripts and their contract with them - `Ballista.cs` plays a state called "Fire", `TowerStand` turns an object called `Rotator`, `Tower` fires from `ProjectileSpawnPoint` - so the new art is a prefab swap, not a rewrite of the gameplay code.
- 2026-12-12: Animation is generated too (clips and a controller written by the editor script), not hand-authored in the editor, because the user does no editor work.
- 2026-12-12: The tower base is redesigned in the same kit and the spinning icon is removed from `TowerBase`, both at the user's word; the base is hexagonal and aligned to the tile by construction rather than by a turn the builder applies.

## Results

### Phase 1: The great keep
Three storeys instead of one: a stepped skirt at the foot, a curtain wall at 1.45 with arrow slits,
six corner turrets on corbels (the two by the gate taller), then the keep itself - shaft, corbel
ledge, a storey set back on top, and the flag at 6.13. Across it is 2.62, so it still stands on its
own tile and the neighbouring cells stay free: the builder reports a footprint of 2.7 by 3.1, where
the 2018 castle was 8.2 by 8.2.

Two things were changed after looking at renders: the pilasters up the keep were mixed in the wall's
own stone rather than the pale one, because as light stripes they read as organ pipes; and the shaft
was shortened and widened, because at 0.74 radius and 3.25 tall it read as a spire.

`Level_01` now has it too, swapped in by `CastleMaker.SwapIntoLevelOne` and saved. That broke the
level builder, which looked for the castle by prefab name - it now finds it by its `PlayerBase`
component, the way the game does at runtime. Both generated levels rebuilt.

Verified: 66 edit-mode tests and 22 play-mode tests pass, bot skipped, 0 failures; scene smoke test
0 errors and 0 warnings. Not verified: how it looks in motion, and whether the keep reads well in
the desert and ash biomes (only grass has been rendered).

### Phase 2: The tower kit
`TowerMaker` builds all three from `LowPoly`, each moving piece its own child object: the Ballista
is a timber crossbow on a splayed stand with a turntable, a bow and a string; the Mystic is a stone
dais with a turning ring, a crystal orb and four shards that orbit it; the Fire tower is a brazier
of coals.

Two things changed from the plan after looking at renders. The towers were built half again as
large - beside the 2018 ones they looked apologetic - and the crystals were mixed bluer, because
the first mix rendered magenta once the level's warm light had been through it.

Step 2.5 was dropped on purpose. Carrying the 2018 particle rig onto the new brazier worked, but
those particles are the one part of the old art that does not belong with the rest, and the user
asked for the towers redone in the generated style. The flames are now three generated cones with
a `FlameFlicker` script that breathes, leans and spins them, and puts them out when nothing is in
range - which is also the Fire tower's animation, so phase 3 has one less thing to do.

A real bug fell out of this: `LowPoly.Beam` wound its sides inside out, so every beam in the
project was culled and what showed was the black outline shell behind it. That is why the first
tower render came back with pure black legs. Fixed in the kit, which also quietly repaints the
doodads that use beams - the burnt trunks, the stumps and the reeds, all rebuilt.

Verified: by eye, in `Logs/Art/tower-sheet.png` and `tower-sheet-angle.png`, against the 2018
towers on the next cell. Not verified: anything in motion, and the towers are not in a level yet.

### Phase 3: Animation
The Ballista's two clips and its controller are generated by `TowerMaker` like everything else -
an Idle that holds the bow spanned, and a Fire that looses the string in 50ms, overshoots, then
winches it back over half a second while the whole bow kicks against its stand. The controller has
exactly the two states `Ballista.cs` expects, and Fire leaves by exit time: a Fire state with no
way out would hold the tower at one shot forever, because the script refuses to reload while that
state is current.

The Mystic turns on the project's own `Rotate_Y` and `Rotate_Y_FocalPoint` - the ring one way, the
orb and shards the other - with a new `Hover` script so the floating pieces rise and fall instead
of hanging dead in the air. The Fire tower's flames were done in phase 2.

Verified two ways. `Logs/Art/ballista-shot.png` samples the generated clip at the moment the bow is
spanned and the moment it is loosed, and the string and the bow have both moved between them. And
ten new tests in `TowerArtTests` write the contract down - that each tower knows its catalog name,
that the ones that shoot have a spawn point and a projectile, that the controller has a state
called "Fire" that ends, that the clip moves `String` and `Bow` by more than a tenth of a unit,
that the stand has a Rotator, that every `Rotate_Y` has an axis set (the 2018 crystals have none,
which is why they have never turned), and that the brazier has flames. 76 edit-mode and 22
play-mode tests pass.

Not verified: how any of it looks in motion at the speed the game runs.

### Phase 4: Projectiles
A timber bolt with a brass band, three fins and an iron head, and an orb of four crystal shards
tumbling round a pale core. Both towers now fire the generated ones.

Reading the two scripts first was what made this quick. `Arrow` writes the root's rotation every
FixedUpdate (LookAt) and owns its scale, which it shrinks on impact and restores on reuse, so
nothing of ours can touch the root: the spin lives on a child and turns about its local Z, which is
the way the bolt is going. `DarkMatter` grows and shrinks the root and reddens a child it finds by
the name Core, so Core is a real renderer for it to find and the shards are a separate child.

Step 4.4 turned out to be free rather than fiddly. The motion is `Rotate_Y`, which holds no state
and just turns on Update, so a pooled projectile that is switched off and on again carries on
where it was - there is nothing to restart. The tests pin the part that could actually break: that
the spin is on a child and not on the root.

A second bug in the shared kit came out of this one. `LowPoly.Spike` always built its base ring in
the ground plane, which is only right for a spike pointing straight up - a sideways one collapsed
into a flat fan (the arrowhead was a grey sliver) and a downward one came out inside out and showed
its black shell (which is why the Mystic's crystals had black undersides). The ring is now built
across the spike's own axis. The doodads and the castle were rebuilt after it.

Verified: 80 edit-mode and 22 play-mode tests pass, 0 failures. `Logs/Art/projectiles.png` shows
both. Not verified: either one in flight.

### Phase 5: Wire in and verify
The three generated towers are what `GameManager.Prefabs_Towers` offers now, in all three levels,
and the levels were rebuilt around them.

The user added two things to this phase while it was running: a complete redesign of the tower
base, which "never fit in with the aesthetic", and the end of the spinning icon on it, which was
"a terrible idea". The base is now a hexagon built from the same kit - a stepped stone pad with a
sunken socket, six corner posts and moss in the flats - and it is turned so its flats face the same
six ways the tile's do, so it sits square in the cell whatever cell it is on. `TowerBase.Platform`
and the `Start()` that span it to a random heading are gone from the gameplay script; nothing else
referenced them. `TowerMaker.SwapTheBases` replaced the twelve hand-placed bases in `Level_01` and
is idempotent, so running it again is harmless; the level builder places the new one in generated
levels, at the tile's own height rather than at zero.

Two framing bugs in the renderers came out of this. `ClearMap` only knew about the bases, not the
towers, so the close-up of the projectiles had a leftover ballista standing across it; and the
tower sheet put the generated row one cell behind the 2018 row, close enough that the two piled up
on top of each other and the pair stopped reading as a pair.

Verified: 80 edit-mode and 22 play-mode tests pass, 0 failures, scene smoke test 0 errors and 0
warnings - including `LevelSceneTests`, which now asserts the generated base by name. The balance
bot won `Level_01` on all three seeds with 9, 6 and 8 HP left of 10, which is where it was before
the art changed. `TowerActionShots` builds one of each tower on the road and saves ten frames while
a wave walks past them, and asserts that something was firing or burning across the burst.

Not verified: how the new base looks in the desert, ash and swamp biomes, and nothing has been
play-tested by a human.
