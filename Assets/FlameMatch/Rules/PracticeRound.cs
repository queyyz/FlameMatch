using System.Collections.Generic;

namespace FlameMatch.Rules
{
    /// <summary>What the nozzle does this frame, as seen by the game world.</summary>
    public struct NozzleInput
    {
        public bool Squeezing;
        /// <summary>The nozzle points at the flames / at the base of the flames, spraying or not.</summary>
        public bool AtFire;
        public bool AtBase;
        /// <summary>Sideways position of the aim point across the fire, in metres.</summary>
        public double Lateral;
    }

    /// <summary>
    /// One round of free practice: a fire, six extinguishers to choose from and no score to lose.
    /// It judges the first extinguisher that was really sprayed and the PASS steps, and explains mistakes.
    /// </summary>
    public sealed class PracticeRound
    {
        private const double AimSeconds = 0.3;
        private const double SweepStep = 0.15;
        private const double SweepWindow = 3;
        private const int SweepTurns = 2;

        private readonly HashSet<ExtinguisherType> pinsOut = new HashSet<ExtinguisherType>();
        private readonly Queue<double> turns = new Queue<double>();
        private double aimed;
        private bool squeezedBefore;
        private bool leverDown;
        private bool sweeping;
        private double sweepLow, sweepHigh; // reached since the last turn
        private int sweepDirection;

        public PracticeRound(FireClass fire) : this(fire, new FireModelSettings()) { }

        public PracticeRound(FireClass fire, FireModelSettings settings)
        {
            Fire = new FireModel(fire, settings);
            Fire.SetAvailable(ExtinguisherRules.AllTypes);
            Pass = new PassSequence();
            Message = "";
        }

        public FireModel Fire { get; private set; }
        public PassSequence Pass { get; private set; }
        public RoundState State { get; private set; }
        public ExtinguisherType? Held { get; private set; }
        /// <summary>The first extinguisher sprayed. Holding one or pulling its pin is not a choice yet.</summary>
        public ExtinguisherType? FirstChoice { get; private set; }
        /// <summary>The unsuitable extinguisher behind a critical mistake.</summary>
        public ExtinguisherType? CriticalChoice { get; private set; }
        public bool Spraying { get; private set; }
        /// <summary>Latest feedback; MessageNumber changes with every new one.</summary>
        public string Message { get; private set; }
        public int MessageNumber { get; private set; }

        public bool FirstChoiceSuits { get { return FirstChoice.HasValue && ExtinguisherRules.IsSuitable(Fire.FireClass, FirstChoice.Value); } }
        public bool PinOut { get { return Held.HasValue && pinsOut.Contains(Held.Value); } }

        public void Take(ExtinguisherType type)
        {
            if (State != RoundState.Running || Held == type) return;
            Held = type;
            if (!FirstChoice.HasValue)
            {
                // Nothing sprayed yet: PASS is judged for the extinguisher that will be used, not for one put back.
                Pass = new PassSequence();
                if (PinOut) Attempt(PassStep.Pull);
            }
            Fire.EquipExtinguisher(type);
            StopTracking();
        }

        public void PullPin()
        {
            if (State != RoundState.Running || !Held.HasValue || !pinsOut.Add(Held.Value)) return;
            Attempt(PassStep.Pull);
        }

        /// <summary>Call after a pause: a lever that is still held must be released before it counts as a new squeeze.</summary>
        public void StopTracking()
        {
            aimed = 0;
            sweeping = false;
            turns.Clear();
            Spraying = false;
            leverDown = false;
            squeezedBefore = true;
        }

        /// <summary>The player decides to get out. That is always allowed and never wrong.</summary>
        public void Leave()
        {
            if (State == RoundState.Running) End(RoundState.PullBack);
        }

        public void Tick(double dt, NozzleInput nozzle)
        {
            Spraying = false;
            if (State != RoundState.Running) return;

            aimed = PinOut && nozzle.AtBase ? aimed + dt : 0;
            if (aimed >= AimSeconds) Attempt(PassStep.Aim);

            if (!nozzle.Squeezing) squeezedBefore = false;
            else if (Held.HasValue && !squeezedBefore)
            {
                squeezedBefore = true;
                leverDown = PinOut; // a lever squeezed against the pin must be released first
                Attempt(PassStep.Squeeze);
                if (!PinOut) Say("ดึงสลักก่อน ถังจึงจะฉีดได้");
            }
            if (!nozzle.Squeezing || !Held.HasValue) leverDown = false;

            Spraying = leverDown && PinOut && !Fire.SprayBlocked && Fire.AgentRemaining > 0;
            if (Spraying && !FirstChoice.HasValue)
            {
                FirstChoice = Held;
                if (!FirstChoiceSuits) Say(ExtinguisherRules.WrongChoiceExplanation(Fire.FireClass, Held.Value));
            }
            TrackSweep(Spraying && nozzle.AtBase, nozzle.Lateral);

            FireTickResult tick = Fire.Tick(dt, Spraying, nozzle.AtFire, nozzle.AtBase);
            if (tick.SpreadApplied || tick.CriticalApplied) Say(ExtinguisherRules.WrongChoiceExplanation(Fire.FireClass, Held.Value));
            if (tick.CriticalApplied) CriticalChoice = Held;
            if (tick.Reignited) Say("ไฟแค่ยุบลงชั่วคราว กำลังกลับมาลุกใหม่ ลองถังชนิดอื่น");

            if (tick.JustExtinguished) End(RoundState.PutOut);
            else if (tick.NewWarning != EvacuationReason.None) End(RoundState.PullBack);
        }

        private void End(RoundState state)
        {
            if (state == RoundState.PutOut) Pass.FailPending();
            State = state;
            Spraying = false;
        }

        private void Attempt(PassStep step)
        {
            ItemResult result;
            List<PassStep> skipped;
            if (!Pass.RecordAttempt(step, out result, out skipped)) return;
            if (result == ItemResult.Passed) Say(PassSequence.ThaiName(step) + " ถูกต้อง");
            else Say(PassSequence.ThaiName(step) + " ข้ามขั้น: " + string.Join(", ", skipped.ConvertAll(s => PassSequence.ThaiName(s)).ToArray()));
        }

        /// <summary>Sweeping = at least two changes of direction within three seconds.</summary>
        private void TrackSweep(bool onBase, double lateral)
        {
            if (!onBase)
            {
                sweeping = false;
                return;
            }
            if (!sweeping)
            {
                sweeping = true;
                sweepLow = sweepHigh = lateral;
                sweepDirection = 0;
                turns.Clear();
                return;
            }
            sweepLow = System.Math.Min(sweepLow, lateral);
            sweepHigh = System.Math.Max(sweepHigh, lateral);
            int direction = sweepDirection <= 0 && lateral - sweepLow >= SweepStep ? 1
                : sweepDirection >= 0 && sweepHigh - lateral >= SweepStep ? -1 : 0;
            if (direction != 0)
            {
                if (sweepDirection != 0) turns.Enqueue(Fire.Elapsed);
                sweepDirection = direction;
                sweepLow = sweepHigh = lateral;
            }
            while (turns.Count > 0 && Fire.Elapsed - turns.Peek() > SweepWindow) turns.Dequeue();
            if (turns.Count >= SweepTurns && !Pass.IsDone(PassStep.Sweep)) Attempt(PassStep.Sweep);
        }

        private void Say(string text)
        {
            Message = text;
            MessageNumber++;
        }
    }
}
