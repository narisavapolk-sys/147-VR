using System;
using System.Collections.Generic;
using System.Numerics;

namespace PoolPhysics.Sim
{
    /// <summary>
    /// WPA 10-ball rules, evaluated PURELY from the EventSimulator event log — same design and
    /// harness contract as <see cref="NineBallRules"/>, so it drops into the offline/golden runner.
    ///
    /// 10-ball specifics vs 9-ball:
    ///   * object balls 1..10; balls must be ROTATED — the cue ball's first contact must be the
    ///     LOWEST-numbered ball still on the table (WrongFirstContact / NoContact otherwise).
    ///   * combination shots ARE legal on the 10 (unlike 8-ball): any ball pocketed after a legal
    ///     first contact counts, so a low ball caroming the 10 in is a win.
    ///   * the 10 must be CALLED to win. Call-shot verification needs pocket identity, which lives
    ///     on the Unity side (the sim event carries a position, not a pocket index), so this pure
    ///     evaluator reports LegalTenPot = "10 fell on a legal shot"; the bridge gates it against
    ///     the called pocket via <see cref="TenBallRules.InCalledPocket"/> before declaring a win.
    ///   * the 10 pocketed on a FOUL is spotted back (TenNeedsRespot), never a win.
    ///
    /// NOT modelled (documented, same exclusions as NineBallRules): push-out, jump cues,
    /// three-foul-match rule, and the break-rail count (10-ball break legality follows the 9-ball
    /// 4-rail convention here).
    /// </summary>
    public enum TenBallFoul { None, NoContact, WrongFirstContact, NoRailAfterContact, CueScratch, CueOutOfBounds, IllegalBreak }

    public sealed class TenBallVerdict
    {
        public TenBallFoul Foul = TenBallFoul.None;
        public int  FirstContactNumber;                       // 0 = none
        public readonly List<int> Potted = new List<int>();   // object-ball numbers pocketed this shot
        public bool CuePocketed;
        public bool TenPotted;
        public bool LegalTenPot;                              // 10 fell on a legal shot (call-pocket checked by caller)
        public bool TenNeedsRespot;                           // 10 fell during a foul -> spot it back
        public bool ShooterContinues;                         // legal shot with >=1 legal pot, 10 not made
        public bool BallInHandForOpponent;                     // any foul
        public Vector2 TenRespotPosition;
        public int  ObjectBallsCushioned;
    }

    public static class TenBallRules
    {
        public const int TargetBall = 10;

        public static int LowestRemaining(HashSet<int> numbersRemaining)
        {
            int lo = int.MaxValue;
            foreach (int n in numbersRemaining) if (n < lo) lo = n;
            return lo == int.MaxValue ? 0 : lo;
        }

        public static TenBallVerdict EvaluateShot(IReadOnlyList<EventSimulator.PoolEventSim> events,
                                                  int cueIndex, IReadOnlyList<int> numberBySimIndex,
                                                  HashSet<int> numbersRemaining,
                                                  bool cueEscapedTable, bool isBreakShot)
        {
            var v = new TenBallVerdict();
            int tenIndex = -1;
            for (int i = 0; i < numberBySimIndex.Count; i++) if (numberBySimIndex[i] == TargetBall) tenIndex = i;
            int lowest = LowestRemaining(numbersRemaining);

            bool railAfterContact = false;
            var cushioned = new HashSet<int>();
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
                        if (e.BallIndex != cueIndex) cushioned.Add(numberBySimIndex[e.BallIndex]);
                        break;
                    case EventSimulator.PoolEventKind.Pocket:
                        if (v.FirstContactNumber != 0) railAfterContact = true;
                        if (e.BallIndex == cueIndex) v.CuePocketed = true;
                        else
                        {
                            if (!v.Potted.Contains(numberBySimIndex[e.BallIndex])) v.Potted.Add(numberBySimIndex[e.BallIndex]);
                            if (e.BallIndex == tenIndex) v.TenPotted = true;
                        }
                        break;
                }
            }
            v.ObjectBallsCushioned = cushioned.Count;

            // ---- foul chain (highest precedence first) ----
            if (cueEscapedTable)                        v.Foul = TenBallFoul.CueOutOfBounds;
            else if (v.CuePocketed)                     v.Foul = TenBallFoul.CueScratch;
            else if (v.FirstContactNumber == 0)         v.Foul = TenBallFoul.NoContact;
            else if (v.FirstContactNumber != lowest)    v.Foul = TenBallFoul.WrongFirstContact;
            else if (isBreakShot && v.Potted.Count == 0 && v.ObjectBallsCushioned < 4)
                                                        v.Foul = TenBallFoul.IllegalBreak;
            else if (!railAfterContact && !isBreakShot) v.Foul = TenBallFoul.NoRailAfterContact;

            bool legal = v.Foul == TenBallFoul.None;
            v.LegalTenPot        = legal && v.TenPotted;   // caller must still confirm the called pocket
            v.TenNeedsRespot     = !legal && v.TenPotted;
            v.ShooterContinues   = legal && v.Potted.Count > 0 && !v.TenPotted;
            v.BallInHandForOpponent = !legal;
            return v;
        }

        /// <summary>Call-shot gate: was the 10 potted in the pocket the shooter called?
        /// <paramref name="calledPocket"/> is the called pocket centre (table-local metres) and
        /// <paramref name="potPosition"/> the sim pocket-event position; within
        /// <paramref name="toleranceM"/> counts as the called pocket. A negative tolerance disables
        /// the check (treats any legal 10-pot as made).</summary>
        public static bool InCalledPocket(Vector2 calledPocket, Vector2 potPosition, float toleranceM)
        {
            if (toleranceM < 0f) return true;
            return (calledPocket - potPosition).LengthSquared() <= toleranceM * toleranceM;
        }

        /// <summary>Respot the 10 on the foot spot, sliding along X if blocked — same deterministic
        /// algorithm as <see cref="NineBallRules.SpotNine"/> (no randomness).</summary>
        public static Vector2 SpotTen(Vector2 footSpot, IReadOnlyList<Vector2> activePositions,
                                      float ballRadius, float playMinX, float playMaxX, float rackDirX)
        {
            const float clearance = 1.002f;
            const float step = 0.001f;
            float clear = ballRadius * 2f * clearance;
            foreach (int dir in new[] { rackDirX, -rackDirX })
            {
                var p = footSpot;
                while (p.X >= playMinX && p.X <= playMaxX)
                {
                    bool blocked = false;
                    for (int i = 0; i < activePositions.Count; i++)
                        if ((activePositions[i] - p).LengthSquared() < clear * clear) { blocked = true; break; }
                    if (!blocked) return p;
                    p.X += dir * step;
                }
            }
            return footSpot;
        }
    }
}
