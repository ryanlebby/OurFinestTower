# Master plan

## Start here
- Status: Six of the seven phases of [plans/game-depth.md](plans/game-depth.md) are done on `phased-game-depth`. The game now opens on a main menu with level select, has three towers that can be upgraded and sold, eight waves, pause and a speed button, and a second map (`Level_02`, "The River Bend") generated from a text layout by an editor script. 61 automated tests pass (39 edit-mode, 22 play-mode); the Windows build works.
- Next action: Phase 7 of [plans/game-depth.md](plans/game-depth.md) (Opus): tune `Level_02`'s waves with the bot, add the last M-008 tests, then merge the branch into master.
- Branch: `phased-game-depth` (master is still at 8393715; nothing merged yet)
- Build/test: Unity 6000.3.11f1; close the editor first (it locks the project). Tests: `bash tools/smoke-test.sh` runs the edit-mode tests, then the play-mode tests (30 s scene smoke test, defeat, waves/victory); about 3 min; exit 0 = all pass; prints each test's result; `summary.txt` and screenshots in `Logs/SmokeTest/`. Balance: `bash tools/balance-report.sh` (a bot plays the whole level at 2x speed, about 2 min, and writes `Logs/SmokeTest/balance.txt`; `BALANCE_LEVEL`, `BALANCE_BOT` and `BALANCE_SEEDS` choose the level, the bot and the runs). Windows build: `bash tools/build-windows.sh [output folder]` (default `Build/Windows/OurFinestTower.exe`, log `Logs/Build/unity.log`); build to a different folder when the user may have a player open, because overwriting a running one corrupts it. New map: `bash tools/build-level.sh <LevelName>` builds `Assets/Scenes/<name>.unity` from `Assets/Levels/<name>.json`.
- Last updated: 2026-12-12

## Goal
"Our Finest Tower" (BeesKnees) is a 3D tower defense game in Unity: the player places towers (Ballista, Mystic, Fire) on a hex grid to stop units walking paths toward the player's castle. Done for a first playable means one complete level with waves, tower placement through the UI, working lose and win conditions, and a standalone Windows build.

## Current items
| ID | Type | Item | Status | Plan | Notes |
|----|------|------|--------|------|-------|
| M-013 | idea | Balance pass after human play-testing | in progress | [game-depth](plans/game-depth.md) | Level 1 was tuned in phase 4 (the bot wins 3/3 with 3-9 HP left); `Level_02`'s waves are still a first guess and are phase 7's job. Known: level 1 peaks in the middle - waves 3 to 5 do the damage and 6 to 8 cost nothing, because twelve maxed towers beat anything the board can field. Earlier notes: User feedback 2026-12-12: fine as a start, no difficulty complaint. Bot runs vary a lot (one setting gave an 8 HP win, a 1 HP win and a loss), so use 3+ runs per change. Current settings: bot wins 3/3 with 8-9 HP. Harder variant tried: wave 4 Blue 7-8, wave 5 Black 5 and Gold 3, starting gold 150 → mixed wins and losses with 0-4 HP. Starting gold 120 → bot loses. Levers: [economy.json](../Assets/Resources/Balance/economy.json), [Level_01.json](../Assets/Resources/Waves/Level_01.json) |
| M-008 | idea | Add edit-mode/play-mode tests for core logic | in progress | [game-depth](plans/game-depth.md) | Phases 1 and 7. Candidates: hex grid math, ObjectPool, Tower targeting. Buff tests exist. Game code is its own assembly (`OurFinestTower.asmdef`); [Tests/EditMode/](../Assets/Tests/EditMode/) (WaveSet) and [Tests/PlayMode/](../Assets/Tests/PlayMode/) exist. Tower targeting, the tower catalog, upgrade/sell, the Fire tower, the level catalog, the menus and the generated levels are all covered now (61 tests). Still to cover in phase 7: hex grid math and ObjectPool/PoolList |

## Plans
| Plan | Summary | Status |
|------|---------|--------|
| [game-depth.md](plans/game-depth.md) | Next stage in 7 phases: tower data, upgrade/sell, Fire tower, harder level 1, menus and level select, level builder and second map, balance and wrap-up | phases 1-6 done; phase 7 left |

## Decisions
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
- 2026-12-12 Next stage is run as a phased plan ([plans/game-depth.md](plans/game-depth.md)) on branch `phased-game-depth`; new maps are generated into scene files from text layouts by an editor script.

## Open questions
- Level 1's difficulty peaks in the middle: waves 3 to 5 are where the damage happens and the last three waves are a formality once the board is full of maxed towers. Making the late waves bigger did not help. Fixing it properly means fewer tower bases, or enemies that counter towers (armour, speed, healing) - a design decision for the user.
- Target platforms beyond Windows desktop? (Affects build settings and input; not blocking.)
