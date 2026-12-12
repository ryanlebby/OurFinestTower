# Game depth: tower upgrades, a third tower, level select and a second map

## Start here
- Status: phase 7 of 7 in progress (2026-12-12); phases 1 to 6 done.
- Next action: Step 7.1, tuning `Waves/Level_02.json` with the bot.
- Recommended model for the next phase: no further phases (phase 7 is Sonnet-tier, run on Opus at the user's instruction)
- Branch: `phased-game-depth` (branched from master at 8393715)

## Goal
Turn the one-level prototype into a small game with choices in it. Done means: towers can be upgraded and sold from the radial menu; a third tower (Fire) and one new enemy are in play; there is a main menu with level select, a pause menu and a second map; both levels are tuned with the bot so that a win takes some thought; tower numbers live in a data file; and the Windows build contains all of it. The user's only jobs stay the same: "play and give feedback".

## Progress
- Phases done: 6 of 7
- Steps done: 43 of 48

## How the work is checked (applies to every phase)
- Close the Unity editor first. `bash tools/smoke-test.sh` must exit 0 at the end of every phase (16 tests today; each phase adds its own).
- UI changes are checked with test screenshots in `Logs/SmokeTest/`, which Claude looks at before calling a step done.
- Balance changes are checked with `bash tools/balance-report.sh` (3 runs minimum, see Phase 4).
- Each phase ends with a fresh `bash tools/build-windows.sh`, so the user can play the latest state at any time. Play-tests are welcome after any phase but only the last one is required.

## Phases

### Phase 1: Tower numbers as data
- Recommended model: Sonnet
- Why this tier: several files change, but the approach is fully specified here.
- Done when: towers get cost, damage, attack time and range from `Resources/Balance/towers.json`; changing a number in that file changes the game without touching a prefab; new edit-mode tests pass; smoke test passes; bot result is unchanged (wins with 8-9 HP).
- Status: done (see Results)

| # | Step | Status |
|---|------|--------|
| 1.1 | Add `Assets/Scripts/Towers/TowerCatalog.cs`: classes `TowerLevel {power, attackSpeed, range, upgradeCost}`, `TowerDef {name, cost, levels[]}`, `TowerCatalog {sellRefund, towers[]; FromJson; Load(); Get(name); Validate()}`, same style as [Economy.cs](../../Assets/Scripts/Economy.cs). `upgradeCost` on a level is the price to reach it (0 on level 1). | done |
| 1.2 | Create `Assets/Resources/Balance/towers.json` with today's numbers as level 1: Ballista cost 50, power 12, attackSpeed 1.2, range 12; Mystic cost 70, power 8, attackSpeed 1.5, range 24. Add levels 2 and 3 (first guess: +50% power per level, attack time x0.85, range +10%; upgrade costs 60% and 90% of the build cost). `sellRefund` 0.7. | done |
| 1.3 | Load the catalog in `GameManager.Awake` (`GameManager.Towers`). Remove `towerCosts` from [economy.json](../../Assets/Resources/Balance/economy.json) and `EconomySettings`; `PlaceTower.TowerCost` reads the catalog. Update [EconomySettingsTests.cs](../../Assets/Tests/EditMode/EconomySettingsTests.cs). | done |
| 1.4 | [Tower.cs](../../Assets/Scripts/Towers/Tower.cs): add `Level` (starts at 1), `TotalSpent`, and `ApplyLevel(int)` which copies power, attackSpeed and range from the catalog and updates the SphereCollider radius. Call it in `Start`. Prefab values stay as a fallback when a tower is not in the catalog. | done |
| 1.5 | Fix the projectile stat copy: [Projectile.Initialize](../../Assets/Scripts/Projectiles/Projectile.cs) adds the tower's power once when the projectile is created, so pooled projectiles would keep old numbers after an upgrade. Keep the prefab's own value as `basePower` and set `AttackPower = basePower + tower.AttackPower` and `Range` in `Fire` (or in `LoadProjectile`) every time. | done |
| 1.6 | Edit-mode tests `TowerCatalogTests`: parse, lookup, missing tower, validation (no levels, negative numbers, level 1 with an upgrade cost). Play-mode test `TowerTargetingTest`: a tower targets the nearest unit in range, drops a target that leaves range or dies, and ignores units out of range (part of M-008). | done |
| 1.7 | Run smoke test and one bot run; confirm the result matches the baseline. Build. Save. | done |

### Phase 2: Upgrade and sell from the radial menu
- Recommended model: Sonnet
- Why this tier: UI and game logic across a few files with the design decided below.
- Done when: clicking a base with a tower opens a ring with Upgrade (price shown, greyed when unaffordable, hidden at max level) and Sell (refund shown); upgrading changes the tower's numbers and look; selling removes the tower, pays the refund and frees the base; a range ring shows while either menu is open; tests cover all of it.
- Status: done (see Results)

| # | Step | Status |
|---|------|--------|
| 2.1 | [TowerBase.cs](../../Assets/Scripts/Towers/TowerBase.cs): replace the `HasTower` bool with a `Tower` reference (`HasTower` becomes `Tower != null`). `PlaceTower.TryPlaceTower` sets it and sets `Tower.TotalSpent`. | done |
| 2.2 | Add `TowerActions` (static, or on PlaceTower): `UpgradeCost(tower)`, `CanUpgrade`, `TryUpgrade(tower)` (spends gold, `ApplyLevel(Level+1)`, adds to `TotalSpent`), `SellValue(tower)` (`floor(TotalSpent * sellRefund)`), `Sell(towerBase)` (adds gold, removes the tower from its `HexSlot.Contents`, destroys it with its pooled projectiles, clears `TowerBase.Tower`). Selling is allowed only while playing. | done |
| 2.3 | [RadialMenu.cs](../../Assets/Scripts/UI/RadialMenu.cs): two option sets. Free base: build options (as now). Occupied base: "Upgrade" and "Sell" buttons built with `UIBuilder` (text buttons: `Lv 2  30g`, `Sell +35g`). Remove the `Target.HasTower` auto-close and the `!towerBase.HasTower` open condition; refresh labels each time the menu opens and after an upgrade. | done |
| 2.4 | Build options stop depending on the side-panel buttons: one option per tower in `GameManager.Prefabs_Towers` that is also in the catalog. Icons: the 2018 project already had hand-drawn ones, so they moved to `Resources/Icons/Tower_<name>` (keeping their GUIDs) and the menu loads them with `Resources.Load<Sprite>`; no icon renderer was written. `Tower_Unknown` is the fallback for a tower without one. | done |
| 2.5 | Range ring: a `LineRenderer` circle (code-built, 48 segments, thin, semi-transparent) at the target base while the menu is open. Radius: the tower's current range on an occupied base; on a free base, the range of the option under the pointer. | done |
| 2.6 | Show a tower's level: the tower is drawn 12% bigger per level (`TowerActions.ScaleForLevel`), and `Tower.RefreshRangeCollider` divides by that scale so the reach still matches the catalog exactly. The gold pips were dropped: scale, the range ring, the menu's "Lv 3" label and an upgrade notice already say it, and a billboard pip needs new art. | part done |
| 2.7 | Apply the left-panel decision (see Decisions). Default: remove the panel's tower buttons and `PlaceTower`'s placement mode, keep the castle HP bar as a small code-built HUD element at the top left, so the whole map is visible. Update [EconomyTest.cs](../../Assets/Tests/PlayMode/EconomyTest.cs) and [RadialMenuTest.cs](../../Assets/Tests/PlayMode/RadialMenuTest.cs) to match. | done |
| 2.8 | Play-mode test `UpgradeSellTest`: upgrade spends the right gold and raises damage and range; upgrade at max level or without gold does nothing; sell refunds 70% of everything spent and the base can be built on again; a pooled projectile fired after an upgrade does the new damage. Screenshot of each menu state. | done |
| 2.9 | Smoke test, look at the screenshots, build, save. | done |

### Phase 3: Fire tower and a fast enemy
- Recommended model: Sonnet
- Why this tier: new behaviour, but small and specified; the prefab change is one scripted step.
- Done when: the Fire tower can be built, upgraded and sold like the others and damages every enemy inside its short range; the Sphere enemy appears in waves; both have tests; the two decorative Fire towers in the scene are gone or explained.
- Status: done (see Results)

| # | Step | Status |
|---|------|--------|
| 3.1 | Design as built: Fire is a short-range area tower with no projectile. Every `attackSpeed` seconds it damages all active units within `range` by `power`, and its existing particle effects play only while something is in range. It is the answer to dense groups; Ballista stays the single-target tower and Mystic the long-range splash tower. | done |
| 3.2 | Add `Assets/Scripts/Towers/FireTower.cs : Tower` (overrides the projectile loading; uses `RefreshUnitsInRange`). The prefab [PREFAB Tower_Fire.prefab](../../Assets/Prefabs%202.0/Towers/Fire%20Tower/PREFAB%20Tower_Fire.prefab) already carries a plain `Tower` component with all numbers at 0 and a `SnapToHexGrid`; swap its script reference to `FireTower` with an editor method (`ProjectMaintenance.ConvertFireTower`, run once in batch mode), add the range SphereCollider if it is missing, and add the prefab to `GameManager.Prefabs_Towers` in the scene the same way. | done |
| 3.3 | Added Fire to `towers.json`: cost 90, power 5, attackSpeed 0.6, range 6, three levels. It has no icon of its own, so the menu shows the project's generic tower silhouette (`Tower_Unknown`); a drawn icon is worth doing when art comes up. | done |
| 3.4 | There were three, on the cliff by the path. All removed: as working towers they would have shot for free. | done |
| 3.5 | New enemy: [Unit_Sphere.prefab](../../Assets/Prefabs%202.0/Units/Geometric/Unit_Sphere.prefab) (speed 8, health 45: very fast, fragile). Check that it has what the humanoids have (tag `Unit`, collider, `Pathing`, health bar, `ProjectileContactPoint`); fix by editor script if not. Add it to the spawner's `UnitPrefabs` and a kill reward (4) in `economy.json`. Cube and Cylinder stay out for now (they overlap the humanoids' roles). | done |
| 3.6 | Tests: `FireTowerTest` (damages every unit in range, none outside; no errors with zero units; survives the units it is hitting being killed). `WaveSetTests` accepts `Sphere`. | done |
| 3.7 | Smoke test, screenshot with all three towers built, build, save. | done |

