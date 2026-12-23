using System.Collections.Generic;

namespace FlameMatch.Rules
{
    /// <summary>
    /// Checks the PASS order. Each step is judged once, on its first attempt: it passes only if every
    /// earlier step was already done, so one step out of order counts as one mistake, never two.
    /// </summary>
    public sealed class PassSequence
    {
        public const int StepCount = 4;
        private readonly ItemResult[] results = { ItemResult.Pending, ItemResult.Pending, ItemResult.Pending, ItemResult.Pending };
        private readonly bool[] done = new bool[StepCount];

        public ItemResult GetResult(PassStep step) { return results[(int)step]; }
        public bool IsDone(PassStep step) { return done[(int)step]; }

        /// <summary>
        /// Record an attempt at a step. Returns true when this was the first attempt (and so was judged);
        /// <paramref name="result"/> then holds the verdict and <paramref name="skipped"/> the earlier steps not yet done.
        /// </summary>
        public bool RecordAttempt(PassStep step, out ItemResult result, out List<PassStep> skipped)
        {
            int i = (int)step;
            skipped = new List<PassStep>();
            for (int j = 0; j < i; j++)
            {
                if (!done[j]) skipped.Add((PassStep)j);
            }
            done[i] = true;
            if (results[i] != ItemResult.Pending)
            {
                result = results[i];
                return false;
            }
            results[i] = skipped.Count == 0 ? ItemResult.Passed : ItemResult.Failed;
            result = results[i];
            return true;
        }

        /// <summary>Steps never attempted count as skipped at the end of a round.</summary>
        public void FailPending()
        {
            for (int i = 0; i < StepCount; i++)
            {
                if (results[i] == ItemResult.Pending) results[i] = ItemResult.Failed;
            }
        }

        public static string ThaiName(PassStep step)
        {
            switch (step)
            {
                case PassStep.Pull: return "ดึงสลัก";
                case PassStep.Aim: return "เล็งหัวฉีดที่ฐานไฟ";
                case PassStep.Squeeze: return "บีบคันบังคับ";
                case PassStep.Sweep: return "ส่ายหัวฉีดซ้าย-ขวา";
            }
            return step.ToString();
        }
    }
}
