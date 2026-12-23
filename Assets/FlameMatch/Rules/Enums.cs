// The rules know nothing about Unity (see the asmdef) and stay within C# 5, so
// Tools/RulesCheck can test them on a machine without Unity.
namespace FlameMatch.Rules
{
    /// <summary>What is burning: A solids, B flammable liquids, C live electrical equipment, K cooking oil.</summary>
    public enum FireClass { A, B, C, K }

    public enum ExtinguisherType { Water, Foam, DryChemicalABC, CO2, CleanAgent, WetChemical }

    /// <summary>What spraying a given extinguisher does to a given fire.</summary>
    public enum SprayEffect { Effective, Ineffective, Reignite, Spread, Critical }

    /// <summary>Why it is time to stop fighting the fire and get out.</summary>
    public enum EvacuationReason { None, FireTooLarge, AgentEmpty, CriticalError, TimeLimit }

    public enum ItemResult { Pending, Passed, Failed }

    /// <summary>PASS: Pull the pin, Aim at the base, Squeeze the lever, Sweep side to side.</summary>
    public enum PassStep { Pull = 0, Aim = 1, Squeeze = 2, Sweep = 3 }

    public enum RoundState { Running, PutOut, PullBack }
}
