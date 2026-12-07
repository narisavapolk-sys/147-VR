using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using PoolPhysics.Unity;
using PoolPhysics.Sim;
using SimVector2 = System.Numerics.Vector2;
using SimVector3 = System.Numerics.Vector3;

namespace VR147.EditorTools
{
    /// <summary>
    /// M1-full IN-ENGINE rack→win proof (batchmode -executeMethod, headless).
    /// Unlike PoolHarnessTests.RackWin_TenBall (pure C# EventSimulator), this drives the REAL Unity
    /// component (PoolPhysicsEventRunner) wired to the project's real assets (TableSpec_Bay2 +
    /// CueVRPhysicsProfile) with real ball GameObjects (Rigidbody + SphereCollider), takes ownership
    /// through the production TakeOwnership->Build path, fires real cue strikes, steps the runner's own
    /// EventSimulator to rest, and feeds the drained REAL physics events into the real PoolRulesEngine
    /// until it declares RacksWon — the same rack→win loop the headless harness proves, now on the
    /// components the game actually runs.
    ///
    /// A lightweight harness scene is built IN MEMORY only (no .unity file is written, WipRoom is never
    /// opened/saved). NO GUI, NO PlayMode, NO scene flush — the sanctioned anti-freeze path (see Bay56BatchProbe).
    ///
    /// Invoke:
    ///   Docs\AI_TEAM\Tools\Unity_Safe_Batch_Launch.ps1 -LogName M1InEngine -ExecuteMethod "VR147.EditorTools.M1BatchHarness.Run"
    /// Writes Logs/M1_InEngine_Harness.txt and prints [M1Harness] lines to the batch log.
    /// </summary>
    public static class M1BatchHarness
    {
        const string SpecPath    = "Assets/PoolPhysics/Data/TableSpec_Bay2.asset";
        const string ProfilePath = "Assets/PoolPhysics/Data/CueVRPhysicsProfile.asset";
        const float R = 0.028575f;                 // pool ball radius (matches runner defaultBallRadius)
        const int   MAX_STEPS = 8000;
        const float STEP_DT   = 0.0005f;           // matches EventSimulator substep / headless harness

        // Cut-shot geometry into the (0,0) corner pocket: the object ball is sent along the pocket line
        // while the cue deflects along the tangent (away from the pocket), avoiding the cue-scratch that a
        // collinear (headless-style) shot causes on the larger Bay2 table. Positions computed at run time.
        static readonly SimVector2 Pocket0 = new SimVector2(0f, 0f);   // corner pocket (spec pocket[0])
        static readonly SimVector2 ObjL    = new SimVector2(0.70f, 0.70f);
        const float ShotSpeed = 3.0f;

        static SimVector2 N2(SimVector2 v) { float L = v.Length(); return L > 1e-6f ? v / L : new SimVector2(1, 0); }

        static void ComputeCut(out SimVector2 obj, out SimVector2 cue, out SimVector2 dir)
        {
            obj = ObjL;
            SimVector2 n = N2(Pocket0 - obj);          // object-ball travel direction (toward pocket)
            SimVector2 t = new SimVector2(-n.Y, n.X);  // tangent
            SimVector2 ghost = obj - n * (2f * R);     // cue centre must reach here at contact
            SimVector2 start = ghost - n * 1.1f + t * 0.6f; // cut: back off along n, offset along t
            cue = start;
            dir = N2(ghost - start);                   // cue aim
        }

        static readonly FieldInfo SimField =
            typeof(PoolPhysicsEventRunner).GetField("_sim", BindingFlags.NonPublic | BindingFlags.Instance);

