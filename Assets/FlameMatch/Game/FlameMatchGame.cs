using System.Collections.Generic;
using FlameMatch.Rules;
using UnityEngine;

namespace FlameMatch
{
    /// <summary>
    /// The whole game: pick a fire, take an extinguisher, put the fire out or get out, see what went well.
    /// The scene holds only this component; the hall, the player and the pages are made when it starts.
    /// </summary>
    public sealed class FlameMatchGame : MonoBehaviour
    {
        private enum Mode { Start, Play, Pause, Result }

        private Controls controls;
        private Hall hall;
        private Mode mode = Mode.Start;
        private bool guideOpen;
        private bool mystery;
        private FireClass kind;
        private int messageSeen;
        private Extinguisher held;

        public Player Player { get; private set; }
        public Screens Screens { get; private set; }
        public Hall Hall => hall;
        public PracticeRound Round { get; private set; }
        public Extinguisher Held => held;
        public bool Playing => mode == Mode.Play && !guideOpen;

        private void Awake()
        {
            controls = new Controls();
            hall = new Hall(transform, FindFirstObjectByType<Town>());
            Player = Player.Create(transform, controls);
            Screens = new Screens(transform, this);
            GoToStart();
        }

        private void OnDestroy()
        {
            controls.Dispose();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && Playing) Pause();
        }

        // ---------------------------------------------------------------- buttons on the pages

        public void Begin(FireClass fire, bool hidden)
        {
            Clear();
            kind = fire;
            mystery = hidden;
            Round = new PracticeRound(fire);
            messageSeen = 0;
            hall.Prepare(fire);
            hall.Fire.Show(fire);
            Player.PlaceAt(hall.Start, hall.Fire.Base);
            mode = Mode.Play;
            guideOpen = false;
            Screens.ShowPlay();
            Screens.Say(hidden ? "ไฟไหม้อะไรอยู่? ดูให้ดีก่อนเลือกถัง" : "เลือกถังที่ตรงกับไฟ แล้วลงมือได้เลย");
        }

        /// <summary>A random fire that is not named; never the same one twice in a row.</summary>
        public void BeginMystery()
        {
            var others = new List<FireClass>(ExtinguisherRules.AllClasses);
            if (Round != null) others.Remove(kind);
            Begin(others[Random.Range(0, others.Count)], true);
        }

        public void Again() => Begin(kind, mystery);

        public void GoToStart()
        {
            Clear();
            mode = Mode.Start;
            guideOpen = false;
            Player.PlaceAt(hall.Start, hall.Fire.Base);
            Screens.ShowStart();
        }

        public void Pause()
        {
            mode = Mode.Pause;
            StopSpray();
            Screens.ShowPause();
        }

        public void Resume()
        {
            mode = Mode.Play;
            Round.StopTracking();
            Screens.ShowPlay();
        }

        public void OpenGuide()
        {
            guideOpen = true;
            StopSpray();
            Screens.ShowGuide();
        }

