using System;
using System.Collections.Generic;

namespace PoolPhysics.Sim
{
    /// <summary>
    /// Snooker rules, evaluated PURELY from the EventSimulator event log — the win-layer counterpart
    /// to NineBallRules / TenBallRules / RotationRules / StraightPoolRules / ChineseKillerRules, so
    /// <see cref="PoolRulesEngine"/> can serve EVERY discipline through one interface.
    ///
    /// This is the FRAME/turn WIN-LAYER view only. The detailed snooker point engine (ball-on state
    /// machine, free-ball, re-spots, 15-reds ordering) stays in the runtime SnookerScoreManager — this
    /// adapter does NOT replace it (avoids diverging from the certified scoring). It answers, per shot:
    ///   * foul (no contact / wrong ball-on / scratch),
    ///   * points for the shot (red=1, colour value; colour re-spots until the reds are gone),
    ///   * whether the striker continues,
    ///   * whether the FRAME is won (black potted legally as the final ball).
    ///
    /// Simplifications (documented): free-ball, the "highest-value-ball" foul penalty, and the exact
    /// colour re-spot order are not modelled here — they belong to SnookerScoreManager. Ball identity
    /// uses snooker values (cue=0, red=1, yellow=2 … black=7) via <see cref="PoolBallIdentity.SnookerPoints"/>.
    /// </summary>
    public enum SnookerFoul { None, NoContact, WrongBallOn, CueScratch, CueOutOfBounds }

    /// <summary>Ball-on phase for the win-layer view.</summary>
    public enum SnookerBallOn { Red, Colour, ColoursInOrder }

    public sealed class SnookerVerdict
    {
        public SnookerFoul Foul = SnookerFoul.None;
        public int FirstContactValue;                       // snooker value of first cue contact (0 = none)
        public readonly List<int> PottedValues = new List<int>();
        public int RedsPotted;                              // count of red balls pocketed (reds share value 1)
        public bool CuePocketed;
        public bool BlackPotted;
        public bool FinalBlackLegal;                        // black potted legally with no reds left -> frame win
        public int PointsForShooter;
        public bool ShooterContinues;
        public bool BallInHandForOpponent;                  // snooker: foul -> opponent plays cue from hand
        public bool FrameWon;
    }

    public static class SnookerRules
    {
        public static SnookerVerdict EvaluateShot(IReadOnlyList<EventSimulator.PoolEventSim> events,
                                                  int cueIndex, IReadOnlyList<int> valueBySimIndex,
                                                  int redsRemaining, SnookerBallOn ballOn,
                                                  bool cueEscapedTable, bool isBreakShot)
        {
            var v = new SnookerVerdict();
            int lowestOn = ExpectedFirstValue(ballOn, redsRemaining);

            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                switch (e.Kind)
                {
                    case EventSimulator.PoolEventKind.BallBall:
                        if (v.FirstContactValue == 0 && (e.BallIndex == cueIndex || e.OtherIndex == cueIndex))
                        {
                            int other = e.BallIndex == cueIndex ? e.OtherIndex : e.BallIndex;
                            v.FirstContactValue = valueBySimIndex[other];
                        }
                        break;
                    case EventSimulator.PoolEventKind.Pocket:
                        if (e.BallIndex == cueIndex) v.CuePocketed = true;
                        else
                        {
                            int val = valueBySimIndex[e.BallIndex];
                            if (val == 1) v.RedsPotted++;
                            if (!v.PottedValues.Contains(val)) v.PottedValues.Add(val);
                            if (val == 7) v.BlackPotted = true;
                        }
                        break;
                }
            }

            // ---- foul chain ----
            if (cueEscapedTable)                         v.Foul = SnookerFoul.CueOutOfBounds;
            else if (v.CuePocketed)                      v.Foul = SnookerFoul.CueScratch;
            else if (v.FirstContactValue == 0)           v.Foul = SnookerFoul.NoContact;
            else if (lowestOn > 0 && v.FirstContactValue != lowestOn) v.Foul = SnookerFoul.WrongBallOn;

            bool legal = v.Foul == SnookerFoul.None;

            if (legal)
            {
                v.PointsForShooter = v.RedsPotted;                                  // each red scores 1
                foreach (int val in v.PottedValues) if (val > 1) v.PointsForShooter += val;  // colours
                v.ShooterContinues = v.PottedValues.Count > 0 && !v.BlackPotted;
            }
            v.FinalBlackLegal = legal && v.BlackPotted && redsRemaining == 0 && ballOn == SnookerBallOn.ColoursInOrder;
            v.FrameWon = v.FinalBlackLegal;
            v.BallInHandForOpponent = !legal;
            return v;
        }

        /// <summary>The snooker value the cue must hit first: red (1) while reds remain, else the
        /// lowest colour on (ColoursInOrder) or any nominated colour (2..7). 0 = no constraint modelled.</summary>
        static int ExpectedFirstValue(SnookerBallOn ballOn, int redsRemaining)
        {
            if (ballOn == SnookerBallOn.Red) return 1;
            if (ballOn == SnookerBallOn.ColoursInOrder)
            {
                // lowest remaining colour; caller passes redsRemaining==0 during this phase.
                // Without a colour-remaining set here, accept any colour value as legal (return -1 sentinel).
                return -1;
            }
            return -1; // NominatedColour: caller's ball-on not modelled at this layer; no first-value constraint.
        }
    }
}
