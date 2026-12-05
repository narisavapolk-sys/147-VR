using System;
using System.Collections.Generic;
using System.Numerics;

namespace PoolPhysics.Sim
{
    /// <summary>Unified foul vocabulary across the pool disciplines the engine dispatches to.</summary>
    public enum RulesFoul
    {
        None, NoContact, WrongFirstContact, NoRailAfterContact, CueScratch,
        CueOutOfBounds, IllegalBreak, CalledBallWrongPocket
    }

    /// <summary>
    /// The single, headless-testable WIN-LAYER the Unity rules bridge drives on the settled boundary.
    /// It owns running rack state (balls remaining, per-player scores, frames won, striker, the
    /// current call) and turns one shot's raw event log into a normalised <see cref="ShotOutcome"/>,
    /// replacing the previous documented stub (<c>RacksWon = {0,0}</c> + the conservative
    /// <see cref="PoolTurnPolicy"/>).
    ///
    /// Supported disciplines: TenBall, Rotation, Straight (14.1), ChineseKiller (killer/endurance).
    /// NineBall / EightBall / Snooker are passed through to their existing behaviour so wiring this
    /// in never regresses a bay that is not one of the four new modes.
    /// </summary>
    public sealed class PoolRulesEngine
    {
        public GameVariant Variant { get; private set; }

        // 2-player frame score (pool disciplines). Killer uses per-player kills + elimination instead.
        public int[] RacksWon { get; private set; } = new[] { 0, 0 };
        public int[] Scores { get; private set; } = new[] { 0, 0 };
        public int Striker { get; private set; }         // 0/1 for head-to-head; player index for killer
        public bool IsBreakShot { get; private set; } = true;

        readonly HashSet<int> _numbersRemaining = new HashSet<int>();
        int _calledBall;
        Vector2 _calledPocket;
        float _potToleranceM = -1f;                       // <0 disables the called-pocket check
        int _targetScore = StraightPoolRules.DefaultTargetScore;
        ChineseKillerState _killer;
        SnookerBallOn _snookerBallOn = SnookerBallOn.Red;
        int _snookerReds = 15;

        /// <summary>Geometry the current variant wants — the bridge reads this to auto-scale the bay.</summary>
        public TableGeometrySpec Geometry => TableGeometrySpec.ForVariant(Variant);

        public PoolRulesEngine(GameVariant variant) { Reset(variant); }

        public void Reset(GameVariant variant)
        {
            Variant = variant;
            RacksWon = new[] { 0, 0 };
            Striker = 0;
            IsBreakShot = true;
            _calledBall = 0; _calledPocket = Vector2.Zero; _potToleranceM = -1f;
            _killer = null;
            BeginRack();
        }

        /// <summary>Set up a fresh rack of the current variant (keeps frame scores).</summary>
        public void BeginRack()
        {
            _numbersRemaining.Clear();
            var g = Geometry;
            for (int n = 1; n <= g.MaxBallNumber; n++) _numbersRemaining.Add(n);
            Scores = new[] { 0, 0 };
            IsBreakShot = true;
            _calledBall = 0;
            _snookerBallOn = SnookerBallOn.Red;
            _snookerReds = 15;
            if (Variant == GameVariant.ChineseKiller && _killer == null)
                _killer = ChineseKillerState.Create(2, new[] { 1, 2 }); // default 2-player killer; owner can re-assign
        }

        /// <summary>Configure the killer roster (2..6 players, one protected ball each).</summary>
        public void ConfigureKiller(int playerCount, int[] targetBallByPlayer)
        {
            _killer = ChineseKillerState.Create(playerCount, targetBallByPlayer);
            Scores = new int[playerCount];
            Striker = 0;
        }

        /// <summary>Nominate the called ball/pocket for the next shot (10-ball and 14.1 call shots).</summary>
        public void SetCall(int ball, Vector2 calledPocket, float potToleranceM)
        {
            _calledBall = ball;
            _calledPocket = calledPocket;
            _potToleranceM = potToleranceM;
        }

