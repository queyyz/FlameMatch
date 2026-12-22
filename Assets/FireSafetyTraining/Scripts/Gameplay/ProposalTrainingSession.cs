using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;
using RuleCore = VRFireSafety.Core;

namespace FireSafetyTraining
{
    /// <summary>
    /// Runs the proposal's fire stage (section 3.6-3.7) in this game's training levels: the fire follows
    /// RuleCore.FireModel, PASS is judged in order with RuleCore.PassSequence, the evacuation warning offers the
    /// choice to evacuate, and the stage is scored with RULE-07 and saved as a SessionRecord + CSV.
    ///
    /// It starts by itself in any scene that has exactly one fire (FireSimulation + FireTypeTag) and at
    /// least one extinguisher, e.g. Garage, Lab, Farm and House. Multi-fire sandboxes such as SampleScene
    /// keep the old free-play behaviour.
    ///
    /// Not measured here yet, so marked N/A: the fire-class question and the alarm / escape-route items
    /// (these scenes have no question panel, alarm button or marked exit).
    /// </summary>
    [DefaultExecutionOrder(100)] // after SprayController, so this frame's hits are already reported
    [DisallowMultipleComponent]
    public sealed class ProposalTrainingSession : MonoBehaviour
    {
        /// <summary>Set to false (e.g. from another script) to keep the old free-play rules everywhere.</summary>
        public static bool Enabled = true;

        public static bool IsRunning => instance != null;
        private static ProposalTrainingSession instance;

        private enum Phase { Intro, Active, EvacuateConfirm, WarningChoice, Finished }

        private const float AimDwellSeconds = 0.3f;
        private const float SweepStepMeters = 0.05f;
        private const float SweepSpanMeters = 0.3f;
        private const float StatusInterval = 0.2f;

        private FireSimulation fire;
        private ProposalFireDriver driver;
        private RuleCore.FireClass fireClass;
        private RuleCore.FireModel model;
        private RuleCore.ScoreSheet sheet;
        private RuleCore.PassSequence pass;
        private RuleCore.SessionRecord record;
        private RuleCore.BehaviorLog log;
        private SprayController[] controllers = new SprayController[0];

        private Phase phase = Phase.Intro;
        private Phase phaseBeforeConfirm = Phase.Active;
        private double simTime;
        private SprayController current;
        private bool wasRequested;
        private float aimDwell;
        private bool sweepTracking;
        private float sweepAnchor;
        private float sweepMin;
        private float sweepMax;
        private int sweepDirection;
        private int sweepReversals;
        private float nextStatusTime;
        private bool saved;
        private double pausedSeconds;
        private bool panelWanted;
        private bool helpPause;
        private string sceneName = "";

        private InputAction yesAction;
        private InputAction noAction;
        private InputAction evacuateAction;
        private InputAction pinAction;

        private GameObject panelCanvas;
        private Text panelText;
        private Camera hudCamera;

        // ---------------------------------------------------------------- start-up

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryStartFor(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
                TryStartFor(scene);
        }

        private static void TryStartFor(Scene scene)
        {
            // A session of the scene being unloaded may still exist for a moment; only one per scene.
            if (!Enabled || !scene.isLoaded || (instance != null && instance.gameObject.scene == scene))
                return;

            FireSimulation found = null;
            int fireCount = 0;
            foreach (FireSimulation candidate in Object.FindObjectsByType<FireSimulation>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (candidate.gameObject.scene != scene || candidate.GetComponent<FireTypeTag>() == null)
                    continue;
                if (!ProposalRules.IsKnown(candidate.GetComponent<FireTypeTag>().Type))
                    return; // badly serialized fire class: keep free play rather than guess
                // Child fires are put out together with their parent; count the top-level fire only.
                if (candidate.transform.parent != null && candidate.transform.parent.GetComponentInParent<FireSimulation>() != null)
                    continue;
                fireCount++;
                found = candidate;
            }
            if (fireCount != 1)
                return;

            var sprayers = new List<SprayController>();
            foreach (SprayController c in Object.FindObjectsByType<SprayController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // An extinguisher without a known type tag cannot be judged, so it is not part of the stage.
                ExtinguisherTypeTag tag = c.GetComponent<ExtinguisherTypeTag>();
                if (c.gameObject.scene == scene && tag != null && ProposalRules.IsKnown(tag.Type))
                    sprayers.Add(c);
            }
            if (sprayers.Count == 0)
                return;

            var host = new GameObject("ProposalTrainingSession");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<ProposalTrainingSession>().Setup(found, sprayers.ToArray(), scene.name);
        }

