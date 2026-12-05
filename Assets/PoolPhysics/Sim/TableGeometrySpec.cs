using System;
using System.Numerics;

namespace PoolPhysics.Sim
{
    /// <summary>
    /// Per-variant TABLE GEOMETRY source of truth (pure C#, no UnityEngine). This is the single
    /// place that answers "how big are the balls / the playfield / the pockets for this game",
    /// so switching a bay to a different discipline can AUTO-SCALE ball, table and pocket sizes
    /// instead of silently reusing whatever the previous variant left behind.
    ///
    /// Chinese Pool matters most here: 中式台球 (killer / endurance) is played on a SMALLER table
    /// with SMALLER, TIGHTER-pocketed balls than American WPA pool, so a bay that was, say,
    /// NineBall must shrink its ball radius and pocket capture radius when it becomes ChineseKiller.
    ///
    /// Numbers are seeded from the values already pinned in this project (PhysicsProfile radii,
    /// BallRack WPA diameter, the snooker-rail pocket radius the golden harness proves) and only
    /// the Chinese-pool set is a documented estimate — flagged [CHINESE-EST] for on-table tuning.
    /// </summary>
    public readonly struct TableGeometrySpec
    {
        /// <summary>Ball radius in metres (physics/visual).</summary>
        public readonly float BallRadius;
        /// <summary>Ball diameter in metres (rack spacing). = 2 * BallRadius.</summary>
        public float BallDiameter => BallRadius * 2f;
        /// <summary>Playfield inner dimensions (m): length (X) x width (Z).</summary>
        public readonly Vector2 PlayfieldSize;
        /// <summary>Base pocket capture radius (m). Corner pockets use BuildSnookerRails' 1.75x.</summary>
        public readonly float PocketCaptureRadius;
        /// <summary>Half-width of the gap left in each rail for a pocket (m) — SnookerPhysicsSetup.pocketGapHalf.</summary>
        public readonly float RailPocketGapHalf;
        /// <summary>Radius of the invisible catch trigger at each pocket (m) — SnookerPhysicsSetup.catchRadius.</summary>
        public readonly float CatchRadius;
        /// <summary>Object-ball count (excluding the cue ball).</summary>
        public readonly int ObjectBalls;
        /// <summary>Highest printed ball number used by the identity parser (0 for snooker colours).</summary>
        public readonly int MaxBallNumber;
        /// <summary>Discipline tag, kept for logging/UI.</summary>
        public readonly GameVariant Variant;

        TableGeometrySpec(GameVariant variant, float ballRadius, Vector2 playfield,
                          float pocketCapture, float gapHalf, float catchRadius,
                          int objectBalls, int maxBallNumber)
        {
            Variant = variant;
            BallRadius = ballRadius;
            PlayfieldSize = playfield;
            PocketCaptureRadius = pocketCapture;
            RailPocketGapHalf = gapHalf;
            CatchRadius = catchRadius;
            ObjectBalls = objectBalls;
            MaxBallNumber = maxBallNumber;
        }

        // ---- project-pinned constants (do NOT drift these without a golden re-baseline) ----
        const float PoolBallR    = 0.028575f; // 57.15 mm WPA (PhysicsProfile.PoolBallRadius / BallRack)
        const float SnookerBallR = 0.02625f;  // 52.5 mm  (PhysicsProfile.SnookerBallRadius)
        const float PoolPocketR  = 0.0962f;   // snooker-rail pocket radius the golden harness proves (NineBallTests PR)
        const float PoolPlayfieldX = 2.54f;   // WipRoom bay inner length (TableSpecData default)
        const float PoolPlayfieldZ = 1.27f;   // WipRoom bay inner width
        const float SnookerPlayfieldX = 3.569f; // 12-ft snooker inner (documented; bays may use a shorter copy)
        const float SnookerPlayfieldZ = 1.778f;

        // ---- [CHINESE-EST] Chinese 8-ball: smaller ball, shorter table, tighter pockets ----
        const float ChineseBallR   = 0.0262f;   // ~52.4 mm (between snooker and WPA) [CHINESE-EST]
        const float ChinesePlayX   = 2.24f;     // ~8-ft Chinese table inner length   [CHINESE-EST]
        const float ChinesePlayZ   = 1.12f;     // ~8-ft Chinese table inner width    [CHINESE-EST]
        const float ChinesePocketR = 0.050f;    // tighter capture than WPA           [CHINESE-EST]

        /// <summary>Authoritative geometry for a variant. Snooker keeps the snooker ball/table set;
        /// every numbered pool discipline uses the WPA set EXCEPT ChineseKiller, which shrinks.</summary>
        public static TableGeometrySpec ForVariant(GameVariant v)
        {
            switch (v)
            {
                case GameVariant.Snooker:
                    return new TableGeometrySpec(v, SnookerBallR,
                        new Vector2(SnookerPlayfieldX, SnookerPlayfieldZ),
                        PoolPocketR, 0.17f, 0.15f, 21, 0);
                case GameVariant.EightBall:
                    return new TableGeometrySpec(v, PoolBallR,
                        new Vector2(PoolPlayfieldX, PoolPlayfieldZ),
                        PoolPocketR, 0.17f, 0.15f, 15, 15);
                case GameVariant.NineBall:
                    return new TableGeometrySpec(v, PoolBallR,
                        new Vector2(PoolPlayfieldX, PoolPlayfieldZ),
                        PoolPocketR, 0.17f, 0.15f, 9, 9);
                case GameVariant.TenBall:
                    return new TableGeometrySpec(v, PoolBallR,
                        new Vector2(PoolPlayfieldX, PoolPlayfieldZ),
                        PoolPocketR, 0.17f, 0.15f, 10, 10);
                case GameVariant.Rotation:
                    return new TableGeometrySpec(v, PoolBallR,
                        new Vector2(PoolPlayfieldX, PoolPlayfieldZ),
                        PoolPocketR, 0.17f, 0.15f, 15, 15);
                case GameVariant.Straight:
                    return new TableGeometrySpec(v, PoolBallR,
                        new Vector2(PoolPlayfieldX, PoolPlayfieldZ),
                        PoolPocketR, 0.17f, 0.15f, 15, 15);
                case GameVariant.ChineseKiller:
                    return new TableGeometrySpec(v, ChineseBallR,
                        new Vector2(ChinesePlayX, ChinesePlayZ),
                        ChinesePocketR, 0.12f, 0.11f, 15, 15);
                default:
                    return new TableGeometrySpec(v, PoolBallR,
                        new Vector2(PoolPlayfieldX, PoolPlayfieldZ),
                        PoolPocketR, 0.17f, 0.15f, 0, 0);
            }
        }

        /// <summary>True when a live bay's current ball radius deviates from this variant's target by
        /// more than <paramref name="toleranceM"/> — the auto-scale trigger for the ball size.</summary>
        public bool BallSizeNeedsRescale(float currentBallRadius, float toleranceM = 0.0005f)
            => Math.Abs(currentBallRadius - BallRadius) > toleranceM;

        /// <summary>True when a live pocket capture radius deviates from this variant's target.</summary>
        public bool PocketSizeNeedsRescale(float currentPocketRadius, float toleranceM = 0.001f)
            => Math.Abs(currentPocketRadius - PocketCaptureRadius) > toleranceM;

        /// <summary>Ratio the ball collider must be multiplied by to move from <paramref name="fromRadius"/>
        /// to this variant's target (1.0 when already correct). Used by the Unity applier to resize
        /// sphere colliders without hardcoding absolute radii against a mesh's lossy scale.</summary>
        public float BallScaleFactor(float fromRadius)
            => fromRadius > 1e-5f ? BallRadius / fromRadius : 1f;

        /// <summary>Ratio the pocket capture radius must change by (1.0 when already correct).</summary>
        public float PocketScaleFactor(float fromRadius)
            => fromRadius > 1e-5f ? PocketCaptureRadius / fromRadius : 1f;

        public override string ToString()
            => $"{Variant}: ballR={BallRadius:F5} field=({PlayfieldSize.X:F2}x{PlayfieldSize.Y:F2}) " +
               $"pocketR={PocketCaptureRadius:F4} gap={RailPocketGapHalf:F2} catch={CatchRadius:F2} " +
               $"objs={ObjectBalls} maxNo={MaxBallNumber}";
    }
}
