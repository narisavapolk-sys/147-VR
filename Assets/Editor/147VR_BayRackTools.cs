#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using PoolPhysics.Unity;
using PoolPhysics.Sim;
using Object = UnityEngine.Object;

namespace _147VR.Rack
{
    /// <summary>
    /// OWNER-CLICK tool to make the EMPTY bays playable (SceneSurvey 2026-12-07: Bay2/5/6 have 22
    /// snooker balls wired; Bay1 [Snooker], Bay3 [EightBall], Bay4 [NineBall] have a runner but ZERO
    /// balls). Pass C only WIRES existing balls — it never creates them — which is why those stayed empty.
    ///
    ///  - Numbered pool bay (EightBall/NineBall/TenBall/Rotation/Straight): creates a triangle rack of
    ///    primitives named "Ball_1..N" (which PoolBallIdentity.TryParsePoolNumber reads; the imported
    ///    "Sphere.NNN" names do NOT) + cue at index 0, wires ballTransforms.
    ///  - Empty SNOOKER bay (Bay1): CLONES the rack of a donor snooker bay (Bay2/5/6) — same relative
    ///    positions + snooker-keyword names (White_CueBall / Red_0NN / Yellow..Black) so SnookerPoints
    ///    reads them — giving a rack "เหมือน Bay2/5/6".
    ///
    /// DRY RUN writes nothing. APPLY is Undoable and does NOT save (owner reviews + saves).
    /// Must run from the Unity GUI with WipRoom open (batchmode cannot headless-load WipRoom here).
    /// </summary>
    public static class BayRackTools
    {
        const float R = 0.028575f;

        [MenuItem("147VR/Physics/Rack Empty Bays — Dry Run (Read-Only)")]
        public static void DryRun() => Run(apply: false);

        [MenuItem("147VR/Physics/Rack Empty Bays — Apply (Undoable / No Save)")]
        public static void Apply() => Run(apply: true);

        static void Run(bool apply)
        {
            var rep = new StringBuilder($"[Rack] {(apply ? "APPLY" : "DRY-RUN")} {DateTime.Now:HH:mm:ss}\n");
            var runners = Object.FindObjectsByType<PoolPhysicsEventRunner>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            rep.AppendLine($"[Rack] runners in scene = {runners.Length}");
            int touched = 0, skipped = 0;

            foreach (var r in runners)
            {
                if (r.BallCount > 0) { rep.AppendLine($"  - {r.BayName}: already has {r.BallCount} balls, skipped"); skipped++; continue; }

                if (r.Variant == GameVariant.Snooker)
                {
                    if (SnookerRack(r, runners, apply, rep)) touched++; else skipped++;
                    continue;
                }

                int max = MaxFor(r.Variant);
                if (max <= 0) { rep.AppendLine($"  - {r.BayName}: variant {r.Variant} not auto-rackable"); skipped++; continue; }
                if (WirePoolBay(r, max, apply, rep)) touched++; else skipped++;
            }

            rep.AppendLine($"[Rack] {(apply ? "created" : "planned")} bays={touched} skipped={skipped}");
            try { Directory.CreateDirectory("Logs"); File.WriteAllText($"Logs/Rack_{(apply ? "Apply" : "DryRun")}.txt", rep.ToString()); } catch { }
            Debug.Log("[Rack] " + rep);
            if (apply)
            {
                EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                Debug.Log("[Rack] scene marked DIRTY (NOT saved). Review racks in the viewport, then Ctrl+S to persist or Ctrl+Z to revert.");
            }
        }

        static int MaxFor(GameVariant v) => v switch
        {
            GameVariant.EightBall => 8,
            GameVariant.NineBall => 9,
            GameVariant.TenBall => 10,
            GameVariant.Rotation => 15,
            GameVariant.Straight => 15,
            _ => 0,
        };

        // ---------- numbered pool rack ----------
        static bool WirePoolBay(PoolPhysicsEventRunner r, int max, bool apply, StringBuilder rep)
        {
            Transform root = r.TableRootTransform;
            Vector2 pf = r.PlayfieldSize;
            if (root == null || pf.x <= 0f || pf.y <= 0f)
            { rep.AppendLine($"  x {r.BayName}: no tableTransform/playfield — cannot rack"); return false; }

            float W = pf.x, L = pf.y;
            float cueX = W * 0.25f, midZ = L * 0.5f, apexX = W * 0.75f;
            float rowGap = 2f * R * 0.87f, colGap = 2f * R + 0.001f;

            var slots = new List<Vector2>();
            int need = max, row = 0;
            while (need > 0)
            {
                int cnt = Math.Min(row + 1, need);
                float x = apexX + row * rowGap;
                for (int k = 0; k < cnt; k++)
                    slots.Add(new Vector2(x, midZ + (k - (cnt - 1) * 0.5f) * colGap));
                need -= cnt; row++;
            }
            rep.AppendLine($"  {r.BayName}: POOL variant={r.Variant} rack={slots.Count} (1..{max}) cue@({cueX:F2},{midZ:F2}) apex=({apexX:F2},{midZ:F2})");
            if (!apply) return true;

            var balls = new List<Transform> { MakeBall(root, r.BayName + "_CueBall", new Vector2(cueX, midZ)) };
            for (int i = 0; i < slots.Count; i++) balls.Add(MakeBall(root, r.BayName + "_Ball_" + (i + 1), slots[i]));
            WireRunner(r, balls);
            rep.AppendLine($"    -> wired {balls.Count} balls (cue index 0)");
            return true;
        }

