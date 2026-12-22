# Fire Safety Training Simulator — architecture and data

## Runtime component map

```text
TrainingSessionController
├── FireScenarioData + CompatibilityDatabase + ScoreSettings
├── FireTarget
│   ├── FireSimulation (intensity/state)
│   ├── FireTypeTag (scenario classification)
│   ├── FireVisuals (low-cost fire/smoke presentation)
│   └── FireHazardEffect (wrong-agent feedback)
├── Extinguisher
│   ├── XRGrabInteractable (controller grab; XRI integration)
│   ├── ExtinguisherTypeTag
│   ├── PASSProcedureTracker (Pull/Aim/Squeeze/Sweep)
│   └── SprayController -> CompatibilityEvaluator -> FireSimulation
├── SafetyDistanceChecker
├── ScoreEvaluator -> SessionSummary
└── SessionLogger -> JSON
```

`TrainingSessionController` coordinates the scenario and records events. Fire simulation owns intensity and state; visuals only present that state. Compatibility is data-driven. The extinguisher interaction reports actions to PASS tracking and sends spray events to the evaluator. Safety distance and scoring consume those events. Summary and JSON logging are outputs, not gameplay authorities.

## Data model

- `FireType`: ClassA, ClassB, ClassC, ClassF. Class D is deliberately not included in this first-release enum.
- `ExtinguisherType`: Water, Foam, CarbonDioxide, DryChemicalABC, WetChemical.
- `CompatibilityResult`: Extinguish, Partial, Ineffective, Dangerous.
- `CompatibilityDatabase`: one editable entry per extinguisher/fire pair, plus a short reviewer-facing explanation. `TryGetResult` returns false for missing data; callers must treat that as configuration error, never silently guess.
- `FireScenarioData`: scenario id/name, fire class, starting intensity, safe distance and fire-base position.
- `ScoreSettings`: editable point weights and penalties. Dangerous penalty defaults higher than ineffective; final scoring formula belongs to the score evaluator implementation.
- `SessionLog` (planned runtime DTO): session/scenario identifiers, selected extinguisher, compatibility outcome, PASS actions, safe-distance violations, aim/time metrics, mistakes, final score and grade. Serialize this DTO as JSON; avoid storing personal data unless the training operator requires it.

## Initial compatibility baseline

The menu `Tools > Fire Safety Training > Create Default Data Assets` creates editable `CompatibilityDatabase.asset` and `ScoreSettings.asset` in `Assets/FireSafetyTraining/Data`. It seeds all 20 pairs from the user-provided starting table. Existing assets are left untouched on repeat runs. Scenario assets can be created through `Assets > Create > Fire Safety Training > Scenario`.

The compatibility table, labels, explanations, safe distances and simulated consequences are training content. A qualified fire-safety officer must verify them against the applicable NFPA edition, local regulations, and the exact extinguisher/product instructions before real training use. Do not use the simulation as operational emergency guidance.

## Unity setup for this data slice

1. Let Unity finish compiling; the project already uses Unity `6000.3.19f1` and URP `17.3.0`.
2. In Project window, select `Assets/FireSafetyTraining/Editor/CreateDefaultTrainingData.cs` only if you want to inspect the generator. Unity compiles it in the Editor assembly.
3. Choose `Tools > Fire Safety Training > Create Default Data Assets`.
4. Open `Assets/FireSafetyTraining/Data/CompatibilityDatabase.asset` and review/edit each pair. Use the `explanation` field to provide approved learner-facing rationale after safety review.
5. Create four scenario assets (General room A, Garage B, Electrical room C, Kitchen K) from `Assets > Create > Fire Safety Training > Scenario`; set the class and scenario values in Inspector.
6. Create game objects and connect these assets when runtime controllers are added in later implementation steps.

No XRI package is installed in the current project manifest yet, so the architecture names the future `XRGrabInteractable` integration but does not add package-specific interaction code in this data/architecture slice.
