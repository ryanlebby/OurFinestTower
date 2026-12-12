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

## Phase 1: Pre-upgrade cleanup (git only, keep .meta files with their assets) - DONE 8a90629
Also moved the dependencies `HEX_Decorations_Mountains.png` and `HEX_Decorations_RoadSegment.mat`, set `hexGRidTest` as the build scene, removed `com.unity.textmeshpro` (unused) and added `com.unity.ugui`, and updated `.gitignore`. The GUID scan found no new missing references; 21 references were already broken before the cleanup, mostly the old built-in UI DLL `f70555f1…`.

1. `git mv` the reused 1.0 files listed above (with their .meta files) into matching folders under `Prefabs 2.0/Map Stuff/`.
2. `git rm` `Assets/Scenes/Level_01.unity`, `Assets/Scenes/Zone_01.unity`, and the rest of `Assets/Prefabs 1.0`.
3. `git rm` `Assets/ProCore` and the two unused `Scriptable Objects/MapTile_*.prefab` files.
4. Move the Fire Tower's Standard Assets dependencies (with .meta files) to `Assets/ThirdParty/StandardAssets/`, then `git rm` the rest of `Standard Assets` and `SampleScenes` once a GUID check shows nothing else uses them.
5. Remove ads, purchasing, analytics and package-manager-ui from `Packages/manifest.json`.
6. Check: every GUID referenced by the remaining `.unity`, `.prefab` and `.mat` files still resolves to a `.meta` file.

## Phase 2: Open in Unity 6000.3.11f1 - DONE
The first batch-mode run took about 80 s to import and exited 0. Assembly-CSharp compiled without changes, and the API updater had nothing to update. The only warning is CS0108 in `Tower.cs` (`name` hides `Object.name`). Unity added its default packages (including test-framework 1.6.0), `packages-lock.json`, new ProjectSettings assets, and folder .meta files for `ThirdParty`, and upgraded the texture .meta files.

1. Batch mode: `Unity.exe -batchmode -quit -accept-apiupdate -projectPath <repo> -logFile <log>` (6000.3.11f1 is at `C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe`).
2. Fix compile errors in `Assets/Scripts` and the kept Standard Assets scripts.

## Phase 3: Make it play - DONE
The user play-tested on 2026-12-12: camera and tower placement work.
The smoke test ([SceneSmokeTest.cs](../../Assets/Tests/PlayMode/SceneSmokeTest.cs), run with `bash tools/smoke-test.sh`) found one bug: `PlayerBase.Start` used `MainPanel.Instance` before `MainPanel.Start` had set it (the order of Start calls is not guaranteed). Fixed by setting `Instance` in `Awake` in MainPanel and GameManager. After the fix: 0 errors and 0 warnings in 30 s. Screenshots show no pink materials, Fire Tower particles working, units pathing, and the HUD HP dropping as units reach the castle. The custom shaders needed no changes. The old Input Manager is still active (`activeInputHandler: 0`).

1. Build Settings already lists only `hexGRidTest` (done in phase 1). Consider renaming it, for example to `Level_01`.
2. Write a batch-mode smoke test: open `hexGRidTest`, enter play mode for about 30 s, log every error or exception, and save screenshots to review.
3. Fix pink materials in custom shaders (`Assets/Shaders`). Stay on the Built-in Render Pipeline.
4. Keep the old Input Manager (Active Input Handling: Input Manager or Both).
5. User play-test: camera, tower placement, unit pathing, projectiles, castle HP display.

## Phase 4: Housekeeping - DONE
Switched meta files to Visible. Added [BuildScript.cs](../../Assets/Editor/BuildScript.cs) and `tools/build-windows.sh`. The first build failed because `HexGridEditor.cs` (editor-only code) was outside an `Editor` folder; it worked in 2018 only because nobody had built the player. Moved it to `Assets/Editor/` and removed unused `using UnityEditor;` lines from `DarkMatter.cs` and `Unit.cs`. The build now succeeds (37 s, 161 MB), and the player runs headless for 15 s with no errors.

1. Set meta files to Visible (currently `Hidden Meta Files`). Asset Serialization is already Force Text.
2. Do a Windows build to `Build/` and record the working build command in the master plan.
