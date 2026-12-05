using System;
using System.Collections.Generic;
using System.Numerics;

namespace PoolPhysics.Sim
{
    // ---------------------------------------------------------------------------
    // RulesTests — headless QA for the pool rules/win-layer added 2026-12-05:
    // TenBallRules, RotationRules (already present), StraightPoolRules,
    // ChineseKillerRules, TableGeometrySpec auto-scale, and the PoolRulesEngine facade.
    // Uses SYNTHETIC event logs (deterministic, physics-independent) so the win-layer
    // logic is exercised directly. Command: dotnet run -c Release -- rules
    // ---------------------------------------------------------------------------
    public static class RulesTests
    {
        const int CUE = 0;
        static int FAILS = 0;
        static void Check(bool cond, string msg) { Console.WriteLine($"  {(cond ? "PASS" : "FAIL")}  {msg}"); if (!cond) FAILS++; }
        public static int Fails => FAILS;

        static EventSimulator.PoolEventSim BB(int a, int b) =>
            new EventSimulator.PoolEventSim { Kind = EventSimulator.PoolEventKind.BallBall, BallIndex = a, OtherIndex = b, Position = new Vector3(1f, 0f, 1f), ImpactSpeed = 1f };
        static EventSimulator.PoolEventSim Pot(int ball, float x = 1f, float z = 1f) =>
            new EventSimulator.PoolEventSim { Kind = EventSimulator.PoolEventKind.Pocket, BallIndex = ball, OtherIndex = -1, Position = new Vector3(x, 0f, z), ImpactSpeed = 1f };
        static EventSimulator.PoolEventSim Rail(int ball) =>
            new EventSimulator.PoolEventSim { Kind = EventSimulator.PoolEventKind.Cushion, BallIndex = ball, OtherIndex = -1, Position = new Vector3(0.5f, 0f, 0.5f), ImpactSpeed = 1f };

        // numberBySimIndex: index 0 = cue (number 0), index i = ball number i.
        static int[] Numbers(params int[] objs)
        {
            var a = new int[objs.Length + 1];
            a[0] = 0;
            for (int i = 0; i < objs.Length; i++) a[i + 1] = objs[i];
            return a;
        }
        static HashSet<int> Set(params int[] ns) => new HashSet<int>(ns);

        public static void RunAll()
        {
            FAILS = 0;
            Geometry();
            TenBall();
            Rotation();
            Straight();
            Killer();
            Snooker();
            Engine();
            Console.WriteLine(FAILS == 0 ? "RULES: ALL PASS" : $"RULES: {FAILS} FAILED");
        }

        // ---- auto-scale sizing ----
        static void Geometry()
        {
            var pool = TableGeometrySpec.ForVariant(GameVariant.NineBall);
            var chinese = TableGeometrySpec.ForVariant(GameVariant.ChineseKiller);
            var ten = TableGeometrySpec.ForVariant(GameVariant.TenBall);

            Check(chinese.BallRadius < pool.BallRadius, $"geo: chinese ball smaller than pool ({chinese.BallRadius:F5} < {pool.BallRadius:F5})");
            Check(chinese.PlayfieldSize.X < pool.PlayfieldSize.X && chinese.PlayfieldSize.Y < pool.PlayfieldSize.Y,
                  $"geo: chinese table smaller than pool ({chinese.PlayfieldSize.X}x{chinese.PlayfieldSize.Y} < {pool.PlayfieldSize.X}x{pool.PlayfieldSize.Y})");
            Check(chinese.PocketCaptureRadius < pool.PocketCaptureRadius, $"geo: chinese pockets tighter ({chinese.PocketCaptureRadius} < {pool.PocketCaptureRadius})");
            Check(Math.Abs(pool.BallRadius - 0.028575f) < 1e-6f, $"geo: WPA pool radius pinned (0.028575), got {pool.BallRadius}");
            Check(ten.MaxBallNumber == 10 && ten.ObjectBalls == 10, $"geo: ten-ball maxNumber/objectBalls == 10 (got {ten.MaxBallNumber}/{ten.ObjectBalls})");
            Check(TableGeometrySpec.ForVariant(GameVariant.Rotation).MaxBallNumber == 15, "geo: rotation uses 1-15");
            Check(pool.BallSizeNeedsRescale(0.0262f), "geo: pool bay at 0.0262 needs rescale");
            Check(!pool.BallSizeNeedsRescale(0.028575f), "geo: pool bay at WPA radius needs no rescale");
            Check(Math.Abs(pool.BallScaleFactor(0.0262f) - pool.BallRadius / 0.0262f) < 1e-6f, "geo: ball scale factor correct");
        }