        // ---------- snooker rack (clone a donor bay) ----------
        static bool SnookerRack(PoolPhysicsEventRunner r, PoolPhysicsEventRunner[] all, bool apply, StringBuilder rep)
        {
            Transform root = r.TableRootTransform;
            if (root == null) { rep.AppendLine($"  x {r.BayName}: SNOOKER but no tableTransform"); return false; }

            PoolPhysicsEventRunner donor = null;
            foreach (var d in all)
                if (d != r && d.Variant == GameVariant.Snooker && d.BallCount > 0 && d.TableRootTransform != null) { donor = d; break; }

            if (donor != null)
            {
                string donorTok = BayToken(donor.BayName), tgtTok = BayToken(r.BayName);
                var items = new List<(string name, Vector2 local)>();
                for (int i = 0; i < donor.BallCount; i++)
                {
                    var t = donor.BallTransformAt(i);
                    if (t == null) continue;
                    Vector3 lp = donor.TableRootTransform.InverseTransformPoint(t.position);
                    string nm = (!string.IsNullOrEmpty(donorTok) && !string.IsNullOrEmpty(tgtTok))
                        ? t.name.Replace(donorTok, tgtTok) : t.name;
                    items.Add((nm, new Vector2(lp.x, lp.z)));
                }
                items.Sort((a, b) => (IsCue(a.name) ? 0 : 1).CompareTo(IsCue(b.name) ? 0 : 1)); // cue first
                rep.AppendLine($"  {r.BayName}: SNOOKER clone from {donor.BayName} — balls={items.Count} (snooker-keyword names)");
                if (!apply) return true;

                var balls = new List<Transform>();
                foreach (var it in items) balls.Add(MakeBall(root, it.name, it.local));
                WireRunner(r, balls);
                rep.AppendLine($"    -> wired {balls.Count} balls (cue index 0)");
                return true;
            }

            // fallback: standard snooker layout (no donor present)
            rep.AppendLine($"  {r.BayName}: SNOOKER, no donor — standard layout");
            if (!apply) return true;
            var outB = StandardSnooker(r.PlayfieldSize, root);
            WireRunner(r, outB);
            rep.AppendLine($"    -> wired {outB.Count} balls");
            return true;
        }

        static List<Transform> StandardSnooker(Vector2 pf, Transform root)
        {
            float W = pf.x, L = pf.y, midZ = L * 0.5f;
            float baulk = W * 0.20f, foot = W * 0.75f, black = W * 0.90f;
            float dR = 0.29f;
            var list = new List<Transform>();
            list.Add(MakeBall(root, "CueBall_White", new Vector2(baulk, midZ + dR * 0.5f)));
            list.Add(MakeBall(root, "Ball_Yellow", new Vector2(baulk, midZ - dR)));
            list.Add(MakeBall(root, "Ball_Green", new Vector2(baulk, midZ + dR)));
            list.Add(MakeBall(root, "Ball_Brown", new Vector2(baulk, midZ)));
            list.Add(MakeBall(root, "Ball_Blue", new Vector2(W * 0.5f, midZ)));
            list.Add(MakeBall(root, "Ball_Pink", new Vector2(foot, midZ)));
            list.Add(MakeBall(root, "Ball_Black", new Vector2(black, midZ)));
            float rowGap = 2f * R * 0.87f, colGap = 2f * R + 0.001f;
            int n = 1;
            for (int row = 0; row < 5 && n <= 15; row++)
            {
                int cnt = row + 1;
                float x = foot + 0.15f + row * rowGap;
                for (int k = 0; k < cnt && n <= 15; k++)
                {
                    float z = midZ + (k - (cnt - 1) * 0.5f) * colGap;
                    list.Add(MakeBall(root, "Ball_Red_" + n.ToString("000"), new Vector2(x, z)));
                    n++;
                }
            }
            return list;
        }

        static string BayToken(string bayName)
        {
            var m = Regex.Match(bayName ?? "", @"Bay\d+");
            return m.Success ? m.Value : "";
        }
        static bool IsCue(string name)
        {
            name = (name ?? "").ToLowerInvariant();
            return name.Contains("cue") || name.Contains("white");
        }

        static void WireRunner(PoolPhysicsEventRunner r, List<Transform> balls)
        {
            var so = new SerializedObject(r);
            var list = so.FindProperty("ballTransforms");
            list.arraySize = balls.Count;
            for (int i = 0; i < balls.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = balls[i];
            so.FindProperty("recordEvents").boolValue = true;
            so.FindProperty("enabled_override").boolValue = false;   // stay in PhysX until director claims
            so.ApplyModifiedProperties();
        }

        static Transform MakeBall(Transform root, string name, Vector2 local)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(root, worldPositionStays: false);
            go.transform.localPosition = new Vector3(local.x, R, local.y);
            go.transform.localScale = Vector3.one;
            var sc = go.GetComponent<SphereCollider>();
            if (sc != null) sc.radius = R;
            var rb = go.GetComponent<Rigidbody>() ?? go.AddComponent<Rigidbody>();
            if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }
            Undo.RegisterCreatedObjectUndo(go, "Rack ball " + name);
            return go.transform;
        }
    }
}
#endif
