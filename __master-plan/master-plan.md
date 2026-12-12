# Master plan

## Start here
- Status: `hexGRidTest` is a complete first level (gold, 5 waves, Victory/Defeat, radial build menu). The user played it on 2026-12-12: "seems good as a start". A 7-phase plan for the next stage is written ([plans/game-depth.md](plans/game-depth.md)) and not started. 16 automated tests pass; the Windows build works.
- Next action: Get the user's go-ahead and their answer on the left tower panel, then start Phase 1 of [plans/game-depth.md](plans/game-depth.md) (Sonnet).
- Branch: `phased-game-depth` (plan only so far; master is at 8393715)
- Build/test: Unity 6000.3.11f1; close the editor first (it locks the project). Tests: `bash tools/smoke-test.sh` runs the edit-mode tests, then the play-mode tests (30 s scene smoke test, defeat, waves/victory); about 3 min; exit 0 = all pass; prints each test's result; `summary.txt` and screenshots in `Logs/SmokeTest/`. Balance: `bash tools/balance-report.sh` (a bot plays the whole level at 2x speed, about 2 min, and writes `Logs/SmokeTest/balance.txt`). Windows build: `bash tools/build-windows.sh` (output `Build/Windows/OurFinestTower.exe`, log `Logs/Build/unity.log`).
- Last updated: 2026-12-12

## Goal
"Our Finest Tower" (BeesKnees) is a 3D tower defense game in Unity: the player places towers (Ballista, Mystic, Fire) on a hex grid to stop units walking paths toward the player's castle. Done for a first playable means one complete level with waves, tower placement through the UI, working lose and win conditions, and a standalone Windows build.

## Current items
| ID | Type | Item | Status | Plan | Notes |
|----|------|------|--------|------|-------|
| M-009 | task | Set up a code-first workflow so the game can be developed without manual editor work | in progress | [game-depth](plans/game-depth.md) | Phase 1 finishes it. Done: smoke test with screenshots ([tools/smoke-test.sh](../tools/smoke-test.sh)) and Windows build ([tools/build-windows.sh](../tools/build-windows.sh)). Waves are data ([WaveSet.cs](../Assets/Scripts/Units/WaveSet.cs)); UI is built in code ([UIBuilder.cs](../Assets/Scripts/UI/UIBuilder.cs)). Still to do: tower stats/costs as data |
| M-013 | idea | Balance pass after human play-testing | todo | [game-depth](plans/game-depth.md) | Phases 4 and 7. User feedback 2026-12-12: fine as a start, no difficulty complaint. Bot runs vary a lot (one setting gave an 8 HP win, a 1 HP win and a loss), so use 3+ runs per change. Current settings: bot wins 3/3 with 8-9 HP. Harder variant tried: wave 4 Blue 7-8, wave 5 Black 5 and Gold 3, starting gold 150 → mixed wins and losses with 0-4 HP. Starting gold 120 → bot loses. Levers: [economy.json](../Assets/Resources/Balance/economy.json), [hexGRidTest.json](../Assets/Resources/Waves/hexGRidTest.json) |
| M-008 | idea | Add edit-mode/play-mode tests for core logic | todo | [game-depth](plans/game-depth.md) | Phases 1 and 7. Candidates: hex grid math, ObjectPool, Tower targeting. Buff tests exist. Game code is its own assembly (`OurFinestTower.asmdef`); [Tests/EditMode/](../Assets/Tests/EditMode/) (WaveSet) and [Tests/PlayMode/](../Assets/Tests/PlayMode/) exist. Still to cover: hex grid math, ObjectPool, tower targeting |
| M-014 | task | Tower upgrade and sell from the radial menu | todo | [game-depth](plans/game-depth.md) | Phase 2 |
| M-015 | task | Fire tower and a fast enemy (Sphere) | todo | [game-depth](plans/game-depth.md) | Phase 3 |
| M-016 | task | Main menu, level select, pause, speed button, level builder and a second map | todo | [game-depth](plans/game-depth.md) | Phases 5 and 6 |

## Plans
| Plan | Summary | Status |
|------|---------|--------|
| [game-depth.md](plans/game-depth.md) | Next stage in 7 phases: tower data, upgrade/sell, Fire tower, harder level 1, menus and level select, level builder and second map, balance and wrap-up | not started |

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
- 2026-12-12 Next stage is run as a phased plan ([plans/game-depth.md](plans/game-depth.md)) on branch `phased-game-depth`; new maps are generated into scene files from text layouts by an editor script.

## Open questions
- Should the left tower panel stay now that the radial menu exists? It covers about a third of the map. Needed before step 2.7 of the plan; default is to remove it and keep a small castle HP bar.
- Target platforms beyond Windows desktop? (Affects build settings and input; not blocking.)
