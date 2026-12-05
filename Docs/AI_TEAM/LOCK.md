## Purpose
Single source for Unity execution ownership between LUNA and Claude.

## Hard Rule
ONE Unity Executor at a time. Multiple AI may reason/review, but only the holder may open Unity, edit project files, run AssetDatabase-sensitive operations, build, or execute runtime tests.

## Current Lock
- Holder: None — no Unity executor active.
- Status: RELEASED (QwenWork code-only pass complete: Quest dynamic-resolution governor + FFR API widening in `QuestRenderBootstrap.cs`; structure-reviewed, compile/PlayMode pending Unity).
- Domain: 2026-12-03 C# source only — `Assets/Scripts/AAA/Quality/QuestRenderBootstrap.cs`. No Scene/Prefab/asset/build-settings writes, no Unity launch, no build, no push. (See detailed record at end of file.)
- Started/ended: 2026-12-03.
- Preflight (record): no Unity/UnityPackageManager/blender running; 8.6 GB RAM free; previous Current Lock was `Holder: None — RELEASED`.
- Release condition met: no Scene or asset touched, no Unity process started. Owner next: open Unity, confirm 0 compile errors on `QuestRenderBootstrap.cs`, PlayMode, watch `[Quality]` logs for `dyn eyeScale` (governor active) and that FFR hits an API (else enable Fixed Foveated Rendering in Meta XR Configurator).
- (Prior pass 2026-11-08, now superseded: SOLO PRACTICE toggle entry point + read-only flag-material audit tool; compile-checked outside Unity with 0 errors.)
- Preflight (record): `tasklist` showed no Unity/UnityPackageManager/Unity.Hub/blender.exe (only an idle blender-mcp bridge); previous Current Lock was `Holder: None — RELEASED`.
- Plan/result: added the missing player-facing path to `TrySetGameMode` (previously zero callers, so the tested UNDO gate was unreachable) plus a runtime bootstrap for the tablet menu (it existed in no scene/prefab); added a read-only flag forensics menu to settle the "flag colours not visible" question inside Unity. Verified headlessly: `dotnet run -c Release -- undo 200` → U1–U11 + fuzz all PASS; standalone Roslyn compile of both files against the project's real Unity/URP/PoolPhysics assemblies → 0 errors.
- Release condition met: no Scene or asset touched, no Unity process started, Git working tree holds only the intended source + doc edits. Owner next: open Unity (import + compile), run `147VR/AAA/NeonVintage/WipRoom/5) Audit Flag Materials (Read-Only)`, review `Logs/WipRoom_Flag_Texture_Audit.txt`, then PlayMode 5/5 and the practice-toggle/UNDO smoke test.

## Before Taking the Lock
0. **GATE SYSTEM (บังคับ):** อ่าน `Docs/AI_TEAM/147VR_GATE.md`. Push ต้องผ่าน G4 = peer-AI/counsel approve + Quest build green + headless verify — ผู้เขียนอนุมัติตัวเองไม่ได้
0b. **ANTI-FREEZE (MANDATORY, all agents):** do NOT enter GUI PlayMode on the full WipRoom — it crashes RAM <1GB and forced hard resets (2026-12-05). Verify via batchmode compile gate + batchmode `-executeMethod` headless probe + `dotnet run -- rules` + EditMode `-runTests` instead. Full rules: root `AGENTS.md` → "UNITY VERIFICATION WITHOUT FREEZING".
1. Read this file.
2. Read `147VR_AI_WORK_PROTOCOL.md`.
3. Read `147VR_CURRENT_STATE.md`.
4. Confirm no Unity/Unity Hub execution is active that could conflict.
5. Write the intended task and ownership here.

## Shared-Zone Rule
Scene setup, prefabs, rendering settings, build settings, and other shared files require the lock even if the change appears cosmetic.

## Handoff
The current holder must record changed files, verification, blockers, and next action before releasing the lock.

## Emergency Rule
If the holder becomes unreachable, do not assume the lock is stale. Inspect actual processes and state, then record a takeover with evidence before editing.

