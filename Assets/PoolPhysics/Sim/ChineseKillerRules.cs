using System;
using System.Collections.Generic;
using System.Numerics;

namespace PoolPhysics.Sim
{
    /// <summary>
    /// Killer / Endurance Chinese Pool — an ELIMINATION ruleset, evaluated PURELY from the
    /// EventSimulator event log + a small mutable <see cref="ChineseKillerState"/> (the win-layer
    /// lives here so it is headless-testable, mirroring how the other *Rules classes stay pure).
    ///
    /// Rule set (documented):
    ///   * 2..6 players, each PROTECTS one assigned target ball (their "life"). The rest of the
    ///     object balls are neutral.
    ///   * No rotation — the shooter may aim at any ball. A legal shot must make cue-ball contact.
    ///   * Legally pocketing an OPPONENT's target ball eliminates ("kills") that opponent and the
    ///     shooter keeps shooting (one kill credited in the endurance tally).
    ///   * Pocketing your OWN target ball self-eliminates the shooter.
    ///   * A scratch (cue potted) or no-contact is a foul: no kills are credited, the balls pocketed
    ///     on the foul are re-spotted by the bridge, and the turn passes with ball-in-hand.
    ///   * Endurance: play continues rack to rack accumulating kills; the match is over when at most
    ///     one player is still alive — that survivor is the winner.
    ///
    /// NOT modelled (documented): the exact respot order of killed balls, "bank" shots as kills,
    /// and per-table call requirements (killer is generally not a call-shot game).
    /// </summary>
    public sealed class ChineseKillerState
    {
        public int PlayerCount;
        public int[] TargetBallByPlayer = Array.Empty<int>();   // player index -> protected ball number (0 = none)
        public bool[] Alive = Array.Empty<bool>();
        public int[] Kills = Array.Empty<int>();                // endurance tally per player
        public int Striker;

        public static ChineseKillerState Create(int playerCount, int[] targetBallByPlayer)
        {
            if (playerCount < 2) throw new ArgumentException("killer needs >= 2 players");
            if (targetBallByPlayer == null || targetBallByPlayer.Length != playerCount)
                throw new ArgumentException("targetBallByPlayer length must equal playerCount");
            var s = new ChineseKillerState
            {
                PlayerCount = playerCount,
                TargetBallByPlayer = (int[])targetBallByPlayer.Clone(),
                Alive = new bool[playerCount],
                Kills = new int[playerCount],
                Striker = 0
            };
            for (int i = 0; i < playerCount; i++) s.Alive[i] = true;
            return s;
        }

        public int Survivors()
        {
            int n = 0;
            for (int i = 0; i < PlayerCount; i++) if (Alive[i]) n++;
            return n;
        }

        /// <summary>Index of the next alive player after <paramref name="from"/> (wraps), or -1 if none.</summary>
        public int NextAliveAfter(int from)
        {
            for (int k = 1; k <= PlayerCount; k++)
            {
                int i = (from + k) % PlayerCount;
                if (Alive[i]) return i;
            }
            return -1;
        }
    }

    public enum ChineseKillerFoul { None, NoContact, CueScratch, CueOutOfBounds }

    public sealed class ChineseKillerVerdict
    {
        public ChineseKillerFoul Foul = ChineseKillerFoul.None;
        public int FirstContactNumber;
        public readonly List<int> Potted = new List<int>();     // object-ball numbers pocketed this shot
        public bool CuePocketed;
        public readonly List<int> KilledPlayers = new List<int>(); // eliminated by this shot (incl. self-kill)
        public bool ShooterSelfEliminated;
        public bool ShooterContinues;
        public bool BallInHandForOpponent;
        public int SurvivorsRemaining;
        public bool MatchOver;
        public int Winner = -1;
        public int NextStriker;
    }

    public static class ChineseKillerRules
    {
        public static ChineseKillerVerdict EvaluateShot(IReadOnlyList<EventSimulator.PoolEventSim> events,
                                                        int cueIndex, IReadOnlyList<int> numberBySimIndex,
                                                        ChineseKillerState state)
        {
            var v = new ChineseKillerVerdict();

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
                        break;
                    case EventSimulator.PoolEventKind.Pocket:
                        if (e.BallIndex == cueIndex) v.CuePocketed = true;
                        else if (!v.Potted.Contains(numberBySimIndex[e.BallIndex]))
                            v.Potted.Add(numberBySimIndex[e.BallIndex]);
                        break;
                }
            }

            // ---- foul chain (a scratch / no-contact credits no kills) ----
            if (v.CuePocketed)                v.Foul = ChineseKillerFoul.CueScratch;
            else if (v.FirstContactNumber == 0) v.Foul = ChineseKillerFoul.NoContact;

            bool legal = v.Foul == ChineseKillerFoul.None;

            int striker = state.Striker;
            if (legal)
            {
                // Attribute each pocketed ball to its owner.
                for (int p = 0; p < state.PlayerCount; p++)
                {
                    int target = state.TargetBallByPlayer[p];
                    if (target <= 0 || !state.Alive[p]) continue;
                    if (v.Potted.Contains(target))
                    {
                        if (!v.KilledPlayers.Contains(p)) v.KilledPlayers.Add(p);
                        if (p == striker) v.ShooterSelfEliminated = true;
                        else state.Kills[striker]++;
                    }
                }
                v.ShooterContinues = !v.ShooterSelfEliminated && v.KilledPlayers.Count > 0;
            }
            v.BallInHandForOpponent = !legal;

            // ---- apply eliminations to the state (the win-layer mutation) ----
            for (int i = 0; i < v.KilledPlayers.Count; i++) state.Alive[v.KilledPlayers[i]] = false;

            v.SurvivorsRemaining = state.Survivors();
            v.MatchOver = v.SurvivorsRemaining <= 1;
            if (v.MatchOver)
            {
                v.Winner = v.SurvivorsRemaining == 1 ? FirstAlive(state) : -1;
                v.NextStriker = v.Winner;
            }
            else
            {
                v.NextStriker = v.ShooterContinues && state.Alive[striker]
                    ? striker
                    : state.NextAliveAfter(striker);
                if (v.NextStriker < 0) v.NextStriker = striker;
                state.Striker = v.NextStriker;
            }
            return v;
        }

        static int FirstAlive(ChineseKillerState s)
        {
            for (int i = 0; i < s.PlayerCount; i++) if (s.Alive[i]) return i;
            return -1;
        }
    }
}