        private void Awake()
        {
            yesAction = CreateAction("Proposal Yes", "<Keyboard>/y", "<XRController>{RightHand}/{PrimaryButton}");
            noAction = CreateAction("Proposal No", "<Keyboard>/n", "<XRController>{RightHand}/{SecondaryButton}");
            evacuateAction = CreateAction("Proposal Evacuate", "<Keyboard>/x", "<XRController>{LeftHand}/{MenuButton}");
            pinAction = CreateAction("Proposal Pull Pin", "<Keyboard>/r", "<XRController>{LeftHand}/{GripButton}");
        }

        private static InputAction CreateAction(string name, string keyboard, string xr)
        {
            var action = new InputAction(name, InputActionType.Button, expectedControlType: "Button");
            action.AddBinding(keyboard);
            action.AddBinding(xr);
            action.Enable();
            return action;
        }

        private void Setup(FireSimulation targetFire, SprayController[] sprayers, string sceneName)
        {
            instance = this;
            this.sceneName = sceneName;
            fire = targetFire;
            controllers = sprayers;
            driver = fire.GetComponent<ProposalFireDriver>();
            if (driver == null)
                driver = fire.gameObject.AddComponent<ProposalFireDriver>();
            driver.enabled = true; // a disabled driver would let the old suppression rules run beside the model

            fireClass = ProposalRules.ToCore(fire.GetComponent<FireTypeTag>().Type);
            model = new RuleCore.FireModel(fireClass, new RuleCore.FireModelSettings());
            sheet = RuleCore.StageScoring.CreateFireSheet();
            pass = new RuleCore.PassSequence();

            // No question panel, alarm button or marked exit in these scenes yet: drop those
            // components from the weight instead of scoring them as failed (RULE-07 N/A).
            sheet.MarkPendingNotApplicable(RuleCore.StageScoring.FireAssess);
            sheet.MarkPendingNotApplicable(RuleCore.StageScoring.FireAlarmDecision);

            record = new RuleCore.SessionRecord
            {
                session_id = RuleCore.Ids.NewSessionId(),
                training_run_id = RuleCore.Ids.NewRunId(),
                participant_id = "",
                scenario_id = sceneName + "-" + fireClass,
                mode = XRSettings.isDeviceActive ? "vr" : "desktop",
                start_time = RuleCore.Ids.Now(),
                comfort_settings = "",
                rule_version = RuleCore.ExtinguisherRules.RuleVersion
            };
            log = new RuleCore.BehaviorLog(record.session_id, record.events);

            foreach (SprayController c in controllers)
            {
                if (c == null) continue;
                c.UseExternalAgent();
                c.SprayLocked = true;
                c.PinPulled += OnPinPulled;
                c.HeldStateChanged += OnHeldStateChanged;
            }

            driver.Apply(model.Level, false);
            FireExtinguisherInventory.InputLocked = true;
            Event("session_start", null, null, fireClass.ToString());
            ShowPanel(
                "ภารกิจฝึกดับเพลิง\n\n" +
                "ดูว่าไฟไหม้อะไร แล้วตัดสินใจ: จะดับเอง หรือจะอพยพ\n\n" +
                "ถ้าดับ: เลือกถังให้ตรงกับไฟ → ดึงสลัก → เล็งที่ฐานไฟ → บีบคันฉีด → ส่ายซ้าย-ขวา\n" +
                "อพยพได้ทุกเมื่อ: กด X  (VR: ปุ่มเมนูมือซ้าย)\n\n" +
                "ไม่แน่ใจ? กด Tab (VR: ปุ่ม X มือซ้าย) เพื่อดูวิธีเล่น เวลาจะหยุดระหว่างดู\n\n" +
                "[Y / ปุ่ม A]  เริ่มฝึก");
        }

