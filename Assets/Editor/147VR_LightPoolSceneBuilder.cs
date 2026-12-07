#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using PoolPhysics.Unity;
using PoolPhysics.Sim;
using VR147.Authority;
using VR147.Test;
using Object = UnityEngine.Object;

namespace _147VR.Rack
{
    /// <summary>
    /// OWNER-CLICK: builds a LIGHT, self-contained pool test scene and saves it to
    /// Assets/Scenes/147VR_PoolTest_Light.unity. It loads NO WipRoom art (so GUI PlayMode will not
    /// freeze this 16 GB box). Contents: camera + light + one table (PoolPhysicsEventRunner wired to
    /// TableSpec_Bay2 + CueVRPhysicsProfile) with a numbered rack (Ball_1..N + cue at index 0) +
    /// PoolPhysicsAuthorityDirector + PoolPhysicsRulesBridge + LightShotDriver.
    ///
    /// After running: press Play. The director auto-claims the bay; LightShotDriver fires a shot
    /// (Space, or auto after ~2.5 s); watch balls move/settle and [RulesBridge] foul/pts/rackWon logs.
    /// NOTE: this switches the open scene — save any unsaved work in your current scene first.
    /// </summary>
    public static class LightPoolSceneBuilder
    {
        const string OutPath = "Assets/Scenes/147VR_PoolTest_Light.unity";
        const string SpecPath = "Assets/PoolPhysics/Data/TableSpec_Bay2.asset";
        const string ProfilePath = "Assets/PoolPhysics/Data/CueVRPhysicsProfile.asset";
        const float R = 0.028575f;

        [MenuItem("147VR/Physics/Build Light Pool PlayMode Scene (new file)")]
        public static void Build()
        {
            var spec = AssetDatabase.LoadAssetAtPath<TableSpec>(SpecPath);
            var profile = AssetDatabase.LoadAssetAtPath<CueVRPhysicsProfile>(ProfilePath);
            if (spec == null || profile == null)
            {
                Debug.LogError($"[LightScene] missing asset spec={(spec != null)} profile={(profile != null)}");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // camera + light so PlayMode renders
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(2f, 2.4f, -1.6f);
            camGo.transform.LookAt(new Vector3(2f, 0f, 0.9f));

            var lightGo = new GameObject("Directional Light");
            var dl = lightGo.AddComponent<Light>();
            dl.type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // table root at origin => local metres == world
            var tableRoot = new GameObject("TestTable");
            tableRoot.transform.position = Vector3.zero;

            var runnerGo = new GameObject("TestRunner");
            runnerGo.transform.SetParent(tableRoot.transform, worldPositionStays: false);
            var runner = runnerGo.AddComponent<PoolPhysicsEventRunner>();

            Vector2 pf = spec.playfieldSize;
            int max = 10; // TenBall rack; change to 8/9 for EightBall/NineBall
            var balls = BuildRack(tableRoot.transform, pf, max);

            var so = new SerializedObject(runner);
            so.FindProperty("tableTransform").objectReferenceValue = tableRoot.transform;
            so.FindProperty("tableSpec").objectReferenceValue = spec;
            so.FindProperty("profileSO").objectReferenceValue = profile;
            var list = so.FindProperty("ballTransforms");
            list.arraySize = balls.Count;
            for (int i = 0; i < balls.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = balls[i];
            so.FindProperty("gameVariant").enumValueIndex = (int)GameVariant.TenBall;
            so.FindProperty("recordEvents").boolValue = true;
            so.FindProperty("logEvents").boolValue = true;
            so.FindProperty("enabled_override").boolValue = false;
            so.ApplyModifiedProperties();

            var authority = new GameObject("PoolPhysics Authority Director");
            authority.AddComponent<PoolPhysicsAuthorityDirector>();
            authority.AddComponent<PoolPhysicsRulesBridge>();

            var driverGo = new GameObject("Light Shot Driver");
            driverGo.AddComponent<LightShotDriver>();

            if (EditorSceneManager.SaveScene(scene, OutPath))
                Debug.Log($"[LightScene] saved {OutPath}. Press Play, then SPACE (or auto ~2.5s) to fire. " +
                          $"table={pf.x:F2}x{pf.y:F2} rackBalls={balls.Count - 1}+cue");
            else
                Debug.LogError("[LightScene] SaveScene failed for " + OutPath);
        }

        static List<Transform> BuildRack(Transform root, Vector2 pf, int max)
        {
            float W = pf.x, L = pf.y;
            float cueX = W * 0.25f, midZ = L * 0.5f, apexX = W * 0.75f;
            float rowGap = 2f * R * 0.87f, colGap = 2f * R + 0.001f;

            var outList = new List<Transform>();
            outList.Add(MakeBall(root, "CueBall", new Vector2(cueX, midZ)));

            var slots = new List<Vector2>();
            int need = max, row = 0;
            while (need > 0)
            {
                int cnt = System.Math.Min(row + 1, need);
                float x = apexX + row * rowGap;
                for (int k = 0; k < cnt; k++)
                    slots.Add(new Vector2(x, midZ + (k - (cnt - 1) * 0.5f) * colGap));
                need -= cnt; row++;
            }
            for (int i = 0; i < slots.Count; i++)
                outList.Add(MakeBall(root, "Ball_" + (i + 1), slots[i]));   // "Ball_N" -> TryParsePoolNumber
            return outList;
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
            if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }   // null-safe under batchmode
            return go.transform;
        }
    }
}
#endif
