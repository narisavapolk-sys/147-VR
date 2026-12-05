using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using PoolPhysics.Unity;
using PoolPhysics.Sim;

namespace VR147.EditorTools
{
    /// <summary>
    /// Headless Bay5/Bay6 physics measurement (batchmode -executeMethod). Loads WipRoom WITHOUT the GUI
    /// (no PlayMode, no scene save/flush, auto-quits), and for each bay's PoolPhysicsEventRunner: takes
    /// ownership (the real TakeOwnership->Build path), fires a fixed cue shot, steps the runner's own
    /// EventSimulator to rest, and reports whether it owns physics + the max ball speed reached.
    ///
    /// Invoke:  Unity_Safe_Batch_Launch.ps1 -LogName Bay56Probe -ExecuteMethod "VR147.EditorTools.Bay56BatchProbe.Run"
    /// Writes Logs/Bay56_Physics_Probe.txt and prints [Bay56Probe] lines to the batch log.
    /// </summary>
    public static class Bay56BatchProbe
    {
        const string ScenePath = "Assets/Scenes/147VR_MainScene_WipRoom.unity";
        static readonly FieldInfo SimField = typeof(PoolPhysicsEventRunner).GetField("_sim", BindingFlags.NonPublic | BindingFlags.Instance);

        public static void Run()
        {
            var report = new System.Text.StringBuilder();
            void Log(string s) { Debug.Log(s); report.AppendLine(s); }

            Log($"[Bay56Probe] start {DateTime.Now:O}");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) { Log("[Bay56Probe] FAILED to open " + ScenePath); Write(report); return; }

            var runners = UnityEngine.Object.FindObjectsByType<PoolPhysicsEventRunner>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Log($"[Bay56Probe] runners in scene = {runners.Length}");

            foreach (var r in runners)
            {
                string bay = r.BayName;
                bool interesting = bay.IndexOf("Bay5", StringComparison.OrdinalIgnoreCase) >= 0
                                || bay.IndexOf("Bay6", StringComparison.OrdinalIgnoreCase) >= 0;
                // Report all, but flag Bay5/Bay6 explicitly.
                r.Enabled = true;                       // TakeOwnership -> Build (real wiring path)
                bool owns = r.OwnsPhysics;
                var sim = SimField != null ? SimField.GetValue(r) as EventSimulator : null;

                float maxSpeed = 0f;
                int steps = 0;
                if (owns && sim != null)
                {
                    r.Shoot(new Vector3(1f, 0f, 0f), 2.5f, Vector2.zero, 0f);
                    for (steps = 0; steps < 6000 && !sim.AllAtRest; steps++)
                    {
                        sim.Step(0.0005f);
                        for (int b = 0; b < sim.Balls.Count; b++)
                        {
                            var ball = sim.Balls[b];
                            if (!ball.Pocketed)
                            {
                                float v = ball.Velocity.Length();
                                if (v > maxSpeed) maxSpeed = v;
                            }
                        }
                    }
                }
                r.Enabled = false;                      // release back to PhysX

                string tag = interesting ? "  <== Bay5/6" : "";
                string specStr = r.Spec != null ? "ok" : "NULL";
                string motion = maxSpeed > 0.05f ? "MOVING" : (owns ? "owns-but-no-motion" : "NOT-OWNED-PhysX");
                Log($"[Bay56Probe] {bay}: ownsPhysics={owns} balls={r.BallCount} pockets={r.PocketCount} " +
                    $"r={r.BallRadius:F5} spec={specStr} simBuilt={(sim != null)} " +
                    $"maxSpeed={maxSpeed:F3} m/s steps={steps} => {motion}{tag}");
            }

            Log("[Bay56Probe] done");
            Write(report);
        }

        static void Write(System.Text.StringBuilder sb)
        {
            try
            {
                Directory.CreateDirectory("Logs");
                File.WriteAllText("Logs/Bay56_Physics_Probe.txt", sb.ToString());
            }
            catch (Exception e) { Debug.LogWarning("[Bay56Probe] could not write report: " + e.Message); }
        }
    }
}
