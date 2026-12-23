using System;
using System.Collections.Generic;
using FlameMatch.Rules;

namespace FlameMatch.Checks
{
    public static class RulesChecks
    {
        private static int failed, total;

        public static int Main()
        {
            Run("Table: suitable extinguishers", Table);
            Run("Table: effect of wrong ones", Effects);
            Run("Fire grows by itself", () => { var f = Model(FireClass.A, null); Step(f, 5, false, false, false); Near(25, f.Level); });
            Run("Right one at the base: -8/s", () => { var f = Model(FireClass.A, ExtinguisherType.Water); Step(f, 1, true, true, true); Near(13, f.Level); });
            Run("Right one off the base: half", () => { var f = Model(FireClass.A, ExtinguisherType.Water); Step(f, 1, true, true, false); Near(17, f.Level); });
            Run("Water on B spreads once per burst", Spread);
            Run("CO2 on A comes back", Reignite);
            Run("Water on C stops the round", Critical);
            Run("Leave at level 60", () => { var r = new PracticeRound(FireClass.A); Play(r, 41, new NozzleInput()); Same(RoundState.PullBack, r.State); Same(EvacuationReason.FireTooLarge, r.Fire.Warning); });
            Run("Leave when the only suitable one is empty", Empty);
            Run("Good round: all steps pass, fire is out", GoodRound);
            Run("No pin: nothing comes out, squeeze is out of order", NoPin);
            Run("Holding or pulling the pin is not a choice", NotAChoice);
            Run("Lever held while switching must be released", HeldLever);
            Run("Each extinguisher has its own pin and agent", OwnPin);
            Run("A steady aim is not a sweep", NoSweep);
            Run("Pin pulled with the lever held does not spray", () => { var r = new PracticeRound(FireClass.C); r.Take(ExtinguisherType.Water); Play(r, 0.1, new NozzleInput()); Play(r, 0.2, Spray(0)); r.PullPin(); Play(r, 0.5, Spray(0)); True(!r.Spraying && !r.FirstChoice.HasValue, "no spray"); Play(r, 0.1, new NozzleInput()); Play(r, 0.1, Spray(0)); True(r.FirstChoice.HasValue, "sprays after release"); });
            Run("PASS starts over for another extinguisher", () => { var r = new PracticeRound(FireClass.A); r.Take(ExtinguisherType.CO2); r.PullPin(); Play(r, 0.5, new NozzleInput { AtFire = true, AtBase = true }); r.Take(ExtinguisherType.Water); Same(ItemResult.Pending, r.Pass.GetResult(PassStep.Aim)); r.Take(ExtinguisherType.CO2); Same(ItemResult.Passed, r.Pass.GetResult(PassStep.Pull)); Same(ItemResult.Pending, r.Pass.GetResult(PassStep.Aim)); });
            Run("A small wiggle is not a sweep", () => { var r = new PracticeRound(FireClass.A); r.Take(ExtinguisherType.Water); r.PullPin(); Play(r, 0.5, new NozzleInput { AtFire = true, AtBase = true }); for (int i = 0; i < 10; i++) Play(r, 0.1, Spray(i % 2 * 0.06)); Same(ItemResult.Pending, r.Pass.GetResult(PassStep.Sweep)); });
            Run("A sweep around the middle counts", () => { var r = new PracticeRound(FireClass.A); r.Take(ExtinguisherType.Water); r.PullPin(); Play(r, 0.5, new NozzleInput { AtFire = true, AtBase = true }); Play(r, 0.1, Spray(0)); for (int i = 0; i < 4; i++) Play(r, 0.2, Spray(i % 2 == 0 ? 0.14 : -0.14)); Same(ItemResult.Passed, r.Pass.GetResult(PassStep.Sweep)); });
            Run("What the right one took off does not come back", () => { var f = Model(FireClass.A, ExtinguisherType.CO2); Step(f, 7, true, true, true); f.EquipExtinguisher(ExtinguisherType.Water); Step(f, 2.4, true, true, true); double left = f.Level; Step(f, 3, false, false, false); True(f.Level < left + 4.5, "level " + f.Level); });
            Run("Held-down fire is not cheap to put out", () => { var f = Model(FireClass.A, ExtinguisherType.CO2); Step(f, 7, true, true, true); f.EquipExtinguisher(ExtinguisherType.Water); Step(f, 1, true, true, true); True(!f.Extinguished, "not after 1 s"); Step(f, 5, true, true, true); True(f.Extinguished, "out in the end"); });
            Run("Leaving is always possible", () => { var r = new PracticeRound(FireClass.B); r.Leave(); Same(RoundState.PullBack, r.State); Same(EvacuationReason.None, r.Fire.Warning); });
            Run("A finished round ignores everything", Finished);
            Console.WriteLine();
            Console.WriteLine((total - failed) + "/" + total + " checks passed");
            return failed == 0 ? 0 : 1;
        }