        private void OnDestroy()
        {
            // Leaving the scene in the middle (next-scene key, quit) is an abort: no score, not a failure.
            // A scene left before the trainee pressed "start" is not a session and is not saved.
            if (record != null && !saved && phase != Phase.Intro)
            {
                Event("session_abort", null, null, "scene_closed");
                var end = new RuleCore.StageEndState { Aborted = true, CriticalError = model != null && model.CriticalErrorOccurred };
                Finish(end, "aborted", "ออกจากฉากก่อนจบด่าน", false);
            }

            foreach (SprayController c in controllers)
            {
                if (c == null) continue;
                c.PinPulled -= OnPinPulled;
                c.HeldStateChanged -= OnHeldStateChanged;
                c.SprayLocked = false;
            }

            yesAction?.Dispose();
            noAction?.Dispose();
            evacuateAction?.Dispose();
            pinAction?.Dispose();
            if (panelCanvas != null)
                Destroy(panelCanvas);

            if (instance == this)
            {
                instance = null;
                FireExtinguisherInventory.InputLocked = false;
            }
        }

        // ---------------------------------------------------------------- main loop

        private void Update()
        {
            if (model == null)
                return;

            // While "how to play" is open the stage is paused: the fire is frozen, nothing can be sprayed
            // and Y/N/X do nothing, so reading the help never costs points.
            if (TrainingInstructionSign.IsOpen)
            {
                if (phase == Phase.Active && !helpPause)
                {
                    // The extinguisher may already have sprayed earlier in this frame: judge that frame
                    // fully (hit, first choice, critical error...) before pausing, so nothing is lost.
                    TickActive(Time.deltaTime, false);
                    if (phase == Phase.Active)
                    {
                        helpPause = true;
                        LockAll();
                        Event("help_open", null, null, null);
                    }
                    return; // this frame was simulated, not paused
                }
                if (phase != Phase.Intro && phase != Phase.Finished)
                    pausedSeconds += Time.deltaTime;
                return;
            }
            if (helpPause)
            {
                // The closing frame still counts as paused: the controllers already ran locked this frame,
                // so simulating it would look like a break in a continuous spray.
                helpPause = false;
                ResetContinuousTracking();
                // A trigger still held from before (or pressed during) the pause is not a new squeeze;
                // the trainee must release and press again.
                wasRequested = true;
                if (phase == Phase.Active)
                {
                    FireExtinguisherInventory.InputLocked = false;
                    SprayController held = FindHeld();
                    if (held != null && held == current)
                        held.SprayLocked = model.SprayBlocked || model.AgentRemaining <= 0;
                }
                pausedSeconds += Time.deltaTime;
                Event("help_close", null, null, null);
                return;
            }

            switch (phase)
            {
                case Phase.Intro:
                    if (Pressed(yesAction)) Begin();
                    break;
                case Phase.Active:
                    TickActive(Time.deltaTime);
                    break;
                case Phase.EvacuateConfirm:
                    pausedSeconds += Time.deltaTime; // the fire is frozen while the question is open
                    if (Pressed(yesAction)) Evacuate();
                    else if (Pressed(noAction)) Resume();
                    break;
                case Phase.WarningChoice:
                    pausedSeconds += Time.deltaTime;
                    if (Pressed(yesAction))
                    {
                        sheet.SetOnce(RuleCore.StageScoring.ItemHeedWarning, RuleCore.ItemResult.Passed);
                        Event("warning_response", null, null, "evacuate");
                        Evacuate();
                    }
                    else if (Pressed(noAction))
                    {
                        sheet.SetOnce(RuleCore.StageScoring.ItemHeedWarning, RuleCore.ItemResult.Failed);
                        Event("warning_response", null, null, "continue_firefighting");
                        FinishSafetyTermination();
                    }
                    break;
                case Phase.Finished:
                    if (Pressed(yesAction))
                        SceneManager.LoadScene(gameObject.scene.name);
                    break;
            }
        }

        private void LateUpdate()
        {
            KeepPanelOnCamera();
        }