        public void SetTargetScore(int target) { if (target > 0) _targetScore = target; }
        public IReadOnlyCollection<int> NumbersRemaining => _numbersRemaining;
        public ChineseKillerState KillerState => _killer;

        /// <summary>
        /// Turn one completed shot into a normalised outcome and advance the win-layer state.
        ///  - events / cueIndex / numberBySimIndex come straight from the runner after BeginShot.
        ///  - cueEscapedTable is the caller's out-of-bounds check.
        ///  - footSpot / activeBallPositions / playMinX / playMaxX / rackDirX support the 10-ball respot.
        /// </summary>
        public ShotOutcome SubmitShot(IReadOnlyList<EventSimulator.PoolEventSim> events,
                                      int cueIndex, IReadOnlyList<int> numberBySimIndex,
                                      bool cueEscapedTable,
                                      Vector2 footSpot, IReadOnlyList<Vector2> activeBallPositions,
                                      float playMinX, float playMaxX, float rackDirX)
        {
            switch (Variant)
            {
                case GameVariant.TenBall:   return SubmitTenBall(events, cueIndex, numberBySimIndex, cueEscapedTable, footSpot, activeBallPositions, playMinX, playMaxX, rackDirX);
                case GameVariant.Rotation:  return SubmitRotation(events, cueIndex, numberBySimIndex);
                case GameVariant.Straight:  return SubmitStraight(events, cueIndex, numberBySimIndex, cueEscapedTable);
                case GameVariant.ChineseKiller: return SubmitKiller(events, cueIndex, numberBySimIndex);
                case GameVariant.Snooker:   return SubmitSnooker(events, cueIndex, numberBySimIndex, cueEscapedTable);
                default:                    return SubmitLegacy(events, cueIndex, numberBySimIndex, cueEscapedTable);
            }
        }

        // ---- 10-ball ----
        ShotOutcome SubmitTenBall(IReadOnlyList<EventSimulator.PoolEventSim> events, int cueIndex,
                                  IReadOnlyList<int> numbers, bool escaped,
                                  Vector2 footSpot, IReadOnlyList<Vector2> active, float minX, float maxX, float dirX)
        {
            var v = TenBallRules.EvaluateShot(events, cueIndex, numbers, _numbersRemaining, escaped, IsBreakShot);
            var o = new ShotOutcome { Foul = MapTenFoul(v.Foul), TenPotted = v.TenPotted };
            o.IsFoul = v.Foul != TenBallFoul.None;
            o.BallInHandForOpponent = v.BallInHandForOpponent;
            foreach (int n in v.Potted) o.PottedThisShot.Add(n);
            if (v.TenNeedsRespot) { o.RespotBalls.Add(TenBallRules.TargetBall); o.TenRespot = TenBallRules.SpotTen(footSpot, active, Geometry.BallRadius, minX, maxX, dirX); }
            if (v.LegalTenPot)
            {
                o.RackWon = true; o.WinnerIndex = Striker; RacksWon[Striker]++;
            }
            else if (v.ShooterContinues) o.ShooterContinues = true;
            else if (!o.IsFoul) PassTurn();
            else if (o.IsFoul) PassTurn();
            CommitPotted(v.Potted, v.TenPotted && !v.LegalTenPot);
            AdvanceAfterShot();
            o.Scores = (int[])Scores.Clone();
            o.RacksWonSnapshot = (int[])RacksWon.Clone();
            o.StrikerAfter = Striker;
            return o;
        }

