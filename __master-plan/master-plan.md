# Master plan

## Start here
- Status: `hexGRidTest` is a complete, balanced-by-bot first level: gold economy (start 150, tower costs, kill rewards, wave bonus), 5 waves, Victory/Defeat. A greedy bot wins with 4/10 HP; wave 4 is the hardest. Needs a human play-test for feel.
- Next action: Ask the user to play a full game and report how it feels (too easy or hard, confusing UI). Meanwhile: M-012 (re-save the scene in Unity 6 format), then M-003 (radial tower menu).
- Branch: master
- Build/test: Unity 6000.3.11f1; close the editor first (it locks the project). Tests: `bash tools/smoke-test.sh` runs the edit-mode tests, then the play-mode tests (30 s scene smoke test, defeat, waves/victory); about 3 min; exit 0 = all pass; prints each test's result; `summary.txt` and screenshots in `Logs/SmokeTest/`. Balance: `bash tools/balance-report.sh` (a bot plays the whole level at 2x speed, about 2 min, and writes `Logs/SmokeTest/balance.txt`). Windows build: `bash tools/build-windows.sh` (output `Build/Windows/OurFinestTower.exe`, log `Logs/Build/unity.log`).
- Last updated: 2026-12-12

## Goal
"Our Finest Tower" (BeesKnees) is a 3D tower defense game in Unity: the player places towers (Ballista, Mystic, Fire) on a hex grid to stop units walking paths toward the player's castle. Done for a first playable means one complete level with waves, tower placement through the UI, working lose and win conditions, and a standalone Windows build.

## Current items
| ID | Type | Item | Status | Plan | Notes |
|----|------|------|--------|------|-------|
| M-003 | task | Implement the radial tower menu | todo | - | [RadialMenu.cs](../Assets/Scripts/UI/RadialMenu.cs) is an empty stub; placement goes through [PlaceTower_HexGrid.cs](../Assets/Scripts/Hex%20Grid/PlaceTower_HexGrid.cs) |
| M-006 | concern | Buff/debuff system is untested | todo | - | Added in 4be9ff9 as "untested"; see [Buffs-Debuffs/](../Assets/Scripts/Buffs-Debuffs/) |
| M-009 | task | Set up a code-first workflow so the game can be developed without manual editor work | in progress | - | Done: smoke test with screenshots ([tools/smoke-test.sh](../tools/smoke-test.sh)) and Windows build ([tools/build-windows.sh](../tools/build-windows.sh)). Waves are data ([WaveSet.cs](../Assets/Scripts/Units/WaveSet.cs)); UI is built in code ([UIBuilder.cs](../Assets/Scripts/UI/UIBuilder.cs)). Still to do: tower stats/costs as data |
| M-012 | concern | Scene is still in Unity 2018's prefab format | todo | - | Cross-prefab references resolve to null (PlaceTower.TowerParentObject did; worked around in code). Re-save the scene and prefabs in Unity 6 format with a batch editor script, then run the tests; expect a large diff |
| M-013 | idea | Balance pass after human play-testing | todo | - | Bot result: HP lost per wave 0/0/1/4/1. Wave 5 is easier than wave 4 because every base is built by then; levers are in [economy.json](../Assets/Resources/Balance/economy.json) and [hexGRidTest.json](../Assets/Resources/Waves/hexGRidTest.json) |
| M-008 | idea | Add edit-mode/play-mode tests for core logic | todo | - | Candidates: hex grid math, ObjectPool, Tower targeting. Game code is its own assembly (`OurFinestTower.asmdef`); [Tests/EditMode/](../Assets/Tests/EditMode/) (WaveSet) and [Tests/PlayMode/](../Assets/Tests/PlayMode/) exist. Still to cover: hex grid math, ObjectPool, tower targeting |

## Plans
| Plan | Summary | Status |
|------|---------|--------|
| (none) | | |

## Decisions
- 2026-12-12 Created `__master-plan/` as the single place for project planning; no earlier plan files existed.
- 2026-12-12 Project is being revived; target Unity 6.3 LTS (6000.3.11f1, already installed) and stay on the Built-in Render Pipeline for the upgrade.
- 2026-12-12 `hexGRidTest` is the main scene: it is the only one with PlayerBase, HexGrid and MainPanel, it uses only `Prefabs 2.0`, and it was edited last.
- 2026-12-12 Retire `Prefabs 1.0`, `Level_01` and `Zone_01` (they stay in git history). Move the 5 files that `Prefabs 2.0` still uses into `Prefabs 2.0` first.
- 2026-12-12 Remove ProCore ProBuilder 2.x; only two unreferenced prefabs used it.
- 2026-12-12 Waves: a JSON file per level in `Resources/Waves/<scene>.json`; groups in a wave spawn in order; the next countdown starts when the field is clear; clearing the last wave wins. Scenes without a file keep random spawning.
- 2026-12-12 Gold rules live in `Resources/Balance/economy.json`. Balance changes are checked with the bot (`tools/balance-report.sh`) before asking the user to play-test.
- 2026-12-12 Build UI in code (for example [GameOverPanel.Create](../Assets/Scripts/UI/GameOverPanel.cs)) rather than editing scenes by hand, and check it with test screenshots.
- 2026-12-12 Develop code-first ("vibe coding"): the user won't do hands-on editor work. Claude drives Unity in batch mode; the user only plays and gives feedback on feel. Stay on Unity rather than rewriting for the web, to keep the existing art and effects.

## Open questions
- Target platforms beyond Windows desktop? (Affects build settings and input; not blocking.)