## Takeover 2026-10-10 (compile-gate verification)
- Holder: QwenWork agent (acting on project owner Mon's explicit authorization to run the UPM/batch proof).
- Prior holder LUNA lock left ACTIVE from 2026-09-08; owner authorized takeover to continue after a machine freeze/reboot.
- Evidence at takeover (2026-10-10 ~06:40 Europe/Rome): `Get-Process` found NO `Unity` and NO `UnityPackageManager` process running; no `Library/EditorInstance.json` present. No conflicting live Unity session.
- Intended task: run `Docs\Tools\Unity_Batch_Safe.ps1` in COMPILE-GATE mode (no `-executeMethod`, no `-runTests`) to obtain real evidence that UPM IPC connects and Unity batch exits 0.
- Scope boundary: tooling/verification only. No Physics Authority, no M5 code, no scene/prefab edits. If the bare open triggers asset import, that is Unity's own refresh only.
- Release condition: QwenWork records the run result (UPM connect / exit code / compile signature) in this file and to the current-state doc, then marks RELEASED.

## Takeover outcome 2026-10-10 — RELEASED
- Compile-gate result: UPM IPC **CONNECTED in 0.7s** on 4f1 (license OK, 86 packages registered, no "Received undefined"). The historical "Could not connect to IPC after 30s" blocker is **resolved** via the correct launcher `Docs\Tools\Unity_Batch_Safe.ps1` (sanitized PATH + full env incl. ALLUSERSPROFILE). Launcher drift already consolidated (`Tools\Launch_147VR_Safe.ps1` is `.DEPRECATED`).
- The run did NOT reach a clean exit-0 verdict: the machine **hard-froze and was power-cycled twice** (owner). Root cause identified = **RAM exhaustion** (16GB, only ~4.5GB free at idle with Blender+Chrome+QwenWork open). NOT Defender (`C:\Users\mongo` already AV-excluded), NOT HDD (C: is a 512GB SSD), pagefile is system-managed.
- Owner decision this session: **canonical editor = Unity 6000.4.4f1** (pinned in ProjectVersion.txt). Stop opening with 12f1 — it wipes/rebuilds `Library/Bee` (full recompile) every switch.
- Owner-approved cleanup: 5 redundant `Library_*` backups + `%TMP%` + `New Unity Project` moved to **Recycle Bin** (not permanently deleted; empty bin to reclaim space).
- **Lock now RELEASED.** No Unity/UnityPackageManager running. Next Unity batch attempt: close Blender/Chrome first, single instance; expect a one-time full rebuild, then fast incremental opens.

## Takeover 2026-10-11 (HDRI atmosphere staging — visual only)
- Holder: QwenWork agent (acting on owner Mon's explicit request to add switchable warm-club HDRI atmospheres for 147-VR).
- Prior state: lock was RELEASED (2026-10-10). Verified `tasklist` shows NO Unity / UnityPackageManager / Blender process at takeover.
- Intended task: stage 3 CC0 Poly Haven HDRI atmospheres (warm_bar, warm_reception_dinner, country_club @2k) into `Assets/AAA/ImportedSnooker/Venue/Skybox/Atmospheres/`, plus a runtime `AtmosphereSkyboxSwitcher.cs` and an editor `147VR_AtmosphereSkybox.cs` (MenuItem-only, mirrors existing `147VR_Skybox.cs`) to build `Skybox/Panoramic` materials and preview each atmosphere.
- Scope boundary: ADDITIVE + VISUAL ONLY. No scene/prefab edits, no physics/collider/transform changes, no Unity opened by the agent, no build. `RenderSettings.skybox` is only touched when the OWNER clicks a menu item in Unity (owner becomes executor at that point).
- Release condition: agent finishes staging files and marks RELEASED; owner performs the Unity menu click + on-device (Quest) visual/perf check.

### Release 2026-10-11 — RELEASED
- Agent staged files only; Unity was NEVER opened by the agent. No scene/prefab/physics/build changes.
- Changed/added files (all additive):
  - `Assets/AAA/ImportedSnooker/Venue/Skybox/Atmospheres/Atmos_WarmBar_2k.hdr`
  - `Assets/AAA/ImportedSnooker/Venue/Skybox/Atmospheres/Atmos_ReceptionDinner_2k.hdr`
  - `Assets/AAA/ImportedSnooker/Venue/Skybox/Atmospheres/Atmos_CountryClub_2k.hdr`  (all 2048x1024 Radiance, CC0 Poly Haven)
  - `Assets/Scripts/AtmosphereSkyboxSwitcher.cs` (runtime, Assembly-CSharp)
  - `Assets/Editor/147VR_AtmosphereSkybox.cs` (MenuItem-only, Assembly-CSharp-Editor)
- Owner next actions (owner becomes executor when clicking): open Unity 6000.4.4f1 (single instance) → menu `147VR/Art/Atmosphere/Build Skybox Materials` → optionally `Add Switcher GameObject (auto-wire materials)` → wire UI buttons to `SetAtmosphere(i)` → verify on Quest (memory/perf) before adopting.
- Lock now RELEASED.

## Takeover 2026-10-11 (scene cleanup — Recycle Bin, non-destructive)
- Holder: QwenWork agent (on owner Mon's explicit instruction: keep only the certified/golden + still-in-use scenes, move the rest to the Recycle Bin).
- Prior state: lock was RELEASED. Unity verified NOT running.
- KEEP (certified/golden + active): `147VR_MainScene.unity`, `147VR_MainScene_V008_TEST.unity`, `147VR_MainScene_V008_CLEAN_TEST.unity`, `147VR_MainScene_ART_V006.unity`, `PoolTable_8Ball.unity`, `PoolTable_9Ball.unity`.
- MOVE TO RECYCLE BIN (7 scenes + their .meta): `147VR_MainScene_PRE_V008.unity`, `SampleScene.unity`, `SampleScene_PRE_M7_4_CLEAN_MAIN_20260903.unity`, `SampleScene_PRE_M7_4_SCENE_CLEANUP_20260902.unity`, `SampleScene_PRE_M7_4_TABLE_SWAP_20260902.unity`, `SampleScene_PRE_M7_4_V004_REPLACEMENT_20260903.unity`, `SampleScene_PRE_V004_REPLACEMENT_20260903_045322.unity`.
- Also: remove the now-deleted `SampleScene.unity` entry from `ProjectSettings/EditorBuildSettings.asset` (was build index 1) to avoid a missing-scene reference.
- Scope boundary: Recycle Bin only (recoverable); `.bak` / `precert_*.bak` files untouched; no edits to any KEPT scene; no physics/authority change; Unity NOT opened by agent.
- Release condition: agent records the moved-file list + verification, marks RELEASED.

### Release 2026-10-11 (scene cleanup) — RELEASED
- Executed via PowerShell `SendToRecycleBin` (recoverable). Moved to Recycle Bin: `147VR_MainScene_PRE_V008.unity`, `SampleScene.unity`, and the 5 `SampleScene_PRE_M7_4_*` / `SampleScene_PRE_V004_*` snapshot scenes — each `.unity` + its `.unity.meta` (14 files total). All verified gone from `Assets/Scenes`.
- `ProjectSettings/EditorBuildSettings.asset` trimmed 4 → 3 scenes (removed deleted `SampleScene`); build order now: `147VR_MainScene` (0), `PoolTable_8Ball` (1), `PoolTable_9Ball` (2).
- Verified remaining scenes in `Assets/Scenes`: `147VR_MainScene.unity`, `147VR_MainScene_ART_V006.unity`, `147VR_MainScene_V008_TEST.unity`, `147VR_MainScene_V008_CLEAN_TEST.unity`, `PoolTable_8Ball.unity`, `PoolTable_9Ball.unity`. `.bak`/`precert_*.bak` untouched.
- No KEPT scene opened/edited; no physics/authority change; Unity NOT opened by agent. Owner: open Unity once so AssetDatabase refreshes (drops deleted .meta) and re-check Build Settings.
- Lock now RELEASED.

## Takeover 2026-10-11 (procedural cue tool — additive editor script)
- Holder: QwenWork agent (owner Mon requested a procedural cue for 147-VR; start = code-generated cue mesh).
- Prior state: lock RELEASED; Unity verified NOT running.
- Intended task: ADD an Editor-only tool `Assets/Editor/147VR_ProceduralCue.cs` (MenuItem `147VR/Art/Cue/Generate Procedural Cue (mesh)`) that builds a surface-of-revolution cue mesh and saves it to `Assets/AAA/ProceduralCue/ProceduralCue.asset`. Original generated geometry (no third-party assets). No scene/physics edits.
- Scope: additive, editor tool only. OWNER clicks the menu in Unity to generate (agent does not open Unity).
- Release condition: agent records the added file and marks RELEASED; owner runs the menu + reviews.

### Release 2026-10-11 (procedural cue tool) — RELEASED
- Added file: `Assets/Editor/147VR_ProceduralCue.cs` (editor-only, MenuItem `147VR/Art/Cue/Generate Procedural Cue (mesh)`). Original generated geometry; no third-party assets; no scene/physics edits.
- Agent did NOT open Unity. Owner next: open Unity 6000.4.4f1 → menu `147VR/Art/Cue/Generate Procedural Cue (mesh)` → creates `Assets/AAA/ProceduralCue/ProceduralCue.asset` + a `ProceduralCue` GameObject (URP Lit). Review the cue, then proceed to the procedural-wood shader step.
- Lock now RELEASED.

## Takeover 2026-10-11 (procedural wood shader + cue material presets — additive)
- Holder: QwenWork agent (owner Mon requested procedural wood shader, several styles, applied to the cue).
- Prior state: lock RELEASED; Unity NOT running.
- Intended task: ADD `Assets/AAA/ProceduralCue/CueProceduralWood.shader` (URP HLSL, fBm wood grain + varnish/clearcoat + fresnel, section-colored by UV.y) + `Assets/Editor/147VR_CueMaterials.cs` (MenuItem to create several preset materials: Ash/Maple/Rosewood/Ebony/Bubinga). All original, additive; no scene/physics edits.
- Scope: additive assets/editor only; OWNER runs the menu in Unity to create/assign materials (agent does not open Unity).
- Release condition: agent records added files and marks RELEASED.

### Release 2026-10-11 (procedural wood shader + presets) — RELEASED
- Added files: `Assets/AAA/ProceduralCue/CueProceduralWood.shader` (URP HLSL procedural wood) + `Assets/Editor/147VR_CueMaterials.cs` (MenuItem `147VR/Art/Cue/Create Cue Material Presets`). All original; no scene/physics edits; Unity NOT opened by agent.
- Owner next: open Unity → (1) `147VR/Art/Cue/Generate Procedural Cue (mesh)`, (2) `147VR/Art/Cue/Create Cue Material Presets` → drag a preset (Ash/Maple/Rosewood/Ebony/Bubinga) onto the cue. If the shader shows a compile error, paste it to the agent to fix.
- Lock now RELEASED.

## Takeover+Release 2026-10-12 (Safe Mode emergency — pre-existing compile error) — RELEASED
- Owner opened Unity → SAFE MODE. Reported errors were in the PRE-EXISTING `Assets/Editor/147VR_LODAudio_Tools.cs` (missing `using UnityEngine.Audio;` → CS0246/CS0103 on `AudioMixer`), NOT the agent's cue/atmosphere scripts (those compiled clean).
- Fix (agent): added `using UnityEngine.Audio;` and removed a call to the non-existent `AudioMixer.CreateAsset(...)` (replaced with a manual-create guidance log; SFX import-settings logic unchanged).
- Owner: let Unity recompile and click "Exit Safe Mode". If any other errors remain, paste them to the agent.
- Lock RELEASED (emergency compile fix only; no scene/physics changes).

## Takeover+Release 2026-10-12 (cue skins + physics seed — additive / non-destructive) — RELEASED
- Added files (all additive; no live scene/physics/golden modified):
  - `Assets/Scripts/CueSkinSelector.cs` (runtime, VISUAL-only player cue-skin switcher).
  - `Assets/Editor/147VR_CuePrefabs.cs` (MenuItem builds one cue prefab per material preset from the generated mesh).
  - `Assets/Editor/147VR_CueMaterials.cs` (added 6th preset Cue_Padauk_Sunset → 6 styles total).
  - `Assets/AAA/Physics/PhysicMaterial_seed.json` (reference data: competitor PhysicMaterial/Rigidbody values + WPBSA + a candidate CushionProfile).
  - `Assets/Editor/147VR_PhysicsSeedProfile.cs` (MenuItem creates a SEPARATE candidate `CushionProfile_SEED.asset` from the seed — does NOT touch the live/certified table).
- Deliberately did NOT build a parallel GOLDEN pipeline — the project already has `PhysicsGoldenRegressionRunner` + `PhysicsGoldenEvaluator` (RegressionTolerancePercent). Seed is a candidate to A/B via the existing golden, per the single-physics-authority rule.
- Owner: after exiting Safe Mode, run the cue menus (mesh → materials → prefabs) and optionally the physics-seed menu, then validate any cushion change with the EXISTING golden runner.
- Lock RELEASED.

## Takeover+Release 2026-10-12 (cue selection UI + skip-CPU2IL decision) — RELEASED
- Added `Assets/Scripts/CueSkinSelectorUI.cs` (runtime: auto-builds one UI button per cue skin, wired to CueSkinSelector). Added `GetSkin(int)` accessor to `CueSkinSelector.cs`. Both additive, visual-only; no physics/scene changes.
- DECISION: NOT running Cpp2IL spin/throw dump — 147VR's existing GOLDEN already certifies spin (M2.2 Follow / M2.3 Draw / M2.4 English / M3 Cushion spinTransfer). Importing a competitor's opaque constants would be noise, not signal. Seed JSON left as passive reference (not applied).
- Lock RELEASED.

## Takeover+Release 2026-10-12 (table art polish — frame wood material + DARC light lift) — RELEASED
- Edited `Assets/AAA/ProceduralCue/CueProceduralWood.shader`: added `_UseSections` toggle (0=plain wood for frame/furniture, 1=cue sections).
- Added `Assets/Editor/147VR_TableArt_Tools.cs`: MenuItems `147VR/Art/Table/Apply Varnished Wood to TABLE FRAME` (creates `Materials/V008/M_TableFrame_Wood.mat`, _UseSections=0, mahogany) and `.../Move DARC Lights Above Table` (repositions DARC_Key/Fill/RimL/RimR above TABLE SURFACE).
- These are VISUAL scene edits the OWNER runs via menu (agent did not open Unity); no physics/golden changes. Verified v008 table import complete (~58 parts, all 6 pockets' throat/net/lining/brass present).
- Lock RELEASED.

## Takeover+Release 2026-10-12 (club dressing — CC0 props + additive layout tool) — RELEASED
- Copied 8 CC0 Poly Haven props (FBX+textures) into `Assets/AAA/ClubProps/` (Chandelier_01, Sofa_01, ArmChair_01, CoffeeTable_01, bar_chair_round_01, Shelf_01, calathea_orbifolia_01, bronze_ray_statue). CC0 = ship-safe.
- Added `Assets/Editor/147VR_ClubDressing.cs` (MenuItem `147VR/Art/Club/Place CC0 Props Around Table (additive)`) — instantiates props under a "ClubDressing" parent around the table in a multiplayer layout. Additive/non-destructive (delete ClubDressing to undo). No physics/scene-structure changes.
- Owner: open Unity (imports the FBX), run the menu, review placement, iterate. Full furnished room + Quest LOD/baked-light is a multi-session effort; concept renders are aspirational, not pixel-guaranteed.
- Lock RELEASED.

## Takeover+Release 2026-10-12 (clean club scene tool — non-destructive) — RELEASED
- Added `Assets/Editor/147VR_ClubSceneSetup.cs` (MenuItem `147VR/Art/Club/Create Clean Club Scene`): duplicates the current scene to `Assets/Scenes/147VR_ClubRoom.unity` and strips venue roots (147VR_VENUE*, Crowd_BB*, Ceil_BB*, ClubDressing), keeping table+physics+XR rig+lights. Original scene file untouched.
- Also fixed a compile collision in `147VR_ClubDressing.cs` (renamed method `Place()`→`PlaceProps()` to avoid CS0102 with the `Place` struct).
- Lock RELEASED.

## Takeover+Release 2026-10-12 (club lighting setup tool) — RELEASED
- Added `Assets/Editor/147VR_ClubLighting.cs` (MenuItem `147VR/Art/Club/Setup Club Lighting`): assigns warm_bar HDRI as `Skybox/Panoramic` skybox + `DynamicGI.UpdateEnvironment()`, adds a `Club_TableLight` spotlight above TABLE SURFACE, creates `Assets/Settings/ClubVolumeProfile.asset` (ACES + Bloom + ColorAdjustments + Vignette, persisted via AddObjectToAsset) bound to a global Volume, and brightens `Table_Mahogany` material assets (`_BaseColor`/`_Smoothness`).
- Additive/editor-only; owner runs the menu; no physics/golden changes. Original scenes untouched.
- Lock RELEASED.

## Takeover+Release 2026-10-13 (club room v1 shell + Vintage props into Assets) — RELEASED
- Copied Miracle Pool "vintage" environment meshes+textures (27 OBJ + 13 PNG, from UnityPy bundle export) into `Assets/AAA/ClubProps/MiraclePool_vintage/`. (Note: OBJ+loose textures — materials not auto-linked; proper glTF export via AssetRipper is the follow-up for full materials.)
- Added `Assets/Editor/147VR_ClubRoomBuild.cs` (MenuItem `147VR/Art/Club/Build Club Room Shell (v1)`): clears leftover venue/ClubDressing roots (KEEPS table visual + physics + XR rig + lights), builds a floor + 4 walls + a low center dais around the table with walnut/parquet colors.
- Additive/editor-only; owner runs the menu; no physics/golden changes. Table+physics left in place (not delete/re-add — avoids breaking certified physics alignment).
- Lock RELEASED.

## Takeover+Release 2026-10-13 (club room consolidated to one-click) — RELEASED
- Rewrote `Assets/Editor/147VR_ClubRoomBuild.cs` into a single menu `147VR/Art/Club/★ Build Full Club Room (one-click)`: idempotently clears prior generated + venue roots (keeps table+physics+rig), turns OFF HDRI background (skybox=null + flat warm ambient), builds floor/walls/CEILING/dais, adds chandelier + warm point light, and places CC0 props. Owner runs ONE menu instead of several. Additive; no physics changes.
- Lock RELEASED.

## Takeover+Release 2026-10-13 (WPBSA table prefab from Unlimited Snooker) — RELEASED
- Created cleaned texture `0108_CushionBorderLogo_CLEAN.png` (solid wood, "snooker UNLIMITED" logo removed).
- Copied Unlimited Snooker meshes+textures into `Assets/AAA/TableSkins/US/{meshes,textures}` (Unity imports OBJ on refresh).
- Added `Assets/Editor/147VR_USPrefabTool.cs` (MenuItem `147VR/Art/Cue/Build WPBSA Table Prefab (from Unlimited Snooker)`): assembles table meshes excluding Slate/TableBase + UI, scales ball to 52.5mm (WPBSA), plain green-cloth/wood/logo-free-border materials, saves `Assets/AAA/TableSkins/US_Table_WPBSA.prefab` (reusable skin). Additive/editor-only; no physics/golden changes.
- Lock RELEASED.

## Takeover+Release 2026-10-13 (vintage room import tool) — RELEASED
- Copied Miracle Pool vintage room meshes+textures (26 OBJ + 13 PNG) into `Assets/AAA/ClubVenue/MiraclePool_vintage/`.
- Added `Assets/Editor/147VR_VintageRoomImport.cs` (MenuItem `147VR/Art/Club/Import Vintage Room (Miracle Pool, scaled)`): assembles the room from OBJ meshes, heuristic texture→material linking by name, scales longest side to ~13 m, drops to floor, saves `VintageRoom_Scaled.prefab`. Heuristic materials + uniform scale are a first pass; positions mostly baked in meshes (layout.json was empty). Additive/editor-only; no physics changes.
- Lock RELEASED.

## Takeover+Release 2026-10-13 (city-night HDRI + bar + bigger room + club placement tool) — RELEASED
- Downloaded CC0 `cobblestone_street_night` (2k) → `Assets/AAA/ImportedSnooker/Venue/Skybox/Atmospheres/Atmos_CityNight_2k.hdr` (replaces pub HDRI seen through windows).
- Copied Bowlliards2 bar meshes+textures → `Assets/AAA/ClubVenue/Bowlliards2_bar/`.
- Enlarged `147VR_VintageRoomImport` target to 18 m.
- Added `Assets/Editor/147VR_ClubPlace.cs` (MenuItem `147VR/Art/Club/Place Tables + Bar + CityNight Skybox`): sets city-night skybox, places VintageRoom + US_Table_WPBSA (rotated 90°) + 2 pool table prefabs + bar group. Additive/editor-only; positions are starting points to nudge.
- Lock RELEASED.


## Takeover 2026-11-05 (owner-approved scene de-duplication) — ACTIVE
- Holder: LUNA (same executor named by the current lock); owner explicitly approved moving obsolete 147VR Unity scenes to the Recycle Bin.
- Preflight: no Unity.exe, UnityPackageManager.exe, Blender process, or Blender MCP listener on TCP 9876 was found. The Unity checkout is on `integration/008-m53` at `f6a746d5`; working tree contains extensive pre-existing modifications/untracked work and MUST NOT be reset, staged, or committed as part of this cleanup.
- Current audit evidence (2026-11-05 `S2_IMPORT_AUDIT_20261105.md`): `147VR_MainScene.unity` remains the canonical Build Settings scene with V008/physics references; preserve it. `147VR_MainScene_V008_TEST.unity` is modified in the working tree; `147VR_ClubRoom.unity` is untracked and references retained table assets. Owner's prior approval is applied only to reversible Recycle Bin moves; no permanent deletion.
- Planned scope: move only `Assets/Scenes/147VR_MainScene_V008_TEST.unity` + `.meta` and `Assets/Scenes/147VR_ClubRoom.unity` + `.meta` to Recycle Bin; keep `147VR_MainScene.unity`, `PoolTable_8Ball.unity`, and `PoolTable_9Ball.unity`. Do not alter Build Settings. Preserve all .bak, Blender asset/source files, and the user's authoritative Blender room file.
- Release condition: record exact moved files and verify canonical main scene/build entries remain intact; update project state handoff and mark RELEASED.

### Release 2026-11-05 â€” owner-approved scene de-duplication
- Moved to Recycle Bin (recoverable): Assets/Scenes/147VR_MainScene_V008_TEST.unity + .meta; Assets/Scenes/147VR_ClubRoom.unity + .meta.
- Preserved canonical Assets/Scenes/147VR_MainScene.unity because the current S2 audit confirms active V008/physics references and Build Settings index 0. Preserved PoolTable_8Ball.unity and PoolTable_9Ball.unity; no Build Settings change.
- No Unity/Blender GUI was opened; no compile/PlayMode test; no Git staging/reset/commit. Existing dirty working tree preserved.
- Blender main room file and .blend1 backup preserved; Blender MCP port 9876 had no listener.
- Lock RELEASED. Next task: resume S2 integration QA from S2_IMPORT_AUDIT_20261105.md under a new recorded lock.

### Supplemental 2026-11-05 — Blender legacy-scene cleanup (file-level, reversible)
- Recycle Bin verified 14 old 147VR/Crucible full-room/blockout .blend files; authoritative room .blend, .blend1 backup, and extracted table asset preserved.
- No Blender GUI/MCP session or scene-content edit. Unity lock remains RELEASED.

### Release 2026-11-05 - Unity Integration QA
- Unity 6000.4.4f1 batch compile completed with UPM IPC connected and zero C# compiler errors. Existing non-blocking warnings were recorded in INTEGRATION_QA_20261105.md.
- Canonical MainScene V008 references were rewired to 147VR_Table_V008_OPT_VISUAL; inactive legacy prefab and unused disabled Bed_Collider marker removed after reference checks. Pre-edit scene backup is in Docs/AI_TEAM/UnityLogs/Backups.
- Targeted PlayMode test V008_MainScene_SerializedWiring_IsValid passed 1/1. Runtime systems remain disabled under Quest Setup and active ball bodies are zero; full shot/rail/pocket regression is blocked pending activation and ball-spawn work.
- Temporary QA editor scripts removed. Durable PlayMode test and QA evidence retained. Unity and UnityPackageManager are no longer running.
- Unity_Safe_Batch_Launch.ps1 restored exactly from HEAD. No Git reset, checkout, stash, stage, or commit. Lock RELEASED.


### Release 2026-11-05 (integration consolidation) — RELEASED
- Holder: OpenCode (GLM agent) under owner authorization "merge the import branch, verify in Unity, start S3". Preflight was recorded in the take-over block above.
- Completed: import-wip housekeeping on the wip repo (d9a63d6 workspace import + 41a0dcb LOCK RELEASED); canonical tidy chain bd009051 → 0be382eb → 1d18afb3 → aa2aa6da; merge-by-content 00811f3e (76 files, +7677/−554); API-drift fix-up 3ba69a9f (Fix A: canonical restores of SnookerScoreManager, SnookerTurnManager, SnookerPhysicsSetup, TableSurfaceProfile, TableSurfaceController; Fix B: import of 147VRMaterialPass, PhysicsAuthorityPreflight, 147VRMainSceneEnv + canonical-M5 SnookerShotTracker with an additive wip merge — snookerRulesEnabled, pool bypass branch, simulator-aware cue-on-table check; SnookerBallTracker kept the combined wip-binding + canonical-guard form).
- Verification: headless .NET battery 10/10 green (validate/eventval/nineball 150/save 300/undo 500/props 400/jartest/touchtest + both golden baselines; dotnet build 0 warning/0 error). Unity compile gate #3 PASSED: "script compilation time: 214.07s", zero "error CS", fresh Assembly-CSharp.dll 14:16:25 / Assembly-CSharp-Editor.dll 14:16:46.
- PlayMode: two headless `-runTests` attempts stalled on this machine (25/15 min; Bee/Tundra rebuild + 538s domain reload) — classified machine-level BLOCKED, with committed SUMMARY evidence. Per AGENTS.md the PlayMode V008 regression must be run by the OWNER via ToolRunner (Logs/editor_cmd.txt) inside an owner-opened Unity GUI; the launcher (Unity_Safe_Batch_Launch.ps1) was fixed (−`-automated`, +`-RunTests/-TestPlatform/-TestResultsFile`) and committed. The pre-merge V008 1/1 evidence remains the last recorded pass.
- S3 audio: 13 clips + metas moved GUID-preserving into Assets/Resources/Audio/SFX so PoolPhysicsAudioHapticsBridge's Resources.Load fallback resolves; bridge gained 8 optional stinger clips + minimal public API; two editor tools retargeted. C# edits will be compiled by the owner's next Unity session; no scene was opened or edited by the agent.
- T28 ink-sign: fix verified already present in EventSimulator.cs L256 (MathF.Max(0f, vn)) + green regression — docs only.
- Docs updated: 147VR_CURRENT_STATE.md, 147VR_PROJECT_MEMORY.md, S2_IMPORT_AUDIT_20261105.md (Addendum 2), LOCK.md (this release).
- Owner items left open: ToolRunner PlayMode V008 re-run; push-to-origin decision (work is local-only); the duplicate venue-set choice (Assets/AAA/ClubVenue vs ClubProps vs MiraclePool_vintage).
- No golden/truth values changed, no scenes edited by the agent, no Unity GUI opened by the agent (headless gates only), Unity and UnityPackageManager are not running. Lock RELEASED.

## Takeover 2026-11-05 (post-hard-reset compile gate re-run)
- Holder: OpenCode (GLM agent), new session after the machine was hard reset by the owner. Prior session ("merge the import branch...") was killed mid-run with the reset and is unreachable.
- Emergency Rule applied: actual process inspection at takeover (Get-Process) showed NO Unity, UnityPackageManager, Blender, or Unity.Hub process; no live Unity session could conflict. Stale `Library/EditorInstance.json` left by the killed Consolidation2 instance (pid 10984) was verified process-less and removed before launch.
- Snooker-vr-pro skill consulted (project rules); script `Unity_Safe_Batch_Launch.ps1` read in full before running (read-before-run rule).
- Intended task: compile-gate #4 on the post-merge state (HEAD 3ba69a9f) to confirm the reset killed nothing under the hood — plain `-batchmode -nographics -quit`, no executeMethod, no runTests, TimeoutSec 900, LogName `ConsolidationCompile4_PostReset`.
- Scope boundary: verification only. No scene/prefab/physics edits, no Git branch ops. Evidence dates back only to the 14:16 gate-#3 commit; note the 15:43 killed run left assemblies at 15:43:36 (partial import of the same committed sources).
- Release condition: record gate result SUMMARY in UnityLogs, update this file, mark RELEASED. PlayMode regression via ToolRunner/owner-opened Unity remains the next step after this gate.

### Release 2026-11-05 (post-hard-reset compile gate #4) — RELEASED
- Result: COMPILE GATE PASSED, clean self-exit. Evidence `Docs/AI_TEAM/UnityLogs/ConsolidationCompile4_PostReset_20261105_165256_SUMMARY.txt` (log gitignored by policy): Unity EXITED code=0 ("Exiting batchmode successfully now!" + return code 0 at end of log), UPM IPC connected, 0 "error CS" occurrences.
- Compile evidence: `[ScriptCompilation] Requested script compilation` at L256, "script compilation time: 22.772341s" at L4946 (fast incremental, warm Library), fresh Assembly-CSharp.dll / Assembly-CSharp-Editor.dll at 16:53:31 (replacing the 15:43:36 partial-import stamps left by the killed run).
- This also retro-validates the removed `-automated` change: the launcher finished cleanly instead of the UnityAutoQuitter hang pattern seen in ConsolidationCompile3/Consolidation(2).
- Machine state after reset was verified in takeover preflight: no conflicting processes, RAM 11.97/15.44 GB free.
- Changed/committed files: Docs/AI_TEAM/LOCK.md (takeover + release), UnityLogs Summary (log file gitignored by .gitignore:24).
- Blockers/next action: post-merge canonical PlayMode regression evidence still missing (headless -runTests non-viable on this machine, 2/2 stalls). Next: run V008MainScenePlayModeTests through ToolRunner (Logs/editor_cmd.txt) inside an owner-opened Unity 6000.4.4f1 session, then update 147VR_CURRENT_STATE.md and release lock.
- Lock now RELEASED.

## Handoff queued 2026-11-06 (owner Unity session - PlayMode regression runbook)
- Owner-approved plan (2026-11-05/06 session chain): the remaining post-merge PlayMode regression is delivered by the OWNER opening Unity (single instance 6000.4.4f1) and running `V008MainScenePlayModeTests` from the built-in Test Runner (Window > General > Test Runner, PlayMode tab, filter `V008MainScenePlayModeTests`). No new editor code is added for this run (zero compile risk; ToolRunner has no test command and headless -runTests is non-viable on this machine, 2/2 stalls - see Consolidation/(2) summaries).
- Evidence chain goal: parse the test outcome from Unity's Editor.log (precedent: V008ProgrammaticPlayMode log recorded `[TestRunnerTools] Test Started`), then write SUMMARY + update 147VR_CURRENT_STATE.md to close the consolidation chain.
- Machine state when queued: working tree clean at b57d6dfc (S3 audio committed by the QwenWork consolidation session b57d6dfc + handoff docs 1792f9b3); S3 code compiled clean in gate #4 (all three files written 16:50, assemblies rebuilt 16:53:31, 0 "error CS"). Push to origin of the 10-commit consolidation chain queued; LFS upload in progress at handoff time.
- Owner holds the executor role while Unity is open; no AI session edits project files during that session.

## Takeover 2026-11-07 — Phase 2 NeonVintage safe staging (owner-approved)
- Holder: GPT-6 remote execution session, temporary and narrowly scoped under the owner's explicit approval: Scene=copy; Git=preserve; import assets=yes. This does not change the long-term LUNA/Physics Authority role.
- Previous handoff said the owner held execution while Unity was open. Live preflight on 2026-11-07 found NO Unity.exe, UnityPackageManager.exe, UnityHub.exe, or Blender.exe process; therefore no live owner Editor session conflicts with this takeover.
- Preflight: canonical checkout integration/008-m53, HEAD 50c3e74a61d50680d69279176f4ecf2032613e84, ahead of origin by 5 commits. Working tree has 712 status rows: 602 untracked, 64 modified, 46 deleted. All are preserved; no reset/clean/stash/checkout/stage/commit/push is authorized.
- Memory preflight: 5.5 GB free / 15.44 GB total. This is borderline for Unity on this machine; do not launch Unity Batchmode or open a second GUI session in this takeover. Follow AGENTS.md: scene changes must be exposed as owner-clicked Editor MenuItems, with rendered preview reviewed by owner.
- Source scene finding: working-tree Assets/Scenes/147VR_MainScene.unity has 122 GameObjects, but the canonical table/Quest setup are archived under inactive WipRoom_Old_Backup. The last committed HEAD version has 109 GameObjects and active 147VR_Table_V008_OPT_VISUAL, with Quest Setup intentionally inactive. Phase 2 working copy must therefore be based on the exact HEAD scene snapshot, not the heavily modified working-tree scene; both original files remain untouched.
- Asset source: manifest.json/manifest_flat.json list 32 FBX exports, 280 materials, 161 textures, 211 light records. FBX list includes alternative per-collection exports (30 files) plus aggregate Static_Baked.fbx (653 objects / 76,874 tris) and Dynamic.fbx (59 objects / 9,568 tris). Never place aggregate and per-collection exports together; this would duplicate geometry. Total aggregate geometry is 86,442 triangles, below the project's 350k visible-triangle budget, but draw calls and actual Quest performance remain NOT MEASURED.
- Scope: create a separate AAA working scene copy from committed HEAD; prepare a safe, additive owner-click staging menu for aggregate static/dynamic FBX only; no Build Settings changes; no writes to the original MainScene; no Physics Authority, collider, Rigidbody, table-root, XR binding, tag, layer, or gameplay edits. Do not invoke legacy destructive Place In Scene path.
- Release condition: working copy and fresh GUID verified; safe editor menu syntax-reviewed; owner opens the working copy and clicks the menu; owner reviews rendered preview before any save/production adoption. Unity remains closed by this agent.


### Release 2026-11-07 — Phase 2 file preparation complete; owner GUI handoff
- Created and verified the separate working copy from committed HEAD; unique scene GUID confirmed, original dirty MainScene hash unchanged, and Build Settings does not reference the working copy.
- Added the additive NeonVintageSafeStager Editor menus and disabled the legacy destructive placement and incomplete PostProcess menu paths. Importer source backup and the phase handoff report are recorded.
- Asset integrity check: 32/32 FBX present, 161/161 referenced textures present, 280/280 material files present, 0 duplicate GUIDs across 2,407 meta files.
- No Unity/UPM/UnityHub/Blender process was launched. New Editor code is NOT yet compiled by Unity; no FBX was staged, no PostProcess asset was created, no Scene was saved, and no rendered preview was claimed.
- Docs updated: Docs/147VR_CURRENT_STATE.md, Docs/147VR_PROJECT_MEMORY.md, and Docs/AI_TEAM/PHASE2_NEONVINTAGE_SAFE_STAGING_20261107.md.
- Git was not staged, committed, pushed, reset, cleaned, or stashed. The original MainScene and existing dirty/untracked work remain preserved.
- Lock now RELEASED. When the owner opens Unity, the owner holds the single-executor lock; no AI session may perform Unity-sensitive edits until the owner closes Unity and releases the lock.
- Owner next: confirm free RAM remains >6 GB; open one Unity 6000.4.4f1 instance; open the AAA working copy; run the Safe menus in the handoff report order; inspect Console and rendered preview; save only after visual and Physics Boundary review.

- Final handoff preflight after file preparation: no Unity/UPM/UnityHub/Blender processes; free RAM 6.38 GB / 15.44 GB. Owner may now open one Unity 6000.4.4f1 instance, provided free RAM remains above 6 GB.


## Takeover 2026-11-08 — Phase 2 asset preparation only
- Holder: GPT-6 via Remote Desktop Commander, under the owner's request to resume Phase 2 and complete the NeonVintage work quickly.
- Scope: compile Editor scripts and run the owner-approved asset-only preparation operation (FBX/texture import settings + generated URP materials). No Scene staging or saving, no Build Settings, no Physics Authority, no XR/gameplay edits, and no Git operations.
- Preflight: no Unity/UPM/UnityHub/Blender process; 9.6 GB free RAM / 15.44 GB; Library exists and is 5.76 GB; pinned Unity 6000.4.4f1. Manifest validated with Python UTF-8: 32/32 FBX and 161/161 textures present.
- ToolRunner queue contains only `aaa-prepare-assets`. Its current implementation opens canonical MainScene in batch memory if needed, but this command only configures importers/builds materials; it does not edit or save the Scene. Original MainScene and working copy hashes are to be rechecked after execution.
- Release condition: confirm Unity exit, UPM/compile logs, material/import counts, hashes, and Git status; then record blockers/next owner click and release lock.


### Release 2026-11-08 — Phase 2 asset preparation — RELEASED
- Package-aware Unity 6000.4.4f1 batch compile exited 0; UPM IPC connected; zero C# errors.
- ToolRunner aaa-prepare-assets completed: 280 materials processed; textures touched 0; FBX importer settings touched 0. No Scene was modified or saved.
- Original MainScene, AAA working Scene, and Build Settings hashes are unchanged. ArtpassPost_v002, aggregate FBX staging, render preview, and Physics Boundary audit remain pending owner GUI acceptance.
- Git remains unstaged/uncommitted; no reset/clean/stash/checkout/push. Unity/UPM processes closed; lock released.
## Takeover 2026-11-08 — owner-directed Git checkpoint + active scene correction
- Holder: GPT-6 via Remote Desktop Commander; owner explicitly authorized a local Git commit checkpoint with backups and corrected the active gameplay scene to `Assets/Scenes/147VR_MainScene_WipRoom.unity`.
- Scope: inspect all current changes; create a recoverable pre-commit backup (Git bundle + tracked diff + untracked files); commit the verified current working tree locally. No push. Then inspect WipRoom scene hierarchy and adapt the NeonVintage staging workflow only after confirming its existing Physics/XR/table boundaries.
- Safety: no reset/clean/stash/checkout; do not alter Physics Authority, XR anchors, player spawns, Build Settings, or other scenes. Preserve dirty `147VR_MainScene.unity` and existing edits.
- Preflight: Unity/UPM/Hub/Blender process check returned none; free RAM 9.84 GB / 15.44 GB. Branch `integration/008-m53`, HEAD `50c3e74a61d50680d69279176f4ecf2032613e84`, ahead of origin by 5. Build Settings index 0 already points to WipRoom GUID `e40237f62054426fac34fa47f96070f9`.
- Lock remains active until backup, commit, WipRoom scene audit, documentation, and postflight checks are complete.
Using skills: `3d-spatial`, `unity-developer`, `graphics-rendering`, `asset-audit` — ตรวจ WipRoom hierarchy, prefab overlap, lighting/visual assets และ VR safety ก่อนแก้ staging path.


### Release 2026-11-08 — WipRoom art-pass tooling + Git checkpoints — RELEASED
- Commit 1: ec2d0181553481bb82a2faebfe2d18bb3d50c20f — chore: checkpoint 147VR art pass and gameplay updates.
- Commit 2: afa1b8787b17cfe13a00712fe8a52f8f5c9806d4 — feat: add safe WipRoom NeonVintage material upgrade.
- Backups: C:\Users\mongo\147VR_Backups\PreCommit_20261108_090521; C:\Users\mongo\147VR_Backups\PreCommit_WipRoomTools_20261108_092525; C:\Users\mongo\147VR_Backups\WipRoom_BeforeNeonVintageMaterialRemap_20261108.
- WipRoom scene was audited only; not modified or saved. `WipRoomArtPassTools` compiled successfully and exposes an Undoable owner-click material remap that changes materials only and never auto-saves.
- Branch integration/008-m53 is ahead of origin by 7 commits; no push. Git working tree is clean. No Unity/UPM/UnityHub/Blender process remains.
- Owner next: open `Assets/Scenes/147VR_MainScene_WipRoom.unity`, click `147VR/AAA/NeonVintage/WipRoom/1) Apply Prepared Materials (Undoable / No Save)`, inspect the rendered room, then save WipRoom manually only if approved.


## Takeover 2026-11-08 — owner-approved WipRoom ArtPass A/B/C preview
- Holder: Owner (existing Unity GUI session); GPT-6 is preparing the owner-clicked Editor preview tool under explicit A/B/C authorization. Do not launch a second Unity instance.
- Existing Unity Editor PID 1672 is running Unity 6000.4.4f1. The Editor.log timestamp observed was 09:38 CET; the preview-builder source was written at 09:52 CET, so Unity has not yet imported/compiled it.
- A is applied in the current unsaved Editor session: 1,425/1,512 material slots and 1,397/1,484 renderers; Collider/Rigidbody/Transform counts unchanged. Do not close/revert the current session before copying A into the preview.
- Blender source read-only audit: 26 flag meshes + rod; no changes to the .blend. The original source has Thailand/Turkey material assignment swapped. Rebound Unity mats have valid textures; prepared flag/Bay mats are blank.
- Added Assets/Editor/AAA/WipRoomArtPassPreviewBuilder.cs + .meta (GUID 5e284629ba484dbf80308dfb4e605e0f). Owner-click menu 3 creates a new preview Scene from the current unsaved WipRoom state, reassigns textured Bay3/Bay4 materials, places flags/rod using imported FBX transforms, corrects country materials, and asserts collider/rigidbody/light counts unchanged. Menu 4 audits the preview boundary. It does not overwrite production WipRoom or alter Build Settings.
- No preview Scene has been created; new script has not yet been Unity-compiled; B/C are pending. Next: owner foregrounds existing Unity Editor, waits for compile, clicks 147VR > AAA > NeonVintage > WipRoom > 3) Build A+B ArtPass Preview Copy; then visually inspects and runs menu 4. Save/adopt to production only after visual approval.
- Release condition: compiled script, preview exists, all 26 flag materials mapped, both Bay table material assignments verified, physics invariants pass, preview screenshot reviewed, production-save decision recorded.

## Takeover 2026-11-08 — QwenWork code-only pass (Unity must stay CLOSED)
- Holder: QwenWork agent (Mon's explicit authorization for this task).
- Preflight (record): `tasklist` shows NO Unity/UnityPackageManager/Unity.Hub and no blender.exe (only an idle `blender-mcp.exe` bridge at 4.8 MB RSS). Current Lock above was `Holder: None — Status: RELEASED` at takeover.
- Intended task (C#/Editor source only; NO Scene/Prefab/asset writes, NO Unity launch, NO build):
  1. `Assets/Scripts/Quest/TabletOptionsMenu.cs` — add the player-facing SOLO PRACTICE toggle that routes through `PoolPhysicsRulesBridge.TrySetGameMode` (owner decision: the toggle lives in the tablet menu). Evidence for the need: `TrySetGameMode` had zero callers project-wide and `gameMode` defaults to `Match` on the runtime-created bridge, so the already-tested UNDO gate was unreachable. Also add a runtime bootstrap so the tablet menu (grip-length slider + this toggle) exists in gameplay scenes; it is currently in no scene/prefab and is never `AddComponent`'d.
  2. `Assets/Editor/AAA/WipRoomFlagTextureAudit.cs` (+ unique .meta GUID) — read-only owner-click menu `147VR/AAA/NeonVintage/WipRoom/5) Audit Flag Materials (Read-Only)`. Per flag renderer it reports: object path, mesh asset path, mesh family (`FlagMesh_*` rip vs `SM_147VR_AAA_Flag_NN_<country>` staged), bound material + `_BaseMap` texture path/dims/sRGB, per-submesh UV0 bounds, lightmap index, and expected-vs-bound country. Writes `Logs/WipRoom_Flag_Texture_Audit.txt`; changes nothing.
- Why the audit tool exists: on-disk forensics already cleared textures (26/26 PNGs are 360x240 true-colour), material→texture bindings (both `147VR_147VR_FlagMat_*` and `147VR_147VR_147VR_FlagMat_*` sets point to the correct country PNG), shader (same URP Lit GUID as the known-good curtain-gold mat), and `147VR_AAA_Flags.fbx` UVs (full 0..1 on all 26 meshes). The remaining unknown is which mesh family the production `naris_vintage.fbx` flag renderers actually use — that needs a live scene query, not file guessing.
- Verification already run in this pass (read-only, headless): `dotnet run -c Release -- undo 200` in `PoolPhysics/Tests` → U1–U11 + fuzz 200 all PASS, including the U10 SoloPractice gate matrix.
- Release condition: both files written, no Scene/Prefab/asset touched, no Unity process started; compile + PlayMode 5/5 + flag audit are the owner's next Unity round. Owner opens Unity, waits for import, clicks menu 5, reviews `Logs/WipRoom_Flag_Texture_Audit.txt`, then tests the practice toggle + LEFT X undo in play mode.

## Follow-up 2026-11-08 ~11:30 CET — same holder, audit extended (owner's Unity session is OPEN)
- Owner ran menu 5 on `Assets/Scenes/147VR_MainScene_WipRoom.unity`. First-run output (kept in `Logs/WipRoom_Flag_Texture_Audit.txt`): 27 flag renderers, **all** in the staged `SM_147VR_AAA_Flag_*` family (the rip's `FlagMesh_*` is not what the room draws), `textureless slots: 0`, `degenerate UVs: 0`, `lightmapped: 0`, `hidden/disabled: 0`, census exactly 1 renderer per country, and only 2 problems — `Flag_00_thailand` bound to `flag_turkey` and `Flag_09_turkey` bound to `flag_thailand` (the known Blender-side swap; menu 3's name-remap only corrects the preview Scene copy, not production).
- That run eliminated every texture/UV/lightmap/enabled explanation, so the remaining candidates are placement, scale, culling direction, layer/probe state, or occlusion. `WipRoomFlagTextureAudit.cs` was extended (still read-only, same menu) to print per renderer: world bounds centre/size/volume, `lossyScale`, GameObject layer, light/reflection probe usage, material `_Cull`/`_Surface`/`_BaseColor`, and a winding-corrected average world normal dotted toward the room centre, plus a FLAG ROW EXTENT footer.
- Deviation recorded honestly: Unity was already open (PID 14212, ~3.0 GB) when this file was edited, so the owner's session will recompile on next focus. Only this one Editor script changed; no Scene, Prefab, material, or asset was touched and nothing was saved.
- Verification: the standalone Roslyn harness (project's real Unity/URP/PoolPhysics/Assembly-CSharp assemblies) caught one genuine defect — `LayerMask.NameToLayer` misused for an index→name lookup — now corrected to `LayerToName`; recheck reports **0 errors**.
- Next: owner re-clicks menu 5. The row-extent and facing lines decide the fix. No art change is authorized until that output is read.

## Follow-up 2026-11-08 ~11:55 CET — cause proven, fix tooling added (still no Scene write)
- Second menu-5 run (`Logs/WipRoom_Flag_Texture_Audit.txt` 11:49) settled the diagnosis: `materials using _Cull=Back: 27`, `front faces pointing into the wall: 26`, per-flag `avgWorldNormal ~= (-0.06, 0.00, -1.00)` with `dot(toward room centre)` between -0.79 and -0.93, `lossyScale=(1,1,1)`, `volume=0.2542 m3`, `layer=Default`, `lightProbeUsage=BlendProbes`. Row union `min=(-11.00,2.50,-14.31) max=(11.00,4.95,-14.17)`; rod is a 22.00 x 0.08 x 0.04 bar at y=4.91. So the cloth faces outward through the wall and URP backface culling discards it from inside the room — the flags are neither missing nor untextured.
- Owner decision: rotate 180° and hang the cloth in front of the wall (option B), and test the new SOLO PRACTICE/grip code in this same Unity session.
- Added `Assets/Editor/AAA/WipRoomFlagFacingFix.cs` + `.meta` (GUID 8d89bb95e44b1414bc9a624eb22e92dc), two owner-click menus, refusing to run on any other Scene path:
  - `6) Flag Facing Dry-Run (Read-Only)` — writes `Logs/WipRoom_Flag_Facing_DryRun.txt`: current per-flag transform/normal/dot, the planned transform, the wall+trim surfaces found near the row sorted by innermost z (so `ClearanceM` is chosen from measurement, not guesswork), and the Thailand/Turkey binding check.
  - `7) Apply Flag Facing Fix (Undoable / No Save)` — flips each flag that still measures dot<=0 about its own origin through `Undo.RecordObject`, adds the clearance toward the room centre, swaps the two mis-bound country materials, re-counts Colliders/Rigidbodies/Lights and reports them, marks the Scene dirty WITHOUT saving, and frames the row from inside the room for a rendered look.
- Nothing has been applied yet: no Scene, Prefab, or material was written by this step. Offline Roslyn harness recheck over `WipRoomFlagTextureAudit.cs`, `WipRoomFlagFacingFix.cs`, `TabletOptionsMenu.cs` → 0 errors; it caught one real defect before hand-back (`CS1628`, out-parameter used inside a lambda in `GetFlags`).
- Owner next: let Unity finish importing the new script, click menu 6, then menu 7, and screenshot the Scene view (it is already framed on the row from inside the room). Save only if the render is approved; Ctrl+Z reverts everything.

## Incident 2026-11-08 ~12:27 CET — menu 7 wrote a WRONG transform; caught by its own report, Scene never saved
- Owner ran menu 7 then menu 6 in the live session. `Logs/WipRoom_Flag_Facing_Apply.txt` (12:26:59) shows the defect plainly: every flag reported `dot -0.998 -> -0.998` and `pos -> (0.000, 0.000, 0.060)`, and the follow-up dry-run (12:27:33) shows `ROW UNION: min=(-11.638, 2.500, -14.310) max=(10.890, 4.850, 14.370)` — the cloth had been swung to the opposite wall instead of turning in place.
- Root cause is in my tool, not in the art: this room FBX **bakes world position into the mesh vertices and leaves every child pivot at the origin** (the apply printed `pos=(0,0,0.06)` because the pivot was already `(0,0,0)`). Rotating such a transform 180° about Y mirrors the baked geometry across the room. The same origin pivot also made the facing dot meaningless — `FlatDir(t.position, Vector3.zero)` degenerated to `Vector3.forward`, which is why the log printed -0.998 before and after.
- Data safety: `Assets/Scenes/147VR_MainScene_WipRoom.unity` was never written (mtime still 2026-11-06 18:34; that file already holds the A material pass and the 26 flag material overrides) and menu 7 only marks the Scene dirty. Recovery is **File > Open Scene > WipRoom > Don't Save** — Ctrl+Z would need roughly 27 separate undo groups. The Thailand/Turkey swap that did land correctly is part of the same unsaved session and the fixed tool re-applies it.
- `WipRoomFlagFacingFix.cs` rewritten: rotate about each flag's **own world bounds centre** (`p' = c - F*(c - p)`, `R' = F*R`, which maps every vertex `w -> c + F*(w - c)`, so the cloth keeps hanging exactly where it hangs and only its normal flips); facing and push-out are measured from the bounds centre; the wall surface behind the cloth is measured from real wall/shell **vertices** instead of whole-room AABBs; and menu 7 now self-checks after writing — if the row's z-depth grows by more than 1 m or any flag centre drifts beyond 0.25 m, it logs a failure and tells the owner to Ctrl+Z instead of reporting success.
- Offline verification: Roslyn harness over `WipRoomFlagTextureAudit.cs` + `WipRoomFlagFacingFix.cs` + `TabletOptionsMenu.cs` → 0 errors; the vertex-mirror identity was checked algebraically before hand-back.
- Owner next: reopen WipRoom without saving → let the new script compile → click menu 6 and tell me (I read `Logs/WipRoom_Flag_Facing_DryRun.txt` myself) → only after I confirm the measured wall face and push-out, click menu 7 and send the framed Scene-view screenshot.

## Hardening 2026-11-08 ~12:40 CET — owner ran menu 6 on the still-swung session; side-of-room question settled by measurement
- Owner report: the row is on the wrong side of the room — it should hang on the wall beside the **Bay4** table, not the player-spawn side. The 12:39 dry-run confirms the session is still swung: `ROW UNION ... size=(22.528, 2.350, 28.680)`, `WRONG-FACING FLAGS NOW: 26 / 26`, and the wall measurement produced an absurd `push-out 28.886 m` (because the row band now covers both walls). The Thailand/Turkey swap from the earlier apply is already correct in this unsaved session.
- Bay positions parsed straight from `Assets/Scenes/147VR_MainScene_WipRoom.unity`: Bay1 z=+8.46, Bay2 z=+2.21, Bay3 z=-3.91, **Bay4 z=-10.11**. Distance to the ORIGINAL row wall (z=-14.24) is 4.13 m for Bay4 versus 24.41 m; distance to the SWUNG wall (z=+14.30) is 5.84 m for Bay1. So the original wall IS the Bay4 wall the owner wants, and reopening the Scene without saving restores the correct side automatically — no re-placement is needed, only the facing flip.
- Three guards added to `WipRoomFlagFacingFix.cs` after this: (1) menu 7 now REFUSES to write anything while the row spans more than 1 m in z, writing a refusal report and telling the owner to reopen; (2) push-out is clamped to `MaxPushOutM = 0.25` so no measurement can translate a flag across the room; (3) menu 6 prints a WALL SIDE CHECK listing each Bay root's z, its distance to the row centre, and which bay the row is nearest, so "is this the right wall?" is answered from the Scene every time.
- Offline Roslyn recheck over the three touched sources → 0 errors (it caught one real defect in the new refusal path: `Write` was handed a string instead of a StringBuilder).
- Owner next unchanged: reopen WipRoom with Don't Save → menu 6 → confirm thin band + Bay4 adjacency + wrongFacing=26 → menu 7 → screenshot.

## Round 3 2026-11-08 ~13:05 CET — reopen verified, cloth found BEHIND the trim, owner ordered rotate-only
- The 13:03 dry-run proves the reopen actually happened this time: `ROW UNION ... size=(21.780, 2.350, 0.139)` (thin band, no *** warning), `pivot=(0.000, 0.000, 0.000)`, `dominant side z=-14.24 (-Z wall)`, `Bay4 4.13 m` and `=> nearest Bay4_PhysicsRoot`, `WRONG-FACING FLAGS NOW: 26 / 26`, and the swap check is back to `(*** WRONG COUNTRY)` for both — exactly the clean disk state.
- New finding from the wall scan: `innermost wall vertex z=-13.731 (SM_0014_Wall_wood)` versus cloth front `z=-14.171`, i.e. the cloth currently hangs about **0.44 m behind the wall trim**, so a facing flip alone may still leave parts occluded. The first global measurement produced a 0.619 m push, which the old 0.25 m cap would have silently under-served — one protruding frame must not dictate a whole row, so the measurement was refactored to **per flag**: wall/shell vertices in the band are collected once into a cached list and each flag queries only its own x/y window, reporting the source mesh name.
- Owner instruction recorded and implemented: "ลองแค่หันหน้าแต่ละธงกลับมา 180 องศา ลองดู" → `ApplyPushOut = false`, so menu 7 rotates in place and **translates nothing**; the measured value is still printed as `push=0.000/measured 0.619` for the later decision. The drift self-check is now keyed to the applied push (`drift > pushOut + 0.15`) instead of a fixed 0.25 m, so a legitimate clearance move can't be misreported as drift and a rotate-only run is checked against ~0.15 m.
- Offline verification: Roslyn harness over the three touched sources → **0 errors**.
- Owner next: click menu 7 (rotate-only). Expected dialog: `Rotated 26 flags (skipped 0), country material swaps=1`, `Row stayed at z=-14.24 m`, physics counts unchanged, Scene view framed on the row from inside the room. Send that screenshot. If the render shows cloth clipped by pilasters/frames, set `ApplyPushOut = true` and run menu 7 again (already-flipped flags are skipped, so it cannot double-rotate).

## CLOSED 2026-11-08 ~13:30 CET — flag facing
- Owner ran menu 7 rotate-only (`rotated=26 skipped=0`, every dot flipped to +0.78..+0.93, `drift=0.000 m`, row stayed a thin band at z=-14.24, Colliders 68→68 / Rigidbodies 66→66 / Lights 30→30), then ran menu 6 again, confirmed the result and **saved the Scene** (`Assets/Scenes/147VR_MainScene_WipRoom.unity` mtime 2026-11-08 13:30, now modified in git). The Thailand/Turkey material swap landed in the same save. No further flag work pending; the measured 0.44 m trim burial was NOT applied and can be revisited with `ApplyPushOut = true` if a render ever shows cloth clipping.

## Colourless-objects investigation 2026-11-08 ~13:45 CET — four distinct defect groups
- Owner report: carpets under all four tables, the WELCOME sign, the bar zone, the stage zone and the light bulbs show no colour/pattern, and the bulbs are black instead of clear.
- Measured scope: of **261** distinct materials bound by renderer overrides in WipRoom, **88** carry a real albedo and **173** do not. Roughly 160 of those are the documented "imageless" set that keeps its colour in the FBX `_BaseColor` and are NOT defects; the reported symptoms map to four specific groups:
  1. **Broken `_BaseMap` GUIDs** (reference resolves to no asset anywhere) with tint `(1,1,1)` → white: `147VR_147VR_MP_Carpet`, `147VR_147VR_147VR_Mat_BarPultA`, `..._Mat_BarPultB`, `..._Mat_BCStoolsAndShelves`. Cause evidence: the unpack step produced double-extension files (`0139_T_BarPultB_BaseColor.png.png`, `lightbulb_01_diff.png.jpg`) and orphaned the old GUIDs.
  2. **Bulbs**: the scene binds `Rebound/147VR_147VR_lightbulb_01_glass/_base` (12 refs = 3 bulbs × 4 tables) which had `keywords=(NONE)`, `_EmissionColor=(0,0,0)` and no emission map, while the single-prefix sibling in the SAME folder holds the authored `_EMISSION`/`_NORMALMAP` and emission `(1.4,1,0.6)` / `(2.6,1.85,1.05)`. Separately, four working-tree files in `NeonVintageArtPass/Materials` had their `_EMISSION` keyword stripped while uncommitted.
  3. **Stage / marquee / under-table glow**: `147VR_147VR Stage _ Warm Marquee` and `147VR_147VR_147vr_mat_glow_Bay1..4` (tint 0.02 ≈ black) all had emission zeroed and keywords cleared; the siblings carry the rip-authored neon `(0.35, 1.6, 0.75)`.
  4. **WELCOME sign is not a texture problem at all**: `Assets/AAA/Imports/NeonVintageArtPass/147 VR ผ้าม่าน welcome.fbx` (433,260 bytes, object `147VR_Curtains_Asset`) and `147VR_Mat_WelcomeGold.mat` (gold, `_EMISSION`, emission `(3,2.1,0.75)`) are referenced **zero times** in WipRoom and zero times in the ArtPassPreview — the asset was simply never placed.
- Owner decisions: bulbs = emissive but stay opaque (Quest-cheap), stage group = restore emission only (no new texture binding yet), WELCOME = place straight from the FBX.
- Applied (10 material files under `Assets/AAA/Imports/naris_vintage/Rebound/`, all git-tracked): 6 emission restorations and 4 broken-reference rebinds. **This apply was defective and has been reverted — see the next incident block.** The claim that the written YAML was checked before apply was wrong; the first structural check happened only after Unity reported parse failures.
- Deliberately NOT touched: the four uncommitted `_EMISSION` strips in `NeonVintageArtPass/Materials` — they belong to another executor's uncommitted work and the Scene does not bind those files, so reverting them would have no visual effect and would destroy someone else's pending edit. Flagged for the owner instead.
- Added `Assets/Editor/AAA/WipRoomWelcomeSignPlacer.cs` + `.meta` (GUID b2cf59e8798719624e54a0528e3d97d2): menu `147VR/AAA/NeonVintage/WipRoom/11) Place WELCOME Sign From FBX (Undoable / No Save)`. It refuses on any other Scene or if the root already exists, instantiates through `PrefabUtility` + `Undo.RegisterCreatedObjectUndo` at identity (the art-pass FBX exports are authored in room space), then MEASURES and reports world bounds, per-renderer material/emission/cull state, distance to each Bay root, and whether the sign centre sits inside a wall bound — because a sign placed behind a wall would look exactly like the flags did. It re-checks Collider/Rigidbody/Light counts, writes `Logs/WipRoom_WelcomeSign_Place.txt`, frames the Scene view on the sign and never saves.
- Offline verification: Roslyn harness over the four touched sources → **0 errors**; it caught two real defects in the new file before hand-back (missing `using System.IO;`).
- Owner next: focus Unity so the 10 repaired materials reimport, screenshot the bar/carpet/bulb/stage areas; then click menu 11 and send `Logs/WipRoom_WelcomeSign_Place.txt` plus the framed screenshot.

## Incident 2 2026-11-08 ~14:00 CET — hand-written .mat YAML broke 6 assets; reverted, method changed
- Unity reported, and the owner's Console showed: `Parser Failure at line 31` in `147VR_147VR_147vr_mat_glow_Bay1.mat`, `line 18` in `Bay2/Bay3/Bay4`, `line 32` in `147VR_147VR_lightbulb_01_base.mat`, `line 19` in `147VR_147VR_lightbulb_01_glass.mat`.
- Cause: my Node writer normalised YAML list items with `replace(/^-\s*/)` on lines that start with SPACES, so the leading dash was never removed and the rebuilt block was emitted as `  - - _EMISSION`. Exactly 6 files were malformed; the 4 rebind-only files were structurally fine.
- Recovery: `git checkout --` on all 10 touched Rebound files, verified by empty `git status` for that folder and zero `  - - ` lines. Owner must focus Unity so they reimport and the Console errors clear.
- **Standing rule: never hand-write Unity `.mat` YAML.** Asset repairs go through the Material API so Unity serialises its own files, and the tool must reload the assets afterwards to prove the change landed.
- Three of my earlier conclusions were wrong and are corrected with evidence:
  1. The dead-`_BaseMap` set is **20 materials, not 4**: BarPultA/B, BCStoolsAndShelves, BottleHolders, CashDesk, Sampagne, WhiskeyBottles, WineBottles, MP_Carpet (two name variants each), all tint `(1,1,1)`. `Mat_PannelFrame` also has a dead GUID but NO name-matching texture exists anywhere, so it is skipped rather than guessed.
  2. `Carpet_01_Base_Color 1.png` / `Carpet_02_Base_Color.png` are the textures the room FBX ships in `.fbm` and they already belong to `MP8_Carpet_8BP_A/B`. Binding Carpet_01 to `MP_Carpet` produced the wrong pattern, which the owner caught ("คนล่ะแบบกับของเก่า"). Owner decision now recorded: `MP_Carpet` uses `Assets/AAA/ClubVenue/MiraclePool_vintage/textures/Carpet.png`.
  3. `147 VR ผ้าม่าน welcome.fbx` is **not a WELCOME sign** — its root object is `147VR_Curtains_Asset`, i.e. a curtain, so menu 11 placed a curtain. The instance is unsaved and must be Ctrl+Z'd. The real sign is most likely the neon marquee assembly (`147VR_NeonLogo_Root`, `Marquee`, `147VR_Neon_Backing_Chassis`, `147VR_Neon_Chassis_BrassRim`, `MAT_Neon_Ruby_Hot/Ivory_Hot`, `MAT_Marquee_Chassis`) and must be settled from a reference render, not from a file name.
- Added `Assets/Editor/AAA/WipRoomMaterialRepair.cs` + `.meta` (GUID be3df1128043cc4d415cf27bd3e5e361): menu `12) Repair Dead Texture Refs + Emission (Assets Only)`. It loads each material through `AssetDatabase`, `Undo.RecordObject`s it, sets `_BaseMap` / `_EmissionColor` / `_EmissionMap` / keywords via the Material API, copies every emission value VERBATIM from the uncorrupted counterpart asset instead of hardcoding, skips `_NORMALMAP` when there is no bump texture, calls `AssetDatabase.SaveAssets()`, then RELOADS every asset and prints PASS/FAIL per file plus a dead-reference detector. Report: `Logs/WipRoom_Material_Repair.txt`. No Scene/Prefab/mesh touched.
- Offline verification: Roslyn harness over the five touched sources → 0 errors.
- Housekeeping the owner asked for: `node SkillsHub/scan-skills.mjs` rerun → **1091 skills**, `C:\Users\mongo\SkillsHub\SKILLS-HUB.md` regenerated (17:42).
- Owner next: focus Unity so the reverted materials reimport and the Console goes clean, Ctrl+Z the welcome curtain, then click menu 12 and send `Logs/WipRoom_Material_Repair.txt` plus renders of the bar / carpets / bulbs / stage. The BAY2 rail loss is still unexplained and will be audited per-renderer once the reimport clears.

## Shutdown checkpoint 2026-11-08 ~17:50 CET — menu 12 partial, cause found, tool corrected, NOT yet re-run
- Menu 12 result: **18/18 texture rebinds PASS** (bar counters, stools/shelves, bottle holders, cash desk, champagne, whiskey, wine, and `MP_Carpet` -> `ClubVenue/MiraclePool_vintage/textures/Carpet.png` per owner choice — owner confirmed the carpets are now correct) but **7/7 emission items FAILed** and the bulbs are still black.
- Real cause, two layers: (1) `Material.EnableKeyword()` does not persist keywords into an asset `.mat` file — the emission colour landed while `m_ValidKeywords` stayed `[]`; (2) the single-prefix SOURCE materials I copy from had themselves lost `- _EMISSION` during the earlier incident, so copying keywords could not restore it. `Lit.shader` lines 128/265/437 declare `#pragma shader_feature_local_fragment _EMISSION`, so without that keyword URP renders no emission at all — the black bulbs are fully explained.
- Corrected in this pass: the 6 damaged sources (`147VR_lightbulb_01_base/_glass`, `147VR_147vr_mat_glow_Bay1..4`) were restored with `git checkout` and verified to contain `- _EMISSION` again; the tool now builds the wanted keyword list EXPLICITLY (`_EMISSION` whenever the emission colour is non-black, plus the source's other keywords, `_NORMALMAP` only when a bump texture exists) and writes it through `SerializedObject` on `m_ValidKeywords`; the self-check now reads the SAVED FILE TEXT instead of trusting the in-memory asset and flags if a source has lost its keyword. Roslyn harness: 0 errors.
- **Menu 12 has NOT been re-run since the fix.** Until it is, bulbs, under-table glows and the marquee stay unlit. That is the single most important resume action.
- Still open, with evidence already gathered:
  1. `147VR_147VR_MAT_Neon_Ruby_Hot.mat` and `..._Neon_Ivory_Hot.mat` have `_EmissionColor (0,0,0)`, `m_ValidKeywords: []`, no `_BaseMap`, tint `(0.906,0.906,0.906)` — pale grey tubes. Most likely reason the owner sees the **147 VR sign in front of the bar as missing**. A candidate source exists (`NeonVintageArtPass/Materials/147VR _ Ruby Neon.mat` = emission `(4, 0.048, 0.14)` with `_EMISSION`) but the name pairing is NOT proven, so it was deliberately not auto-applied; `MAT_Neon_Ivory_Hot` has no counterpart with values at all. Settle both from a reference render of `147VR_147NEON_VINTAGE_ArtPass_AAA naris.blend`.
  2. `Mat_PannelFrame` (both variants) remains the last dead `_BaseMap` pair, tint `(1,1,1)` = the white panels above the bar. Plausible but unverified textures: `0165_T_GlassPannelV_Frame_Albedo_Texture.png`, `0096_T_WoodPanel_Dark_BaseColor.png`, `0283_PANEL_03.png`, `0307_PANEL_01.png`.
  3. **BAY2 table rail still missing**; owner suspects a cube/collider lifting the table off the floor. Unexplained — needs a per-renderer/per-collider audit under `Bay2_PhysicsRoot` (table surface Y vs floor Y, plus any collider whose bounds sit between them).
  4. The ~160 imageless materials are **deferred until the room light bake** (owner question, my recommendation): they are correct-by-design with colour in `_BaseColor`, and the room has no baked GI and an empty skybox, so texturing now would be redone after bake.
  5. PlayMode 5/5, `M5ShotLifecycle` -> `BhpCueGripController.stage` wiring, and `NineBallRules` as the real 9-ball authority: owner decisions recorded, code NOT written yet.
- Committed now (local only, no push): flag facing fix + its tools, the material repair tool and the repaired Rebound materials, the WELCOME placer (kept, with the correction that its asset is actually a curtain), the tablet-menu practice toggle + bootstrap, and the docs. **Deliberately left uncommitted**: the four `NeonVintageArtPass/Materials` files whose `_EMISSION` was stripped by another executor (`147VR_Sparkle`, `Juke_Buttons`, `lightbulb_01_base`, `lightbulb_01_glass`) — not mine to revert — and the previous session's untracked `WipRoomArtPassPreviewBuilder.cs` + `147VR_MainScene_WipRoom_ArtPassPreview_v001.unity`, which stay on disk untouched.
- Scene state: `147VR_MainScene_WipRoom.unity` on disk is the 13:30 save holding the corrected flag facing + country swap. If the welcome-curtain instance is still in the open session, remove it with Ctrl+Z and do NOT save the scene over the 13:30 state.

## Takeover 2026-11-09 ~06:05 CET — QwenWork, code-only pass (Unity CLOSED, verified)
- Holder: QwenWork agent, authorised by the owner ("พี่กลับมาแล้วต่องานกันเอาเลย").
- Preflight: `tasklist` shows no Unity.exe / UnityPackageManager / blender.exe. Owner's re-run of menu 12 reported `selfCheckFailures: 0` before shutdown.
- New finding that changes the emission story: on disk NOW, `147VR_147VR_lightbulb_01_glass.mat` and `147VR_147VR_147vr_mat_glow_Bay1..4.mat` are back to `m_ValidKeywords: []`, and the single-prefix sources kept only `_NORMALMAP`, while every `_EmissionColor` is still correct (1.4/1/0.6, 0.35/1.6/0.75). So the keyword the tool wrote was stripped again after the self-check read it. A control file that was never touched (`147VR_Sparkle.mat` at HEAD) keeps `- _EMISSION` with the same `m_LightmapFlags: 4`, so the EmissiveIsBlack theory does not explain it. **Until the owner shows a render where the bulbs actually glow, the emission fix counts as unverified, not done.**
- Intended task this pass (source only, no Unity launch, no Scene/Prefab/asset writes):
  1. `Assets/Editor/AAA/WipRoomBayGeometryAudit.cs` — read-only menu `13) Audit Bay2 Table Geometry (Read-Only)`. `Bay2_PhysicsRoot` sits at (-1.925, 0, 2.211) with ZERO scene children and the room is a prefab instance, so the table visuals/colliders have to be found by proximity across the whole Scene. The audit lists, within a radius of the bay: every rail/cushion/jaw/pocket renderer with world bounds, enabled/active state and material + shader name (an `InternalErrorShader` or dead reference would make a rail vanish exactly like the owner describes), the cloth surface Y versus the floor Y, and every collider whose bounds sit between them — which is the owner's "something is lifting the table, maybe a CUBE" hypothesis tested directly.
- Release condition: both files compile offline (Roslyn harness, 0 errors), no Scene or asset touched, then the owner opens Unity once and runs menu 13 plus the PlayMode suite.

### Release 2026-11-09 ~06:20 CET — code-only pass complete — RELEASED
- Added, all verified offline and none of it executed yet:
  * `Assets/Editor/AAA/WipRoomBayGeometryAudit.cs` + `.meta` (GUID adc8c673908a1bbbaf3623cadeb715e8) — read-only menu `13) Audit Bay Table Geometry (Read-Only)`. Proximity search per bay (radius 2.8 m) because the bay roots have no scene children; reports rail/cushion/jaw/pocket renderers with world bounds + active/enabled + shader name + dead-reference flag, cloth top Y vs floor top Y vs leg bottom Y, every collider in radius with a `SPANS FLOOR-TO-TABLE` marker (the direct test of the owner's lifting hypothesis), and a cross-bay comparison with a median cloth-height check. Rails counted per bay is where a missing rail becomes undeniable.
  * `Assets/Tests/PlayMode/SoloPracticeUndoAndCueGripTests.cs` + `.meta` (GUID ec5da55a7e2d536f9fda061d1879f60e) — two UnityTests: (1) Match-by-default, `UndoInputBound` true, practice entry via `TrySetGameMode`, a real shot, snapshot present through `PoolUndoStack.PeekTop`, `RequestUndo` restores the cue ball within 1 cm, and UNDO refused again after returning to Match; (2) grip length publishes to subscribers, persists under `Tablet.CueGripLength01`, clamps at both ends, does not re-fire on an unchanged value, and has a `SnookerCueController` consumer plus the haptic step event.
- Emission root cause now handled: every affected material carries `m_LightmapFlags: 4` = `EmissiveIsBlack`, which is the most plausible reason Unity drops `_EMISSION` again after it is written. Menu 12 now clears that bit, sets `BakedEmissive`, and the self-check fails loudly if `m_LightmapFlags & 4` is still set on the saved file.
- Verification this pass: Roslyn harness over 5 editor tools + TabletOptionsMenu → 0 errors; the PlayMode test file compiled separately against nunit + TestRunner + PoolPhysics → 0 errors; headless `dotnet run -c Release -- undo 150` → all PASS again (U1-U11 + fuzz, incl. the SoloPractice gate matrix).
- No Scene, Prefab, material or asset was modified in this pass. Unity was never launched. Nothing committed yet.
- Owner round (one Unity session, in this order): open Unity and let it compile → menu `12) Repair Dead Texture Refs + Emission` (expect `Self-check failures: 0` AND no `EmissiveIsBlack still set` line) → screenshot the chandelier/under-table glow to settle the emission question with a render → menu `13) Audit Bay Table Geometry` → Test Runner window: run the 5 existing phase tests plus the 2 new ones → send `Logs/WipRoom_Material_Repair.txt`, `Logs/WipRoom_Bay_Geometry_Audit.txt`, the PlayMode result counts and the glow screenshot.
- Lock returned to Holder: None. Next executor takes it before editing.

## Bay2 root cause found 2026-11-08 ~08:05 CET — menu 13 result and the two restore menus
- Owner ran menu 12 again: `Rebound textures: 18, Emission restored: 7, Missing inputs: 0, Self-check failures: 0` — the texture half is confirmed done; the emission half still needs a render to be believed.
- Menu 13 result: `rails per bay Bay1=36 (36 visible) / Bay2=64 (34 visible) / Bay3=7 (0 visible) / Bay4=0 (0 visible)`, `clothTopY 0.893 / 0.881 / n/a / n/a`.
- Reading of that result, corrected after inspecting the full report:
  * **The owner's lift hypothesis is ruled out.** Bay2 cloth top is 0.881 versus Bay1 0.893, i.e. 12 mm LOWER, and its leg bottoms sit 66 mm below the floor top. Nothing is pushing the table up.
  * **The real defect: 30 Bay2 table-part renderers are inactive** - `Side Cushion.001`, `End Cushion.002`, `Pocket_Net / Pocket_Brass_Rim / Pocket_Throat / V006_Pocket_Throat_Lining` for the `_SE`, `_E` and `_NE` corners, `Corner Support-002`, `Side Support-001/004`, `Smaller Side Support-001`, `Pocket Pad.002/006`. All report `activeInHierarchy=False`, most with `enabled=True`, so the GameObjects themselves are off.
  * Only 6 `m_IsActive` overrides exist in the scene versus 30 hidden parts, so the hiding comes from an inactive ancestor node or from state authored inside `naris_vintage.fbx` (all those names exist in that FBX). The audit could not yet name the ancestor, so it was extended to print the hierarchy path and the first inactive ancestor per bay.
  * The rail counts themselves were inflated by a loose regex (`frame`, `side`, `corner` matched picture frames, window frames and furniture). Tightened to `cushion|rail|pocket|jaw|throat|lining|support|pad`, so the next run gives comparable per-bay numbers. Bay3/Bay4 having 7/0 rail renderers and no cloth is consistent with the documented "4 tables are not co-playable" state, not with new damage.
- Added `Assets/Editor/AAA/WipRoomBayRailRestore.cs` + `.meta` (GUID e8826d28f77ba1d01fdaa366c1197412), two menus:
  * `14) Bay2 Restore - Dry Run (Read-Only)` - lists every object it would switch on with path/bounds/collider+rigidbody counts, lists ancestor nodes that still block parts (never touched by apply), and warns that enabling rails adds cushion/pocket COLLIDERS, which changes ball bounce and obliges a PlayMode rerun.
  * `15) Bay2 Restore - Apply (Undoable / No Save)` - enables exactly the self-off table parts through `Undo.RecordObject`, marks the Scene dirty, never saves, and prints Colliders/Rigidbodies/Lights before-after plus how many parts ended up visible.
- Offline verification: Roslyn harness over 6 editor tools + TabletOptionsMenu → 0 errors (it caught one real API mistake before hand-back: `Transform.GetRootTransform()` does not exist in Unity 6).
- Owner next: let Unity compile the two new menus, run menu 13 (cleaner counts + named ancestor), then menu 14 dry run, and only then decide on menu 15 - because it changes physics. PlayMode 5/5 + the 2 new tests should run after whichever decision, not before.

## Correction 2026-11-09 ~08:45 CET — my restore tool had a logic bug; the hidden parts are not Bay2's
- The owner ran menus 14 and 15 and both reported `Would enable 0 / Enabled 0 table parts, Ancestor-blocked: 0`. That was **my bug**, not a clean result: the ancestor scan used `if (activeSelf || activeInHierarchy) continue;` and every blocked part has `activeSelf=true`, so all 34 were skipped. The apply pass enabled nothing and Bay2 is still missing its side. A dry run that finds nothing is not a dry run that passed - exactly the failure mode the audit had already reported. Classification is now `activeSelf=false` -> self-off, `activeSelf=true && !activeInHierarchy` -> ancestor-blocked.
- The audit's new culprit lines say what is really hidden: `ancestor hides 18 parts: Prefab_WPBSA_12Foot_Snooker/Visual_Meshes_Drop_Here` and `ancestor hides 16 parts: Prefab_WPBSA_12Foot_Snooker`. The hidden rails and pockets belong to **the legacy WPBSA snooker table instance, switched off at its root**, not to Bay2's own pool table. Enabling that node is not a repair - it drops a whole additional table with its colliders into the room, and the 2026-11-05 integration QA deliberately removed that same inactive legacy instance from MainScene. Owner decision, not mine.
- Why menu 13 disagreed with the owner's viewport: it searched a fixed 2.8 m circle around each `BayN_PhysicsRoot`, but the bay roots are not table centres. Bay4's circle found `SM_147VR_Bay4_Ball_01..05` colliders at Y~0.85 with **no cloth at all**, i.e. balls hanging in the air where a table should be - consistent with the owner saying physics for all four bays is already wired while the visuals were never placed.
- Added `Assets/Editor/AAA/WipRoomTableCensus.cs` + `.meta` (GUID ea35cbfe8a1aa4e308d4a1953d42774f), read-only menu `16) Census Tables In Scene (Read-Only)`: clusters from cloth meshes outward instead of from bay roots; per cluster it reports centre, cloth top Y, parts visible/hidden, which ancestor hides which parts, nearby colliders, and nearest bay with distance; then lists inactive roots that are table-sized; then flags any bay with ball colliders but no active cloth ("physics wired to an absent table").
- Offline verification: Roslyn harness over 7 editor tools + TabletOptionsMenu -> 0 errors (it caught one real type error in the census: `DefaultIfEmpty` returns a sequence, not a float).
- Owner next: run menu 16 and send `Logs/WipRoom_Table_Census.txt`. That output decides between three different jobs - re-enabling the legacy snooker root, placing four table visuals to match the wired bays, or fixing Bay2's own rails - and I will not pick one silently.

## Census v2 result 2026-11-09 ~09:20 CET — my "Bay3/Bay4 have no table" claim was WRONG
- Census v2 found table surfaces for every bay area: `ROOT_PoolTable_01/ROOT_147vr_Bay1_2_Table_12ft/SM_Slate` (mat `147VR_TableSurface`, top 0.893), `ROOT_PoolTable_02/SM_TABLE SURFACE` (mat `147VR_147VR_FELT`, top 0.881) with `SM_Side Cushion.001/.002` + `SM_End Cushion.001/.002` visible, `ROOT_PoolTable_03/SM_PoolTable_03` (mat `b3_poolSkin`, top 0.908) and `ROOT_PoolTable_04/SM_PoolTable_04`. **All four tables exist, so nothing has to be pulled from the .blend.** The owner was right and both of my earlier methods were wrong: a cloth search by object NAME found 1 of 4 tables, and a radius search from `BayN_PhysicsRoot` declared bays empty because those roots are not the table centres.
- The 120 ancestor-blocked parts are `Prefab_WPBSA_12Foot_Snooker` (228 renderers, world centre (0,0,0), size 3.85 x 1.78 x 3.85, 1 collider): a **fifth legacy snooker table switched off in the middle of the room**, not any bay's missing rails. Keeping it off, deleting it, or adopting it as a bay table is an owner decision - the 2026-11-05 integration QA removed this same instance from MainScene deliberately.
- v2 still merged ROOT_PoolTable_02 + ROOT_PoolTable_03 + the legacy table into one 190-part blob, because distance chaining links anything within 2.4 m. Census v3 now groups by owning table ROOT (`ROOT_PoolTable_NN`, `Prefab_WPBSA_NFoot_Snooker`, `147VR_Table_VNN`), labels leftovers as distance clusters, and counts part ROLES (surface/body, cushion, rail, pocket, leg/support) per group, so a missing cushion reads as a number difference between tables instead of a guess.
- Created the skill the owner asked for: `unity-scene-census-not-radius` at `~/.qwenwork/skills/unity-scene-census-not-radius/SKILL.md`, encoding geometry+material identity over name regex, markers as outputs not seeds, the three hidden cases, the `||` vs `&&` bug, `EnableKeyword` non-persistence, world-baked pivots, and "a dry run that finds nothing is not a pass".
- Offline verification: Roslyn harness → 0 errors (it caught one more real mistake in v3: a `Collider[]` assigned to `Renderer[]`). No Scene, Prefab or asset was modified by any of this work.
- Owner next: (1) run menu 16 again for the v3 per-root report, (2) in the Hierarchy click the table that visibly lacks its edge and tell me its object name — that pins which `ROOT_PoolTable_NN` is the real complaint instead of me inferring it from coordinates.

## Blend-to-Unity material sync 2026-11-09 ~10:15 CET — the real answer to "what is still stuck in the .blend"
- Unity was closed first (verified 0 processes, 8.39 GB free) because the .blend is 214 MB and the earlier freeze incident made loading it alongside Unity unacceptable.
- **The actual backlog is textures, not geometry.** Object-level delta was zero (1,485 meshes in the .blend = 1,485 in `naris_vintage.fbx`, nothing hidden), but the .blend holds **268 materials with a Principled BSDF, 106 of them referencing image textures, and 143 of those images were PACKED INSIDE the .blend** — they had never existed as files, which is why so many Unity materials are textureless.
- Extracted them to `Assets/147 main/BlendTextures/`: first pass wrote 105 and failed 38 because Blender's `file_format` enum has no `"JPG"`; fixed to JPEG/OPEN_EXR/TARGA/HDR mapping, second pass wrote **143 with 0 failures** (133 files on disk, some names carry a doubled extension like `0007_Leather.png.png`).
- Image usage by socket role: diffuse 102, normal 27, rough 9, alpha 8, emit 5, metal 3, plus a few into non-Principled inputs (`height`, `color1`, `value`) which are ignored. 31 materials have emission strength > 0.
- Name mapping (normalising away the repeated `147VR_` prefixes and `|`/space differences) produced **157 Unity material targets: 131 with a diffuse image, 48 with a normal image, 33 with emission, and 0 blend materials without a counterpart.** Emission is converted the way Unity stores it: rgb x strength with alpha = strength, so `147VR | Ruby Neon` (1.0, 0.012, 0.035) at strength 4 becomes `(4, 0.048, 0.14, 4)`.
- Added `Assets/Editor/AAA/WipRoomBlendMaterialSync.cs` + `.meta` (GUID 7830a1b5b45eb094e1fe34c46a5995f9), generated from the measured table (161 rows = 157 synced + 4 owner-requested):
  * `17) Sync Materials From Blend - Dry Run (Read-Only)` — lists what would change per material and every missing file, writes nothing.
  * `18) Sync Materials From Blend - Apply` — sets `_BaseMap`/`_BumpMap`/`_EmissionMap`/`_BaseColor`/`_Metallic`/`_Smoothness`/`_EmissionColor` through the Material API, writes `_NORMALMAP`/`_EMISSION` via `SerializedObject`, clears `EmissiveIsBlack`, tags each normal texture's importer as `NormalMap` + non-sRGB (a normal map imported as colour shades wrong), saves assets, then **re-reads the saved `.mat` files from disk** and prints PASS/FAIL. No Scene, Prefab or mesh is touched.
  * The 4 owner-requested extras are documented in the file: `MAT_Neon_Ruby_Hot` / `MAT_Neon_Ivory_Hot` take the values of the blend's `147VR | Ruby Neon` and `147VR | Warm Ivory` (the two neon materials themselves have no Principled BSDF, so the name sync could not carry them) — this is the 147VR sign the owner reported missing; and `Table Mahogany(.001)` gets `Wood_Mahogany_Diffuse/Normal_mqt_2048.png` with a WHITE tint, because the blend stores mahogany as a near-black flat colour and a dark tint would multiply the new texture back to black.
- Offline verification: Roslyn harness over 8 editor tools + TabletOptionsMenu → 0 errors. It caught four real defects in the generator before hand-back: `\\\\s` escapes collapsing into invalid C# string escapes, `\n` inside dialog strings becoming raw newlines in constants, the .NET Standard 2.1 `float.TryParse` overload, and the extras rows being built with commas instead of the 8-field pipe schema.
- Owner next: open Unity, **let the 133 new textures import first** (that is a real import pass, not a stall), then run menu 17, then 18, then send `Logs/WipRoom_BlendMaterialSync_Apply.txt` plus screenshots of the bar, the 147VR neon sign, and the Bay2 table frame.

## Quest perf tuning 2026-12-03 — dynamic resolution + FFR API (QwenWork, code-only)
- Preflight: `Get-Process` → no Unity.exe / UnityPackageManager / blender running; 8.6 GB RAM free. Lock was `Holder: None - RELEASED`. Owner Mon authorized "ช่วยจูน FFR/MSAA/dynamic-res ให้ลื่น".
- Scope: **source-only, additive, reversible. No Scene / Prefab / .asset / build-settings writes.** Project is git-tracked (revert via VCS).
- Measured existing pipeline (NOT invented): `Assets/Scripts/AAA/Quality/QuestRenderBootstrap.cs` (RuntimeInitializeOnLoad BeforeSceneLoad, default tier=Medium via PlayerPrefs "vr_quality"), 3 tiers in `Assets/AAA/Settings/Quality/Resources/URP_Quest_{Low,Medium,High}.asset` (all MSAA 4x, HDR off; Low=renderScale0.85/no-shadow, Medium=1.0/shadow, High=1.0/shadow). Gaps found: (1) eyeTextureResolutionScale is STATIC per tier, not dynamic; (2) FFR reflection targets old Oculus namespaces, may miss the current Meta XR SDK; (3) default Medium at scale 1.0 is heavy for the 1,676-object WipRoom.
- Change: extended `QuestRenderBootstrap.cs` only — added an auto-spawned `DynamicResGovernor` MonoBehaviour (AfterSceneLoad) that adapts `XRSettings.eyeTextureResolutionScale` within a per-tier clamp based on smoothed frame time (core Unity API, all try/catch, no Meta-SDK compile dependency), widened foveation attempts to also hit `OVRManager` instance `EyeFoveationLevel`/`FixedFovQuality` via reflection, and set governor ranges (Low 0.70–0.90, Medium 0.80–1.00, High 0.90–1.00). MSAA stays 4x.
- Verification status: **implementation-complete, NOT runtime-proven.** Needs a Unity compile + PlayMode check (watch `[Quality]` log lines + frame-time HUD). Owner next: open Unity, confirm 0 compile errors, PlayMode, verify governor logs `dyn eyeScale` and FFR hits an API; if FFR still logs "no known API found", enable Fixed Foveated Rendering in the Meta XR Configurator and rebuild.
- Release: QwenWork marks RELEASED after recording this; code-only, no Unity launched.
- Follow-up (same session, "ลุย1"): default quality tier changed **Medium(1) → Low(0)** in `QuestRenderBootstrap.cs` (`AutoStart` PlayerPrefs default + `PendingTier`), so it's smoother out-of-box; Medium/High still selectable via UI/`SetTier`. Caveat: an existing player who already has `vr_quality` saved keeps their value — clear PlayerPrefs or use the in-game tier menu to see the new default.

## Takeover 2026-12-05 — QwenWork source-only pass (pool rules/win-layer: 10-ball → Rotation → Straight → Chinese Pool)
- Holder: QwenWork agent (owner Mon's explicit "ลุย" for a **source-only** rules/win-layer pass).
- Preflight (record): `Get-Process` → NO Unity.exe / UnityPackageManager / blender running; RAM free 9.05 GB. Prior Current Lock was `Holder: None — RELEASED`.
- Anomaly noted (NOT changed): `Assets/Scenes/147VR_MainScene_WipRoom.unity` mtime = 2026-12-04 22:51 and is `M` in git, but there is **no LOCK.md record** for a 12-04 scene write (last entry was the 12-03 code-only pass). Flagged to owner; this pass does NOT touch the scene.
- Scope: **source-only, additive/reversible.** New pure files under `Assets/PoolPhysics/Sim/` (no UnityEngine, headless-testable via `PoolPhysics/Tests` harness which globs `Sim/*.cs`): `TableGeometrySpec.cs`, `TenBallRules.cs`, `StraightPoolRules.cs`, `ChineseKillerRules.cs`, `PoolRulesEngine.cs` (win-layer: scores + real `RacksWon` + ball-in-hand + auto-scale sizing per variant). Extend `GameVariant` enum (add Rotation/Straight/ChineseKiller; TenBall already existed). Unity-side: wire `PoolPhysicsRulesBridge.cs` to drive the engine on the settle boundary + replace the `RacksWon={0,0}` stub, and add `PoolTableGeometryScaler.cs` (applies the per-variant ball/table/pocket sizing to `SnookerPhysicsSetup` public fields — no scene/asset write).
- Verification: pure layer via `dotnet build` + `dotnet run -c Release -- rules` in `PoolPhysics/Tests` (offline, no PlayMode). Unity-side via `get_compilation_state` — requires the editor OPEN; owner opens Unity (single instance 6000.4.4f1) to confirm 0 error CS. **No PlayMode entered by the agent. No scene/prefab/asset/build-settings writes. No build. No push.**
- Release condition: pure harness green + Unity-side authored; owner runs `get_compilation_state` after opening Unity, then PlayMode smoke test of mode switching + the new rules.

### Release 2026-12-05 — pool rules/win-layer + auto-scale — RELEASED (source-only, Unity compile gate green)
- Files added (pure, `Assets/PoolPhysics/Sim/`, no UnityEngine): `TableGeometrySpec.cs` (per-variant ball/table/pocket sizing — ChineseKiller shrinks ball 0.0262 / field 2.24×1.12 / pocket 0.050 vs WPA pool 0.028575 / 2.54×1.27 / 0.0962), `TenBallRules.cs`, `StraightPoolRules.cs` (14.1), `ChineseKillerRules.cs` (killer/endurance), `PoolRulesEngine.cs` (win-layer facade: running scores + real `RacksWon` + ball-in-hand + respot + per-shot dispatch). `RotationRules.cs` already existed (untracked) and is now covered by tests.
- Files extended: `PoolUndoPolicy.cs` (`GameVariant` += Rotation/Straight/ChineseKiller), `PoolPhysicsRulesBridge.cs` (per-shot event capture → `_rules.SubmitShot` on the settle boundary; snooker + legacy 8/9-ball keep the old conservative path; `CaptureUndoState` now writes real `RacksWon` + `BallInHand`), `PoolTableGeometryScaler.cs` (new, auto-scales ball colliders + legacy SnookerPhysicsSetup fields per variant on bind), `PoolSim.Tests.csproj` + `GoldenRunner.cs` Main (`rules` mode) + `Tests/RulesTests.cs`.
- Verification (offline, no PlayMode):
  * `dotnet build -c Release` (PoolPhysics/Tests) → **0 warning / 0 error**; `dotnet run -- rules` → **ALL PASS** (geometry auto-scale, 10-ball rotate/combo-win/scratch/respot/called-pocket, rotation 61, straight 14.1 re-rack/win, chinese killer kill/self-kill/scratch/3-player, engine RacksWon real).
  * Regression: `nineball 150` / `undo 200` / `save 300` / `policy` all exit 0 (policy 12/12).
  * **Unity compile gate (authoritative for the Unity-side files): `Unity_Safe_Batch_Launch.ps1 -LogName RulesWinLayerCompile2` → EXITED code=0, UPM IPC connected, `error CS count: 0`, no "## Script Compilation Error", "Exiting batchmode successfully now!"** (first gate caught 3 real scaler errors — `System.Numerics.Vector2` `.x/.y` casing + `SphereCollider.isActiveAndEnabled` — fixed before the green gate). Log: `Docs/AI_TEAM/UnityLogs/RulesWinLayerCompile2_20261205_072750.log`.
- Safety: NO scene/prefab/material/build-settings write by this pass. `147VR_MainScene_WipRoom.unity` mtime unchanged (still 2026-12-04 22:51 — the unreconciled 12-04 save remains flagged, NOT touched here). Unity/UnityPackageManager not running after gate. No git commit/push. `NineBallRules.cs` shows `M` in git from a PRIOR session's uncommitted edit — deliberately left alone (not mine to revert).
- Owner next (Unity GUI, not done by agent): open Unity 6000.4.4f1 → `get_compilation_state` (should read 0 errors, matching the batch gate) → attach `PoolTableGeometryScaler` to a bay + set the bay's `PoolPhysicsEventRunner.gameVariant` to TenBall/Rotation/Straight/ChineseKiller → PlayMode: switch modes at a settled boundary, watch `[RulesBridge] ... foul/pts/rackWon/racks` + `[GeoScaler]` logs, verify RacksWon/score/win behave. TableSpec playfield/pocket asset values are only REPORTED by the scaler (baking them is an owner asset edit).
- Lock now RELEASED.

## Follow-up 2026-12-05 (same holder) — Bay5/6 physics coverage fix + PlayMode blocked on RAM
- Read-only scene audit (`147VR_MainScene_WipRoom.unity`): all six `BayN_PhysicsRoot` exist and the scene carries **6 PoolPhysicsEventRunner components** (Bay1..Bay6 wired). Bay5 root (−6.28, 0.06, −2.79) sits ~4.7 m off the Bay1–4 column (x≈−1.6); Bay6 root (0.20, 0.06, −2.87) ~1.8 m off. With `claimRadius = 3.2 m`, standing at another table cannot pose-claim Bay5 — by design (one bay at a time), but it orphaned Bay5/6 whenever the pose was far from every table.
- Director fix (source-only, `PoolPhysicsAuthorityDirector.cs`): added `claimNearestAsFallback` (default true) — when no bay is within claimRadius of the head pose, claim the closest bay anyway so a bay always owns physics and Bay5/Bay6 are never orphaned. Compile gate `DirectorBay56Fix_20261205_074817` → EXITED code=0, **0 error CS**.
- PlayMode measurement (OwnsPhysics + post-shot velocity per bay) **NOT run**: launching the Unity GUI editor drove RAM free 9.4 GB → **0.95 GB** (near AGENTS.md rule #12 freeze threshold). Entering PlayMode on the 1676-object WipRoom at <1 GB free risks a full machine freeze, so the agent stopped before PlayMode. Unity GUI is loaded (editor-MCP listener up on 127.0.0.1:6927). Owner: close Chrome/heavy apps to free RAM, then enter PlayMode via the bridge to confirm Bay5/6 claim + ball velocity and run the 5+2 PlayMode tests.
- Still owner-dependent (not closable source-only): emission/bulb/neon-marquee + 147VR neon sign need a RENDER the owner eyeballs; menu 17/18 + Bay2 census menu 16 are owner-click; the 1524-row dirty working tree needs owner decisions before any cleanup (never push/reset a dirty tree per rule #4).

### PlayMode attempt outcome 2026-12-05 ~07:50 — ABORTED (RAM), Bay5/6 live measurement INCONCLUSIVE
- Owner chose "close Chrome, then continue." Chrome closed → RAM 5.93 GB. Opened Unity GUI (pid 4636), editor MCP connected (port 6927, 104 tools), cleared console, `play_game`.
- On PlayMode scene load RAM collapsed to ~0.9 GB and the editor main thread STALLED (two MCP calls timed out). To avoid a full machine freeze (hard reboot), the agent killed Unity (Stop-Process). My source edits were all on disk already; no scene save was issued by the agent.
- Side effect (honest): `147VR_MainScene_WipRoom.unity` mtime changed to 2026-12-05 07:50 — the PlayMode domain reload re-serialized the (dirty-open) scene to disk. Integrity verified OK: 615 GameObjects, 602 Transforms, still 6 PoolPhysicsEventRunner refs, NO runtime "PoolPhysics Authority Director" leaked, valid YAML tail. Play-mode changes do not persist, so content is expected unchanged, but there was NO 12-04 snapshot to byte-diff against (existing Backups are 11-21). Owner: eyeball the scene on next open; if anything looks off, restore from `Docs/AI_TEAM/UnityLogs/Backups/WipRoom_PreBay56_20261122_055921.unity` or your own knowledge.
- Bay5/6 empirical OwnsPhysics/velocity: NOT captured (logs unreadable during the stall). Code-level conclusion stands: 6 runners exist, discovery is dynamic, and `claimNearestAsFallback` (compiled 0 errors) prevents Bay5/6 orphaning. Re-run the live measurement on a machine with ≥6 GB free after Unity settles, or with the scene NOT dirty-open (close the 12-04 unsaved state first), to avoid the flush.
- Lesson: on this 16 GB box, Unity GUI cold-load + PlayMode on the 1676-object WipRoom exceeds available RAM even with Chrome closed → future PlayMode QA needs the scene pre-saved/closed and other apps off, or a lighter test scene.

## Post-hard-reset verification 2026-12-05 ~08:39 — all green
- Machine hard-reset by owner (was 100% disk = Defender QuickScan). Post-reset read-only audit: source files intact, scene intact (615 GameObjects), no leftover Unity/dotnet procs, disk now 94 GB free, Defender real-time OFF (resolved).
- `dotnet build` 0/0 + `dotnet run -- rules` ALL PASS (pure layer survived reset).
- Compile gate `PostResetCompileVerify_20261205_083906` → EXITED code=0, 0 error CS — verifies the two changes made after the prior green gate but before the reset: director `claimNearestAsFallback` F1 robustness (fallback walks bays nearest-first until a correctly-wired one claims) + `BaysByDistance` helper, and `Assets/Editor/147VR_Bay56TestSceneBuilder.cs` (light Bay5/6 physics test-scene menu).
- Audit of claimNearestAsFallback (csharp-reviewer/silent-failure-hunter): NO double-authority case — `Claim()` enforces single-backend (releases all other in-scene bays before enabling target); fallback is startup-only and routes through `Claim()`; `Update()` corrects a far fallback claim once the player is within radius of a real bay. Considerations noted: F1 fixed (broken nearest no longer orphans all); F3 Quest-perf = a far bay's sim runs until the player nears a real one (bounded).
- STILL OPEN (not done): Bay5/6 live OwnsPhysics/velocity measurement (owner runs the new builder menu + PlayMode the light scene); PlayMode smoke test of the 4 pool modes + 5+2 tests; the dirty working tree (all verified work is UNCOMMITTED — at risk from another reset; recommend a scoped local commit).

## 2026-12-05 ~08:47 — commit done + Bay5/6 live measurement attempt (blocked, scene re-flushed but intact)
- **Committed** the verified work (local, no push): HEAD `7d2c1020` — 23 scoped files (rules/win-layer + auto-scale + bridge wiring + director fallback + builder + tests + LOCK). `NineBallRules.cs` left uncommitted (prior session's edit, not mine). Work is now safe from another reset.
- Bay5/6 live measurement: launched Unity GUI (loaded WipRoom, RAM 3.88 GB edit-mode), ran menu `147VR/Physics/Build Bay5-6 Physics Test Scene` → it built the scene (bays copied=2, runners=2) BUT emitted many `Cross scene references are not supported: 'BayN_PhysicsRoot(Clone)' ... invalid reference to 'SM_147VR_BayN_Ball_*'` — the bay balls live OUTSIDE the PhysicsRoot, so copying the root alone drops the runner's ballTransforms → the light scene would report balls=0 / OwnsPhysics=false (MISLEADING). Deleted that broken test scene (Recycle Bin).
- Did NOT PlayMode the full WipRoom for the velocity number: it froze the machine earlier (rule #12), and a freeze/reset is worse than a deferred measurement. Physics-moves-balls is already proven headless (PoolSim.Tests smoke + nineball shots); Bay5/6 runners exist (6) + discovery is dynamic + `claimNearestAsFallback` fix is committed — so the wiring/claim layer is sound; only the in-scene OwnsPhysics+velocity number is pending.
- Side effect (honest): opening the GUI again re-serialized `147VR_MainScene_WipRoom.unity` (mtime now 2026-12-05 08:46). Integrity verified: 615 GameObjects, 6 runner refs, NO leaked director/probe objects — logical content preserved, just re-serialized. The 2026-12-04 work IS backed up under `Assets/_Backups/*20261204/` (BarLogo, BarPult2_StagePlacement, Bay6WarningCleanup, floor/walnut variants) so it is recoverable/traceable. Unity quit via `quit_editor` (does not save), RAM restored to 10.35 GB.
- Next (safe, no GUI PlayMode): rewrite the builder to also carry each bay's referenced balls (+ tableTransform) into the light scene and rewire `ballTransforms` via SerializedObject — OR run a batchmode `-executeMethod` headless sim probe (loads scene headless, builds EventSimulator per bay, Shoots, steps, logs velocity; no GUI, no PlayMode, no scene flush). Recommend the batchmode probe.

## 2026-12-05 ~08:53 — Bay5/6 physics MEASURED (batchmode headless probe) — all bays own + move
- Added `Assets/Editor/147VR_Bay56BatchProbe.cs` (committed `e4fcec37`): batchmode `-executeMethod` that opens WipRoom headless, and per `PoolPhysicsEventRunner` does the real `Enabled=true` (TakeOwnership→Build), `Shoot`, steps the runner's own EventSimulator to rest, reports OwnsPhysics + max ball speed. No GUI, no PlayMode, no scene save (WipRoom mtime stayed 08:46 — batchmode does not flush).
- Result (`Logs/Bay56_Physics_Probe.txt`): 6 runners; **Bay5_PhysicsRoot and Bay6_PhysicsRoot both ownsPhysics=True, balls=22, spec=ok, simBuilt=True, maxSpeed=2.499 m/s → MOVING**; Bay1–4 likewise MOVING. => Bay5/6 wiring is VALID and balls run through the sim physics. The earlier "Bay5/6 not claimed" was runtime pose-proximity (one-bay-at-a-time), now covered by `claimNearestAsFallback`.
- The GUI light-scene builder (`147VR_Bay56TestSceneBuilder.cs`, uncommitted) has a known bug: bay balls live outside PhysicsRoot so copying the root drops `ballTransforms` (cross-scene-ref warnings) → that path is superseded by the batchmode probe for measurement. Builder left uncommitted pending a fix if a GUI light scene is still wanted.
- Remaining: PlayMode smoke test of the 4 pool modes in-game + the 5+2 PlayMode tests need the Test Runner (GUI PlayMode — RAM-careful); rules themselves are already proven via `dotnet rules` ALL PASS. Snooker-via-engine unification still optional/not started.

## 2026-12-05 ~08:56 — EditMode test run (batchmode -runTests, headless) — 63/66 pass, 3 pre-existing failures
- `Unity_Safe_Batch_Launch.ps1 -RunTests -TestPlatform EditMode` → EXITED code=2 (= tests ran, some failed; NOT a stall), 0 compile errors. Results `Logs/editmode_results.xml`: **total 66, passed 63, failed 3**.
- The 3 failures are all in the M5 / SnookerBallTracker cue-identity area, NOT the pool rules/win-layer:
  * `M5PostCueReliabilityTests.NotificationFault_IsReported_Without_RollingBack_CommittedState` → `InvalidOperationException: Duplicate cue-ball identity` (M5ShotObservationBuilder.BuildIdentityMap:70).
  * `M5RuntimeTransactionTests.Tracker_CalibrationCueOffTable_EmitsFalseCueOnTable` → `Duplicate cue identity: expected exactly one BallInfo with points==0; found 2`.
  * `M5RuntimeTransactionTests.Tracker_Resolves_CalibrationSphere009_ByPointsZero` → expected null, got a BallInfo.
- Confirmed NOT a regression from this pass: my two commits (7d2c1020, e4fcec37) touch none of `SnookerBallTracker.cs` / `M5ShotObservationBuilder.cs` / the two M5 test files; those files are clean in git (last touched `c0f8c2fc` 2026-11-20). => pre-existing cue-identity bug in calibration-scene handling (two balls mapping to points==0), logged as a NEW backlog item to investigate separately.
- Batchmode -runTests EditMode is SAFE on this box (exited cleanly, no scene flush, no PlayMode). PlayMode tests (the 5+2) remain the GUI-only path.

## 2026-12-05 ~09:21 — 3 queued items done (commit f5e68f71) — EditMode 65/66
- Item 1 (cue-identity): production bug fixed in `SnookerBallTracker.Refresh` — the table root was scanned as a ball and `SnookerPoints("M5CueIdentityTable"/"M5PostCueRig")` matched the "cue" substring → phantom second points==0 cue → "found 2". Fix: skip the root transform in the name scan. Also `M5PostCueReliabilityTests.NotificationFault` needed `LogAssert.Expect` for the applier's exception + "[M5 TXN] State committed…" error logs.
- Item 2 (PlayMode tests 5+2): NOT run — `SoloPracticeUndoAndCueGripTests` loads `147VR_MainScene_WipRoom` (SceneName const) → GUI PlayMode = the anti-freeze-forbidden freeze scenario; batchmode PlayMode also stalls on this box (2/2 prior). The features' PURE logic is already covered headless (`dotnet undo` U1–U11 incl. SoloPractice gate matrix, green). PlayMode wiring assertions remain a manual GUI/Test-Runner task.
- Item 3 (unify Snooker): added pure `SnookerRules.cs` + `PoolRulesEngine` Snooker dispatch + `ConfigureSnooker` + headless Snooker tests (ALL PASS). Additive — SnookerScoreManager's authoritative scoring untouched.
- Gates: `dotnet build` 0/0 + `dotnet run -- rules` ALL PASS; batchmode EditMode 65/66 (compile 0 error). The 1 remaining fail `Tracker_Resolves_CalibrationSphere009_ByPointsZero` is a STALE 09-21 assertion (`Assert.IsNull(FindBall("Sphere.009"))`) vs the 11-20 calibration-cue block that now tracks Sphere.009 (so FindBall correctly finds it). Left for the snooker owner — not pool work, not touched to avoid regressing certified snooker.
- ART-readiness: no blocker from the rules/win-layer/physics side. Pool modes + auto-scale + win-layer + Snooker-in-engine are committed and green; Bay5/6 physics measured MOVING. Open non-blocking items: (a) PlayMode integration tests deferred to GUI, (b) the one stale snooker test assertion, (c) the large uncommitted working tree from prior sessions (not this pass's work).

## 2026-12-05 ~09:41 — junk cleared + took over AURA's lighting bake (commit 2198e41e)
- Junk cleared to Recycle Bin (recoverable): `Assets/_Recovery/` (22 Unity crash-recovery files), `Assets/AuraAudit/` (stray screenshot), 87 AURA scratch files in `Docs/`+`Tools/` (probes/.txt/.png — nothing under Assets referenced them, grep=0). Dirty tree 1533 → ~1430. Kept: `Assets/_Backups/*20261204/`, `.mat` WIP, `.claude/skills`.
- Took over AURA's "bake ต่อ" (owner: AURA freezes the machine). Added `Assets/Editor/QuestLightingBake.cs` (batchmode -executeMethod, NO GUI): Setup / BakeStatic / RealtimeFallback.
- Discovered the scene was NOT build-hostile anymore — AURA's `aura_lightfallback_realtime` had already switched all 67 lights to Realtime (Setup reported nonBaked=67). So the scene was lit + buildable but with 67 realtime lights (Quest-heavy, no GI).
- Ran `BakeStatic` headless: 61 lights → Baked, 6 bay TournamentTableLights → Mixed (soft shadow), ProgressiveGPU res4/512/16/64/32. **Bake completed: EXITED code=0, RAM stayed ~10.9 GB (NO freeze).** Generated `LightingData.asset` + `Lightmap-0_comp_light.exr` (1.4 MB) + dir/shadowmask + 3 ReflectionProbes. Scene no longer build-hostile, has baked GI.
- Safety: BakeStatic does NOT save before baking (abort-safe). Quality is a LOW-RES placeholder (res 4, 1 chart) — raise lightmapResolution for final. Committed `2198e41e` (tool + scene + lightmaps). Owner: open Unity, eyeball the lighting (they watch live); re-bake at higher res when the machine is free.
- Note: the scene file also carries the 2026-12-04 BarLogo/BarPult2 work (now committed here) + prior re-serializations; backups under `Assets/_Backups/*20261204/`.