        private void Begin()
        {
            phase = Phase.Active;
            HidePanel();
            // The session starts when the trainee presses start, not while the intro is being read.
            record.start_time = RuleCore.Ids.Now();
            FireExtinguisherInventory.InputLocked = false;
            // Every extinguisher stays locked; TickActive releases only the one the trainee holds.
            Event("stage_begin", null, null, null);
            TrainingScoreboard.SetStatus("เริ่มฝึกแล้ว: ประเมินไฟ แล้วดับไฟหรืออพยพ");
        }

        private void Resume()
        {
            phase = phaseBeforeConfirm;
            HidePanel();
            ResetContinuousTracking();
            FireExtinguisherInventory.InputLocked = false;
            // The equipped extinguisher is released again by TickActive at the end of its next frame.
        }

        private void ResetContinuousTracking()
        {
            aimDwell = 0f;
            sweepTracking = false;
        }

        /// <param name="acceptCommands">False on the frame the help opens: judge the spray that already
        /// happened, but ignore pin / evacuate presses made together with the help key.</param>
        private void TickActive(float dt, bool acceptCommands = true)
        {
            simTime += dt;

            // 1) This frame's discharge. Only the extinguisher that was equipped (and so unlocked) going
            //    into the frame could spray; judge it before looking at what the trainee holds now, so a
            //    discharge in the same frame as a switch is never lost or charged to the wrong type.
            SprayController actor = current;
            bool spraying = actor != null && actor.LastSprayFrame == Time.frameCount;
            bool onFire = spraying && driver.WasHitThisFrameBy(actor);
            bool onBase = onFire && driver.IsOnBase(driver.LastHit);

            // The first extinguisher that really discharges is the trainee's confirmed choice
            // (browsing the hotbar or pulling a pin is not), hit or miss.
            if (spraying && sheet.IsPending(RuleCore.StageScoring.ItemFirstExtinguisher))
            {
                RuleCore.ExtinguisherType type = ProposalRules.ToCore(TypeOf(actor));
                bool suitable = RuleCore.ExtinguisherRules.IsSuitable(fireClass, type);
                sheet.SetOnce(RuleCore.StageScoring.ItemFirstExtinguisher, suitable ? RuleCore.ItemResult.Passed : RuleCore.ItemResult.Failed);
                Event("first_extinguisher", ObjectId(actor), null, suitable ? "suitable" : "unsuitable");
                if (!suitable)
                {
                    TrainingScoreboard.SetStatus(RuleCore.ExtinguisherRules.WrongChoiceExplanation(fireClass, type));
                    nextStatusTime = Time.unscaledTime + 3f; // keep the explanation readable
                }
            }

            TrackSweep(actor, onBase);

            RuleCore.FireTickResult tick = model.Tick(dt, spraying, onFire, onBase);
            if (tick.SpreadApplied)
                Event("fire_spread", ObjectId(actor), null, "+" + model.Settings.SpreadJump.ToString(CultureInfo.InvariantCulture));
            if (tick.Reignited)
                Event("fire_reignite", ObjectId(actor), null, "co2_on_class_a");
            if (tick.CriticalApplied)
            {
                LockAll();
                Event("critical_error", ObjectId(actor), null, null);
            }

            driver.Apply(model.Level, model.Extinguished);

            if (tick.JustExtinguished)
            {
                FinishExtinguished();
                return;
            }

            if (tick.NewWarning != RuleCore.EvacuationReason.None)
            {
                Event("evacuation_warning", null, null, tick.NewWarning.ToString());
                phase = Phase.WarningChoice;
                LockAll();
                ShowPanel("ระบบแนะนำให้อพยพ\n\n" + RuleCore.FireModel.ThaiReason(tick.NewWarning) +
                          "\n\n[Y / ปุ่ม A] หยุดดับไฟและอพยพ\n[N / ปุ่ม B] ดับไฟต่อ (ระบบจะยุติเพื่อความปลอดภัย)");
                return;
            }

            // 2) What the trainee holds now becomes the equipped extinguisher for the next frame.
            SprayController held = FindHeld();
            if (held != current)
            {
                current = held;
                // A trigger already held while equipping still counts as a squeeze.
                wasRequested = false;
                ResetContinuousTracking();
                if (held != null)
                {
                    model.EquipExtinguisher(ProposalRules.ToCore(TypeOf(held)));
                    Event("extinguisher_equipped", ObjectId(held), null, null);
                }
                else
                {
                    model.UnequipExtinguisher();
                }
            }

            // Only the equipped extinguisher may discharge; any other one still held (hotbar plus an
            // XRI grab) stays locked so its agent can never count against the wrong extinguisher.
            foreach (SprayController c in controllers)
                if (c != null && c != held) c.SprayLocked = true;

            // Squeezing the lever counts as the "Squeeze" attempt even if nothing comes out yet.
            bool requested = held != null && held.SprayRequested;
            if (requested && !wasRequested)
                RecordPass(RuleCore.PassStep.Squeeze, ObjectId(held));
            wasRequested = requested;

            TrackAim(held, dt);

            // The model decides when the agent is gone or spraying must stop (critical error).
            if (held != null)
                held.SprayLocked = model.SprayBlocked || model.AgentRemaining <= 0;

            // Pulling the pin takes effect from the next frame's spray (the controller already ran).
            if (acceptCommands && held != null && Pressed(pinAction))
                held.PullPin(); // OnPinPulled judges PASS step 1

            // Voluntary evacuation is handled after this frame's spray, so a critical error, the fire
            // going out or an automatic warning in the same frame is never skipped.
            if (acceptCommands && Pressed(evacuateAction))
            {
                phaseBeforeConfirm = Phase.Active;
                phase = Phase.EvacuateConfirm;
                LockAll();
                ShowPanel("ยืนยันการอพยพ\n\nต้องการหยุดดับไฟและอพยพหรือไม่?\n\n[Y / ปุ่ม A] อพยพ     [N / ปุ่ม B] กลับไปฝึกต่อ");
                return;
            }

            if (Time.unscaledTime >= nextStatusTime)
            {
                nextStatusTime = Time.unscaledTime + StatusInterval;
                TrainingScoreboard.SetStatus(StatusLine(held));
            }
        }

