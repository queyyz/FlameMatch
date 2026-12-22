using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using VRFireSafety.Core;

namespace VRFireSafety.Tests
{
    /// <summary>
    /// Expected results written before running (section 7.3). Shared by the Unity Test Runner
    /// (CoreTests.cs) and the stand-alone runner in Tools/CoreTestRunner, so keep it C# 5.
    /// </summary>
    public static class CoreScenarioChecks
    {
        public static List<KeyValuePair<string, Action>> All()
        {
            var list = new List<KeyValuePair<string, Action>>();
            Add(list, "Table1_SuitableExtinguishers", Table1_SuitableExtinguishers);
            Add(list, "Table2_StageRacksAndEffects", Table2_StageRacksAndEffects);
            Add(list, "Fire_GrowsOnePerSecond", Fire_GrowsOnePerSecond);
            Add(list, "Fire_CorrectAtBase_MinusEight", Fire_CorrectAtBase_MinusEight);
            Add(list, "Fire_OffBase_HalfEffect", Fire_OffBase_HalfEffect);
            Add(list, "Fire_WaterOnB_SpreadsOncePerBurst", Fire_WaterOnB_SpreadsOncePerBurst);
            Add(list, "Fire_CO2OnA_Reignites", Fire_CO2OnA_Reignites);
            Add(list, "Fire_CO2OnA_ReignitesWhenMissingOrEmpty", Fire_CO2OnA_ReignitesWhenMissingOrEmpty);
            Add(list, "Fire_WaterOnC_CriticalStopsSpray", Fire_WaterOnC_CriticalStopsSpray);
            Add(list, "Fire_WarnAtLevel60", Fire_WarnAtLevel60);
            Add(list, "Fire_WarnWhenAgentEmpty", Fire_WarnWhenAgentEmpty);
            Add(list, "Fire_WarnAfter60Seconds", Fire_WarnAfter60Seconds);
            Add(list, "Fire_ExtinguishedWithABC", Fire_ExtinguishedWithABC);
            Add(list, "Pass_InOrder_AllPassed", Pass_InOrder_AllPassed);
            Add(list, "Pass_OutOfOrder_OnePenaltyOnly", Pass_OutOfOrder_OnePenaltyOnly);
            Add(list, "Score_DocExample_95", Score_DocExample_95);
            Add(list, "Score_EvacuateEarly_100_OfApplicable60", Score_EvacuateEarly_100_OfApplicable60);
            Add(list, "Score_Boundaries_0_79_80_100", Score_Boundaries_0_79_80_100);
            Add(list, "Score_UsesUnroundedValueToDecide", Score_UsesUnroundedValueToDecide);
            Add(list, "Score_StatusRules", Score_StatusRules);
            Add(list, "Score_ItemLosesPointsOnce", Score_ItemLosesPointsOnce);
            Add(list, "Csv_EscapingAndEmptyScore", Csv_EscapingAndEmptyScore);
            Add(list, "Csv_AtomicWriteKeepsOldFileOnFailure", Csv_AtomicWriteKeepsOldFileOnFailure);
            return list;
        }

        private static void Add(List<KeyValuePair<string, Action>> list, string name, Action a)
        {
            list.Add(new KeyValuePair<string, Action>(name, a));
        }

        // ---------- helpers ----------

        private static void True(bool condition, string message)
        {
            if (!condition) throw new Exception("Check failed: " + message);
        }

        private static void Near(double expected, double actual, string message)
        {
            if (Math.Abs(expected - actual) > 1e-6)
                throw new Exception("Check failed: " + message + " expected " + expected + " but was " + actual);
        }

        private static FireModel Model(FireClass c, ExtinguisherType? t)
        {
            var m = new FireModel(c, new FireModelSettings());
            if (t.HasValue) m.EquipExtinguisher(t.Value);
            return m;
        }

        private static ScoreSheet AllPassedFireSheet()
        {
            var sheet = StageScoring.CreateFireSheet();
            foreach (var c in sheet.Components)
                foreach (var item in c.Items)
                    item.Result = ItemResult.Passed;
            return sheet;
        }

        // ---------- table ----------

