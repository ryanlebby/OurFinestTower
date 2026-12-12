# Plan: Upgrade to Unity 6.3 LTS

Goal: the project opens in Unity 6000.3.11f1 (installed) with no compile errors, `hexGRidTest` plays as it did in 2018, and it builds for Windows. Unity 2018.2.9f1 is not installed, so the project cannot be opened until this is done.

Work on branch `upgrade/unity-6`. Commit at the end of every phase.

## Findings (2026-12-12)
- `hexGRidTest` uses only `Prefabs 2.0` and current scripts (PlayerBase, HexGrid, MainPanel, PlaceTower, UnitSpawner, GameManager).
- `Prefabs 1.0` is used only by `Level_01` and `Zone_01`, plus these files that `Prefabs 2.0` prefabs reuse:
  - `Map Stuff/Models/Castle/HEX_Decorations_Castle.fbx` (Prefab_Castle)
  - `Map Stuff/Models/Mountains/HEX_Decorations_Mountains.fbx` and `.mat` (Prefab_HEX_Decorations_Mountains)
  - `Map Stuff/Roads/Road_60DegBend/HEX_Decorations_Road_60.fbx` (Prefab_Road_60Deg)
  - `Map Stuff/Roads/Road_Straight/HEX_Decorations_Road_180.fbx` (Prefab_Road_Straight)
  - Check each moved .fbx/.mat for its own dependencies (textures, materials) and move those too.
- ProCore ProBuilder 2.x (Unity 5 DLLs) is used only by `Scriptable Objects/MapTile_Grass.prefab` and `MapTile_Water.prefab`, which nothing references.
- `Standard Assets` is needed only for the Fire Tower: 6 ParticleSystems materials and the scripts `FireLight.cs`, `ParticleSystemMultiplier.cs`, `ParticleSystemDestroyer.cs`. `FPSController` and `FireMobile` are used only by the scenes being removed.
- Packages `com.unity.ads`, `com.unity.purchasing` and `com.unity.analytics` look unused. `com.unity.package-manager-ui` is built in now. TextMeshPro has moved into `com.unity.ugui`.

## Phase 1: Pre-upgrade cleanup (git only, keep .meta files with their assets)
1. `git mv` the reused 1.0 files listed above (with their .meta files) into matching folders under `Prefabs 2.0/Map Stuff/`.
2. `git rm` `Assets/Scenes/Level_01.unity`, `Assets/Scenes/Zone_01.unity`, and the rest of `Assets/Prefabs 1.0`.
3. `git rm` `Assets/ProCore` and the two unused `Scriptable Objects/MapTile_*.prefab` files.
4. Move the Fire Tower's Standard Assets dependencies (with .meta files) to `Assets/ThirdParty/StandardAssets/`, then `git rm` the rest of `Standard Assets` and `SampleScenes` once a GUID check shows nothing else uses them.
5. Remove ads, purchasing, analytics and package-manager-ui from `Packages/manifest.json`.
6. Check: every GUID referenced by the remaining `.unity`, `.prefab` and `.mat` files still resolves to a `.meta` file.

## Phase 2: Open in Unity 6000.3.11f1
1. Open the project from Unity Hub with 6000.3.11f1 and accept the API updater.
2. Fix compile errors in `Assets/Scripts` and the kept Standard Assets scripts.
3. Import the TextMeshPro essential resources if the HUD uses TMP.

## Phase 3: Make it play
1. Set Build Settings to `hexGRidTest` only. Consider renaming it, for example to `Level_01`.
2. Fix pink materials in custom shaders (`Assets/Shaders`). Stay on the Built-in Render Pipeline.
3. Keep the old Input Manager (Active Input Handling: Input Manager or Both).
4. Play-test: camera, tower placement, unit pathing, projectiles, castle HP display.

## Phase 4: Housekeeping
1. Update `.gitignore` for modern Unity (`UserSettings/`, `Logs/`, `MemoryCaptures/`, `.vs/`, `.idea/`).
2. Check that Asset Serialization is Force Text and meta files are visible.
3. Do a Windows build to `Build/` and record the working build command in the master plan.