        // ---------------------------------------------------------------- PASS

        private void OnPinPulled(SprayController controller, float time)
        {
            if (phase == Phase.Active)
                RecordPass(RuleCore.PassStep.Pull, ObjectId(controller));
        }

        private void TrackAim(SprayController held, float dt)
        {
            if (pass.IsDone(RuleCore.PassStep.Aim) || held == null || !held.IsPinPulled)
            {
                aimDwell = 0f;
                return;
            }

            if (held.TryGetAimPoint(out FireSimulation target, out Vector3 point) && target != null &&
                target.GetComponentInParent<ProposalFireDriver>() == driver && driver.IsOnBase(point))
            {
                aimDwell += dt;
                if (aimDwell >= AimDwellSeconds)
                    RecordPass(RuleCore.PassStep.Aim, ObjectId(held));
            }
            else
            {
                aimDwell = 0f;
            }
        }

        private void TrackSweep(SprayController held, bool onFire)
        {
            if (!onFire || held == null)
            {
                sweepTracking = false;
                return;
            }

            Vector3 toFire = driver.BasePosition - held.Nozzle.position;
            toFire.y = 0f;
            Vector3 side = toFire.sqrMagnitude > 0.0001f ? Vector3.Cross(Vector3.up, toFire.normalized) : fire.transform.right;
            float lateral = Vector3.Dot(driver.LastHit - driver.BasePosition, side);

            if (!sweepTracking)
            {
                sweepTracking = true;
                sweepAnchor = sweepMin = sweepMax = lateral;
                sweepDirection = 0;
                sweepReversals = 0;
                return;
            }

            float moved = lateral - sweepAnchor;
            if (Mathf.Abs(moved) >= SweepStepMeters)
            {
                int direction = moved > 0f ? 1 : -1;
                if (sweepDirection != 0 && direction != sweepDirection)
                    sweepReversals++;
                sweepDirection = direction;
                sweepAnchor = lateral;
            }
            sweepMin = Mathf.Min(sweepMin, lateral);
            sweepMax = Mathf.Max(sweepMax, lateral);

            if (!pass.IsDone(RuleCore.PassStep.Sweep) && sweepReversals >= 1 && sweepMax - sweepMin >= SweepSpanMeters)
                RecordPass(RuleCore.PassStep.Sweep, ObjectId(held));
        }

