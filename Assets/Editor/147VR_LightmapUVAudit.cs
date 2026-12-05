using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Headless (batchmode -nographics) lighting + UV audit for WipRoom after a bake. Graphics-free
/// (no ReadPixels/Blit — those need a GPU device unavailable under -nographics). Diagnoses the
/// "weird lighting" the owner sees (floor, bar front panel, 147VR logo) via the inputs that actually
/// determine baked-GI correctness: lightmap assignment, UV2 presence, and UV2 packing coverage.
///
/// Invoke: Unity_Safe_Batch_Launch.ps1 -LogName LightAudit -ExecuteMethod "LightmapUVAudit.Run"
/// Writes Logs/Lightmap_UV_Audit.txt. Read-only: does not modify the scene.
/// </summary>
public static class LightmapUVAudit
{
    const string ScenePath = "Assets/Scenes/147VR_MainScene_WipRoom.unity";
    static readonly (string match, string label)[] Targets = new[]
    {
        ("Floor", "floor"), ("Walnut", "floor-walnut"), ("Parquet", "floor-parquet"),
        ("BarPult", "bar-front-panel"), ("Welcome", "147VR-logo/welcome"), ("Neon", "neon"),
        ("Marquee", "marquee"), ("FELT", "table-felt"), ("TABLE SURFACE", "table-surface"),
        ("Curtain", "curtain"), ("Ceiling", "ceiling"), ("Coffer", "ceiling-coffer"),
    };

    public static void Run()
    {
        var sb = new StringBuilder();
        var sc = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!sc.IsValid()) { Emit("[LightAudit] scene open FAILED"); return; }

        int baked = 0, mixed = 0, rt = 0, dynShadow = 0;
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l == null) continue;
            if (l.lightmapBakeType == LightmapBakeType.Baked) baked++;
            else if (l.lightmapBakeType == LightmapBakeType.Mixed) mixed++;
            else rt++;
            if (l.shadows != LightShadows.None && l.lightmapBakeType != LightmapBakeType.Baked) dynShadow++;
        }
        var lms = LightmapSettings.lightmaps;
        sb.AppendLine($"[lights] baked={baked} mixed={mixed} realtime={rt} dynamicShadowLights={dynShadow} (Quest budget: dynamic shadow <=1)");
        sb.AppendLine($"[lightmaps] count={lms.Length}; per-chart res: " + string.Join(", ", System.Array.ConvertAll(lms, lm => lm.lightmapColor != null ? lm.lightmapColor.width + "x" + lm.lightmapColor.height : "null")));

        var seen = new HashSet<Mesh>();
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (r == null) continue;
            string n = r.name; string label = null;
            foreach (var t in Targets) if (n.IndexOf(t.match, StringComparison.OrdinalIgnoreCase) >= 0) { label = t.label; break; }
            if (label == null) continue;

            Mesh m = null;
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null) m = mf.sharedMesh;
            if (m == null) { sb.AppendLine($"[surf] {label} '{n}': NO MeshFilter/mesh (skip)"); continue; }
            if (!seen.Add(m)) continue;

            Vector2[] uv2 = null;
            try { uv2 = m.uv2; } catch { }
            int lmIdx = r.lightmapIndex;
            bool bakedIn = lmIdx >= 0 && lmIdx < lms.Length;

            string uvInfo = "NO UV2 -> baked GI broken";
            if (uv2 != null && uv2.Length > 0)
            {
                double cov = UV2Coverage(m);
                Vector2 mn = new Vector2(float.MaxValue, float.MaxValue), mx = new Vector2(float.MinValue, float.MinValue);
                foreach (var p in uv2) { mn.x = Math.Min(mn.x, p.x); mn.y = Math.Min(mn.y, p.y); mx.x = Math.Max(mx.x, p.x); mx.y = Math.Max(mx.y, p.y); }
                uvInfo = $"UV2 n={uv2.Length} bounds=({mn.x:F2},{mn.y:F2})-({mx.x:F2},{mx.y:F2}) coverage={cov:F2}x {(cov > 1.2 ? "OVERLAP/bleed" : cov < 0.4 ? "SPARSE" : "ok")}";
            }
            sb.AppendLine($"[surf] {label} '{n}' lmIdx={lmIdx}{(bakedIn ? "" : " (UNBAKED)")} {uvInfo}");
        }

        Emit(sb.ToString());
    }

    static double UV2Coverage(Mesh m)
    {
        Vector2[] uv2; try { uv2 = m.uv2; } catch { return -1; }
        if (uv2 == null || uv2.Length < 3) return -1;
        int[] tris = m.triangles;
        double area = 0;
        for (int i = 0; i + 2 < tris.Length && i + 2 < uv2.Length; i += 3)
        {
            if (tris[i] >= uv2.Length || tris[i + 1] >= uv2.Length || tris[i + 2] >= uv2.Length) continue;
            var a = uv2[tris[i]]; var b = uv2[tris[i + 1]]; var c = uv2[tris[i + 2]];
            area += Math.Abs((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y)) * 0.5;
        }
        return area; // vs 1.0 per chart
    }

    static void Emit(string s)
    {
        Debug.Log("[LightAudit]\n" + s);
        try { Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/Lightmap_UV_Audit.txt", s); } catch { }
    }
}
