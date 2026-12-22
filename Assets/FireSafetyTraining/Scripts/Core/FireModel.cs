using System;
using System.Collections.Generic;

namespace VRFireSafety.Core
{
    /// <summary>Proposed default values from section 3.6 (6). To be tuned after the pilot and expert review.</summary>
    public sealed class FireModelSettings
    {
        public double StartLevel = 20;
        public double GrowthPerSecond = 1;
        public double CorrectSuppressionPerSecond = 8;
        public double OffBaseFactor = 0.5;
        public double SpreadJump = 15;
        public double AgentSeconds = 10;
        public double EvacuateLevel = 60;
        public double EvacuateAfterSeconds = 60;
        public double MaxLevel = 100;
    }

    /// <summary>What one Tick did, so the game can log events and show feedback.</summary>
    public sealed class FireTickResult
    {
        public bool Sprayed;
        public SprayEffect Effect = SprayEffect.Ineffective;
        public bool SpreadApplied;
        public bool CriticalApplied;
        public bool Reignited;
        public bool JustExtinguished;
        public EvacuationReason NewWarning = EvacuationReason.None;
    }

    /// <summary>
    /// Fire level 0–100 model (section 3.6 (6)). Starts small, grows over time, drops when a
    /// suitable extinguisher is sprayed at the base, and raises an evacuation warning once
    /// when any of the four conditions is met.
    /// </summary>
    public sealed class FireModel
    {
        private readonly FireModelSettings settings;
        private readonly Dictionary<ExtinguisherType, double> agentLeft = new Dictionary<ExtinguisherType, double>();
        private bool hasExtinguisher;
        private ExtinguisherType current;
        private double co2Suppressed;
        private bool spreadAppliedThisBurst;
        private bool sprayBlocked;

        public FireModel(FireClass fireClass, FireModelSettings settings)
        {
            if (settings == null) throw new ArgumentNullException("settings");
            this.settings = settings;
            FireClass = fireClass;
            Level = settings.StartLevel;
        }

        public FireClass FireClass { get; private set; }
        public double Level { get; private set; }
        public double Elapsed { get; private set; }
        public bool Extinguished { get; private set; }
        public bool CriticalErrorOccurred { get; private set; }
        public EvacuationReason Warning { get; private set; }
        public FireModelSettings Settings { get { return settings; } }

        public bool HasExtinguisher { get { return hasExtinguisher; } }
        public ExtinguisherType CurrentExtinguisher { get { return current; } }

        /// <summary>After a critical error spraying is stopped (section 3.6 (2)).</summary>
        public bool SprayBlocked { get { return sprayBlocked; } }

        public double AgentRemaining
        {
            get
            {
                if (!hasExtinguisher) return 0;
                double left;
                return agentLeft.TryGetValue(current, out left) ? left : settings.AgentSeconds;
            }
        }

        /// <summary>Switch to a confirmed extinguisher. Each extinguisher keeps its own remaining agent.</summary>
        public void EquipExtinguisher(ExtinguisherType type)
        {
            if (!agentLeft.ContainsKey(type)) agentLeft[type] = settings.AgentSeconds;
            current = type;
            hasExtinguisher = true;
        }

        public void UnequipExtinguisher()
        {
            hasExtinguisher = false;
        }

        /// <summary>
        /// Advance the simulation. <paramref name="spraying"/> means agent is actually leaving the
        /// nozzle (pin pulled and lever squeezed). <paramref name="onFire"/> means the stream hits the
        /// fire, <paramref name="onBase"/> means it hits the base of the fire.
        /// </summary>
        public FireTickResult Tick(double dt, bool spraying, bool onFire, bool onBase)
        {
            var result = new FireTickResult();
            if (dt < 0) dt = 0;
            if (Extinguished) return result;

            Elapsed += dt;
            Level += settings.GrowthPerSecond * dt;

            bool canSpray = spraying && hasExtinguisher && !sprayBlocked && AgentRemaining > 0;
            bool holdingDown = false; // CO2 keeping class A flames down this tick
            if (canSpray)
            {
                result.Sprayed = true;
                double used = Math.Min(dt, AgentRemaining);
                agentLeft[current] = AgentRemaining - used;

                SprayEffect effect = ExtinguisherRules.GetEffect(FireClass, current);
                result.Effect = effect;
                if (onFire)
                {
                    double rate = settings.CorrectSuppressionPerSecond * (onBase ? 1.0 : settings.OffBaseFactor) * used;
                    switch (effect)
                    {
                        case SprayEffect.Effective:
                            Level -= rate;
                            break;
                        case SprayEffect.Reignite:
                            double drop = Math.Min(Math.Max(Level, 0), rate);
                            Level -= drop;
                            co2Suppressed += drop;
                            holdingDown = AgentRemaining > 0;
                            break;
                        case SprayEffect.Spread:
                            if (!spreadAppliedThisBurst)
                            {
                                Level += settings.SpreadJump;
                                spreadAppliedThisBurst = true;
                                result.SpreadApplied = true;
                            }
                            break;
                        case SprayEffect.Critical:
                            if (FireClass == FireClass.K) Level += settings.SpreadJump;
                            CriticalErrorOccurred = true;
                            sprayBlocked = true;
                            result.CriticalApplied = true;
                            break;
                    }
                }
            }
            else
            {
                spreadAppliedThisBurst = false;
            }

            // CO2 only holds class A flames down while it keeps hitting them: when the spray stops,
            // misses, runs out or the extinguisher changes, the fire comes back before any other check.
            if (!holdingDown && co2Suppressed > 0)
            {
                Level += co2Suppressed;
                co2Suppressed = 0;
                result.Reignited = true;
            }

            if (Level > settings.MaxLevel) Level = settings.MaxLevel;
            if (Level <= 0)
            {
                Level = 0;
                if (co2Suppressed <= 0)
                {
                    Extinguished = true;
                    result.JustExtinguished = true;
                    return result;
                }
            }

            if (Warning == EvacuationReason.None)
            {
                EvacuationReason reason = CheckEvacuation();
                if (reason != EvacuationReason.None)
                {
                    Warning = reason;
                    result.NewWarning = reason;
                }
            }
            return result;
        }

        private EvacuationReason CheckEvacuation()
        {
            if (CriticalErrorOccurred) return EvacuationReason.CriticalError;
            if (Level >= settings.EvacuateLevel) return EvacuationReason.FireTooLarge;
            if (hasExtinguisher && AgentRemaining <= 0) return EvacuationReason.AgentEmpty;
            if (Elapsed > settings.EvacuateAfterSeconds) return EvacuationReason.TimeLimit;
            return EvacuationReason.None;
        }

        public static string ThaiReason(EvacuationReason reason)
        {
            switch (reason)
            {
                case EvacuationReason.FireTooLarge: return "ไฟลุกลามจนเกินกว่าถังดับเพลิงจะควบคุมได้";
                case EvacuationReason.AgentEmpty: return "สารในถังหมดแล้วแต่ไฟยังไม่ดับ";
                case EvacuationReason.CriticalError: return "เกิดข้อผิดพลาดวิกฤตจากการใช้ถังผิดชนิด";
                case EvacuationReason.TimeLimit: return "ใช้เวลาดับไฟนานเกิน 60 วินาทีแล้ว";
            }
            return "";
        }
    }
}
