using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Read-only (batchmode) probe for AAA lighting item 2: find purple/magenta wall materials and PROPOSE
/// desaturated values WITHOUT changing them (owner approves first — material edits are risky + the
/// council says lock gameplay before chasing look). Reports each candidate material's current _BaseColor
/// and a suggested ~35%-desaturated, slightly-darkened value that keeps a warm-neutral "vintage" tone.
///
/// Invoke: Unity_Safe_Batch_Launch.ps1 -LogName WallAlbedo -ExecuteMethod "WallAlbedoProbe.Run"
/// Writes Logs/Wall_Albedo_Proposal.txt. Does NOT modify any material.
/// </summary>
public static class WallAlbedoProbe
{
    const string ScenePath = "Assets/Scenes/147VR_MainScene_WipRoom.unity";
    static readonly string[] WallHints = { "Wall", "Panel", "Plaster", "Damask", "Backdrop", "Curtain" };

    public static void Run()
    {
        var sb = new StringBuilder();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var seen = new HashSet<Material>();
        int candidates = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (r == null) continue;
            bool nameHit = false; foreach (var h in WallHints) if (r.name.IndexOf(h, System.StringComparison.OrdinalIgnoreCase) >= 0) { nameHit = true; break; }
            if (!nameHit) continue;
            foreach (var mat in r.sharedMaterials)
            {
                if (mat == null || !seen.Add(mat)) continue;
                if (!mat.HasProperty("_BaseColor")) continue;
                Color c = mat.GetColor("_BaseColor");
                float sat = Saturation(c);
                // Flag purple/magenta-ish or highly saturated diffuse that would bleed colour into GI.
                bool purple = c.b > c.g * 1.25f && c.r > c.g * 1.1f && sat > 0.25f;
                if (sat < 0.18f && !purple) continue;
                candidates++;
                Color des = Desaturate(c, 0.35f);   // proposed
                sb.AppendLine($"{mat.name}: cur=({c.r:F2},{c.g:F2},{c.b:F2}) sat={sat:F2}{(purple ? " PURPLE-BLEED" : "")}  ->  propose=({des.r:F2},{des.g:F2},{des.b:F2})");
            }
        }
        sb.Insert(0, $"[wallalbedo] candidate saturated/purple materials={candidates} (PROPOSAL ONLY — not applied; owner approves before edit + re-bake)\n");
        Debug.Log("[WallAlbedo]\n" + sb);
        try { Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/Wall_Albedo_Proposal.txt", sb.ToString()); } catch { }
    }

    static float Saturation(Color c)
    {
        float mx = Mathf.Max(c.r, c.g, c.b), mn = Mathf.Min(c.r, c.g, c.b);
        return mx <= 0f ? 0f : (mx - mn) / mx;
    }

    static Color Desaturate(Color c, float amount)
    {
        float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        float r = Mathf.Lerp(c.r, lum, amount);
        float g = Mathf.Lerp(c.g, lum, amount);
        float b = Mathf.Lerp(c.b, lum, amount);
        // slight darken to reduce bounce energy (vintage, not neon)
        return new Color(r * 0.9f, g * 0.9f, b * 0.9f, c.a);
    }
}
