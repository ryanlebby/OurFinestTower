# Master plan

## Start here
- Status: Three playable levels, the third built in a generated desert biome. The game opens on a main menu with level select and saved progress; three towers that can be upgraded and sold from a radial menu; eight waves per level; pause and a speed button; and maps generated from a text layout by an editor script, now including which biome the map is made of. Art is generated too: three biome tile sets (desert, volcanic ash, swamp), each with its own ground, road and water, and six low-poly doodads. 89 automated tests pass (66 edit-mode, 23 play-mode). Maps have height: a layout can raise a cell, and the builder stacks the biome's cliff tiles under it the way the hand-built `Level_01` does. Every level now stands on a generated great keep: three storeys on one tile, gate on the flat face the road arrives at, in place of the 2018 building that covered seven cells. The three towers, their two projectiles and the tower base are generated and animated too.
- Next action: Finishing [plans/tower-art.md](plans/tower-art.md) at phase 6: send the pictures, merge `phased-tower-art` to `master`.
- Branch: `phased-tower-art`
- Build/test: Unity 6000.3.11f1; close the editor first (it locks the project). Tests: `bash tools/smoke-test.sh` runs the edit-mode tests, then the play-mode tests (30 s scene smoke test, defeat, waves/victory); about 3 min; exit 0 = all pass; prints each test's result; `summary.txt` and screenshots in `Logs/SmokeTest/`. Balance: `bash tools/balance-report.sh` (a bot plays the whole level at 2x speed, about 2 min, and writes `Logs/SmokeTest/balance.txt`; `BALANCE_LEVEL`, `BALANCE_BOT` and `BALANCE_SEEDS` choose the level, the bot and the runs). Windows build: `bash tools/build-windows.sh [output folder]` (default `Build/Windows/OurFinestTower.exe`, log `Logs/Build/unity.log`); build to a different folder when the user may have a player open, because overwriting a running one corrupts it. New map: `bash tools/build-level.sh <LevelName>` builds `Assets/Scenes/<name>.unity` from `Assets/Levels/<name>.json`. Art: `bash tools/make-tiles.sh` paints the biome tiles (ground, road and water per biome) and `bash tools/make-doodads.sh` builds the doodad meshes and prefabs, `bash tools/make-castle.sh` builds the great keep and `bash tools/make-towers.sh` builds the towers, their projectiles and the tower base; all write into `Assets/Prefabs 2.0/Map Stuff/`. Pictures of the art: `-executeMethod TileSheetRenderer.RenderDoodads`, `.RenderDioramas`, `.RenderCastles`, `.RenderTowers`, `.RenderBallistaShot` or `.RenderBiomePreviews`, which write to `Logs/Art/` and never save a scene.
- Last updated: 2026-12-12

## Goal
"Our Finest Tower" (BeesKnees) is a 3D tower defense game in Unity: the player places towers (Ballista, Mystic, Fire) on a hex grid to stop units walking paths toward the player's castle. Done for a first playable means one complete level with waves, tower placement through the UI, working lose and win conditions, and a standalone Windows build.

## Current items
| ID | Type | Item | Status | Plan | Notes |
|----|------|------|--------|------|-------|
| M-017 | idea | Level 1 peaks in its middle | todo | - | Waves 3 to 5 do the damage and the last three are a formality, because twelve maxed towers beat anything the level can field. Level 2 works around it with `enemyHealthScale`; level 1 could use the same, or fewer bases, or enemies that counter towers (armour, healing, speed) |
| M-020 | idea | More biomes and more doodads | todo | - | Three biomes and six doodads cover the trio the user asked for. The generators take a table of colours and a recipe of primitives, so tundra, jungle or a lava field is a table entry plus a recipe, not new art |
| M-021 | concern | Level 3 is tuned by the bot only | todo | - | Settled at `enemyHealthScale` 1.8 with wave 8 cut 15%: 5 wins in 6 bot runs, mean 5.7 HP left, the one loss in wave 8. The bot plays better than a person. Needs a play-test |
| M-022 | idea | On level 3 the castle shows the player its back | todo | - | The gate now faces the road, which is right, but level 3's road arrives from the south and the camera looks from the north-east, so the keep is seen from behind. Rerouting the last leg to arrive from the north would fix it, at the cost of a longer path and another balance pass |
| M-023 | task | A great keep, and towers in the generated style | in progress | [plans/tower-art.md](plans/tower-art.md) | The user picked a bigger keep built from the same generator over either castle, and asked for the three towers and their projectiles in the same style, animated |
| M-024 | idea | Level 3's bases were moved for a castle that no longer needs the room | todo | - | Two cells by the castle were given up when the old castle covered them. The hex castle leaves them free, so they could come back - at the cost of another six-run balance pass, since the level is tuned around the bases it has |
| M-019 | idea | More to build than three towers | todo | - | Three towers is thin. Candidates: a slowing tower (the unused buff system is already there for it), targeting choices (first/strongest), and a level that uses the water as more than decoration. The user's steer: a new tower need not stay inside medieval and mystical, and `TowerMaker` makes one a recipe rather than an art job |