        private void RecordPass(RuleCore.PassStep step, string objectId)
        {
            if (!pass.RecordAttempt(step, out RuleCore.ItemResult result, out List<RuleCore.PassStep> skipped))
                return; // each step is judged once, on its first attempt (RULE-07)

            string id = RuleCore.PassSequence.ItemId(step);
            sheet.SetOnce(id, result);
            string detail = result.ToString();
            if (skipped.Count > 0)
            {
                var names = new List<string>();
                foreach (RuleCore.PassStep s in skipped) names.Add(RuleCore.PassSequence.ItemId(s));
                detail += " skipped=" + string.Join("+", names.ToArray());
            }
            Event("pass_step", objectId, id, detail);
            TrainingScoreboard.SetStatus(result == RuleCore.ItemResult.Passed
                ? "PASS: " + RuleCore.PassSequence.ThaiName(step) + " ถูกต้อง"
                : "PASS: " + RuleCore.PassSequence.ThaiName(step) + " ผิดลำดับ");
            nextStatusTime = Time.unscaledTime + 1.5f; // let the trainee read it
        }

        // ---------------------------------------------------------------- endings

        private void Evacuate()
        {
            sheet.SetOnce(RuleCore.StageScoring.ItemHeedWarning, RuleCore.ItemResult.Passed);
            bool equipmentAssessed = !sheet.IsPending(RuleCore.StageScoring.ItemFirstExtinguisher);
            MarkNotReachedNotApplicable();
            Event("evacuate", null, null, null);

            var end = new RuleCore.StageEndState { GoalsMet = true, CriticalError = model.CriticalErrorOccurred };
            Finish(end, "evacuated", equipmentAssessed
                ? "เลือกอพยพได้เหมาะสม"
                : "เลือกอพยพได้เหมาะสม ยังไม่ได้ประเมินการใช้อุปกรณ์", true);
        }

        private void FinishExtinguished()
        {
            pass.FailPending();
            for (int i = 0; i < RuleCore.PassSequence.StepCount; i++)
            {
                var step = (RuleCore.PassStep)i;
                sheet.SetOnce(RuleCore.PassSequence.ItemId(step), pass.GetResult(step));
            }
            sheet.SetOnce(RuleCore.StageScoring.ItemHeedWarning, RuleCore.ItemResult.Passed);
            Event("fire_extinguished", null, null, null);

            var end = new RuleCore.StageEndState { GoalsMet = true, CriticalError = model.CriticalErrorOccurred };
            Finish(end, "extinguished", "ไฟดับสนิท", true);
        }

        private void FinishSafetyTermination()
        {
            MarkNotReachedNotApplicable();
            var end = new RuleCore.StageEndState
            {
                SafetyTerminated = true,
                SafetyReason = "ยืนยันดับไฟต่อหลังระบบเตือนให้อพยพ (" + RuleCore.FireModel.ThaiReason(model.Warning) + ")",
                CriticalError = model.CriticalErrorOccurred,
                GoalsMet = false
            };
            Finish(end, "safety_terminated", "ระบบยุติการดับไฟเพื่อความปลอดภัย", true);
        }

        /// <summary>Equipment and PASS items the trainee never reached because they left by an allowed path are N/A.</summary>
        private void MarkNotReachedNotApplicable()
        {
            sheet.MarkPendingNotApplicable(RuleCore.StageScoring.FireEquipment);
            pass.MarkPendingNotApplicable();
            for (int i = 0; i < RuleCore.PassSequence.StepCount; i++)
            {
                string id = RuleCore.PassSequence.ItemId((RuleCore.PassStep)i);
                if (sheet.IsPending(id))
                    sheet.SetOnce(id, RuleCore.ItemResult.NotApplicable);
            }
        }

