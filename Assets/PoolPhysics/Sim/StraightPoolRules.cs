using System;
using System.Collections.Generic;
using System.Numerics;

namespace PoolPhysics.Sim
{
    /// <summary>
    /// 14.1 "Straight Pool" continuous rules, evaluated PURELY from the EventSimulator event log.
    /// Same harness contract as NineBallRules / RotationRules.
    ///
    /// Rule set (documented simplifications in the class notes):
    ///   * 15 object balls, NO rotation — any ball may be struck first.
    ///   * Every shot except the break is a CALLED shot (ball + pocket). A legally pocketed ball
    ///     scores ONE point; if several drop on one legal shot each counts.
    ///   * The shooter continues only when the CALLED ball is among the balls legally pocketed.
    ///   * First player to reach <see cref="TargetScore"/> (default 100) wins the rack.
    ///   * When 14 balls are down the table is RE-RACKED and play continues (RackNeedsReset).
    ///   * Fouls (no contact / no rail after contact / scratch / called ball in the wrong pocket)
    ///     score nothing, respot the called ball, and hand the opponent ball-in-hand.
    ///
    /// NOT modelled (documented): the 141 "challenge" call, the exact re-rack geometry when the
    /// 15th ball would sit on the foot spot, and the behind-the-head-string restriction on the
    /// ball-in-hand placement (the bridge places ball-in-hand; this layer only flags it).
    /// </summary>
    public enum StraightFoul { None, NoContact, NoRailAfterContact, CueScratch, CueOutOfBounds, CalledBallWrongPocket }

    public sealed class StraightVerdict
    {
        public StraightFoul Foul = StraightFoul.None;
        public int FirstContactNumber;                        // 0 = none (informational; no rotation)
        public readonly List<int> Potted = new List<int>();   // object-ball numbers pocketed this shot
        public bool CuePocketed;
        public bool CalledBallMade;                           // called ball among the potted, in the called pocket
        public bool CalledBallWrongPocket;                    // called ball dropped but not in the named pocket
        public int  PointsForShooter;                         // legally pocketed balls (each 1) on a legal shot
        public bool ShooterContinues;                         // legal AND called ball made
        public bool BallInHandForOpponent;                     // any foul
        public bool RackWon;                                  // shooter reached TargetScore
        public bool RackNeedsReset;                           // 14 balls down -> re-rack before continuing
        public int  ShooterScoreAfterShot;
        public int  BallsRemainingAfterShot;
    }

    public static class StraightPoolRules
    {
        public const int ObjectBalls = 15;
        public const int DefaultTargetScore = 100;

        public static int LowestRemaining(HashSet<int> numbersRemaining)
        {
            int lo = int.MaxValue;
            foreach (int n in numbersRemaining) if (n < lo) lo = n;
            return lo == int.MaxValue ? 0 : lo;
        }

        /// <summary>
        /// Evaluate one shot.
        ///  - events: full chronological event list.
        ///  - cueIndex: sim cue index after BeginShot.
        ///  - numberBySimIndex: ball number per sim index.
        ///  - numbersRemaining: object-ball numbers on the table BEFORE this shot.
        ///  - calledBall: the number the shooter nominated (0 on the break = no call).
        ///  - calledPocket / potToleranceM: called pocket centre + capture tolerance for the
        ///    wrong-pocket foul; potToleranceM &lt; 0 disables the pocket check.
        ///  - cueEscapedTable: caller's out-of-bounds flag.
        ///  - shooterScoreBefore: running score prior to this shot.
        ///  - isBreakShot: first shot of the rack (no call required).
        ///  - targetScore: win threshold (default 100).
        /// </summary>
        public static StraightVerdict EvaluateShot(IReadOnlyList<EventSimulator.PoolEventSim> events,
                                                   int cueIndex, IReadOnlyList<int> numberBySimIndex,
                                                   HashSet<int> numbersRemaining,
                                                   int calledBall, Vector2 calledPocket, float potToleranceM,
                                                   bool cueEscapedTable, int shooterScoreBefore,
                                                   bool isBreakShot, int targetScore = DefaultTargetScore)
        {
            var v = new StraightVerdict();
            bool railAfterContact = false;

            // Track the called ball's pot position so the wrong-pocket foul is measurable.
            Vector2 calledPotPos = Vector2.Zero; bool calledPotSeen = false;

            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                switch (e.Kind)
                {
                    case EventSimulator.PoolEventKind.BallBall:
                        if (v.FirstContactNumber == 0 && (e.BallIndex == cueIndex || e.OtherIndex == cueIndex))
                        {
                            int other = e.BallIndex == cueIndex ? e.OtherIndex : e.BallIndex;
                            v.FirstContactNumber = numberBySimIndex[other];
                        }
                        break;
                    case EventSimulator.PoolEventKind.Cushion:
                    case EventSimulator.PoolEventKind.Jaw:
                        if (v.FirstContactNumber != 0) railAfterContact = true;
                        break;
                    case EventSimulator.PoolEventKind.Pocket:
                        if (v.FirstContactNumber != 0) railAfterContact = true;
                        if (e.BallIndex == cueIndex) { v.CuePocketed = true; }
                        else
                        {
                            int num = numberBySimIndex[e.BallIndex];
                            if (!v.Potted.Contains(num)) v.Potted.Add(num);
                            if (num == calledBall)
                            {
                                calledPotPos = new Vector2(e.Position.X, e.Position.Z);
                                calledPotSeen = true;
                            }
                        }
                        break;
                }
            }

            // Was the called ball made in the called pocket?
            bool calledMadeSomewhere = !isBreakShot && calledBall > 0 && v.Potted.Contains(calledBall);
            if (calledMadeSomewhere && potToleranceM >= 0f && calledPotSeen)
            {
                bool inCalled = (calledPocket - calledPotPos).LengthSquared() <= potToleranceM * potToleranceM;
                if (!inCalled) v.CalledBallWrongPocket = true;
                else v.CalledBallMade = true;
            }
            else if (calledMadeSomewhere)
            {
                v.CalledBallMade = true; // pocket check disabled
            }

            // ---- foul chain ----
            if (cueEscapedTable)                              v.Foul = StraightFoul.CueOutOfBounds;
            else if (v.CuePocketed)                           v.Foul = StraightFoul.CueScratch;
            else if (v.FirstContactNumber == 0)               v.Foul = StraightFoul.NoContact;
            else if (v.CalledBallWrongPocket)                 v.Foul = StraightFoul.CalledBallWrongPocket;
            else if (!railAfterContact && v.Potted.Count == 0 && !isBreakShot)
                                                              v.Foul = StraightFoul.NoRailAfterContact;

            bool legal = v.Foul == StraightFoul.None;

            if (legal)
            {
                v.PointsForShooter = v.Potted.Count;                 // 1 pt per legally pocketed ball
                v.ShooterContinues = isBreakShot ? v.Potted.Count > 0 : v.CalledBallMade;
            }
            v.ShooterScoreAfterShot = shooterScoreBefore + v.PointsForShooter;

            int remaining = 0;
            foreach (int n in numbersRemaining) if (!v.Potted.Contains(n)) remaining++;
            v.BallsRemainingAfterShot = remaining;
            v.RackNeedsReset = legal && remaining <= 1;              // 14 down -> re-rack
            v.RackWon = legal && v.ShooterScoreAfterShot >= targetScore;
            v.BallInHandForOpponent = !legal;
            return v;
        }
    }
}
