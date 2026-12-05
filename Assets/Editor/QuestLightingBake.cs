using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Takes over the WipRoom lighting that AURA left build-hostile (26 lights in Baked mode, 0 lightmaps,
/// only the 7 realtime lights illuminate). Every method runs headless via batchmode -executeMethod —
/// NO GUI, per the project anti-freeze rule. Three steps, usable independently:
///
///   Setup()            — apply the cheap-bake settings + make only the 6 bay tournament spots cast
///                        baked soft shadows, all other baked lights shadowless. Light, no bake.
///   Bake()             — run Lightmapping.Bake() with those cheap settings and report lightmap count.
///                        This is the heavy step; run only when the machine has headroom.
///   RealtimeFallback() — if a bake is not viable now, switch the baked lights to Realtime so the scene
///                        is lit + buildable immediately (no lightmaps). Higher per-frame cost on Quest,
///                        but unblocks ART iteration without a bake.
///
/// Invoke: Unity_Safe_Batch_Launch.ps1 -LogName X -ExecuteMethod "VR147.EditorTools.QuestLightingBake.Setup"
/// </summary>
public static class QuestLightingBake
{
    const string SettingsPath = "Assets/Settings/147VR_Quest_BakedLighting.lighting";
    const string ScenePath = "Assets/Scenes/147VR_MainScene_WipRoom.unity";

    static LightingSettings LoadSettings()
    {
        var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsPath);
        if (s == null) Debug.LogWarning("[LightingBake] settings asset not found: " + SettingsPath);
        return s;
    }

    static UnityEngine.SceneManagement.Scene Open()
    {
        var sc = UnityEngine.SceneManagement.SceneManager.GetSceneByName("147VR_MainScene_WipRoom");
        if (!sc.IsValid() || !sc.isLoaded)
            sc = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        return sc;
    }

    public static void Setup()
    {
        var log = new StringBuilder();
        var sc = Open();
        var s = LoadSettings();
        if (s != null)
        {
            s.lightmapResolution = 4f;
            s.lightmapMaxSize = 512;
            s.directSampleCount = 16;
            s.indirectSampleCount = 64;
            s.environmentSampleCount = 32;
            s.maxBounces = 1;
            s.ao = true; s.aoMaxDistance = 1f;
            EditorUtility.SetDirty(s);
            log.AppendLine("settings res=4 max=512 d16 i64 e32 bounces1 ao=on");
        }
        int bakedShadow = 0, bakedNoShadow = 0, other = 0;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l == null) continue;
            bool baySpot = l.name.StartsWith("Bay") && l.name.Contains("TournamentTableLight");
            if (l.lightmapBakeType == LightmapBakeType.Baked)
            {
                l.shadows = baySpot ? LightShadows.Soft : LightShadows.None;
                if (baySpot) bakedShadow++; else bakedNoShadow++;
                EditorUtility.SetDirty(l);
            }
            else other++;
        }
        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc);
        AssetDatabase.SaveAssets();
        log.AppendLine("bakedShadow=" + bakedShadow + " bakedNoShadow=" + bakedNoShadow + " nonBaked=" + other);
        Report(log);
    }

    public static void Bake()
    {
        var log = new StringBuilder();
        Open();
        log.AppendLine("bake starting: running=" + Lightmapping.isRunning + " lightmaps=" + LightmapSettings.lightmaps.Length);
        Lightmapping.Bake();   // synchronous; blocks until done
        log.AppendLine("bake done. lightmaps=" + LightmapSettings.lightmaps.Length);
        var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc);
        AssetDatabase.SaveAssets();
        Report(log);
    }

    public static void BakeStatic()
    {
        var log = new StringBuilder();
        var sc = Open();
        int baked = 0, mixed = 0;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l == null) continue;
            bool baySpot = l.name.StartsWith("Bay") && l.name.Contains("TournamentTableLight");
            // Quest budget: at most 1 dynamic (Mixed) shadow light. First bay spot stays Mixed, rest Baked.
            if (baySpot && mixed == 0) { l.lightmapBakeType = LightmapBakeType.Mixed; l.shadows = LightShadows.Soft; mixed++; }
            else { l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.None; baked++; }
            EditorUtility.SetDirty(l);
        }
        // Do NOT save before baking: if the bake is aborted (freeze guard), the scene file stays in its
        // current functional state instead of being left with baked-mode lights and zero lightmaps.
        log.AppendLine("modes set baked=" + baked + " mixed=" + mixed + "; baking (cheap settings)...");
        Lightmapping.Bake();
        log.AppendLine("bake done. lightmaps=" + LightmapSettings.lightmaps.Length);
        var sc2 = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(sc2);
        EditorSceneManager.SaveScene(sc2);
        AssetDatabase.SaveAssets();
        Report(log);
    }

    public static void RealtimeFallback()
    {
        var log = new StringBuilder();
        var sc = Open();
        int changed = 0;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l == null || l.lightmapBakeType == LightmapBakeType.Realtime) continue;
            bool baySpot = l.name.StartsWith("Bay") && l.name.Contains("TournamentTableLight");
            l.lightmapBakeType = LightmapBakeType.Realtime;
            l.shadows = baySpot ? LightShadows.Soft : LightShadows.None;
            EditorUtility.SetDirty(l);
            changed++;
        }
        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc);
        AssetDatabase.SaveAssets();
        log.AppendLine("realtimeFallback: lights switched=" + changed + " (no lightmaps; scene lit + buildable)");
        Report(log);
    }

    // AAA re-bake per counsel+designer: neutralize the baked ambient (the #1 magenta cause),
    // cap dynamic shadow lights at 2 (table spots), raise texel density + bounces/indirect for a
    // multi-chart sharp GI. Headless; saves only after the bake completes.
    public static void AAAFix()
    {
        var log = new StringBuilder();
        var sc = Open();

        // 1) Ambient: neutral, NOT purple, undo AURA's ~2.2x boost.
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.5f, 0.52f, 0.55f);   // neutral-cool grey, saturation ~0.05

        // 2) Light mix: 2 hero table spots Mixed+soft shadow (Quest cap 2), rest Baked shadowless.
        int mixed = 0, baked = 0;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l == null) continue;
            bool baySpot = l.name.StartsWith("Bay") && l.name.Contains("TournamentTableLight");
            if (baySpot && mixed < 2) { l.lightmapBakeType = LightmapBakeType.Mixed; l.shadows = LightShadows.Soft; mixed++; }
            else { l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.None; baked++; }
            EditorUtility.SetDirty(l);
        }

        // 3) GI quality: higher texel density (multi-chart), bounces 2, more indirect, tighter AO.
        var s = LoadSettings();
        if (s != null)
        {
            s.lightmapResolution = 24f;
            s.lightmapMaxSize = 2048;
            s.maxBounces = 2;
            s.directSampleCount = 16;
            s.indirectSampleCount = 128;
            s.environmentSampleCount = 64;
            s.ao = true; s.aoMaxDistance = 0.4f;
            EditorUtility.SetDirty(s);
        }

        log.AppendLine($"AAAFix: ambient neutral(0.5,0.52,0.55) mixed={mixed} baked={baked} res=24 bounces=2 indirect=128; baking...");
        Lightmapping.Bake();

        var lms = LightmapSettings.lightmaps;
        log.AppendLine($"bake done. charts={lms.Length}");
        var sc2 = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(sc2);
        EditorSceneManager.SaveScene(sc2);
        AssetDatabase.SaveAssets();
        Report(log);
    }

    static void Report(StringBuilder sb)
    {
        Debug.Log("[LightingBake]\n" + sb);
        try { System.IO.Directory.CreateDirectory("Logs"); System.IO.File.AppendAllText("Logs/LightingBake.txt", sb + System.Environment.NewLine); } catch { }
    }
}