        private static void Table()
        {
            var expected = new Dictionary<FireClass, string>
            {
                { FireClass.A, "Water,Foam,DryChemicalABC" }, { FireClass.B, "Foam,DryChemicalABC,CO2" },
                { FireClass.C, "DryChemicalABC,CO2,CleanAgent" }, { FireClass.K, "WetChemical" }
            };
            foreach (var pair in expected)
            {
                var suits = new List<string>();
                foreach (ExtinguisherType t in ExtinguisherRules.AllTypes) if (ExtinguisherRules.IsSuitable(pair.Key, t)) suits.Add(t.ToString());
                Same(pair.Value, string.Join(",", suits.ToArray()));
            }
        }

        private static void Effects()
        {
            Same(SprayEffect.Reignite, ExtinguisherRules.GetEffect(FireClass.A, ExtinguisherType.CO2));
            Same(SprayEffect.Spread, ExtinguisherRules.GetEffect(FireClass.B, ExtinguisherType.Water));
            Same(SprayEffect.Critical, ExtinguisherRules.GetEffect(FireClass.C, ExtinguisherType.Water));
            Same(SprayEffect.Critical, ExtinguisherRules.GetEffect(FireClass.C, ExtinguisherType.Foam));
            Same(SprayEffect.Critical, ExtinguisherRules.GetEffect(FireClass.K, ExtinguisherType.Water));
            foreach (FireClass c in ExtinguisherRules.AllClasses)
                foreach (ExtinguisherType t in ExtinguisherRules.AllTypes)
                    Same(ExtinguisherRules.IsSuitable(c, t), ExtinguisherRules.WrongChoiceExplanation(c, t) == "");
        }

        private static void Spread()
        {
            var f = Model(FireClass.B, ExtinguisherType.Water);
            Step(f, 1, true, true, true); Near(36, f.Level);
            Step(f, 1, false, false, false); Step(f, 1, true, true, true); Near(53, f.Level);
        }

        private static void Reignite()
        {
            var f = Model(FireClass.A, ExtinguisherType.CO2);
            Step(f, 3, true, true, true); True(f.Level < 20, "held down");
            Step(f, 5, false, false, false); Near(20, f.Level);
        }

        private static void Critical()
        {
            var r = new PracticeRound(FireClass.C);
            r.Take(ExtinguisherType.Water); r.PullPin(); Play(r, 0.1, new NozzleInput()); Play(r, 0.5, Spray(0));
            Same(RoundState.PullBack, r.State); Same(EvacuationReason.CriticalError, r.Fire.Warning);
            Same(ExtinguisherType.Water, r.CriticalChoice.Value); True(!r.FirstChoiceSuits, "first choice wrong");
        }

        private static void Empty()
        {
            var r = new PracticeRound(FireClass.K);
            r.Take(ExtinguisherType.WetChemical); r.PullPin(); Play(r, 0.1, new NozzleInput());
            Play(r, 11, new NozzleInput { Squeezing = true });
            Same(RoundState.PullBack, r.State); Same(EvacuationReason.AgentEmpty, r.Fire.Warning);
        }

        private static void GoodRound()
        {
            var r = new PracticeRound(FireClass.K);
            r.Take(ExtinguisherType.WetChemical); r.PullPin();
            Play(r, 0.5, new NozzleInput { AtFire = true, AtBase = true });
            for (int i = 0; i < 100 && r.State == RoundState.Running; i++) Play(r, 0.1, Spray(i % 10 < 5 ? i % 10 * 0.1 : 1 - i % 10 * 0.1));
            Same(RoundState.PutOut, r.State); True(r.FirstChoiceSuits, "first choice");
            foreach (PassStep s in Enum.GetValues(typeof(PassStep))) Same(ItemResult.Passed, r.Pass.GetResult(s));
        }