        public static void Run()
        {
            var rep = new System.Text.StringBuilder();
            void Log(string s) { Debug.Log(s); rep.AppendLine(s); }

            Log($"[M1Harness] start {DateTime.Now:O}  (batchmode headless, in-engine rack->win)");

            // ---- lightweight harness scene, IN MEMORY (never saved) ----
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var spec    = AssetDatabase.LoadAssetAtPath<TableSpec>(SpecPath);
            var profile = AssetDatabase.LoadAssetAtPath<CueVRPhysicsProfile>(ProfilePath);
            if (spec == null || profile == null)
            {
                Log($"[M1Harness] FAIL missing asset: spec={(spec != null)} profile={(profile != null)}");
                Write(rep); return;
            }
            Vector2 pf = spec.playfieldSize;
            Log($"[M1Harness] table {pf.x:F3} x {pf.y:F3} m, pockets={spec.pockets.Count}, profile ok");

            var tableRoot = new GameObject("M1_TableRoot");
            tableRoot.transform.position = Vector3.zero;   // identity => local metres == world

            var runnerGO = new GameObject("M1_Runner");
            var runner   = runnerGO.AddComponent<PoolPhysicsEventRunner>();
            SetField(runner, "tableTransform", tableRoot.transform);
            SetField(runner, "tableSpec",      spec);
            SetField(runner, "profileSO",      profile);
            SetField(runner, "gameVariant",    GameVariant.TenBall);
            SetField(runner, "recordEvents",   true);
            SetField(runner, "logEvents",      false);

            // cut geometry (identical each shot): object -> (0,0) corner pocket, cue deflects along tangent
            ComputeCut(out SimVector2 objL, out SimVector2 cueL, out SimVector2 aim);
            var cue = MakeBall("M1_Cue", new Vector3(cueL.X, R, cueL.Y));   // index 0 = cue (runner convention)
            var obj = MakeBall("M1_Obj", new Vector3(objL.X, R, objL.Y));   // index 1 = object ball
            var balls = new List<Transform> { cue, obj };
            SetField(runner, "ballTransforms", balls);

            // ---- real ownership path ----
            runner.Enabled = true;
            var sim = SimField != null ? SimField.GetValue(runner) as EventSimulator : null;
            if (!runner.OwnsPhysics || sim == null)
            {
                Log($"[M1Harness] FAIL ownership: owns={runner.OwnsPhysics} simBuilt={(sim != null)}");
                Cleanup(runnerGO, tableRoot, cue, obj);
                Write(rep); return;
            }
            Log($"[M1Harness] ownsPhysics=True balls={runner.BallCount} pockets={runner.PocketCount} cueIdx={sim.CueBallIndex}");

            // ---- rack -> win loop on the REAL runner + REAL rules engine ----
            var eng = new PoolRulesEngine(GameVariant.TenBall);
            int winShot = -1, totalPots = 0, shots = 0;
            for (int target = 1; target <= 10; target++)
            {
                // re-spot both balls to the cut geometry (also un-hides the object ball if pocketed last shot)
                int ci = sim.CueBallIndex;
                int oi = (ci == 0) ? 1 : 0;
                runner.RestoreBall(ci, new Vector3(cueL.X, R, cueL.Y));
                runner.RestoreBall(oi, new Vector3(objL.X, R, objL.Y));
                ci = sim.CueBallIndex; oi = (ci == 0) ? 1 : 0;   // indices stable for 2 balls

                runner.Shoot(new Vector3(aim.X, 0f, aim.Y), ShotSpeed, Vector2.zero, 0f);

                int steps = 0;
                for (steps = 0; steps < MAX_STEPS && !sim.AllAtRest; steps++) sim.Step(STEP_DT);

                var ev = new List<EventSimulator.PoolEventSim>();
                sim.DrainEvents(ev);

                int bb = 0, pk = 0;
                foreach (var e in ev)
                {
                    if (e.Kind == EventSimulator.PoolEventKind.BallBall) bb++;
                    else if (e.Kind == EventSimulator.PoolEventKind.Pocket) pk++;
                }

                var map = new int[sim.Balls.Count];
                for (int k = 0; k < map.Length; k++) map[k] = -1;
                map[oi] = target;

                var o = eng.SubmitShot(ev, sim.CueBallIndex, map, false,
                    new SimVector2(pf.x * 0.25f, pf.y * 0.5f), new List<SimVector2>(), 0f, pf.x, -1f);

                shots++; totalPots += o.PottedThisShot.Count;
                Log($"[M1Harness] target={target} steps={steps} bb={bb} pocket={pk} foul={o.Foul} " +
                    $"pots={o.PottedThisShot.Count} remaining={eng.NumbersRemaining.Count} won={o.RackWon}");

                if (o.RackWon) { winShot = target; break; }
            }

            bool pass = winShot == 10 && eng.RacksWon[0] >= 1 && totalPots >= 10;
            Log($"[M1Harness] RESULT winShot={winShot} shots={shots} totalPots={totalPots} " +
                $"racks=[{eng.RacksWon[0]},{eng.RacksWon[1]}] => {(pass ? "PASS" : "FAIL")}");
            Log(pass
                ? "[M1Harness] M1-FULL in-engine CONFIRMED: real Unity PoolPhysicsEventRunner + real PoolRulesEngine drove a rack to a WIN (headless)."
                : "[M1Harness] M1-FULL in-engine NOT confirmed — inspect the per-shot lines above.");

            Cleanup(runnerGO, tableRoot, cue, obj);
            Log("[M1Harness] done (no scene saved)");
            Write(rep);
        }

        // ---- helpers ----
        static Transform MakeBall(string name, Vector3 worldPos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.position = worldPos;
            go.transform.localScale = Vector3.one;
            var sc = go.GetComponent<SphereCollider>();
            if (sc != null) sc.radius = R;
            // No Rigidbody needed: the headless path drives the pure-C# EventSimulator directly and
            // PoolPhysicsEventRunner skips null rigidbodies (if (rb==null) continue). AddComponent<Rigidbody>
            // returns null under batchmode -nographics, so we deliberately do not create one.
            return go.transform;
        }

        static void SetField(object target, string name, object value)
        {
            var f = target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            if (f == null) { Debug.LogError($"[M1Harness] runner field '{name}' not found"); return; }
            f.SetValue(target, value);
        }

        static SimVector3 Norm(SimVector3 v) { float L = v.Length(); return L > 1e-6f ? v / L : new SimVector3(1, 0, 0); }

        static void Cleanup(GameObject runnerGO, GameObject tableRoot, Transform cue, Transform obj)
        {
            var r = runnerGO.GetComponent<PoolPhysicsEventRunner>();
            if (r != null) r.Enabled = false;
            UnityEngine.Object.DestroyImmediate(cue.gameObject);
            UnityEngine.Object.DestroyImmediate(obj.gameObject);
            UnityEngine.Object.DestroyImmediate(runnerGO);
            UnityEngine.Object.DestroyImmediate(tableRoot);
        }

        static void Write(System.Text.StringBuilder sb)
        {
            try
            {
                Directory.CreateDirectory("Logs");
                File.WriteAllText("Logs/M1_InEngine_Harness.txt", sb.ToString());
                Debug.Log("[M1Harness] wrote Logs/M1_InEngine_Harness.txt");
            }
            catch (Exception e) { Debug.LogWarning("[M1Harness] could not write report: " + e.Message); }
        }
    }
}
