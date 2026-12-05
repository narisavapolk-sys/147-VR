using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VR147.EditorTools
{
    /// <summary>
    /// Builds a LIGHTWEIGHT physics test scene containing only Bay5 + Bay6 (copied from the currently
    /// open WipRoom) plus a camera and a light, so OwnsPhysics / post-shot velocity can be measured in
    /// PlayMode WITHOUT loading the full 1,676-object WipRoom — which exhausts this 16 GB machine's RAM
    /// and stalls the editor MCP (documented 2026-12-05). The authority director, rules bridge and cue
    /// grip are bootstrapped automatically at play time by <c>PoolPhysicsAuthorityDirector</c>'s
    /// RuntimeInitializeOnLoadMethod, so nothing else needs to be added here.
    ///
    /// The copy is additive: Bay5/Bay6 are instantiated into a NEW empty scene set as active, so the
    /// open WipRoom scene is never modified or dirtied.
    /// </summary>
    public static class Bay56TestSceneBuilder
    {
        const string OutPath = "Assets/Scenes/147VR_Bay56_PhysicsTest.unity";
        static readonly string[] BayNames = { "Bay5_PhysicsRoot", "Bay6_PhysicsRoot" };

        [MenuItem("147VR/Physics/Build Bay5-6 Physics Test Scene (from open WipRoom)")]
        public static void Build()
        {
            GameObject bay5 = GameObject.Find("Bay5_PhysicsRoot");
            GameObject bay6 = GameObject.Find("Bay6_PhysicsRoot");
            if (bay5 == null && bay6 == null)
            {
                Debug.LogError("[Bay56Test] Neither Bay5_PhysicsRoot nor Bay6_PhysicsRoot found in the open scene. " +
                               "Open Assets/Scenes/147VR_MainScene_WipRoom.unity first.");
                EditorUtility.DisplayDialog("Bay5/6 Test Scene",
                    "Bay5/Bay6 PhysicsRoot not found.\nOpen 147VR_MainScene_WipRoom.unity first, then run this again.", "OK");
                return;
            }

            // Additive empty scene; keep WipRoom loaded and untouched.
            var testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(testScene);

            int copied = 0;
            if (bay5 != null) { Object.Instantiate(bay5); copied++; }
            if (bay6 != null) { Object.Instantiate(bay6); copied++; }

            // A Camera tagged MainCamera so the director's editor head-pose fallback (Camera.main) works.
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.transform.position = new Vector3(-2.0f, 2.6f, 3.2f);
            camGo.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -0.6f, -1.6f));

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Confirm each copied bay actually has a runner (so the owner knows the probe is valid).
            int runners = 0;
            foreach (GameObject root in testScene.GetRootGameObjects())
                runners += root.GetComponentsInChildren<PoolPhysics.Unity.PoolPhysicsEventRunner>(true).Length;

            bool saved = EditorSceneManager.SaveScene(testScene, OutPath);

            Debug.Log($"[Bay56Test] Built {OutPath}: bays copied={copied}, runners found={runners}, saved={saved}. " +
                      "Open it (File > Open Scene, single) and PlayMode — read [Authority] handoff logs to confirm " +
                      "Bay5/Bay6 OwnsPhysics, then fire a shot and read ball velocity. This scene is light, so PlayMode " +
                      "will not exhaust RAM like full WipRoom.");

            if (saved)
            {
                EditorUtility.DisplayDialog("Bay5/6 Test Scene",
                    $"Created {OutPath}\nBays copied: {copied}\nRunners found: {runners}\n\n" +
                    "Open it and PlayMode to measure Bay5/Bay6 OwnsPhysics + velocity.", "OK");
            }
        }

        [MenuItem("147VR/Physics/Build Bay5-6 Physics Test Scene (from open WipRoom)", true)]
        static bool BuildValidate() => !EditorApplication.isPlaying;
    }
}