        private static void Table1_SuitableExtinguishers()
        {
            True(ExtinguisherRules.IsSuitable(FireClass.A, ExtinguisherType.Water), "A water");
            True(ExtinguisherRules.IsSuitable(FireClass.A, ExtinguisherType.Foam), "A foam");
            True(ExtinguisherRules.IsSuitable(FireClass.A, ExtinguisherType.DryChemicalABC), "A ABC");
            True(!ExtinguisherRules.IsSuitable(FireClass.A, ExtinguisherType.CO2), "A not CO2");
            True(ExtinguisherRules.IsSuitable(FireClass.B, ExtinguisherType.CO2), "B CO2");
            True(!ExtinguisherRules.IsSuitable(FireClass.B, ExtinguisherType.Water), "B not water");
            True(ExtinguisherRules.IsSuitable(FireClass.C, ExtinguisherType.CleanAgent), "C clean agent");
            True(!ExtinguisherRules.IsSuitable(FireClass.C, ExtinguisherType.Foam), "C not foam");
            True(ExtinguisherRules.IsSuitable(FireClass.K, ExtinguisherType.WetChemical), "K wet chemical");
            True(!ExtinguisherRules.IsSuitable(FireClass.K, ExtinguisherType.DryChemicalABC), "K not ABC");
        }

        private static void Table2_StageRacksAndEffects()
        {
            var rackA = ExtinguisherRules.RackFor(FireClass.A);
            True(rackA.Length == 4 && Array.IndexOf(rackA, ExtinguisherType.Foam) >= 0, "F1 rack has foam");
            var rackK = ExtinguisherRules.RackFor(FireClass.K);
            True(Array.IndexOf(rackK, ExtinguisherType.WetChemical) >= 0 && Array.IndexOf(rackK, ExtinguisherType.Foam) < 0, "F4 rack swaps foam for wet chemical");

            True(ExtinguisherRules.GetEffect(FireClass.A, ExtinguisherType.CO2) == SprayEffect.Reignite, "F1 CO2 reignites");
            True(ExtinguisherRules.GetEffect(FireClass.B, ExtinguisherType.Water) == SprayEffect.Spread, "F2 water spreads");
            True(ExtinguisherRules.GetEffect(FireClass.C, ExtinguisherType.Water) == SprayEffect.Critical, "F3 water critical");
            True(ExtinguisherRules.GetEffect(FireClass.C, ExtinguisherType.Foam) == SprayEffect.Critical, "F3 foam critical");
            True(ExtinguisherRules.GetEffect(FireClass.K, ExtinguisherType.Water) == SprayEffect.Critical, "F4 water critical");
            True(ExtinguisherRules.GetEffect(FireClass.K, ExtinguisherType.CO2) == SprayEffect.Ineffective, "F4 CO2 ineffective");
            True(ExtinguisherRules.GetEffect(FireClass.K, ExtinguisherType.DryChemicalABC) == SprayEffect.Ineffective, "F4 ABC ineffective");
        }

        // ---------- fire model ----------

        private static void Fire_GrowsOnePerSecond()
        {
            var m = Model(FireClass.A, null);
            for (int i = 0; i < 10; i++) m.Tick(1, false, false, false);
            Near(30, m.Level, "level after 10 s");
        }

        private static void Fire_CorrectAtBase_MinusEight()
        {
            var m = Model(FireClass.A, ExtinguisherType.DryChemicalABC);
            m.Tick(1, true, true, true);
            Near(13, m.Level, "20 + 1 - 8");
            Near(9, m.AgentRemaining, "agent used for 1 s");
        }

        private static void Fire_OffBase_HalfEffect()
        {
            var m = Model(FireClass.A, ExtinguisherType.DryChemicalABC);
            m.Tick(1, true, true, false);
            Near(17, m.Level, "20 + 1 - 4");
        }

        private static void Fire_WaterOnB_SpreadsOncePerBurst()
        {
            var m = Model(FireClass.B, ExtinguisherType.Water);
            var r = m.Tick(1, true, true, true);
            True(r.SpreadApplied, "spread on first tick");
            Near(36, m.Level, "20 + 1 + 15");
            m.Tick(1, true, true, true);
            Near(37, m.Level, "no second jump in the same burst");
            m.Tick(1, false, false, false);
            m.Tick(1, true, true, true);
            Near(54, m.Level, "new burst jumps again: 37 + 1 + 1 + 15");
        }