        private static void NoPin()
        {
            var r = new PracticeRound(FireClass.A);
            r.Take(ExtinguisherType.Water); Play(r, 0.1, new NozzleInput()); Play(r, 1, Spray(0));
            True(!r.Spraying && !r.FirstChoice.HasValue, "nothing sprayed"); Near(10, r.Fire.AgentRemaining);
            Same(ItemResult.Failed, r.Pass.GetResult(PassStep.Squeeze));
        }

        private static void NotAChoice()
        {
            var r = new PracticeRound(FireClass.A);
            r.Take(ExtinguisherType.CO2); r.PullPin(); Play(r, 1, new NozzleInput());
            r.Take(ExtinguisherType.Water); r.PullPin(); Play(r, 0.1, new NozzleInput()); Play(r, 0.2, Spray(0));
            Same(ExtinguisherType.Water, r.FirstChoice.Value);
        }

        private static void HeldLever()
        {
            var r = new PracticeRound(FireClass.A);
            r.Take(ExtinguisherType.Water); r.PullPin(); Play(r, 0.1, new NozzleInput()); Play(r, 0.2, Spray(0)); True(r.Spraying, "sprays");
            r.StopTracking(); Play(r, 0.5, Spray(0)); True(!r.Spraying, "held lever does not spray");
            Play(r, 0.1, new NozzleInput()); Play(r, 0.1, Spray(0)); True(r.Spraying, "new squeeze sprays");
        }

        private static void OwnPin()
        {
            var r = new PracticeRound(FireClass.A);
            r.Take(ExtinguisherType.Water); r.PullPin(); Play(r, 0.1, new NozzleInput()); Play(r, 1, new NozzleInput { Squeezing = true });
            r.Take(ExtinguisherType.Foam); True(!r.PinOut, "new pin"); Near(10, r.Fire.AgentRemaining);
            r.Take(ExtinguisherType.Water); True(r.PinOut, "still out"); Near(9, r.Fire.AgentRemaining);
        }

        private static void NoSweep()
        {
            var r = new PracticeRound(FireClass.A);
            r.Take(ExtinguisherType.Water); r.PullPin(); Play(r, 0.5, new NozzleInput { AtFire = true, AtBase = true }); Play(r, 10, Spray(0));
            Same(RoundState.PutOut, r.State); Same(ItemResult.Failed, r.Pass.GetResult(PassStep.Sweep));
        }

        private static void Finished()
        {
            var r = new PracticeRound(FireClass.A);
            Play(r, 41, new NozzleInput()); double level = r.Fire.Level;
            r.Take(ExtinguisherType.Water); r.PullPin(); Play(r, 5, Spray(0));
            True(!r.Held.HasValue && !r.Spraying, "ignored"); Near(level, r.Fire.Level);
        }

        // ---------------------------------------------------------------- helpers

        private static NozzleInput Spray(double lateral) { return new NozzleInput { Squeezing = true, AtFire = true, AtBase = true, Lateral = lateral }; }

        private static FireModel Model(FireClass c, ExtinguisherType? held)
        {
            var f = new FireModel(c, new FireModelSettings());
            if (held.HasValue) f.EquipExtinguisher(held.Value);
            return f;
        }

        private static void Step(FireModel f, double seconds, bool spray, bool fire, bool bottom) { for (int i = 0; i < (int)Math.Round(seconds * 100); i++) f.Tick(0.01, spray, fire, bottom); }
        private static void Play(PracticeRound r, double seconds, NozzleInput n) { for (int i = 0; i < (int)Math.Round(seconds * 100); i++) r.Tick(0.01, n); }

        private static void Run(string name, Action check)
        {
            total++;
            try { check(); Console.WriteLine("PASS  " + name); }
            catch (Exception e) { failed++; Console.WriteLine("FAIL  " + name + " :: " + e.Message); }
        }

        private static void Near(double expected, double actual) { if (Math.Abs(expected - actual) > 0.05) throw new Exception("expected " + expected + ", got " + actual); }
        private static void Same<T>(T expected, T actual) { if (!Equals(expected, actual)) throw new Exception("expected " + expected + ", got " + actual); }
        private static void True(bool ok, string what) { if (!ok) throw new Exception(what); }
    }
}