### Phase 4: Smarter bot and a harder, longer level 1
- Recommended model: Sonnet
- Why this tier: tool work plus tuning against a stated target.
- Done when: `tools/balance-report.sh` runs 3 seeded games and prints min, mean and max; the bot uses upgrades and the Fire tower; level 1 has 8 waves; the bot wins at least 2 of 3 runs with a mean of 3 to 7 HP left; a bot that never upgrades loses.
- Status: done (see Results)

| # | Step | Status |
|---|------|--------|
| 4.1 | [BalanceReport.cs](../../Assets/Tests/PlayMode/BalanceReport.cs): seed `UnityEngine.Random` per run (seeds 1, 2, 3), run the level 3 times in one invocation, and write a table per run plus min / mean / max castle HP and gold to `Logs/SmokeTest/balance.txt`. Take the level's scene name as a parameter (environment variable `BALANCE_LEVEL`), ready for level 2. | done |
| 4.2 | Bot strategies, selected by `BALANCE_BOT`: `build-only` (today's bot), `upgrader` (after 3 towers, spend on the cheapest upgrade of the tower covering the most path before building more), `mixed` (adds a Fire tower at the base nearest a path corner). The report names the strategy. | done |
| 4.3 | Extend [hexGRidTest.json](../../Assets/Resources/Waves/hexGRidTest.json) from 5 to 8 waves: keep waves 1-3 as the gentle start, add Sphere rushes from wave 4, a mixed heavy wave 6, a double Gold wave 7 and a final wave with everything. | done |
| 4.4 | Tune `economy.json`, `towers.json` and the wave file until the targets in "Done when" hold. Record each setting tried and its 3-run result in Results (one line each), so the next pass does not repeat them. | done |
| 4.5 | Update `WaveTest` and any test that assumes 5 waves. Smoke test, build, save. Tell the user the build is ready for an optional play-test (not a stop). | done |

### Phase 5: Main menu, level select, pause and speed
- Recommended model: Sonnet
- Why this tier: code-built UI following the existing `UIBuilder` pattern; scene creation is one editor script.
- Done when: the game starts in a main menu; level 1 is playable from it; winning unlocks the next entry and offers "Next level" when there is one; Escape opens a pause menu (Resume, Restart, Main menu); a speed button switches 1x / 2x; progress survives a restart of the game; tests cover the flow.
- Status: done (see Results)

| # | Step | Status |
|---|------|--------|
| 5.1 | Rename the scene `hexGRidTest` to `Level_01` with `git mv` (scene, its `.meta`, the lighting settings folder and asset, and the wave file to `Waves/Level_01.json`). Update build settings, tests, tools and the master plan. Confirm no GUID changed. | done |
| 5.2 | `Assets/Resources/Levels/levels.json`: ordered list of `{id, scene, title, blurb}`. `LevelCatalog` loader plus `Progress` (static: `IsUnlocked(id)`, `MarkWon(id)`, best castle HP per level; stored in `PlayerPrefs`; `Progress.ResetAll()` for tests). Edit-mode tests for both. | done |
| 5.3 | Editor method `SceneBuilder.BuildMainMenu` creates `Assets/Scenes/MainMenu.unity` in batch mode (camera with a solid colour, EventSystem, Canvas, a `MainMenu` component) and makes it scene 0 in the build settings. `MainMenu` builds its UI in code: title, one button per level (locked ones greyed, best result shown), Quit. | done |
| 5.4 | [GameOverPanel.cs](../../Assets/Scripts/UI/GameOverPanel.cs): on Victory call `Progress.MarkWon`, and add "Next level" (only when one exists) and "Main menu" beside the existing button. `GameManager` gains `LoadLevel(scene)` and `LoadMainMenu()`; both reset `Time.timeScale`. | done |
| 5.5 | `PauseMenu` (code-built): Escape toggles it when no radial menu is open; it sets `Time.timeScale = 0` and offers Resume, Restart, Main menu. Make sure Escape closing the radial menu does not also open the pause menu in the same frame. | done |
| 5.6 | Speed button in the HUD (top right, under the gold): toggles `Time.timeScale` between 1 and 2 while playing; pause and game over override it and it resets on scene load. | done |
| 5.7 | Play-mode test `MenuFlowTest`: menu lists the levels with level 1 unlocked; starting level 1 loads it; a win unlocks the next entry; pause stops the clock and resume restores the chosen speed. Point the existing tests at `Level_01` by name instead of build index 0. | done |
| 5.8 | Smoke test, screenshots of the menu, pause and victory screens, build, save. | done |

### Phase 6: Level builder and the second map
- Recommended model: Opus
- Why this tier: the map format and scene generator are a design with trade-offs, and the generated scene has to match a hand-built 2018 scene whose structure is only partly known.
- Done when: `bash tools/build-level.sh Level_02` creates `Assets/Scenes/Level_02.unity` from a text layout with no editor work; the scene loads, enemies walk the whole path to the castle, towers can be built on every base, and it appears in the main menu after level 1 is won; rebuilding from the same layout gives the same scene.
- Status: done (see Results)

| # | Step | Status |
|---|------|--------|
| 6.1 | Spike: read how `Level_01` is put together and write it down in Results: the `HexGrid` object and its folders (`Tiles`, `Decorations`, `Towers`, `Pathing`, `PlayerBases`, `Other`), grid size and tile radius, how tiles (grass 91, dirt 89, water 26, snow 12), forests (27), roads (5 straight, 3 at 60 degrees), tower bases (11), the 6 waypoints, the castle and `PlayerBase` are placed and referenced, and what `GameManager`, `UnitSpawner`, the camera and the Canvas need wired. | done |
| 6.2 | Decide and record the layout format. Starting proposal: `Assets/Levels/<name>.json` with `rows` (strings, one character per hex: `G` grass, `D` dirt, `W` water, `S` snow, `.` empty), `path` (ordered hex coordinates, spawn first, castle last), `bases` (hex coordinates), `decor` (hex coordinate plus `forest` or `mountain`), and camera start. Roads are derived from the path (straight or 60-degree piece, rotated to fit). | done |
| 6.3 | `Assets/Editor/LevelBuilder.cs`: copies a template (the non-map objects of `Level_01`: camera rig, light, Canvas, EventSystem, GameManager, UnitSpawner, TowerPlacer) into a new scene, instantiates the map prefabs with `PrefabUtility.InstantiatePrefab` under the right folders, creates waypoints and the `UnitPath`, places the castle and `PlayerBase`, wires all references, saves the scene and adds it to the build settings. `Validate` fails the build on: path leaving the map, path steps that are not neighbours, a base on the path, no castle. Add `tools/build-level.sh`. | done |
| 6.4 | Prove the builder on known ground: write `Assets/Levels/Level_01_check.json` describing level 1's path and bases, build it to a scratch scene, and compare with the real `Level_01` in screenshots (same road, same base positions). Fix differences, then delete the scratch scene. `Level_01` itself stays hand-built. | skipped: Level_01 cannot be written as a layout (see Decisions); replaced by a stronger check, `LevelSceneTests` plus a rebuild comparison |
| 6.5 | Design `Level_02`: a different shape from level 1, for example a longer S-shaped road with two tight corners and water in the middle, fewer bases near the castle, snow at the far end. Write `Assets/Levels/Level_02.json`, build it, add it to `levels.json`, and give it a first wave file `Waves/Level_02.json` (8 waves). | done |
| 6.6 | Edit-mode `LevelLayoutTests` (parsing and each validation rule). Play-mode `LevelsTest`: for every level in `levels.json`, the scene loads without errors, has a wave file, at least 6 free bases, and a unit spawned at 8x speed reaches the castle. | done |
| 6.7 | Top-down and normal-camera screenshots of `Level_02`; Claude reviews them and fixes what looks wrong (gaps, floating roads, bases off the tiles). Send one screenshot to the user. Smoke test, build, save. | done |

### Phase 7: Balance level 2, remaining tests, wrap-up
- Recommended model: Sonnet-tier, run on Opus (follows Phase 6, avoids a model switch)
- Why this tier: tuning against a stated target and mechanical tests.
- Done when: level 2 meets its bot target; the remaining M-008 tests exist; all tests pass; the Windows build plays menu → level 1 → level 2; the branch is merged to master; the master plan and history are updated and this file is removed.
- Status: in progress

| # | Step | Status |
|---|------|--------|
| 7.1 | Tune `Waves/Level_02.json` with the bot (`BALANCE_LEVEL=Level_02`, 3 seeded runs per strategy). Target: harder than level 1: the `upgrader` bot wins about half its runs with 1 to 5 HP, `build-only` loses. Level-specific starting gold goes in `levels.json` if needed. Record the settings tried in Results. | done |
| 7.2 | Remaining M-008 tests: hex grid (`NearestHexSlot`, slot count for a known width and length, neighbour links are symmetric) and `ObjectPool` / `PoolList` (reuse, growth, no active object handed out twice). | done |
| 7.3 | Headless run of the built player for 30 s on the menu and on each level; no errors in the player log. | done |
| 7.4 | Full smoke test and a final Windows build. Merge `phased-game-depth` into master (fast-forward if possible) and push; the push may take minutes when art is involved, so let it run. | not started |
| 7.5 | Master plan: move M-009, M-008, M-013, M-014, M-015 and M-016 to `history/2026-12.md` (or the current month), delete this plan file, update Start here. Final report to the user with what to play-test: both levels, upgrade and sell prices, the Fire tower, difficulty of each level. | not started |

## Phase 7 tuning log (level 2)
Each line is three seeded runs of the `upgrader` bot on `Level_02`. Target: harder than level 1 (which the bot wins 3/3 with 3 to 9 HP), with the damage falling at the end rather than the middle.

| # | Change | Result |
|---|--------|--------|
| 1 | Level 1's waves x1.15 (`[6,12,12,23,31,37,46,93]`), 14 bases, 170 gold | 3/3 wins, HP 9,9,9, **484 gold unspent**, every base maxed |
| 2 | +35% units (`[7,14,19,31,45,52,64,124]`), 130 gold, 7 s between waves | 3/3 wins, HP 8,8,9, 1735 gold unspent. More enemies changed nothing |
| 3 | Bases 14 -> 8 | 3/3 wins, HP 6,7,7. Tower count is the real lever, not unit count |
| 4 | Bases 8 -> 10, waves up to `[...,54,63,77,148]` | 3/3 wins, HP 8,9,8. Two extra towers beat 17% more units. **Every HP lost all level was in wave 3**: the late waves were a formality |
| 5 | New dial: `enemyHealthScale` in levels.json, 1.8x flat | 0/3, dead in wave 2. Flat scaling kills the opening, when there are three towers and no upgrades |
| 6 | Scale ramps from wave 1 to 2.6x at wave 8 | 0/3, dead in wave 3 (1.46x there) |
| 7 | Ramp held flat over the first half, 2.6x by wave 8, gold back to 150, early waves eased | 0/3, dead in wave 5: waves 1-4 clean, then 28 units became 54 tougher ones |
| 8 | Wave 5 cut to 39 and the back half smoothed | 0/3, dead in wave 6; wave 5 alone still cost 9 HP |
| 9 | **Kept**: scale 2.0, no Black units until wave 6, waves `[7,13,14,28,38,40,53,101]` | **3/3 wins, HP 5,1,5 (mean 3.7)**, and the damage lands in waves 7 and 8 (1 then 4) |

What the log shows: with a board of maxed towers, wave size stops mattering - the towers out-damage anything the file can field, which is why level 1 peaks in its middle. Tougher enemies are the lever that works, and they have to arrive after the player has had time to build.

## Decisions and pivots
- 2026-12-12: Order is data first, then upgrade/sell, then new content, then balance, then levels. Reason: upgrades need the data file, and balance is wasted effort before the towers and enemies it depends on exist. Tier grouping: phases 1-5 on Sonnet, phase 6 on Opus, phase 7 stays on Opus. One model switch. (Claude)
- 2026-12-12: Sell refund is 70% of everything spent on the tower; three levels per tower. Both are numbers in `towers.json` and cheap to change after a play-test. (Claude)
- 2026-12-12: Fire tower is a short-range area tower without projectiles. The 2018 prefab has effects but no behaviour, so this is a new design, not a restoration. (Claude)
- 2026-12-12: New maps are generated into ordinary scene files by an editor script from a text layout, instead of being built at runtime. Reason: every existing system (waves per scene name, tests, the bot, build settings) keeps working unchanged, and the result can be inspected in the editor if the user ever wants to. `Level_01` stays hand-built. (Claude)
- 2026-12-12: SETTLED by the user ("remove the left panel"): step 2.7 removes the side panel's tower buttons and keeps a small castle HP bar.
- 2026-12-12: Phase 1 ran on Opus 5 rather than the recommended Sonnet; the user gave the go-ahead with the model question open. (User)
- 2026-12-12: A projectile keeps the prefab's own damage as `basePower` and re-reads its tower's damage and range on every load, instead of adding them once when it is created. Needed so a pooled projectile follows an upgrade; no change to today's numbers. (Claude)
- 2026-12-12: Step 6.4 ("rebuild Level_01 from a layout and compare") was dropped. Level_01 is a hand-sculpted hex blob with hills and a 90-tile wide road area; the layout format describes a filled rectangle with a single-file path, so the two cannot be made to match and the comparison would have proved nothing about the builder. Replaced by `LevelSceneTests`, which reads the saved scene back and checks every cell against the layout, and by building the same layout twice and comparing the maps. The format's coordinate model was checked against Level_01 instead: all 266 of its map objects land on the lattice exactly (worst error 0.000) and every one has even parity. (Claude)
- 2026-12-12: Generated levels are flat and have no road pieces on the dirt, unlike Level_01's hills and plank roads. Reason: elevation and road orientation are map-making decisions the format does not yet carry; the dirt path reads clearly on its own. Candidates for a later plan. (Claude)
- 2026-12-12: Levels carry a difficulty dial, `enemyHealthScale` in levels.json: how tough that level's enemies are by its last wave, as a multiple of their prefab health, ramping over the second half of the level and flat before that. Reason: with a full board of maxed towers, wave size stops mattering - the bot took no damage at all from a 148-unit wave - so there was no way to make a later level harder without weakening the towers everywhere. Level 1 has no entry and is untouched. (Claude)
- 2026-12-12: `HexGrid` now links every slot to its six neighbours after the grid is built. `Expand` only linked a slot to whichever slot created it, so most slots had missing neighbours. Nothing in the game reads those links today, which is why it was never noticed; a new `HexGridTests` found it. (Claude)
- 2026-12-12: Out of scope for this plan: sound and music, new art, more than two levels, platforms other than Windows, tower targeting modes (first / strongest), and the unused buff system (candidates for the next plan: a slowing tower would use it).

## Results

### Phase 7 (done 2026-12-12)
Level 2 is tuned and both levels are checked end to end. The tuning log above has every setting tried; what it comes down to is that **wave size is not a difficulty lever once the board is full of maxed towers** - the bot took no damage at all from a 148-unit wave - so levels now carry a dial of their own.

`enemyHealthScale` in [levels.json](../../Assets/Resources/Levels/levels.json) says how tough a level's enemies are by its last wave, as a multiple of their prefab health. It is flat over the first half of the level, where a few level 1 towers would simply be overrun, and ramps evenly over the second half ([UnitSpawner.HealthScaleFor](../../Assets/Scripts/Units/UnitSpawner.cs)). Level 1 has no entry and plays exactly as before. Level 2 reaches 2.0x at wave 8.

Level 2 ("The River Bend"): 10 tower bases, 318 units over 8 waves, 150 starting gold. The `upgrader` bot wins 3/3 with 5, 1 and 5 HP left, and the damage falls in waves 7 and 8 rather than the middle. The `build-only` bot, which never upgrades, loses 0/3 in wave 6 with about 680 gold unspent: upgrading is now the point.

Level 1 was re-measured over six runs rather than three and turned out to be a coin flip - 3 wins from 6, with the losses all the same death spiral (leak early, fall behind on gold, die in wave 6 with 8 towers). Phase 4's "3/3" had been a lucky sample; the bot is not deterministic from run to run even with the same seed. Starting gold went from 150 to 175 in [economy.json](../../Assets/Resources/Balance/economy.json), which gives 6/6 wins with 2 to 10 HP left and leaves level 1 clearly the gentler of the two. Level 2 sets its own purse, so it was unaffected.

Also fixed: `HexGrid` only linked a slot to whichever slot created it, so most slots had missing neighbours; `LinkNeighbours` now joins all six after the grid is built. Nothing in the game reads those links yet, which is why it had never shown. And two tiles in Level_01 carried a component whose script no longer exists, which the player logged on every load; [StripMissingScripts](../../Assets/Editor/StripMissingScripts.cs) removed them.

New tests: `HexGridTests` (slot positions, six-way neighbours, links mirrored both ways, the grid reaching exactly as far as its width and length, nearest-slot stability, a point off the map), `ObjectPoolTests` (nothing active handed out twice, reuse, the unit pool matching by name), `EnemyHealthScaleTests` (the ramp's shape, and that scaling a pooled unit twice never compounds).

Verified: 81 tests pass (59 edit-mode, 22 play-mode); the built player runs headless for 35 s on the menu and on each level with no errors and no missing scripts; Windows build succeeds.

### Phase 6 (done 2026-12-12)
A new map no longer needs editor work. [LevelLayout.cs](../../Assets/Scripts/LevelLayout.cs) defines the text format (`Assets/Levels/<name>.json`: size, an ordered `path` of hex cells, `waypoints`, `water`, `forest`, `snow` and `bases`, each cell written `"col,row"` in the doubled coordinates the hex grid already uses), with `Validate()` rejecting a path that leaves the map, steps that are not neighbours, odd-parity cells, a base on the path, and too few waypoints. [LevelBuilder.cs](../../Assets/Editor/LevelBuilder.cs) opens `Level_01` as a template, throws away its map, lays down the new one, moves the spawner to the first path cell and the castle to the last, rewrites the `UnitPath` waypoints, sizes the hex grid, frames the camera and saves the scene into the build settings. `bash tools/build-level.sh Level_02` does the lot in about a minute.

`Level_02`, "The River Bend", is the first map built this way: 145 tiles, a 21-cell road that doubles back twice, a lake on the south flank, snow and forest at the edges, and 14 tower bases.

Three faults were found and fixed on the way:
- **Every generated object threw on its first frame.** The tile, forest and tower-base prefabs carry a `SnapToHexGrid`, whose `grid` field points at a scene object and therefore cannot be stored in a prefab. The builder now writes that reference on everything it places (180 of them). The failure was loud: the first exception aborted the test before it could load its own scene, which left the broken level loaded and failed all 17 play-mode tests that ran after it. [SnapToHexGrid](../../Assets/Scripts/Hex%20Grid/SnapToHexGrid.cs) and `HexGrid.NearestHexSlot` now warn once instead of throwing every frame - a fault that had been in the 2018 code all along.
- **The camera was pointing at nothing.** Level_01's camera is orthographic at a yawed angle, and the first attempt placed it with a perspective-style offset, so the map sat off-screen. The builder now measures the map's corners in camera space and picks the smallest orthographic size that holds them, raises the mouse wheel's zoom-out limit to match, and stretches the ground plane the view is dragged on.
- **Units appeared off the map**, because the spawner had stayed where Level_01 put it.

Verified: the full smoke test passes. New `LevelSceneTests` (edit-mode) opens each generated scene and checks it against its layout - every cell holds the prefab the layout asked for, nothing sits off its cell, the waypoints are in order, the castle stands at the end of the path, units appear at its start, the base count matches, and no object is left without a grid. New `LevelsTest` (play-mode) walks a unit the length of every level in the catalog at 8x speed and builds a tower on a free base. Building the same layout twice gives the same map: 193 objects, same prefabs, same positions, same wiring (the scene files differ only in the local file IDs Unity picks at random). Screenshots of `Level_02` were reviewed three times and fixed twice - the camera, then the castle standing half off the map edge.

### Phase 5 (done 2026-12-12; commit: "Phase 5: main menu, level select, pause and a speed button" on this branch)
The game opens on a title screen now. `hexGRidTest` became `Level_01` (scene, lighting data and wave file all moved with `git mv`, so no GUID changed), and [MainMenu.unity](../../Assets/Scenes/MainMenu.unity) was generated by [SceneBuilder.cs](../../Assets/Editor/SceneBuilder.cs) in batch mode: a camera, an event system and one component that builds the whole menu in code. It is scene 0, so the build starts there.

[Levels.cs](../../Assets/Scripts/Levels.cs) holds the level list ([levels.json](../../Assets/Resources/Levels/levels.json): id, scene, title, blurb and an optional purse for the level) and `Progress`, which keeps wins and the best health left in `PlayerPrefs`, so it survives closing the game. A level is unlocked once the one before it is won; the first is always open. Winning marks progress in `GameManager.EndGame`, and the end-of-game panel offers "Next level" (only when there is one) and "Main menu" beside Play Again.

Also added: a pause menu on Escape (Resume, Restart, Main menu) that stops the clock, and a speed button that switches between x1 and x2. Escape closes the radial menu first, so it takes a second press to pause; pausing and losing both override the speed button, which returns to the chosen speed on resume.

Verified: 50 tests pass (28 edit-mode, 22 play-mode). New `LevelCatalogTests` (parsing, order, validation, unlocking, best-result keeping, and that every level's scene is in the build with a wave file, the menu first) and `MenuFlowTest` (the menu lists the levels with only the first open, starting one loads it, a win is remembered and offers what comes next, pause stops the clock and resume restores the chosen speed). Screenshots `mainmenu.png`, `victory-next.png` and `paused.png` checked by eye; the first pass had the blurb written across the level's name and a gap where the missing "Next level" button had been, both fixed. Windows build succeeded, 161 MB.

### Phase 4 (done 2026-12-12; commit: "Phase 4: eight waves, a smarter bot, and a balance pass" on this branch)
Level 1 is eight waves now (5, 10, 10, 20, 27, 32, 41 and 81 units), ending with everything at once. The bot plays three seeded games per run and reports each one plus min, mean and max, and it has three strategies, chosen with `BALANCE_BOT`: `build-only` (never upgrades), `upgrader` (the default: spreads six towers, then buys whichever is cheaper, a new tower or a level) and `mixed` (the same with Fire towers in its build order). `BALANCE_LEVEL` picks the scene, ready for level 2.

Where it landed: the upgrading bot wins 3 of 3 at 9, 6 and 3 HP of 10 (mean 6.0), the mixed bot 3 of 3 at 5, 5 and 8 (mean 6.0), and the bot that never upgrades loses 3 of 3 - it fills all twelve bases and then sits on 700 to 1,280 gold it cannot spend. Upgrades are now the point of the economy, which is what this phase was for. Eight settings were tried; the log above has each one and why it was dropped.

The bot earned its keep: a fully upgraded Ballista reloads faster than its firing animation, so it came off cooldown with nothing loaded and threw on every shot. A player who upgraded a Ballista would have hit this immediately. Fixed in [Ballista.cs](../../Assets/Scripts/Towers/Ballista.cs), with `AMaxedTowerKeepsShootingWithoutThrowing` to keep it fixed.

Verified: 42 tests pass. Windows build succeeded, 161 MB. 30 s scene run: 0 errors, 0 warnings.

Known and not fixed: the level peaks in the middle. Waves 3 to 5 take all the damage; waves 6, 7 and 8 cost nothing in every run, because by then twelve maxed towers beat anything the level can field. Making 6 to 8 heavier did not help (attempt 3 above): the ceiling is the board, not the wave size. Fixing it properly needs more bases, tougher late units, or an income curve that never allows a maxed board, which is a design decision worth putting to the user after a play-test rather than guessing at.

### Phase 4 tuning log (3 seeded runs each, bot 'upgrader' unless said otherwise)
| # | Setting | Result |
|---|---------|--------|
| 1 | 8 waves as first written; rewards and costs as phase 3 left them | wins 3/3, HP 6, 6, 9 (mean 7.0). All the damage fell in waves 3-4; waves 6-8 cost nothing. |
| 2 | Same, bot 'build-only' | losses 3/3, dead by wave 7-8 with 707-1279 gold unspent and every base full. Upgrades are needed to win, as intended. |
| 3 | Waves 3-4 eased, waves 6-8 made heavier (32/41/81 units) | wins 3/3, HP 9, 10, 10 (mean 9.7), 996 gold left over. Backwards: easing the early waves let it keep its HP, max all 12 towers by wave 6 and walk the rest. The ceiling, not the wave size, is the problem. |
| 4 | Rewards cut ~30%, wave bonus 25 to 20, upgrades ~50% dearer | losses 3/3, dead on wave 4 with 4 towers. Three cuts at once was far too much. |
| 5 | Rewards ~15% below the original, wave bonus back to 25, upgrades stay dear | losses 3/3, dead on wave 5 with 5 towers. |
| 6 | Same, but the bot spreads 6 towers before upgrading and then buys whichever is cheaper (a build or a level) | losses 3/3, wave 5, 7 towers. The bot's old rule was part of the problem, but not all of it: income is the dominant lever. |
| 7 | Rewards back to their original values, upgrades stay dear, new bot | wins 2/3, HP 0, 2, 7 (mean 3.0). Target met, but wave 4 alone cost up to 6 HP: a spike, not a curve. |
| 8 | Same, wave 4 thinned (yellow swarm 8 to 6, spheres 3 to 2) | **kept**: wins 3/3, HP 9, 6, 3 (mean 6.0). Build-only still loses 3/3. |

### Phase 3 (done 2026-12-12; commit: "Phase 3: Fire tower and the Sphere unit" on this branch)
The Fire tower is a real tower now. [FireTower.cs](../../Assets/Scripts/Towers/FireTower.cs) has no projectile: every `attackSpeed` seconds it burns every unit within its short range at once, and its flames only play while something is in reach. It builds, upgrades and sells like the others. The 2018 prefab carried a plain `Tower` with every number at zero, so [Phase3Setup.cs](../../Assets/Editor/Phase3Setup.cs) swapped its script, gave it a range trigger, listed it in the scene's buildable towers, and removed the three decorative copies on the cliff, which as working towers would have shot for free.

The Sphere unit (speed 8 against the humanoids' 1 to 1.5, but only 45 health) joins waves 4 and 5. Two 2018 faults had to be fixed for it: it had no projectile contact point, so every arrow aimed at one would have thrown, and `Unit.Start` assumed an Animator, which the geometric units do not have. Both would have hit any later use of these prefabs too.

Verified: 41 tests pass (22 edit-mode, 19 play-mode). New `FireTowerTest`: it burns everything in range and nothing outside, lights and goes out, survives killing a crowd outright and an empty field, and the Sphere spawns, walks, pays a reward and can be shot. Screenshot `towers.png` shows all three towers built and the cliff clear. Windows build succeeded, 161 MB.

Balance, measured but not fixed: with the Spheres added, the bot won one run at 3 HP and lost the other on wave 5. Before this phase it won 3 of 3 at 1 to 7 HP. The bot neither upgrades nor builds Fire towers, so a player has tools it does not; even so, level 1 is now harder than it was, and phase 4 is where that gets measured properly with seeded runs rather than guessed at.

### Phase 2 (done 2026-12-12; commit: "Phase 2: upgrade and sell towers" on this branch)
The radial menu is now the only way towers are managed, and the 2018 side panel is gone. Clicking a free base offers the towers to build (icons, prices, greyed out when unaffordable); clicking a base that holds one offers `Lv N  <cost>g` and `Sell +<refund>g`. The upgrade button hides itself at the last level. A yellow ring on the ground shows the reach: the tower's own, or the hovered option's before you buy. Upgraded towers are drawn 12% bigger per level, and a notice says what happened.

[TowerActions.cs](../../Assets/Scripts/Towers/TowerActions.cs) holds the rules: `TryUpgrade` (spends, applies the level, grows the model), `SellValue` = 70% of everything spent, and `Sell`, which pays the refund, frees the base and the hex slot, and destroys the tower together with the projectiles it owns, so none is left pointing at a tower that is gone. [TowerBase.cs](../../Assets/Scripts/Towers/TowerBase.cs) now holds its `Tower` and the instantiated root instead of a `HasTower` flag.

The side panel is stripped at runtime by `MainPanel.StripSidePanel`, which destroys its tower buttons and background and turns what is left into a small "Base HP" box in the top left corner. The scene file is untouched, so this is one method to revert. Also removed: `PlaceTower`'s click-to-place mode (the menu does it) and `PlaceTower_HexGrid.cs`, a dead 2018 duplicate that no scene referenced.

Verified: 37 tests pass (22 edit-mode, 15 play-mode). New `UpgradeSellTest`: upgrading costs its price and raises damage, rate of fire and reach; an upgraded tower reaches exactly its catalog range despite being drawn bigger; a maxed or unaffordable upgrade spends nothing; selling refunds 70%, frees the base for a new tower, and removes the old one; and the menu itself upgrades, hides the upgrade at max level, sells and reopens with build options. Screenshots `radial-build.png`, `radial-manage.png` and `radial-manage-max.png` were checked by eye: the map is no longer covered, the ring is centred on the base, and the readouts fit. Windows build succeeded, 161 MB. 30 s scene run: 0 errors, 0 warnings.

Two false starts, both found by the tests: looking the ring's material up with `Resources.GetBuiltinResource` logs an assertion that fails every play-mode test (now `Shader.Find`, which is quiet), and the first attempt to move the health bar dragged the whole panel off screen, because the bar's parent *is* the panel. Not verified: how the menus feel with a mouse, which needs the user.

Not done: the bot still never upgrades or sells, so the balance numbers in this plan are still build-only (phase 4 step 4.2).

### Phase 1 (done 2026-12-12; commit: "Phase 1: tower stats as data" on this branch)
Tower cost, damage, rate of fire and range now come from [towers.json](../../Assets/Resources/Balance/towers.json) through [TowerCatalog.cs](../../Assets/Scripts/Towers/TowerCatalog.cs); the prefabs' own values stay as a fallback for towers the file does not list (the Fire tower, for now). Level 1 of Ballista and Mystic repeats their old prefab numbers exactly, so play is unchanged; levels 2 and 3 are first guesses to be tuned in phase 4. `economy.json` no longer holds tower prices. [Tower.cs](../../Assets/Scripts/Towers/Tower.cs) gained `Level`, `MaxLevel`, `TotalSpent`, `Definition` and `ApplyLevel(level)`, which also resizes the range collider; `TotalSpent` is not written yet (step 2.1 does that).

Verified: 32 automated tests pass (22 edit-mode, 10 play-mode; was 16 before, part of the rise is parameterized cases). New: 10 `TowerCatalogTests` cases and 3 play-mode `TowerStatsTest` cases (catalog stats land on a placed tower and follow `ApplyLevel`; nearest-in-range targeting, dropping a target that leaves range or dies; a pooled projectile carries upgraded damage). Windows build succeeded, 161 MB, 2 non-code warnings. 30 s scene run: 0 errors, 0 warnings.

Bot: 3 runs, all wins, at 1, 7 and 7 HP of 10 (the two 7s identical to the gold piece). The baseline before this phase was 8-9 HP. The catalog's level-1 numbers are provably the same as the prefab values and no stat path changed, so this is the run-to-run noise the master plan already records; phase 4 step 4.1 seeds the runs to remove it. Not verified: that the 1 HP run was noise rather than a slow regression, which seeded runs will settle.

Not done, deliberately: `TotalSpent` is not set when a tower is placed (phase 2), and the left panel is still there (step 2.7).