        private static void Fire_CO2OnA_Reignites()
        {
            var m = Model(FireClass.A, ExtinguisherType.CO2);
            m.Tick(1, true, true, true); // 21 -> 13
            m.Tick(1, true, true, true); // 14 -> 6
            m.Tick(1, true, true, true); // 7 -> 0, held down by CO2
            Near(0, m.Level, "flames knocked down");
            True(!m.Extinguished, "not really out");
            var r = m.Tick(1, false, false, false);
            True(r.Reignited, "reignites after spraying stops");
            Near(24, m.Level, "1 + 23 suppressed");
        }

        private static void Fire_CO2OnA_ReignitesWhenMissingOrEmpty()
        {
            var m = Model(FireClass.A, ExtinguisherType.CO2);
            m.Tick(1, true, true, true);  // 21 -> 13, 8 held down
            var r = m.Tick(1, true, false, false); // still spraying but aimed away
            True(r.Reignited, "reignites when the spray leaves the fire");
            Near(22, m.Level, "13 + 1 + 8");

            var e = Model(FireClass.A, ExtinguisherType.CO2);
            for (int i = 0; i < 9; i++) e.Tick(1, true, true, true);
            True(!e.Extinguished, "CO2 never really puts out class A");
            r = e.Tick(1, true, true, true); // last second of agent: the fire returns in this same tick
            True(r.Reignited, "reignites on the tick the agent runs out");
            True(e.Level > 0, "fire is back before the warning");
            True(r.NewWarning == EvacuationReason.AgentEmpty, "and warns: agent empty, was " + r.NewWarning);
        }

        private static void Fire_WaterOnC_CriticalStopsSpray()
        {
            var m = Model(FireClass.C, ExtinguisherType.Water);
            var r = m.Tick(0.5, true, true, true);
            True(r.CriticalApplied, "critical applied");
            True(m.SprayBlocked, "spraying stopped");
            True(r.NewWarning == EvacuationReason.CriticalError, "evacuation warning: critical");
            double agent = m.AgentRemaining;
            r = m.Tick(1, true, true, true);
            True(!r.Sprayed, "cannot spray after critical");
            Near(agent, m.AgentRemaining, "no agent used");
        }

        private static void Fire_WarnAtLevel60()
        {
            var m = Model(FireClass.A, null);
            EvacuationReason seen = EvacuationReason.None;
            int at = -1;
            for (int i = 1; i <= 45 && seen == EvacuationReason.None; i++)
            {
                seen = m.Tick(1, false, false, false).NewWarning;
                if (seen != EvacuationReason.None) at = i;
            }
            True(seen == EvacuationReason.FireTooLarge, "fire too large");
            True(at == 40, "warned at 40 s (level 60), was " + at);
        }

        private static void Fire_WarnWhenAgentEmpty()
        {
            var m = Model(FireClass.A, ExtinguisherType.DryChemicalABC);
            EvacuationReason seen = EvacuationReason.None;
            for (int i = 0; i < 10; i++)
            {
                var r = m.Tick(1, true, false, false); // spraying but missing the fire
                if (r.NewWarning != EvacuationReason.None) seen = r.NewWarning;
            }
            True(seen == EvacuationReason.AgentEmpty, "agent empty, was " + seen);
        }

        private static void Fire_WarnAfter60Seconds()
        {
            var s = new FireModelSettings();
            s.GrowthPerSecond = 0;
            var m = new FireModel(FireClass.A, s);
            EvacuationReason seen = EvacuationReason.None;
            for (int i = 0; i < 61; i++) seen = m.Tick(1, false, false, false).NewWarning;
            True(seen == EvacuationReason.TimeLimit, "time limit, was " + seen);
        }

        private static void Fire_ExtinguishedWithABC()
        {
            var m = Model(FireClass.A, ExtinguisherType.DryChemicalABC);
            m.Tick(1, true, true, true);
            m.Tick(1, true, true, true);
            var r = m.Tick(1, true, true, true);
            True(r.JustExtinguished && m.Extinguished, "out after 3 s");
            True(m.Warning == EvacuationReason.None, "no warning");
        }

        // ---------- PASS ----------