## Plans
| Plan | Summary | Status |
|------|---------|--------|
| [plans/tower-art.md](plans/tower-art.md) | A great keep for every level, then the Ballista, Mystic and Fire towers and their projectiles rebuilt from the generated low-poly kit, animated | phase 6 of 6 |

## Decisions
- 2026-12-12 The tower base is generated in the same kit and the spinning icon is gone from `TowerBase`: the user said the old base never fitted the aesthetic and the spin "was a terrible idea".
- 2026-12-12 The castle for every level is a generated great keep, not the 2018 building and not the one-hex version: shown all three at map zoom, the user picked the bigger generated keep. Run as a phased plan ([plans/tower-art.md](plans/tower-art.md)) on branch `phased-tower-art`.
- 2026-12-12 The towers' new art keeps the gameplay scripts' contract: `Ballista.cs` plays a state called "Fire", `TowerStand` turns an object called `Rotator`, `Tower` fires from `ProjectileSpawnPoint`. Animation is generated by the editor script, clips and controller alike, because the user does no editor work.
- 2026-12-12 Created `__master-plan/` as the single place for project planning; no earlier plan files existed.
- 2026-12-12 Project is being revived; target Unity 6.3 LTS (6000.3.11f1, already installed) and stay on the Built-in Render Pipeline for the upgrade.
- 2026-12-12 `hexGRidTest` is the main scene: it is the only one with PlayerBase, HexGrid and MainPanel, it uses only `Prefabs 2.0`, and it was edited last.
- 2026-12-12 Retire `Prefabs 1.0`, `Level_01` and `Zone_01` (they stay in git history). Move the 5 files that `Prefabs 2.0` still uses into `Prefabs 2.0` first.
- 2026-12-12 Remove ProCore ProBuilder 2.x; only two unreferenced prefabs used it.
- 2026-12-12 Waves: a JSON file per level in `Resources/Waves/<scene>.json`; groups in a wave spawn in order; the next countdown starts when the field is clear; clearing the last wave wins. Scenes without a file keep random spawning.
- 2026-12-12 Gold rules live in `Resources/Balance/economy.json`. Balance changes are checked with the bot (`tools/balance-report.sh`) before asking the user to play-test.
- 2026-12-12 Never name methods `Reset()` on MonoBehaviours (Unity calls it when the component is added in the editor); reuse resets are `ResetForReuse()`.
- 2026-12-12 Build UI in code (for example [GameOverPanel.Create](../Assets/Scripts/UI/GameOverPanel.cs)) rather than editing scenes by hand, and check it with test screenshots.
- 2026-12-12 Develop code-first ("vibe coding"): the user won't do hands-on editor work. Claude drives Unity in batch mode; the user only plays and gives feedback on feel. Stay on Unity rather than rewriting for the web, to keep the existing art and effects.
- 2026-12-12 The left tower panel is gone (the user's call); the radial menu on a base is the only way to build, and a small castle HP bar stays top-left.
- 2026-12-12 Maps are described by a text layout (`Assets/Levels/<name>.json`) and generated into a scene by `LevelBuilder`; `Level_01` stays hand-built. Generated maps are flat and have no road pieces, which the format does not yet carry.
- 2026-12-12 Everything in this stage runs on Opus and does not stop between phases (the user's instruction), and each phase ends with a full save-progress.
- 2026-12-12 Difficulty is set per level by `enemyHealthScale` in levels.json, not by wave size: once the board is full of maxed towers, more units change nothing. It is flat over the first half of a level and ramps over the second.
- 2026-12-12 The balance bot is not deterministic from run to run, even with a fixed seed. Judge a change on six runs, not three.
- 2026-12-12 Build the player to a folder the user is not running from: overwriting a live player corrupts it mid-game.
- 2026-12-12 Next stage is run as a phased plan ([plans/game-depth.md](plans/game-depth.md)) on branch `phased-game-depth`; new maps are generated into scene files from text layouts by an editor script.
- 2026-12-12 Map art is generated from the mesh, not painted by hand: `BiomeTileMaker` rasterises the tile mesh in UV space to paint a biome's ground, road and water, and `DoodadMaker` builds doodad meshes from primitives with one shared palette texture. Both are editor scripts, run from `tools/`, and their output is committed.
- 2026-12-12 Doodads get their black outline from an inverted hull (the mesh fattened, flipped and painted black), because the 2018 art has its outlines painted into the texture and these have no texture to paint.
- 2026-12-12 Colours are mixed against the level's warm light, not in the abstract: a neutral grey renders pink in `Level_01`, so stone and ash are mixed cool on purpose.
- 2026-12-12 A map declares its `biome` in its layout, and `LevelLayout` holds the table of which prefabs each biome uses. The table lives in the runtime class rather than the level builder so the scene tests read the same one.
- 2026-12-12 Which doodad stands on a cell comes from a hash of the cell, so a map's scatter is fixed. The hash must mix its high bits down: on this grid column + row is always even, so any sum or xor of odd multiples picks the same doodad everywhere.
- 2026-12-12 Elevation works the way Level_01 does it by hand: a raised cell is a stack of cliff tiles with the cell's own tile on top, written `"3,-5=2"` in the layout's `hills` list, 1 to 4 high. The road, the water and the tower bases stay on the ground, so units walk one height and a tower still snaps to the grid.
- 2026-12-12 A cliff tile is painted nearly flat in tone. The side pattern repeats identically on every tile of a stack, so blotching turns a hill into a pile of pancakes; Level_01's dirt columns are almost plain brown for the same reason.
- 2026-12-12 The castle's gate is the model's own -X: Level_01 stands at yaw 90 with its road arriving from the north, and every generated level is turned from that one measurement.
- 2026-12-12 The builder refuses a layout that puts a tower base or a doodad inside the castle, measured against the model's real footprint in the castle's own space, not the world's. The clearance is calibrated against Level_01, which leaves the six neighbouring cells empty but puts a forest two columns out.
- 2026-12-12 Generated levels get a generated castle ([CastleMaker](../Assets/Editor/CastleMaker.cs)): a hexagonal keep inside a hexagonal curtain wall, sized to one tile. The 2018 castle is a square building 8.2 across that covers its own hex and all six neighbours, which are exactly the cells a level wants for its last towers; the hex one covers 2.6 by 3.0. The builder swaps it into the template scene, keeping the castle's health and re-wiring `UnitPath` and the grid.
- 2026-12-12 The hex castle lines up with the grid by construction, not by hand: corner k sits at 30 + 60k degrees so face 2 looks along -X, where the 2018 castle keeps its gate. The six cells a road can arrive from lie at 30 + 60k, so when the builder turns the castle to face its road, every other face lands on a tile face as well.
- 2026-12-12 The model kit is shared: [LowPoly](../Assets/Editor/LowPoly.cs) holds the mesh builder, the inverted-hull outline and the palette texture, and `DoodadMaker` and `CastleMaker` both build on it.

## Open questions
- How hard should the levels be? The bot wins level 1 six times out of six and level 2 three times out of three with 1 to 5 HP left, but a person plays worse than the bot. This needs a play-test, not another bot run.
- Level 1 still peaks in its middle (M-017). Worth fixing, or is the shape fine?
- Target platforms beyond Windows desktop? (Affects build settings and input; not blocking.)
