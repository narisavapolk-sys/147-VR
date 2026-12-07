using UnityEngine;
using PoolPhysics.Unity;

namespace VR147.Test
{
    /// <summary>
    /// Minimal input for the LIGHT pool test scene so the live loop is demonstrable in the Editor
    /// without a VR controller. On PlayMode (or on Space) it fires one cue shot at the claimed bay once
    /// the bay owns physics AND is at rest — the exact boundary the live PoolPhysicsRulesBridge settles on.
    /// The AuthorityDirector auto-claims a bay at PlayMode (RuntimeInitializeOnLoad bootstrap), so the
    /// shot flows runner -> EventSimulator -> rules bridge -> win-layer, and [RulesBridge] logs appear.
    /// </summary>
    public sealed class LightShotDriver : MonoBehaviour
    {
        [Tooltip("Key that fires a shot (repeatable).")]
        public KeyCode fireKey = KeyCode.Space;
        [Tooltip("Auto-fire once this many seconds after PlayMode starts (so you see the loop without input).")]
        public float autoFireAfterSeconds = 2.5f;
        [Tooltip("Cue speed in m/s.")]
        public float speed = 3.5f;
        [Tooltip("Aim at the rack apex (break) or straight down the table.")]
        public bool aimAtRack = true;

        PoolPhysicsEventRunner _runner;
        bool _autoFired;

        void Update()
        {
            if (_runner == null) _runner = FindFirstObjectByType<PoolPhysicsEventRunner>();
            if (_runner == null || !_runner.OwnsPhysics || !_runner.AtRest) return;

            bool fire = UnityEngine.Input.GetKeyDown(fireKey) || (!_autoFired && Time.timeSinceLevelLoad >= autoFireAfterSeconds);
            if (!fire) return;
            _autoFired = true;

            Vector3 dir = Aim();
            _runner.Shoot(dir, speed, Vector2.zero, 0f);
            Debug.Log($"[LightShot] fired bay={_runner.BayName} dir={dir} speed={speed:F2} balls={_runner.BallCount}");
        }

        Vector3 Aim()
        {
            Transform root = _runner.TableRootTransform;
            if (root == null) return Vector3.forward;
            Vector2 pf = _runner.PlayfieldSize;
            Vector3 cuePos = _runner.BallTransformAt(_runner.CueBallIndex) is Transform c ? c.position : root.position;
            Vector3 target = aimAtRack
                ? root.TransformPoint(new Vector3(pf.x * 0.75f, 0f, pf.y * 0.5f))   // rack apex
                : root.TransformPoint(new Vector3(pf.x * 1.00f, 0f, pf.y * 0.5f));   // straight down table
            Vector3 d = target - cuePos; d.y = 0f;
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.forward;
        }
    }
}
