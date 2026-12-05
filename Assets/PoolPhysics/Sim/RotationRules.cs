using System.Collections.Generic;

namespace PoolPhysics.Sim
{
    /// <summary>
    /// Classic "Rotation" (aka 61) rules, evaluated PURELY from the EventSimulator event log
    /// (BallBall/Cushion/Jaw/Pocket) + the ball-number mapping of that run — mirrors the
    /// NineBallRules design so it plugs into the same offline/golden harness.
    ///
    /// Rule set (verified against playing-pool.com / American Billiard Club rotation rules):
    ///   * 15 object balls numbered 1..15.
    ///   * The cue ball must first contact the LOWEST-numbered ball still on the table;
    ///     otherwise it is a foul (WrongFirstContact / NoContact).
    ///   * Any object ball pocketed scores points equal to its number (1..15). A legal shot may
    ///     pocket balls higher than the lowest via combination, so all pocketed balls count.
    ///   * A foul gives the opponent ball-in-hand; balls pocketed on a foul are spotted back
    ///     (rotation respots pocketed balls on a foul rather than leaving them down).
    ///   * A shooter keeps the table on any legal shot that pockets at least one ball.
    ///   * First player to reach <see cref="TargetScore"/> (61) wins the rack.
    ///
    /// NOT modelled (documented, same exclusions as NineBallRules): push-out, jump cues,
    /// three-foul-match rule, the American-Rotation variant scoring (1-10 = 1pt, 11-15 = 2pt)
    /// and call-shot "reject" mechanics. This class implements the classic 61 scoring.
    /// </summary>
    public static class RotationRules
    {
        public const int ObjectBalls = 15;   // balls 1..15
        public const int TargetScore = 61;   // first to 61 wins

        public enum Foul { None, NoContact, WrongFirstContact, NoRailAfterContact }

        /// <summary>Verdict for ONE completed shot.</summary>
        public sealed class Verdict
        {
            public Foul Foul = Foul.None;
            public int FirstContactNumber;                 // 0 = no contact
            public readonly List<int> Potted = new List<int>();  // object-ball numbers pocketed
            public bool CuePocketed;
            public int PointsForShooter;                   // sum of potted numbers when legal (0 on foul)
            public bool ShooterContinues;                  // legal shot with >=1 pot
            public bool BallInHandForOpponent;             // any foul
            public bool RackWon;                           // shooter reached TargetScore
            public int ShooterScoreAfterShot;              // caller supplies running score via shooterScoreBefore
        }

        public static int LowestRemaining(HashSet<int> numbersRemaining)
        {
            int lo = int.MaxValue;
            foreach (int n in numbersRemaining) if (n < lo) lo = n;
            return lo == int.MaxValue ? 0 : lo;
        }

        /// <summary>
        /// Evaluate one shot.
        ///  - events: full chronological event list (DrainEvents after RunToRest).
        ///  - cueIndex: sim cue-ball index after BeginShot.
        ///  - numberBySimIndex: ball number per sim index.
        ///  - numbersRemaining: object-ball numbers on the table BEFORE this shot.
        ///  - shooterScoreBefore: the shooter's running score prior to this shot (for win check).
        ///  - isBreakShot: first shot of the rack.
        /// </summary>
        public static Verdict EvaluateShot(IReadOnlyList<EventSimulator.PoolEventSim> events,
                                           int cueIndex, IReadOnlyList<int> numberBySimIndex,
                                           HashSet<int> numbersRemaining,
                                           int shooterScoreBefore, bool isBreakShot)
        {
            var v = new Verdict();
            int lowest = LowestRemaining(numbersRemaining);

            bool railAfterContact = false;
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
                        if (e.BallIndex == cueIndex) v.CuePocketed = true;
                        else if (!v.Potted.Contains(numberBySimIndex[e.BallIndex]))
                            v.Potted.Add(numberBySimIndex[e.BallIndex]);
                        break;
                }
            }

            // ---- foul chain ----
            if (v.CuePocketed)                            v.Foul = Foul.NoContact; // scratch handled as foul below
            if (v.FirstContactNumber == 0)                v.Foul = Foul.NoContact;
            else if (v.FirstContactNumber != lowest)      v.Foul = Foul.WrongFirstContact;
            else if (!railAfterContact && !isBreakShot)   v.Foul = Foul.NoRailAfterContact;
            if (v.CuePocketed) v.Foul = Foul.WrongFirstContact; // any scratch is a foul; opponent gets ball-in-hand

            bool legal = v.Foul == Foul.None;

            if (legal)
            {
                foreach (int n in v.Potted) v.PointsForShooter += n;
                v.ShooterContinues = v.Potted.Count > 0;
            }
            v.ShooterScoreAfterShot = shooterScoreBefore + v.PointsForShooter;
            v.RackWon = legal && v.ShooterScoreAfterShot >= TargetScore;
            v.BallInHandForOpponent = !legal;
            return v;
        }
    }
}
