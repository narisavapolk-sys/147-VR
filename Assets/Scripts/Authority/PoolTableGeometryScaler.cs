using System.Collections.Generic;
using UnityEngine;
using PoolPhysics.Sim;
using PoolPhysics.Unity;

namespace VR147.Authority
{
    /// <summary>
    /// Applies the per-variant <see cref="TableGeometrySpec"/> to a live bay so switching a table to a
    /// different discipline AUTO-SCALES the ball size, table size and pocket size — most importantly
    /// Chinese Pool, which is played with a SMALLER ball on a SHORTER table with TIGHTER pockets than
    /// American WPA pool. The <see cref="PoolPhysicsRulesBridge"/> calls <see cref="ApplyVariant"/> on
    /// every bay bind, so the resize happens automatically as a bay is taken over.
    ///
    /// What it changes at RUNTIME (no scene/asset file writes by this code):
    ///   * every ball's local scale + SphereCollider so its WORLD radius equals the spec radius;
    ///   * the legacy <c>SnookerPhysicsSetup</c> ballRadius / pocketGapHalf / catchRadius (public fields).
    /// What it only REPORTS (these live on the TableSpec ScriptableObject / runner defaults, so baking
    /// them is an owner asset edit, not a runtime write):
    ///   * playfield size and pocket capture radius deltas.
    ///
    /// IMPORTANT: the EventSimulator reads ball radius when it BUILDS, so run this BEFORE the bay takes
    /// ownership (scene load / bay setup), or re-open the bay, for the sim to pick up the new geometry.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-600)]   // before PoolPhysicsRulesBridge (-500) and the runner (1000)
    public sealed class PoolTableGeometryScaler : MonoBehaviour
    {
        [Tooltip("If set, this bay's runner is scaled by ApplyVariant. Otherwise pass the runner in.")]
        [SerializeField] PoolPhysicsEventRunner targetRunner;
        [Tooltip("Optional legacy physics setup to keep in sync (single-table scenes).")]
        [SerializeField] SnookerPhysicsSetup legacySetup;
        [SerializeField] bool log = true;

        public GameVariant LastApplied { get; private set; } = (GameVariant)(-1);

        void Start()
        {
            if (targetRunner != null)
                ApplyVariant(targetRunner.Variant, targetRunner);
        }

        /// <summary>Scale a bay to the geometry its variant expects. Safe to call repeatedly.</summary>
        public void ApplyVariant(GameVariant variant, PoolPhysicsEventRunner runner = null)
        {
            runner = runner != null ? runner : targetRunner;
            var spec = TableGeometrySpec.ForVariant(variant);
            LastApplied = variant;

            int resized = 0, missing = 0;
            if (runner != null)
            {
                for (int i = 0; i < runner.BallCount; i++)
                {
                    Transform ball = runner.BallTransformAt(i);
                    if (ball == null) { missing++; continue; }
                    if (ResizeBall(ball, spec.BallRadius)) resized++;
                }
            }
            else
            {
                // No runner: fall back to scaling every ball collider under this object once.
                foreach (SphereCollider s in GetComponentsInChildren<SphereCollider>(true))
                    if (LooksLikeBall(s) && ResizeBall(s.transform, spec.BallRadius)) resized++;
            }

            // Keep the legacy PhysX setup aligned when present (its public fields feed EnsurePhysics).
            if (legacySetup != null)
            {
                legacySetup.ballRadius = spec.BallRadius;
                legacySetup.pocketGapHalf = spec.RailPocketGapHalf;
                legacySetup.catchRadius = spec.CatchRadius;
            }

            if (log)
                Debug.Log($"[GeoScaler] {variant}: ballR->{spec.BallRadius:F5} field=({spec.PlayfieldSize.X:F2}x{spec.PlayfieldSize.Y:F2}) " +
                          $"pocketR->{spec.PocketCaptureRadius:F4} gap={spec.RailPocketGapHalf:F2} catch={spec.CatchRadius:F2} " +
                          $"| balls resized={resized} missing={missing}" +
                          (runner != null ? $" | NOTE: TableSpec playfield/pocket are asset values — bake via the table spec asset if the bay differs." : string.Empty),
                          this);
        }

        /// <summary>Set a ball's world radius to <paramref name="targetWorldRadius"/> by adjusting its
        /// local scale and SphereCollider radius (radius is local-space, so divide by lossy scale).</summary>
        static bool ResizeBall(Transform ball, float targetWorldRadius)
        {
            if (ball == null || targetWorldRadius <= 0f) return false;
            SphereCollider sphere = ball.GetComponent<SphereCollider>();
            if (sphere == null) return false;

            // Current world radius from the collider; scale the whole transform so it lands on target.
            float sx = Mathf.Max(1e-5f, Mathf.Abs(ball.localScale.x));
            float currentWorld = sphere.radius * ball.lossyScale.x;
            if (Mathf.Abs(currentWorld - targetWorldRadius) <= 0.0005f) return true; // already correct

            float factor = targetWorldRadius / currentWorld;
            ball.localScale = new Vector3(ball.localScale.x * factor, ball.localScale.y * factor, ball.localScale.z * factor);
            // Re-derive local radius against the NEW lossy scale so world radius == target.
            float newLossyX = Mathf.Max(1e-5f, ball.lossyScale.x);
            sphere.radius = targetWorldRadius / newLossyX;
            return true;
        }

        static bool LooksLikeBall(SphereCollider s)
        {
            if (s == null || !s.enabled || !s.gameObject.activeInHierarchy) return false;
            float r = s.radius * s.transform.lossyScale.x;
            return r > 0.015f && r < 0.05f;   // ball-sized spheres only
        }
    }
}