        // ---- rotation (61) ----
        ShotOutcome SubmitRotation(IReadOnlyList<EventSimulator.PoolEventSim> events, int cueIndex, IReadOnlyList<int> numbers)
        {
            int before = Scores[Striker];
            var v = RotationRules.EvaluateShot(events, cueIndex, numbers, _numbersRemaining, before, IsBreakShot);
            var o = new ShotOutcome { IsFoul = v.Foul != RotationRules.Foul.None, Foul = MapRotationFoul(v.Foul) };
            Scores[Striker] = v.ShooterScoreAfterShot;
            foreach (int n in v.Potted) o.PottedThisShot.Add(n);
            if (v.Foul != RotationRules.Foul.None) foreach (int n in v.Potted) o.RespotBalls.Add(n); // rotation respots on foul
            o.BallInHandForOpponent = v.BallInHandForOpponent;
            o.PointsAwarded = v.PointsForShooter;
            if (v.RackWon) { o.RackWon = true; o.WinnerIndex = Striker; RacksWon[Striker]++; }
            else if (v.ShooterContinues) o.ShooterContinues = true;
            else PassTurn();
            CommitPotted(v.Potted, v.Foul != RotationRules.Foul.None);
            AdvanceAfterShot();
            o.Scores = (int[])Scores.Clone();
            o.RacksWonSnapshot = (int[])RacksWon.Clone();
            o.StrikerAfter = Striker;
            return o;
        }

        // ---- straight (14.1) ----
        ShotOutcome SubmitStraight(IReadOnlyList<EventSimulator.PoolEventSim> events, int cueIndex,
                                   IReadOnlyList<int> numbers, bool escaped)
        {
            int before = Scores[Striker];
            var v = StraightPoolRules.EvaluateShot(events, cueIndex, numbers, _numbersRemaining,
                _calledBall, _calledPocket, _potToleranceM, escaped, before, IsBreakShot, _targetScore);
            var o = new ShotOutcome { IsFoul = v.Foul != StraightFoul.None, Foul = MapStraightFoul(v.Foul) };
            Scores[Striker] = v.ShooterScoreAfterShot;
            foreach (int n in v.Potted) o.PottedThisShot.Add(n);
            if (v.Foul != StraightFoul.None) foreach (int n in v.Potted) o.RespotBalls.Add(n);
            o.BallInHandForOpponent = v.BallInHandForOpponent;
            o.PointsAwarded = v.PointsForShooter;
            o.RackNeedsReset = v.RackNeedsReset;
            if (v.RackWon) { o.RackWon = true; o.WinnerIndex = Striker; RacksWon[Striker]++; }
            else if (v.ShooterContinues) o.ShooterContinues = true;
            else PassTurn();
            CommitPotted(v.Potted, v.Foul != StraightFoul.None);
            if (o.RackNeedsReset && !o.RackWon) { o.RespotBalls.Clear(); BeginRack(); } // re-rack the 15
            else AdvanceAfterShot();
            o.Scores = (int[])Scores.Clone();
            o.RacksWonSnapshot = (int[])RacksWon.Clone();
            o.StrikerAfter = Striker;
            return o;
        }

        // ---- chinese killer / endurance ----
        ShotOutcome SubmitKiller(IReadOnlyList<EventSimulator.PoolEventSim> events, int cueIndex, IReadOnlyList<int> numbers)
        {
            var v = ChineseKillerRules.EvaluateShot(events, cueIndex, numbers, _killer);
            var o = new ShotOutcome { IsFoul = v.Foul != ChineseKillerFoul.None, Foul = MapKillerFoul(v.Foul) };
            foreach (int n in v.Potted) o.PottedThisShot.Add(n);
            if (v.Foul != ChineseKillerFoul.None) foreach (int n in v.Potted) o.RespotBalls.Add(n);
            o.BallInHandForOpponent = v.BallInHandForOpponent;
            o.KilledPlayers = new List<int>(v.KilledPlayers);
            o.ShooterSelfEliminated = v.ShooterSelfEliminated;
            o.Kills = (int[])_killer.Kills.Clone();
            o.Scores = (int[])_killer.Kills.Clone();          // endurance tally surfaces as "score"
            if (v.MatchOver) { o.RackWon = true; o.MatchOver = true; o.WinnerIndex = v.Winner; if (v.Winner >= 0 && v.Winner < 2) RacksWon[v.Winner]++; }
            else if (v.ShooterContinues) o.ShooterContinues = true;
            Striker = v.NextStriker;
            // remove killed balls from remaining so the rack shrinks correctly
            foreach (int p in v.KilledPlayers)
            {
                int target = _killer.TargetBallByPlayer[p];
                if (target > 0) _numbersRemaining.Remove(target);
            }
            AdvanceAfterShot();
            o.RacksWonSnapshot = (int[])RacksWon.Clone();
            o.StrikerAfter = Striker;
            o.SurvivorsRemaining = v.SurvivorsRemaining;
            return o;
        }

