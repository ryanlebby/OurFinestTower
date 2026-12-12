# Master plan

## Start here
- Status: The Unity 6.3 LTS upgrade is complete on `upgrade/unity-6` (all 4 phases). `hexGRidTest` passes the smoke test, the user confirmed camera and tower placement work, and the Windows build runs. Not yet merged to master.
- Next action: Merge `upgrade/unity-6` into master (user's call), then start gameplay with M-004 (game over).
- Branch: upgrade/unity-6
- Build/test: Unity 6000.3.11f1; close the editor first (it locks the project). Smoke test: `bash tools/smoke-test.sh` (plays `hexGRidTest` for 30 s; exit 0 = pass; `summary.txt` and screenshots in `Logs/SmokeTest/`). Windows build: `bash tools/build-windows.sh` (output `Build/Windows/OurFinestTower.exe`, log `Logs/Build/unity.log`).
- Last updated: 2026-12-12

## Goal
"Our Finest Tower" (BeesKnees) is a 3D tower defense game in Unity: the player places towers (Ballista, Mystic, Fire) on a hex grid to stop units walking paths toward the player's castle. Done for a first playable means one complete level with waves, tower placement through the UI, working lose and win conditions, and a standalone Windows build.

## Current items
| ID | Type | Item | Status | Plan | Notes |
|----|------|------|--------|------|-------|
| M-001 | task | Upgrade project to Unity 6.3 LTS (6000.3.11f1) | waiting | [unity6-upgrade.md](plans/unity6-upgrade.md) | All phases done on `upgrade/unity-6`; waiting to be merged to master |
| M-003 | task | Implement the radial tower menu | todo | - | [RadialMenu.cs](../Assets/Scripts/UI/RadialMenu.cs) is an empty stub; placement goes through [PlaceTower_HexGrid.cs](../Assets/Scripts/Hex%20Grid/PlaceTower_HexGrid.cs) |
| M-004 | task | Add the lose condition (game over) | todo | - | [PlayerBase.KillBase](../Assets/Scripts/Base/PlayerBase.cs) only logs and resets HP |
| M-005 | task | Add a wave system and a win condition | todo | - | [UnitSpawner.cs](../Assets/Scripts/Units/UnitSpawner.cs) spawns randomly on a timer |
| M-006 | concern | Buff/debuff system is untested | todo | - | Added in 4be9ff9 as "untested"; see [Buffs-Debuffs/](../Assets/Scripts/Buffs-Debuffs/) |
| M-009 | task | Set up a code-first workflow so the game can be developed without manual editor work | in progress | - | Done: smoke test with screenshots ([tools/smoke-test.sh](../tools/smoke-test.sh)) and Windows build ([tools/build-windows.sh](../tools/build-windows.sh)). Still to do: levels and waves defined as data |
| M-010 | concern | `Tower.name` hides `Object.name` (warning CS0108) | todo | - | [Tower.cs:9](../Assets/Scripts/Towers/Tower.cs#L9); renaming the field would lose its serialized values in prefabs, so use `new` or migrate with `[FormerlySerializedAs]` |
| M-008 | idea | Add edit-mode/play-mode tests for core logic | todo | - | Candidates: hex grid math, ObjectPool, Tower targeting; easier after M-001 (Test Framework package) |

## Plans
| Plan | Summary | Status |
|------|---------|--------|
| [plans/unity6-upgrade.md](plans/unity6-upgrade.md) | 4 phases: git-only asset cleanup, open in 6000.3, make `hexGRidTest` play, housekeeping and build | done; waiting for merge |

## Decisions
- 2026-12-12 Created `__master-plan/` as the single place for project planning; no earlier plan files existed.
- 2026-12-12 Project is being revived; target Unity 6.3 LTS (6000.3.11f1, already installed) and stay on the Built-in Render Pipeline for the upgrade.
- 2026-12-12 `hexGRidTest` is the main scene: it is the only one with PlayerBase, HexGrid and MainPanel, it uses only `Prefabs 2.0`, and it was edited last.
- 2026-12-12 Retire `Prefabs 1.0`, `Level_01` and `Zone_01` (they stay in git history). Move the 5 files that `Prefabs 2.0` still uses into `Prefabs 2.0` first.
- 2026-12-12 Remove ProCore ProBuilder 2.x; only two unreferenced prefabs used it.
- 2026-12-12 Develop code-first ("vibe coding"): the user won't do hands-on editor work. Claude drives Unity in batch mode; the user only plays and gives feedback on feel. Stay on Unity rather than rewriting for the web, to keep the existing art and effects.

## Open questions
- Target platforms beyond Windows desktop? (Affects build settings and input; not blocking.)