        public void CloseGuide()
        {
            guideOpen = false;
            if (mode == Mode.Play) Resume();
            else if (mode == Mode.Pause) Screens.ShowPause();
            else if (mode == Mode.Result) Screens.ShowResult(Round);
            else Screens.ShowStart();
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------------------------------------------------------------- every frame

        private void Update()
        {
            bool playing = Playing;
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;

            if (controls.Help.WasPressedThisFrame())
            {
                if (guideOpen) CloseGuide(); else OpenGuide();
            }
            else if (controls.Pause.WasPressedThisFrame())
            {
                if (guideOpen) CloseGuide();
                else if (mode == Mode.Play) Pause();
                else if (mode == Mode.Pause) Resume();
            }
            else if (playing) Play(Time.deltaTime);
            else if (mode == Mode.Result && !guideOpen && controls.Again.WasPressedThisFrame()) Again();
            else PointAtPage();

            if (Playing) Player.ShowRay(held == null ? 3f : 0f);
        }

        private void LateUpdate() => Screens.Follow(false);

        private void PointAtPage()
        {
            Vector3? point = null;
            if (!Controls.Headset) point = controls.Point.ReadValue<Vector2>();
            else
            {
                Ray ray = Player.Aim;
                Transform page = Screens.Canvas.transform;
                bool hit = new Plane(page.forward, page.position).Raycast(ray, out float distance);
                if (hit) point = ray.GetPoint(distance);
                Player.ShowRay(hit ? distance : 3f);
            }
            Screens.Current.Point(point, controls.Click.WasPressedThisFrame());
        }

        private void Play(float dt)
        {
            Player.Walk(dt, hall);
            Ray aim = Player.Aim;
            Extinguisher seen = hall.Find(aim, 2.6f, held);

            ExtinguisherType[] all = ExtinguisherRules.AllTypes;
            for (int i = 0; i < all.Length; i++)
                if (controls.Slots[i].WasPressedThisFrame()) Take(all[i]);
            if (controls.Next.WasPressedThisFrame()) Step(1);
            else if (controls.Previous.WasPressedThisFrame()) Step(-1);
            else if (seen != null && controls.Grab.WasPressedThisFrame()) Take(seen.Type);
            if (controls.Pin.WasPressedThisFrame()) Round.PullPin();
            if (controls.Leave.WasPressedThisFrame()) Round.Leave();

            Vector3 from = held != null ? held.transform.position : aim.origin;
            var input = new NozzleInput { Squeezing = controls.Spray.IsPressed() };
            Vector3 target = hall.Fire.Read(from, aim, ref input, out bool tooFar);
            if (input.AtFire && !hall.ReachesFire(Controls.Headset ? from : Player.Head.transform.position)) input.AtFire = input.AtBase = false;
            Round.Tick(dt, input);

            hall.Fire.SetLevel((float)Round.Fire.Level);
            if (held != null)
            {
                held.ShowPin(!Round.PinOut);
                held.PointAt(target);
                held.Spray(Round.Spraying);
            }

            if (Round.State != RoundState.Running)
            {
                StopSpray();
                mode = Mode.Result;
                Screens.ShowResult(Round);
                return;
            }
            if (Round.MessageNumber != messageSeen)
            {
                messageSeen = Round.MessageNumber;
                Screens.Say(Round.Message);
            }
            Screens.UpdatePlay(Round, mystery, Hint(seen, tooFar));
        }

        private string Hint(Extinguisher seen, bool tooFar)
        {
            if (seen != null) return Controls.Name("E", "Grip ขวา") + "  หยิบ" + ExtinguisherRules.ThaiName(seen.Type);
            if (held == null) return "";
            if (!Round.PinOut) return Controls.Name("R", "Grip ซ้าย") + "  ดึงสลัก";
            if (Round.Fire.AgentRemaining <= 0) return "ถังนี้หมดแล้ว เปลี่ยนถังหรือถอยออก";
            return tooFar ? "ไกลเกินไป เดินเข้าไปอีกนิด" : "";
        }

        private void Step(int by)
        {
            ExtinguisherType[] all = ExtinguisherRules.AllTypes;
            int now = held == null ? (by > 0 ? -1 : 0) : System.Array.IndexOf(all, held.Type);
            Take(all[(now + by + all.Length) % all.Length]);
        }

        private void Take(ExtinguisherType type)
        {
            if (held != null && held.Type == type) return;
            if (held != null) held.PutBack();
            held = hall.Rack.Find(e => e.Type == type);
            held.Hold(Player.Grip);
            Round.Take(type);
        }

        private void StopSpray()
        {
            Round?.StopTracking();
            if (held != null) held.Spray(false);
        }

        private void Clear()
        {
            if (held != null) held.PutBack();
            held = null;
            foreach (Extinguisher e in hall.Rack) e.ShowPin(true);
            hall.Fire.Clear();
        }
    }
}