        private static void Pass_InOrder_AllPassed()
        {
            var p = new PassSequence();
            ItemResult r;
            List<PassStep> skipped;
            for (int i = 0; i < 4; i++)
            {
                True(p.RecordAttempt((PassStep)i, out r, out skipped), "first attempt judged");
                True(r == ItemResult.Passed, "step " + i + " passed");
            }
        }

        private static void Pass_OutOfOrder_OnePenaltyOnly()
        {
            var p = new PassSequence();
            ItemResult r;
            List<PassStep> skipped;
            p.RecordAttempt(PassStep.Pull, out r, out skipped);
            p.RecordAttempt(PassStep.Squeeze, out r, out skipped);
            True(r == ItemResult.Failed && skipped.Count == 1 && skipped[0] == PassStep.Aim, "squeeze before aim fails, aim reported skipped");
            p.RecordAttempt(PassStep.Aim, out r, out skipped);
            True(r == ItemResult.Passed, "aim itself is not penalised again");
            p.RecordAttempt(PassStep.Sweep, out r, out skipped);
            True(r == ItemResult.Passed, "sweep after all earlier steps");
            True(!p.RecordAttempt(PassStep.Squeeze, out r, out skipped), "second squeeze is not judged again");
        }

        // ---------- scoring (section 3.7) ----------

        private static void Score_DocExample_95()
        {
            var sheet = AllPassedFireSheet();
            sheet.Find(PassSequence.ItemId(PassStep.Sweep)).Result = ItemResult.Failed;
            var res = ScoreCalculator.Compute(sheet, new StageEndState { GoalsMet = true });
            Near(95, res.RawTotal, "20 + 30 + 20 + 15 + 10");
            True(res.Outcome == SessionOutcome.Pass, "pass");
        }

        private static void Score_EvacuateEarly_100_OfApplicable60()
        {
            var sheet = StageScoring.CreateFireSheet();
            sheet.SetOnce(StageScoring.ItemFireClass, ItemResult.Passed);
            sheet.SetOnce(StageScoring.ItemAlarm, ItemResult.Passed);
            sheet.SetOnce(StageScoring.ItemSafeDecision, ItemResult.Passed);
            sheet.SetOnce(StageScoring.ItemHeedWarning, ItemResult.Passed);
            sheet.MarkPendingNotApplicable(StageScoring.FireEquipment);
            sheet.MarkPendingNotApplicable(StageScoring.FireSequence);
            var res = ScoreCalculator.Compute(sheet, new StageEndState { GoalsMet = true });
            Near(60, res.ApplicableWeight, "applicable weight");
            Near(100, res.RawTotal, "100 on the measured parts");
            True(sheet.ComponentSummary().Contains("equipment=N/A"), "N/A shown");
        }

        private static ScoreResult TwoPart(double passedWeight, double failedWeight, StageEndState end)
        {
            var sheet = new ScoreSheet();
            if (passedWeight > 0)
            {
                var a = sheet.AddComponent("a", "a", passedWeight);
                a.Items.Add(new ScoreItem { Id = "a1", Result = ItemResult.Passed });
            }
            if (failedWeight > 0)
            {
                var b = sheet.AddComponent("b", "b", failedWeight);
                b.Items.Add(new ScoreItem { Id = "b1", Result = ItemResult.Failed });
            }
            return ScoreCalculator.Compute(sheet, end);
        }

        private static void Score_Boundaries_0_79_80_100()
        {
            var ok = new StageEndState { GoalsMet = true };
            var r0 = TwoPart(0, 100, ok);
            Near(0, r0.RawTotal, "0");
            True(r0.Outcome == SessionOutcome.NeedsPractice, "0 needs practice");
            var r79 = TwoPart(79, 21, ok);
            Near(79, r79.RawTotal, "79");
            True(r79.Outcome == SessionOutcome.NeedsPractice, "79 needs practice");
            var r80 = TwoPart(80, 20, ok);
            True(r80.Outcome == SessionOutcome.Pass, "80 passes");
            var r100 = TwoPart(100, 0, ok);
            Near(100, r100.RawTotal, "100");
            True(r100.Outcome == SessionOutcome.Pass, "100 passes");
        }

        private static void Score_UsesUnroundedValueToDecide()
        {
            var r = TwoPart(79.96, 20.04, new StageEndState { GoalsMet = true });
            Near(80.0, r.DisplayTotal, "shown as 80.0");
            True(r.Outcome == SessionOutcome.NeedsPractice, "79.96 is below 80");
        }