        // ---- snooker (win-layer view; detailed scoring stays in SnookerScoreManager) ----
        ShotOutcome SubmitSnooker(IReadOnlyList<EventSimulator.PoolEventSim> events, int cueIndex,
                                  IReadOnlyList<int> values, bool escaped)
        {
            var v = SnookerRules.EvaluateShot(events, cueIndex, values, _snookerReds, _snookerBallOn, escaped, IsBreakShot);
            var o = new ShotOutcome { IsFoul = v.Foul != SnookerFoul.None, Foul = MapSnookerFoul(v.Foul) };
            o.PointsAwarded = v.PointsForShooter;
            o.BallInHandForOpponent = v.BallInHandForOpponent;
            foreach (int val in v.PottedValues) o.PottedThisShot.Add(val);

            if (v.Foul == SnookerFoul.None)
            {
                _snookerReds -= v.RedsPotted;
                if (_snookerReds < 0) _snookerReds = 0;
                if (_snookerReds == 0 && _snookerBallOn == SnookerBallOn.Red) _snookerBallOn = SnookerBallOn.ColoursInOrder;
            }
            if (v.FrameWon) { o.RackWon = true; o.MatchOver = true; o.WinnerIndex = Striker; RacksWon[Striker]++; }
            else if (v.ShooterContinues) o.ShooterContinues = true;
            else PassTurn();
            AdvanceAfterShot();
            o.Scores = (int[])Scores.Clone();
            o.RacksWonSnapshot = (int[])RacksWon.Clone();
            o.StrikerAfter = Striker;
            return o;
        }

        /// <summary>Set the snooker frame state for the engine's win-layer view (does not touch
        /// SnookerScoreManager's authoritative point engine; used for unified headless testing).</summary>
        public void ConfigureSnooker(SnookerBallOn ballOn, int redsRemaining)
        {
            _snookerBallOn = ballOn;
            _snookerReds = redsRemaining < 0 ? 0 : (redsRemaining > 15 ? 15 : redsRemaining);
        }

        // ---- nine/eight/snooker pass-through: conservative turn rule, no rack accounting ----
        ShotOutcome SubmitLegacy(IReadOnlyList<EventSimulator.PoolEventSim> events, int cueIndex,
                                 IReadOnlyList<int> numbers, bool escaped)
        {
            int pots = 0; bool cue = false; bool contact = false;
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                if (e.Kind == EventSimulator.PoolEventKind.BallBall &&
                    (e.BallIndex == cueIndex || e.OtherIndex == cueIndex)) contact = true;
                else if (e.Kind == EventSimulator.PoolEventKind.Pocket)
                {
                    if (e.BallIndex == cueIndex) cue = true;
                    else pots++;
                }
            }
            var o = new ShotOutcome();
            o.IsFoul = cue || escaped || !contact;
            o.BallInHandForOpponent = cue || escaped;
            o.ShooterContinues = PoolTurnPolicy.ShouldKeepTurnAfterPot(cue || escaped, pots);
            if (!o.ShooterContinues) PassTurn();
            o.Scores = (int[])Scores.Clone();
            o.RacksWonSnapshot = (int[])RacksWon.Clone();
            o.StrikerAfter = Striker;
            return o;
        }

