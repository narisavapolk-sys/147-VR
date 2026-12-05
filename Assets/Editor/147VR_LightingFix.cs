using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Batchmode (headless, no GUI/PlayMode) lighting FIX for the issues found by LightmapUVAudit:
///   1. Generate lightmap UV2 on meshes that have none (table surface, bar front panel, ceiling,
///      welcome backdrop) by enabling ModelImporter.generateLightmapUV on their source models + reimport.
///   2. Mark UNBAKED room/static renderers as ContributeGI so the bake gives them lightmap indices.
///   3. Reduce dynamic shadow lights to 1 (keep Bay1 TournamentTableLight Mixed, others Baked) per Quest budget.
///   4. Raise lightmapResolution 4 -> 12 and max size 512 -> 2048 (multiple charts) for sharp GI.
/// Then run QuestLightingBake.BakeStatic (step 5). Read/modify scene+assets; owner authorised the art fix.
///
/// Invoke: Unity_Safe_Batch_Launch.ps1 -LogName LightFix -ExecuteMethod "LightingFix.Run"
/// </summary>
public static class LightingFix
{
    const string ScenePath = "Assets/Scenes/147VR_MainScene_WipRoom.unity";
    const string SettingsPath = "Assets/Settings/147VR_Quest_BakedLighting.lighting";

    // Room/static patterns that SHOULD contribute GI when currently unbaked. Excludes dynamic/dust/lights/balls.
    static readonly string[] StaticInclude =
    {
        "Coffer","Ceiling","Wall","Floor","DrumHead","BarPult","Bar","Welcome","Curtain","Ornament",
        "Panel","Sunburst","Trim","Gallery","Stage","Backdrop","Picture","Frame","Shelf","Statue",
        "Plant","Cornice","Molding","Column","Arch","Rug","Carpet","TABLE SURFACE","FELT"
    };
    static readonly string[] StaticExclude = { "Dust","Particle","Light","Ball","Cue","Camera","Collider","Trigger","Volume","Reflection" };

    public static void Run()
    {
        var sb = new StringBuilder();
        var sc = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!sc.IsValid()) { Emit("scene open FAILED"); return; }

        // ---- Step 1: generate UV2 on meshes missing it ----
        var modelPaths = new HashSet<string>();
        int missingUv2Meshes = 0;
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (r == null) continue;
            var mf = r.GetComponent<MeshFilter>();
            Mesh m = mf != null ? mf.sharedMesh : null;
            if (m == null) continue;
            bool hasUv2 = false; try { hasUv2 = m.uv2 != null && m.uv2.Length > 0; } catch { }
            if (hasUv2) continue;
            missingUv2Meshes++;
            string path = AssetDatabase.GetAssetPath(m);
            if (!string.IsNullOrEmpty(path) && (path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith(".obj", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".max", StringComparison.OrdinalIgnoreCase)))
                modelPaths.Add(path);
        }
        int reimported = 0;
        foreach (var p in modelPaths)
        {
            var imp = AssetImporter.GetAtPath(p) as ModelImporter;
            if (imp == null) continue;
            var so = new SerializedObject(imp);
            var prop = so.FindProperty("generateSecondaryUV");
            if (prop == null) { sb.AppendLine("[uv2] no generateSecondaryUV prop on " + p); continue; }
            if (!prop.boolValue)
            {
                prop.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                imp.SaveAndReimport();
                reimported++;
                sb.AppendLine("[uv2] reimported model (generateLightmapUV on): " + p);
            }
        }
        sb.AppendLine($"[uv2] meshes missing UV2={missingUv2Meshes} source models reimported={reimported}");

        // ---- Step 2: mark UNBAKED room meshes ContributeGI ----
        int marked = 0;
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (r == null) continue;
            if (r.lightmapIndex >= 0) continue;                 // already baked
            string n = r.name;
            bool inc = false; foreach (var k in StaticInclude) if (n.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) { inc = true; break; }
            if (!inc) continue;
            bool exc = false; foreach (var k in StaticExclude) if (n.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) { exc = true; break; }
            if (exc) continue;
            var go = r.gameObject;
            var flags = GameObjectUtility.GetStaticEditorFlags(go);
            if ((flags & StaticEditorFlags.ContributeGI) == 0)
            {
                GameObjectUtility.SetStaticEditorFlags(go, flags | StaticEditorFlags.ContributeGI);
                marked++;
            }
        }
        sb.AppendLine($"[static] renderers marked ContributeGI={marked}");

        // ---- Step 3: dynamic shadow lights -> 1 (keep Bay1 Mixed, others Baked) ----
        int dyn = 0, mixedKept = 0, bakedDowngraded = 0;
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l == null) continue;
            bool baySpot = l.name.StartsWith("Bay") && l.name.Contains("TournamentTableLight");
            if (baySpot)
            {
                if (mixedKept == 0) { l.lightmapBakeType = LightmapBakeType.Mixed; l.shadows = LightShadows.Soft; mixedKept++; }
                else { l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.None; bakedDowngraded++; }
                EditorUtility.SetDirty(l);
            }
            else if (l.shadows != LightShadows.None && l.lightmapBakeType != LightmapBakeType.Baked)
            { l.shadows = LightShadows.None; EditorUtility.SetDirty(l); }   // no other dynamic shadows
            if (l.shadows != LightShadows.None && l.lightmapBakeType != LightmapBakeType.Baked) dyn++;
        }
        sb.AppendLine($"[shadow] keptMixed={mixedKept} baySpotsToBaked={bakedDowngraded} dynamicShadowNow={dyn} (budget <=1)");

        // ---- Step 4: raise resolution ----
        var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsPath);
        if (s != null)
        {
            s.lightmapResolution = 12f;
            s.lightmapMaxSize = 2048;
            s.directSampleCount = 32;
            s.indirectSampleCount = 128;
            EditorUtility.SetDirty(s);
            sb.AppendLine("[res] lightmapResolution=12 maxSize=2048 d32 i128");
        }

        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc);
        AssetDatabase.SaveAssets();
        sb.AppendLine("PREP DONE. Next: run QuestLightingBake.BakeStatic (re-bake at res 12).");
        Emit(sb.ToString());
    }

    static void Emit(string s)
    {
        Debug.Log("[LightingFix]\n" + s);
        try { Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/LightingFix.txt", s); } catch { }
    }

    // Diagnostic: dump ModelImporter serialized property names to find the lightmap-UV toggle in Unity 6.
    public static void DumpProps()
    {
        var sb = new StringBuilder();
        string[] samples = { "Assets/AAA/ImportedSnooker/Bay1Visual/147VR_Bay1_TableVisual.fbx", "Assets/AAA/LockedCeiling/147VR_Ceiling_BlenderExact.fbx" };
        foreach (var p in samples)
        {
            var imp = AssetImporter.GetAtPath(p);
            if (imp == null) { sb.AppendLine(p + " -> importer null"); continue; }
            sb.AppendLine(p + " (" + imp.GetType().Name + "):");
            var so = new SerializedObject(imp);
            var it = so.GetIterator();
            bool enter = true;
            while (it.Next(enter))
            {
                enter = true;
                if (it.name.ToLowerInvariant().Contains("uv") || it.name.ToLowerInvariant().Contains("lightmap") ||
                    it.name.ToLowerInvariant().Contains("wrapp") || it.name.ToLowerInvariant().Contains("atlas"))
                    sb.AppendLine("   " + it.propertyPath + " = " + it.propertyType);
            }
        }
        Emit(sb.ToString());
    }
}