        private static void Score_StatusRules()
        {
            var aborted = TwoPart(100, 0, new StageEndState { Aborted = true });
            True(aborted.Outcome == SessionOutcome.Aborted && !aborted.HasScore, "aborted has no score");

            var safety = TwoPart(100, 0, new StageEndState { GoalsMet = true, SafetyTerminated = true, SafetyReason = "x" });
            True(safety.Outcome == SessionOutcome.SafetyTermination, "safety termination overrides score");

            var critical = TwoPart(90, 10, new StageEndState { GoalsMet = true, CriticalError = true });
            True(critical.Outcome == SessionOutcome.NeedsPractice, "critical error cannot pass");

            var goals = TwoPart(100, 0, new StageEndState { GoalsMet = false });
            True(goals.Outcome == SessionOutcome.NeedsPractice, "goal not met cannot pass");

            var empty = ScoreCalculator.Compute(new ScoreSheet(), new StageEndState { GoalsMet = true });
            True(empty.Outcome == SessionOutcome.Incomplete && !empty.HasScore, "no weight -> incomplete");
        }

        private static void Score_ItemLosesPointsOnce()
        {
            var sheet = StageScoring.CreateFireSheet();
            True(sheet.SetOnce(StageScoring.ItemFirstExtinguisher, ItemResult.Failed), "first decision set");
            True(!sheet.SetOnce(StageScoring.ItemFirstExtinguisher, ItemResult.Passed), "later decision ignored");
            True(!sheet.SetOnce(StageScoring.ItemFirstExtinguisher, ItemResult.Failed), "repeat ignored");
            var item = sheet.Find(StageScoring.ItemFirstExtinguisher);
            True(item.Result == ItemResult.Failed, "first decision kept");
            True(item.Corrections.Count == 1, "correction stored for feedback");
        }

        // ---------- CSV ----------

        private static void Csv_EscapingAndEmptyScore()
        {
            True(CsvExport.Escape("a,b") == "\"a,b\"", "comma quoted");
            True(CsvExport.Escape("say \"hi\"") == "\"say \"\"hi\"\"\"", "quotes doubled");
            True(CsvExport.Escape("=SUM(A1)") == "'=SUM(A1)", "formula guarded");
            True(CsvExport.Escape("-5") == "-5", "negative number kept");

            var rec = new SessionRecord { session_id = "S-1", scenario_id = "F1", total_score = "", feedback = "ไฟ, ควัน" };
            rec.events.Add(new BehaviorEvent { event_id = "S-1-0001", session_id = "S-1", event_type = "alarm" });
            string sessions = CsvExport.BuildSessionsCsv(new[] { rec });
            string[] lines = sessions.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
            True(lines.Length == 2, "header + 1 row");
            True(lines[0].Split(',').Length == CsvExport.SessionColumns.Length, "header columns");
            True(lines[1].Contains(",,"), "empty score stays an empty cell");
            True(lines[1].Contains("\"ไฟ, ควัน\""), "Thai text with comma quoted");
            string events = CsvExport.BuildEventsCsv(new[] { rec });
            True(events.Contains("S-1-0001"), "event row");
        }

        private static void Csv_AtomicWriteKeepsOldFileOnFailure()
        {
            string dir = Path.Combine(Path.GetTempPath(), "vrfs-test-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, "sessions.csv");
            try
            {
                CsvExport.WriteAtomic(path, "old");
                byte[] bytes = File.ReadAllBytes(path);
                True(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "UTF-8 BOM");
                CsvExport.WriteAtomic(path, "new ไทย");
                True(File.ReadAllText(path, Encoding.UTF8) == "new ไทย", "replaced");

                File.SetAttributes(path, FileAttributes.ReadOnly);
                bool threw = false;
                try { CsvExport.WriteAtomic(path, "broken"); }
                catch (Exception) { threw = true; }
                True(threw, "failure reported");
                True(File.ReadAllText(path, Encoding.UTF8) == "new ไทย", "old file untouched");
                True(!File.Exists(path + ".tmp"), "temp file cleaned up");
            }
            finally
            {
                if (File.Exists(path)) File.SetAttributes(path, FileAttributes.Normal);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }
    }
}