        // ---- helpers ----
        void CommitPotted(List<int> potted, bool respotOnFoul)
        {
            if (respotOnFoul) return; // balls come back; remaining set unchanged
            for (int i = 0; i < potted.Count; i++) _numbersRemaining.Remove(potted[i]);
        }
        void PassTurn() { Striker = Striker == 0 ? 1 : 0; }
        void AdvanceAfterShot() { if (IsBreakShot) IsBreakShot = false; }

        static RulesFoul MapTenFoul(TenBallFoul f) => f switch
        {
            TenBallFoul.NoContact => RulesFoul.NoContact,
            TenBallFoul.WrongFirstContact => RulesFoul.WrongFirstContact,
            TenBallFoul.NoRailAfterContact => RulesFoul.NoRailAfterContact,
            TenBallFoul.CueScratch => RulesFoul.CueScratch,
            TenBallFoul.CueOutOfBounds => RulesFoul.CueOutOfBounds,
            TenBallFoul.IllegalBreak => RulesFoul.IllegalBreak,
            _ => RulesFoul.None
        };
        static RulesFoul MapRotationFoul(RotationRules.Foul f) => f switch
        {
            RotationRules.Foul.NoContact => RulesFoul.NoContact,
            RotationRules.Foul.WrongFirstContact => RulesFoul.WrongFirstContact,
            RotationRules.Foul.NoRailAfterContact => RulesFoul.NoRailAfterContact,
            _ => RulesFoul.None
        };
        static RulesFoul MapStraightFoul(StraightFoul f) => f switch
        {
            StraightFoul.NoContact => RulesFoul.NoContact,
            StraightFoul.NoRailAfterContact => RulesFoul.NoRailAfterContact,
            StraightFoul.CueScratch => RulesFoul.CueScratch,
            StraightFoul.CueOutOfBounds => RulesFoul.CueOutOfBounds,
            StraightFoul.CalledBallWrongPocket => RulesFoul.CalledBallWrongPocket,
            _ => RulesFoul.None
        };
        static RulesFoul MapKillerFoul(ChineseKillerFoul f) => f switch
        {
            ChineseKillerFoul.NoContact => RulesFoul.NoContact,
            ChineseKillerFoul.CueScratch => RulesFoul.CueScratch,
            ChineseKillerFoul.CueOutOfBounds => RulesFoul.CueOutOfBounds,
            _ => RulesFoul.None
        };
        static RulesFoul MapSnookerFoul(SnookerFoul f) => f switch
        {
            SnookerFoul.NoContact => RulesFoul.NoContact,
            SnookerFoul.WrongBallOn => RulesFoul.WrongFirstContact,
            SnookerFoul.CueScratch => RulesFoul.CueScratch,
            SnookerFoul.CueOutOfBounds => RulesFoul.CueOutOfBounds,
            _ => RulesFoul.None
        };
    }

    /// <summary>Normalised per-shot result the bridge consumes to drive turn/score/respot/win.</summary>
    public sealed class ShotOutcome
    {
        public RulesFoul Foul = RulesFoul.None;
        public bool IsFoul;
        public int PointsAwarded;
        public bool ShooterContinues;
        public bool BallInHandForOpponent;
        public bool RackWon;
        public bool MatchOver;
        public int WinnerIndex = -1;
        public bool RackNeedsReset;
        public int StrikerAfter;
        public readonly List<int> PottedThisShot = new List<int>();
        public readonly List<int> RespotBalls = new List<int>();
        public int[] Scores = Array.Empty<int>();
        public int[] RacksWonSnapshot = new[] { 0, 0 };
        // ten-ball specifics
        public bool TenPotted;
        public Vector2 TenRespot;
        // killer specifics
        public List<int> KilledPlayers = new List<int>();
        public bool ShooterSelfEliminated;
        public int[] Kills = Array.Empty<int>();
        public int SurvivorsRemaining = -1;
    }
}