        // ---- 10-ball ----
        static void TenBall()
        {
            var remaining = Set(1, 5, 10);
            var nums = Numbers(1, 5, 10);   // idx1=1, idx2=5, idx3=10

            // legal break: contact lowest (1), pot 1, rail
            var ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 1), Rail(1), Pot(1) };
            var v = TenBallRules.EvaluateShot(ev, CUE, nums, remaining, false, true);
            Check(v.FirstContactNumber == 1 && v.Foul == TenBallFoul.None && v.ShooterContinues,
                  $"ten S1: legal break pot continues (first={v.FirstContactNumber} foul={v.Foul})");

            // wrong first contact: hit 5 while 1 remains
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 2), Rail(2) };
            v = TenBallRules.EvaluateShot(ev, CUE, nums, remaining, false, false);
            Check(v.Foul == TenBallFoul.WrongFirstContact && v.BallInHandForOpponent,
                  $"ten S2: wrong first contact foul (foul={v.Foul})");

            // combo legal win: hit lowest 1, 10 drops (idx3) -> legal ten pot, win
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 1), Pot(3) };
            v = TenBallRules.EvaluateShot(ev, CUE, nums, Set(1, 10), false, false);
            Check(v.Foul == TenBallFoul.None && v.TenPotted && v.LegalTenPot && !v.ShooterContinues,
                  $"ten S3: combo legal 10 = win (foul={v.Foul} ten={v.TenPotted} legal={v.LegalTenPot})");

            // 10 on a foul -> respot, not a win
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 2), Pot(3) }; // wrong first (5), then 10 in
            v = TenBallRules.EvaluateShot(ev, CUE, nums, remaining, false, false);
            Check(v.Foul == TenBallFoul.WrongFirstContact && v.TenPotted && v.TenNeedsRespot && !v.LegalTenPot,
                  $"ten S4: 10 on foul respots (foul={v.Foul} respot={v.TenNeedsRespot})");

            // scratch
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 1), Pot(CUE) };
            v = TenBallRules.EvaluateShot(ev, CUE, nums, remaining, false, false);
            Check(v.Foul == TenBallFoul.CueScratch && v.BallInHandForOpponent, $"ten S5: scratch foul (foul={v.Foul})");

            // called-pocket gate
            Check(TenBallRules.InCalledPocket(new Vector2(0.1f, 0.1f), new Vector2(0.12f, 0.09f), 0.05f),
                  "ten S6: pot within called-pocket tolerance");
            Check(!TenBallRules.InCalledPocket(new Vector2(0.1f, 0.1f), new Vector2(2.0f, 1.0f), 0.05f),
                  "ten S6: pot outside called-pocket tolerance rejected");
        }

        // ---- rotation (61) ----
        static void Rotation()
        {
            var nums = Numbers(1, 2, 3);
            // legal pot ball 1 -> +1, continues
            var ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 1), Rail(1), Pot(1) };
            var v = RotationRules.EvaluateShot(ev, CUE, nums, Set(1, 2, 3), 0, false);
            Check(v.Foul == RotationRules.Foul.None && v.PointsForShooter == 1 && v.ShooterContinues,
                  $"rot S1: pot 1 scores 1 continues (points={v.PointsForShooter} foul={v.Foul})");

            // win: 60 before + pot 1 = 61
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 1), Rail(1), Pot(1) };
            v = RotationRules.EvaluateShot(ev, CUE, nums, Set(1, 2, 3), 60, false);
            Check(v.RackWon && v.ShooterScoreAfterShot >= RotationRules.TargetScore,
                  $"rot S2: reaches 61 wins (score={v.ShooterScoreAfterShot} won={v.RackWon})");

            // foul: wrong first contact respots, ball-in-hand
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 2), Pot(2) };
            v = RotationRules.EvaluateShot(ev, CUE, nums, Set(1, 2, 3), 10, false);
            Check(v.Foul == RotationRules.Foul.WrongFirstContact && v.BallInHandForOpponent && v.PointsForShooter == 0,
                  $"rot S3: wrong contact foul no points (foul={v.Foul} pts={v.PointsForShooter})");
        }

        // ---- straight (14.1) ----
        static void Straight()
        {
            var nums = Numbers(1, 2, 7);
            // called ball 7 made -> +1, continues
            var ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 3), Pot(3) }; // idx3 = ball 7
            var v = StraightPoolRules.EvaluateShot(ev, CUE, nums, Set(1, 2, 7), 7, new Vector2(1f, 1f), -1f, false, 0, false);
            Check(v.Foul == StraightFoul.None && v.CalledBallMade && v.PointsForShooter == 1 && v.ShooterContinues,
                  $"str S1: called 7 made scores 1 continues (pts={v.PointsForShooter} made={v.CalledBallMade})");

            // win at target
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 3), Pot(3) };
            v = StraightPoolRules.EvaluateShot(ev, CUE, nums, Set(1, 2, 7), 7, new Vector2(1f, 1f), -1f, false, 99, false);
            Check(v.RackWon && v.ShooterScoreAfterShot >= StraightPoolRules.DefaultTargetScore,
                  $"str S2: 99+1 reaches 100 wins (score={v.ShooterScoreAfterShot} won={v.RackWon})");

            // re-rack at 14 down: only 2 balls remain, pot the called one -> remaining 1 -> reset
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 1), Pot(1) };
            v = StraightPoolRules.EvaluateShot(ev, CUE, nums, Set(1, 2), 1, new Vector2(1f, 1f), -1f, false, 10, false);
            Check(v.RackNeedsReset && v.BallsRemainingAfterShot <= 1,
                  $"str S3: 14 down re-racks (remaining={v.BallsRemainingAfterShot} reset={v.RackNeedsReset})");

            // foul: no contact
            ev = new List<EventSimulator.PoolEventSim> { Rail(CUE) };
            v = StraightPoolRules.EvaluateShot(ev, CUE, nums, Set(1, 2, 7), 7, new Vector2(1f, 1f), -1f, false, 0, false);
            Check(v.Foul == StraightFoul.NoContact && v.BallInHandForOpponent && v.PointsForShooter == 0,
                  $"str S4: no-contact foul (foul={v.Foul})");
        }

        // ---- chinese killer / endurance ----
        static void Killer()
        {
            // 2 players, targets {1,2}, striker 0
            var st = ChineseKillerState.Create(2, new[] { 1, 2 });
            var nums = Numbers(1, 2);   // idx1 = ball1 (p0), idx2 = ball2 (p1)

            // shooter 0 pots ball 2 (player 1's target) -> kills p1, survivors 1 -> match over, winner 0
            var ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 2), Pot(2) };
            var v = ChineseKillerRules.EvaluateShot(ev, CUE, nums, st);
            Check(v.Foul == ChineseKillerFoul.None && v.KilledPlayers.Contains(1) && v.MatchOver && v.Winner == 0,
                  $"kill S1: potting opponent's ball kills them and wins (killed=[{string.Join(",", v.KilledPlayers)}] winner={v.Winner})");
            Check(st.Kills[0] == 1, $"kill S1: endurance kill credited to shooter (kills0={st.Kills[0]})");

            // self-kill: striker 0 pots own ball 1 -> self eliminated
            var st2 = ChineseKillerState.Create(2, new[] { 1, 2 });
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 1), Pot(1) };
            v = ChineseKillerRules.EvaluateShot(ev, CUE, nums, st2);
            Check(v.ShooterSelfEliminated && v.KilledPlayers.Contains(0) && v.Winner == 1,
                  $"kill S2: potting own target self-eliminates (self={v.ShooterSelfEliminated} winner={v.Winner})");

            // scratch = foul, no kill, ball-in-hand, turn passes
            var st3 = ChineseKillerState.Create(2, new[] { 1, 2 });
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 2), Pot(CUE) };
            v = ChineseKillerRules.EvaluateShot(ev, CUE, nums, st3);
            Check(v.Foul == ChineseKillerFoul.CueScratch && v.KilledPlayers.Count == 0 && v.BallInHandForOpponent,
                  $"kill S3: scratch is a foul, no kill (foul={v.Foul} killed={v.KilledPlayers.Count})");

            // 3-player survival: kill one of three, match NOT over, striker continues
            var st4 = ChineseKillerState.Create(3, new[] { 1, 2, 3 });
            nums = Numbers(1, 2, 3);
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 2), Pot(2) };
            v = ChineseKillerRules.EvaluateShot(ev, CUE, nums, st4);
            Check(!v.MatchOver && v.SurvivorsRemaining == 2 && v.ShooterContinues && v.NextStriker == 0,
                  $"kill S4: 3-player, one kill -> continues, not over (survivors={v.SurvivorsRemaining} next={v.NextStriker})");
        }

        // ---- snooker via the unified engine ----
        static void Snooker()
        {
            // legal red pot: hit red (value 1), pot it -> +1, continues, frame not won
            var eng = new PoolRulesEngine(GameVariant.Snooker);
            eng.ConfigureSnooker(SnookerBallOn.Red, 15);
            var values = new[] { 0, 1, 7 };   // idx0 cue, idx1 red, idx2 black
            var ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 1), Pot(1) };
            var o = eng.SubmitShot(ev, CUE, values, false, Vector2.Zero, new List<Vector2>(), 0f, 3.57f, -1f);
            Check(!o.IsFoul && o.PointsAwarded == 1 && o.ShooterContinues && !o.RackWon,
                  $"snk S1: legal red +1 continues (foul={o.Foul} pts={o.PointsAwarded} won={o.RackWon})");

            // wrong ball-on: hit black (value 7) while reds remain -> foul
            var eng2 = new PoolRulesEngine(GameVariant.Snooker);
            eng2.ConfigureSnooker(SnookerBallOn.Red, 15);
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 2), Pot(2) };
            o = eng2.SubmitShot(ev, CUE, values, false, Vector2.Zero, new List<Vector2>(), 0f, 3.57f, -1f);
            Check(o.IsFoul && o.Foul == RulesFoul.WrongFirstContact,
                  $"snk S2: wrong ball-on foul (foul={o.Foul})");

            // final black legal -> frame won, RacksWon real
            var eng3 = new PoolRulesEngine(GameVariant.Snooker);
            eng3.ConfigureSnooker(SnookerBallOn.ColoursInOrder, 0);
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 2), Pot(2) };   // hit+pot black (value 7)
            o = eng3.SubmitShot(ev, CUE, values, false, Vector2.Zero, new List<Vector2>(), 0f, 3.57f, -1f);
            Check(o.RackWon && o.MatchOver && o.RacksWonSnapshot[0] == 1,
                  $"snk S3: final black -> frame won (won={o.RackWon} racks=[{o.RacksWonSnapshot[0]},{o.RacksWonSnapshot[1]}])");

            // scratch -> foul, ball-in-hand
            var eng4 = new PoolRulesEngine(GameVariant.Snooker);
            eng4.ConfigureSnooker(SnookerBallOn.Red, 15);
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 1), Pot(CUE) };
            o = eng4.SubmitShot(ev, CUE, values, false, Vector2.Zero, new List<Vector2>(), 0f, 3.57f, -1f);
            Check(o.IsFoul && o.BallInHandForOpponent && o.Foul == RulesFoul.CueScratch,
                  $"snk S4: scratch foul (foul={o.Foul})");
        }

        // ---- engine facade ----
        static void Engine()
        {
            var eng = new PoolRulesEngine(GameVariant.TenBall);
            Check(eng.Geometry.BallRadius > 0.028f, "eng: ten-ball geometry uses WPA ball");

            // legal 10 win through the engine -> RacksWon[0] == 1
            var nums = Numbers(1, 10);   // idx1=1, idx2=10
            var ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 1), Pot(2) }; // hit 1 (lowest), combo 10 in
            var o = eng.SubmitShot(ev, CUE, nums, false, new Vector2(0.6f, 0.635f), new List<Vector2>(), 0f, 2.54f, -1f);
            Check(o.RackWon && o.WinnerIndex == 0 && o.RacksWonSnapshot[0] == 1,
                  $"eng ten: legal 10 -> rack won, RacksWon real (won={o.RackWon} racks=[{o.RacksWonSnapshot[0]},{o.RacksWonSnapshot[1]}])");

            // rotation score accumulates across two legal pots
            var rot = new PoolRulesEngine(GameVariant.Rotation);
            nums = Numbers(1, 2);
            ev = new List<EventSimulator.PoolEventSim> { BB(CUE, 1), Rail(1), Pot(1) };
            o = rot.SubmitShot(ev, CUE, nums, false, Vector2.Zero, new List<Vector2>(), 0f, 2.54f, -1f);
            Check(o.PointsAwarded == 1 && o.Scores[0] == 1 && o.ShooterContinues,
                  $"eng rot: pot 1 scores 1, striker keeps (pts={o.PointsAwarded} score0={o.Scores[0]})");

            // engine for chinese killer exposes geometry shrink
            var ch = new PoolRulesEngine(GameVariant.ChineseKiller);
            Check(ch.Geometry.BallRadius < TableGeometrySpec.ForVariant(GameVariant.TenBall).BallRadius,
                  "eng: chinese geometry auto-shrinks ball vs ten-ball");
        }
    }
}