        private void Finish(RuleCore.StageEndState end, string status, string note, bool showResult)
        {
            if (saved)
                return;
            saved = true;

            RuleCore.ScoreResult result = RuleCore.ScoreCalculator.Compute(sheet, end);
            record.end_time = RuleCore.Ids.Now();
            record.paused_duration = System.Math.Round(pausedSeconds, 3);
            record.status = status;
            record.stop_reason = note;
            record.component_scores = sheet.ComponentSummary();
            record.applicable_weight = result.ApplicableWeight.ToString("0.##", CultureInfo.InvariantCulture);
            record.total_score = result.HasScore ? result.DisplayTotal.ToString("0.0", CultureInfo.InvariantCulture) : "";
            record.critical_error = end.CriticalError;
            record.outcome = result.Outcome.ToString();
            record.feedback = string.Join(" | ", result.Feedback.ToArray());
            Event("stage_end", null, null, status);

            bool stored = ProposalDataStore.TrySaveAndExport(record, out string storeMessage);

            if (!showResult)
                return;

            phase = Phase.Finished;
            LockAll();
            FireExtinguisherInventory.InputLocked = true;

            var text = new StringBuilder();
            text.Append("ผล: ").Append(RuleCore.ScoreCalculator.ThaiOutcome(result.Outcome)).Append('\n');
            text.Append(result.HasScore
                ? "คะแนน " + result.DisplayTotal.ToString("0.0", CultureInfo.InvariantCulture) + " / 100 (คิดจากน้ำหนัก " + record.applicable_weight + ")"
                : "ไม่มีคะแนน").Append('\n');
            text.Append(result.OutcomeReason).Append(" · ").Append(note).Append("\n\n");
            foreach (RuleCore.ScoreComponent c in sheet.Components)
            {
                text.Append("• ").Append(c.Label).Append(": ");
                text.Append(c.IsApplicable
                    ? c.Earned.ToString("0.#", CultureInfo.InvariantCulture) + "/" + c.Weight.ToString("0", CultureInfo.InvariantCulture)
                    : "N/A").Append('\n');
            }
            if (result.Feedback.Count > 0)
            {
                text.Append("\nสิ่งที่ควรปรับ:\n");
                foreach (string f in result.Feedback) text.Append("- ").Append(f).Append('\n');
            }
            text.Append('\n').Append(stored ? "บันทึกผลแล้ว" : storeMessage);
            text.Append("\n\n[Y / ปุ่ม A] ฝึกใหม่     Enter / คลิกจอยซ้าย: ไปฉากถัดไป");
            ShowPanel(text.ToString());
            TrainingScoreboard.SetStatus("จบด่าน: " + RuleCore.ScoreCalculator.ThaiOutcome(result.Outcome));
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>Held extinguishers in pick-up order; the last valid one is the equipped extinguisher.</summary>
        private readonly List<SprayController> heldOrder = new List<SprayController>();

        private void OnHeldStateChanged(SprayController controller, ExtinguisherType type, bool held, float time)
        {
            heldOrder.Remove(controller);
            if (!held)
                return;
            heldOrder.Add(controller);
            // Take the spray away from every other extinguisher at once, not only at the next session tick.
            foreach (SprayController c in controllers)
                if (c != null && c != controller) c.SprayLocked = true;
        }

        /// <summary>The equipped extinguisher: the one picked up most recently that is still held.</summary>
        private SprayController FindHeld()
        {
            for (int i = heldOrder.Count - 1; i >= 0; i--)
            {
                SprayController c = heldOrder[i];
                if (c != null && c.isActiveAndEnabled && c.IsHeld) return c;
                heldOrder.RemoveAt(i);
            }
            // Held before this session subscribed (e.g. grabbed during scene start).
            foreach (SprayController c in controllers)
                if (c != null && c.isActiveAndEnabled && c.IsHeld) return c;
            return null;
        }

        private void LockAll()
        {
            ResetContinuousTracking();
            foreach (SprayController c in controllers)
            {
                if (c == null) continue;
                c.SetSpraying(false);
                c.SprayLocked = true;
            }
            FireExtinguisherInventory.InputLocked = true;
        }

        private static ExtinguisherType TypeOf(SprayController c)
        {
            ExtinguisherTypeTag tag = c != null ? c.GetComponent<ExtinguisherTypeTag>() : null;
            return tag != null ? tag.Type : ExtinguisherType.Water;
        }

        private static string ObjectId(SprayController c)
        {
            return c == null ? "" : ProposalRules.ToCore(TypeOf(c)).ToString();
        }

        private void Event(string type, string objectId, string stepId, string result)
        {
            log?.Add(simTime, type, sceneName, objectId, stepId, result);
        }

        private string StatusLine(SprayController held)
        {
            var sb = new StringBuilder();
            sb.Append("ไฟ ").Append(model.Level.ToString("0", CultureInfo.InvariantCulture)).Append("/100");
            if (held != null)
            {
                sb.Append("  |  ").Append(RuleCore.ExtinguisherRules.ThaiName(ProposalRules.ToCore(TypeOf(held))));
                sb.Append(" สารเหลือ ").Append(model.AgentRemaining.ToString("0.0", CultureInfo.InvariantCulture)).Append(" วิ");
                if (!held.IsPinPulled) sb.Append("  |  ยังไม่ดึงสลัก (R)");
            }
            sb.Append("  |  X = อพยพ");
            return sb.ToString();
        }

        private static bool Pressed(InputAction action)
        {
            return action != null && action.WasPressedThisFrame();
        }

        // ---------------------------------------------------------------- panel (world space, follows the HUD camera)

        private void ShowPanel(string message)
        {
            panelMessage = message;
            if (panelCanvas == null)
                BuildPanel();
            panelText.text = message;
            FitPanelText();
            panelWanted = true;
            KeepPanelOnCamera();
        }

        private string panelMessage = "";

        /// <summary>Long results (many feedback lines) shrink the font instead of running off the panel.</summary>
        private void FitPanelText()
        {
            const float available = 680f;
            for (int size = 30; size >= 20; size -= 2)
            {
                panelText.fontSize = size;
                if (panelText.preferredHeight <= available)
                    return;
            }
        }

        private void HidePanel()
        {
            panelWanted = false;
            if (panelCanvas != null)
                panelCanvas.SetActive(false);
        }

        private void BuildPanel()
        {
            panelCanvas = new GameObject("ProposalTrainingPanel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            Canvas canvas = panelCanvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 200;
            panelCanvas.GetComponent<RectTransform>().sizeDelta = new Vector2(1300f, 760f);

            // Same look as the "how to play" panel: rounded dark card with an orange accent bar.
            RectTransform background = TrainingUiKit.Box(panelCanvas.transform, "Background", 0, 0, 1300f, 760f, TrainingUiKit.PanelColor);
            TrainingUiKit.Box(background, "AccentBar", 0, 0, 1300f, 10f, TrainingUiKit.Accent, false);
            panelText = TrainingUiKit.Label(background, "", 48, 40, 1204, 680, 30, TrainingUiKit.TextMain, TextAnchor.UpperLeft);
            panelText.supportRichText = false;
        }

        /// <summary>Follows the HUD camera; hidden while the "how to play" panel is open so they never overlap.</summary>
        private void KeepPanelOnCamera()
        {
            // The panel hangs on a camera that can be destroyed (third-person view off): rebuild it.
            if (panelCanvas == null && panelWanted)
            {
                BuildPanel();
                panelText.text = panelMessage;
                FitPanelText();
            }
            if (panelCanvas == null)
                return;
            bool visible = panelWanted && !TrainingInstructionSign.IsOpen;
            if (panelCanvas.activeSelf != visible)
                panelCanvas.SetActive(visible);
            if (!visible)
                return;
            if (hudCamera == null || !hudCamera.isActiveAndEnabled)
            {
                hudCamera = FireExtinguisherInventory.ActiveHudCamera;
                if (hudCamera == null || !hudCamera.isActiveAndEnabled) hudCamera = Camera.main;
            }
            if (hudCamera == null)
                return;

            Transform t = panelCanvas.transform;
            if (t.parent != hudCamera.transform)
                t.SetParent(hudCamera.transform, false);
            t.localPosition = new Vector3(0f, 0f, 1.2f);
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one * 0.001f;
        }
    }
}
