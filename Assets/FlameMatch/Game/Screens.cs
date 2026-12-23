using System.Collections.Generic;
using FlameMatch.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace FlameMatch
{
    /// <summary>All pages: start, play display, pause, guide and result. They show state and report clicks; the game decides.</summary>
    public sealed class Screens
    {
        private readonly FlameMatchGame game;
        private readonly Canvas canvas;
        private readonly Page start, play, pause, guide, result;
        private readonly Image[] slots = new Image[6];
        private readonly Image[] steps = new Image[PassSequence.StepCount];
        private readonly RectTransform levelBar, agentBar;
        private readonly Text fireName, message, prompt, agentText, keys;
        private readonly RectTransform messageBox;
        private Text resultTitle, resultReason;
        private readonly Text[] resultRows = new Text[4];
        private Page current;
        private float messageUntil;

        public Page Current => current;
        public Canvas Canvas => canvas;

        public Screens(Transform parent, FlameMatchGame game)
        {
            this.game = game;
            var go = new GameObject("Screens", typeof(Canvas));
            go.transform.SetParent(parent, false);
            canvas = go.GetComponent<Canvas>();
            if (Controls.Headset)
            {
                canvas.renderMode = RenderMode.WorldSpace;
                go.GetComponent<RectTransform>().sizeDelta = new Vector2(1920f, 1080f);
                go.transform.localScale = Vector3.one * 0.0012f;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = go.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // the whole page always fits
            }

            start = BuildStart();
            pause = BuildPause();
            guide = BuildGuide();
            result = BuildResult();

            play = new Page(canvas.transform, "Play");
            Transform root = play.Root;
            RectTransform top = Ui.Box(root, 40, 30, 760, 112, Ui.Paper);
            fireName = Ui.Label(top, "", 28, 8, 704, 44, 30, Ui.Ink);
            Ui.Box(top, 28, 62, 704, 28, Ui.Line);
            levelBar = Ui.Box(top, 28, 62, 704, 28, Ui.Ember);
            for (int i = 0; i < steps.Length; i++)
            {
                RectTransform chip = Ui.Box(root, 900 + i * 248, 30, 236, 70, Ui.Paper);
                steps[i] = chip.GetComponent<Image>();
                Ui.Label(chip, StepName((PassStep)i), 0, 0, 236, 66, 26, Ui.Ink, TextAnchor.MiddleCenter);
            }
            messageBox = Ui.Box(root, 460, 170, 1000, 108, Ui.Ink);
            message = Ui.Label(messageBox, "", 30, 0, 940, 104, 30, Color.white, TextAnchor.MiddleCenter);
            prompt = Ui.Label(root, "", 460, 620, 1000, 60, 32, Color.white, TextAnchor.MiddleCenter);
            Ui.Box(root, 957, 537, 6, 6, Color.white).gameObject.SetActive(!Controls.Headset);
            for (int i = 0; i < slots.Length; i++)
            {
                ExtinguisherType type = ExtinguisherRules.AllTypes[i];
                RectTransform slot = Ui.Box(root, 40 + i * 212, 930, 200, 112, Ui.Paper);
                slots[i] = slot.GetComponent<Image>();
                Ui.Box(slot, 12, 12, 176, 34, game.Hall.ColorOf(type));
                Ui.Label(slot, ExtinguisherRules.ShortLabel(type), 12, 11, 176, 34, 24, Color.white, TextAnchor.MiddleCenter);
                Ui.Label(slot, (i + 1) + "  " + ShortThai(type), 6, 52, 188, 50, 26, Ui.Ink, TextAnchor.MiddleCenter);
            }
            RectTransform tank = Ui.Box(root, 1330, 930, 550, 112, Ui.Paper);
            agentText = Ui.Label(tank, "", 24, 8, 502, 44, 28, Ui.Ink);
            Ui.Box(tank, 24, 64, 502, 24, Ui.Line);
            agentBar = Ui.Box(tank, 24, 64, 502, 24, Ui.Good);
            keys = Ui.Label(root, "", 40, 874, 1840, 46, 26, Color.white, TextAnchor.MiddleCenter);
            foreach (Text t in new[] { prompt, keys }) t.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);

            Show(start);
        }

        public void ShowStart() => Show(start);
        public void ShowPause() => Show(pause);
        public void ShowGuide() => Show(guide);

        public void ShowPlay()
        {
            keys.text = Controls.Name(
                "1-6 เลือกถัง     R ดึงสลัก     คลิกค้าง = ฉีด     X ถอยออก     Tab คู่มือ     Esc พัก",
                "A/B เปลี่ยนถัง     Grip ซ้าย ดึงสลัก     Trigger ขวา ฉีด     Y ถอยออก     X คู่มือ     Menu พัก");
            messageUntil = 0f;
            Show(play);
        }

        private void Show(Page page)
        {
            foreach (Page p in new[] { start, play, pause, guide, result }) p.Visible = p == page;
            current = page;
            Follow(true);
        }

        // ---------------------------------------------------------------- pages

        private Page BuildStart()
        {
            var page = new Page(canvas.transform, "Start");
            RectTransform card = Ui.Box(page.Root, 210, 90, 1500, 900, Ui.Paper);
            Ui.Label(card, "FlameMatch", 70, 38, 1000, 110, 78, Ui.Ember);
            Ui.Label(card, "ดูให้ออกว่าไฟไหม้อะไร แล้วเลือกถังดับเพลิงให้ตรงกัน ฝึกกี่รอบก็ได้ ไม่มีคะแนน", 74, 150, 1350, 60, 32, Ui.Soft);
            FireClass[] all = ExtinguisherRules.AllClasses;
            for (int i = 0; i < all.Length; i++)
            {
                FireClass kind = all[i];
                RectTransform b = page.AddButton(card, "Fire" + kind, "", 70 + i * 345, 250, 325, 300, Ui.Card, () => game.Begin(kind, false));
                Ui.Box(b, 107, 26, 110, 110, Ui.Ember);
                Ui.Label(b, kind.ToString(), 107, 22, 110, 110, 70, Color.white, TextAnchor.MiddleCenter);
                Ui.Label(b, Material(kind), 10, 150, 305, 60, 32, Ui.Ink, TextAnchor.MiddleCenter);
                Ui.Label(b, game.Hall.PlaceName(kind) ?? ExtinguisherRules.Examples(kind), 14, 205, 297, 80, 25, Ui.Soft, TextAnchor.UpperCenter);
            }
            page.AddButton(card, "Mystery", "สุ่มไฟ ให้ดูเองว่าเป็นประเภทไหน", 70, 590, 1360, 100, Ui.Ember, game.BeginMystery, 36);
            page.AddButton(card, "Guide", "คู่มือ: ถังไหนใช้กับไฟอะไร", 70, 715, 670, 86, Ui.Ink, game.OpenGuide);
            page.AddButton(card, "Quit", "ออกจากเกม", 760, 715, 670, 86, Ui.Soft, game.Quit);
            Ui.Label(card, "เกมนี้ใช้เรียนรู้เบื้องต้น ไม่แทนการอบรมจริง  เหตุจริงให้อพยพและโทร 199", 70, 825, 1360, 50, 26, Ui.Soft, TextAnchor.MiddleCenter);
            return page;
        }

        private Page BuildPause()
        {
            var page = new Page(canvas.transform, "Pause");
            RectTransform card = Ui.Box(page.Root, 610, 220, 700, 620, Ui.Paper);
            Ui.Label(card, "พักการฝึก", 0, 34, 700, 80, 52, Ui.Ink, TextAnchor.MiddleCenter);
            page.AddButton(card, "Resume", "ฝึกต่อ", 70, 140, 560, 92, Ui.Ember, game.Resume);
            page.AddButton(card, "Restart", "เริ่มรอบนี้ใหม่", 70, 250, 560, 92, Ui.Ink, game.Again);
            page.AddButton(card, "Guide", "คู่มือ", 70, 360, 560, 92, Ui.Ink, game.OpenGuide);
            page.AddButton(card, "Menu", "กลับหน้าแรก", 70, 470, 560, 92, Ui.Soft, game.GoToStart);
            return page;
        }

        private Page BuildGuide()
        {
            var page = new Page(canvas.transform, "Guide");
            RectTransform card = Ui.Box(page.Root, 110, 50, 1700, 980, Ui.Paper);
            Ui.Label(card, "ถังไหนใช้กับไฟอะไร", 60, 26, 1000, 80, 50, Ui.Ink);
            ExtinguisherType[] types = ExtinguisherRules.AllTypes;
            for (int c = 0; c < types.Length; c++)
                Ui.Label(card, ShortThai(types[c]), 440 + c * 205, 118, 195, 50, 28, Ui.Ink, TextAnchor.MiddleCenter);
            for (int r = 0; r < ExtinguisherRules.AllClasses.Length; r++)
            {
                FireClass kind = ExtinguisherRules.AllClasses[r];
                float y = 172 + r * 92;
                Ui.Label(card, kind + "  " + Material(kind), 60, y, 370, 82, 30, Ui.Ink, TextAnchor.MiddleLeft);
                for (int c = 0; c < types.Length; c++)
                {
                    SprayEffect effect = ExtinguisherRules.GetEffect(kind, types[c]);
                    RectTransform cell = Ui.Box(card, 440 + c * 205, y, 195, 82, EffectColor(effect));
                    Ui.Label(cell, EffectName(effect), 0, 0, 195, 78, 27, Color.white, TextAnchor.MiddleCenter);
                }
            }
            string[] how =
            {
                "1. ดึงสลัก  (" + Controls.Name("R", "Grip ซ้าย") + ")\nสลักยังอยู่ ถังจะฉีดไม่ออก",
                "2. เล็งที่ฐานไฟ\nไม่ใช่ที่ยอดเปลวไฟ ยืนห่างราว 2-3 เมตร",
                "3. บีบคัน  (" + Controls.Name("คลิกซ้ายหรือ Space ค้าง", "Trigger ขวาค้าง") + ")\nถังหนึ่งใบฉีดได้ราว 10 วินาที",
                "4. ส่ายซ้าย-ขวา\nกวาดให้ทั่วฐานไฟจนดับสนิท"
            };
            for (int i = 0; i < how.Length; i++)
            {
                RectTransform box = Ui.Box(card, 60 + i % 2 * 800, 562 + i / 2 * 122, 780, 110, Ui.Card);
                Ui.Label(box, how[i], 26, 0, 730, 106, 27, Ui.Ink, TextAnchor.MiddleLeft);
            }
            Ui.Label(card, "เดิน: " + Controls.Name("W A S D  มอง: เมาส์  หยิบถัง: 1-6 หรือมองที่ถังแล้วกด E", "จอยซ้าย  หัน: จอยขวา  หยิบถัง: A/B หรือชี้แล้วกด Grip ขวา") +
                           "\nไฟโตขึ้นเรื่อย ๆ ถ้าไฟใหญ่หรือสารหมดให้ถอยออกทันที", 60, 812, 1050, 120, 27, Ui.Soft, TextAnchor.MiddleLeft);
            page.AddButton(card, "Close", "ปิดคู่มือ", 1240, 836, 400, 92, Ui.Ember, game.CloseGuide);
            return page;
        }

        private Page BuildResult()
        {
            var page = new Page(canvas.transform, "Result");
            RectTransform card = Ui.Box(page.Root, 260, 80, 1400, 920, Ui.Paper);
            resultTitle = Ui.Label(card, "", 60, 34, 1280, 90, 58, Ui.Good);
            resultReason = Ui.Label(card, "", 62, 126, 1276, 60, 31, Ui.Soft);
            string[] heads = { "ไฟรอบนี้", "ถังที่ใช้ได้", "ถังแรกที่คุณฉีด", "PASS" };
            float[] tops = { 206, 304, 402, 572 };
            float[] heights = { 86, 86, 158, 158 };
            for (int i = 0; i < heads.Length; i++)
            {
                RectTransform row = Ui.Box(card, 60, tops[i], 1280, heights[i], Ui.Card);
                Ui.Label(row, heads[i], 28, 0, 260, heights[i] - 4, 30, Ui.Soft, TextAnchor.MiddleLeft);
                resultRows[i] = Ui.Label(row, "", 300, 0, 950, heights[i] - 4, 30, Ui.Ink, TextAnchor.MiddleLeft);
                resultRows[i].supportRichText = true;
            }
            page.AddButton(card, "Again", "ลองอีกครั้ง", 60, 770, 410, 96, Ui.Ember, game.Again);
            page.AddButton(card, "Mystery", "สุ่มไฟใหม่", 495, 770, 410, 96, Ui.Ink, game.BeginMystery);
            page.AddButton(card, "Menu", "หน้าแรก", 930, 770, 410, 96, Ui.Soft, game.GoToStart);
            return page;
        }

        public void ShowResult(PracticeRound round)
        {
            FireClass kind = round.Fire.FireClass;
            bool putOut = round.State == RoundState.PutOut;
            resultTitle.text = putOut ? "ไฟดับสนิท" : round.Fire.Warning == EvacuationReason.None ? "ถอยออกมาอย่างปลอดภัย" : "ถึงเวลาต้องถอย";
            resultTitle.color = putOut || round.Fire.Warning == EvacuationReason.None ? Ui.Good : Ui.Bad;
            resultReason.text = putOut
                ? "ใช้เวลา " + round.Fire.Elapsed.ToString("0") + " วินาที"
                : round.Fire.Warning == EvacuationReason.None
                    ? "ไม่มั่นใจแล้วถอยออกมาเป็นการตัดสินใจที่ถูกเสมอ"
                    : FireModel.ThaiReason(round.Fire.Warning) + "  เหตุจริงให้อพยพและโทร 199";
            resultRows[0].text = ExtinguisherRules.ThaiName(kind) + "  (" + ExtinguisherRules.Examples(kind) + ")";
            resultRows[1].text = ExtinguisherRules.SuitableText(kind);
            if (!round.FirstChoice.HasValue) resultRows[2].text = "ยังไม่ได้ฉีด";
            else
            {
                string text = ExtinguisherRules.ThaiName(round.FirstChoice.Value) + "  " +
                    (round.FirstChoiceSuits ? Paint("เลือกถูก", Ui.Good) : Paint("ไม่ตรงกับไฟ", Ui.Bad) + "\n" + ExtinguisherRules.WrongChoiceExplanation(kind, round.FirstChoice.Value));
                if (round.CriticalChoice.HasValue && round.CriticalChoice != round.FirstChoice)
                    text += "\n" + ExtinguisherRules.WrongChoiceExplanation(kind, round.CriticalChoice.Value);
                resultRows[2].text = text;
            }
            var parts = new List<string>();
            for (int i = 0; i < PassSequence.StepCount; i++)
            {
                var step = (PassStep)i;
                ItemResult r = round.Pass.GetResult(step);
                string verdict = r == ItemResult.Passed ? Paint("ถูกต้อง", Ui.Good)
                    : r == ItemResult.Pending ? Paint("ยังไม่ถึงขั้นนี้", Ui.Soft)
                    : Paint(round.Pass.IsDone(step) ? "ข้ามขั้น" : "ไม่ได้ทำ", Ui.Bad);
                parts.Add(PassSequence.ThaiName(step) + ": " + verdict);
            }
            resultRows[3].text = parts[0] + "      " + parts[1] + "\n" + parts[2] + "      " + parts[3];
            Show(result);
        }

        // ---------------------------------------------------------------- while playing

        public void Say(string text)
        {
            message.text = text;
            messageUntil = Time.time + 4f;
        }

        public void UpdatePlay(PracticeRound round, bool mystery, string hint)
        {
            FireModel fire = round.Fire;
            fireName.text = (mystery ? "ไฟปริศนา ดูเองว่าไหม้อะไร" : "ไฟ" + ExtinguisherRules.ThaiName(fire.FireClass)) + "  " + fire.Level.ToString("0") + "/100";
            Fill(levelBar, 704f, (float)(fire.Level / 100));
            for (int i = 0; i < steps.Length; i++)
            {
                ItemResult r = round.Pass.GetResult((PassStep)i);
                steps[i].color = r == ItemResult.Passed ? Ui.Hex("#9FDDBD") : r == ItemResult.Failed ? Ui.Hex("#F2B4AB") : Ui.Paper;
            }
            for (int i = 0; i < slots.Length; i++)
                slots[i].color = round.Held == ExtinguisherRules.AllTypes[i] ? Ui.Hex("#FFC27A") : Ui.Paper;
            agentText.text = !round.Held.HasValue ? "ยังไม่ได้ถือถัง"
                : (round.PinOut ? "พร้อมฉีด" : "สลักยังอยู่") + "   สารเหลือ " + fire.AgentRemaining.ToString("0.0") + " วิ";
            Fill(agentBar, 502f, round.Held.HasValue ? (float)(fire.AgentRemaining / fire.Settings.AgentSeconds) : 0f);
            messageBox.gameObject.SetActive(Time.time < messageUntil);
            prompt.text = hint;
        }

        /// <summary>In a headset the page floats ahead of the eyes and catches up when the player turns away.</summary>
        public void Follow(bool now)
        {
            if (!Controls.Headset || game.Player == null) return;
            Transform head = game.Player.Head.transform;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            // Closer and smaller near a wall, so that the page never disappears into it.
            float distance = 2f;
            while (distance > 0.5f && !(game.Hall.Sees(head.position, head.position + forward * distance) &&
                                        game.Hall.Sees(head.position, head.position + forward * distance + side * (distance * 0.6f)) &&
                                        game.Hall.Sees(head.position, head.position + forward * distance - side * (distance * 0.6f)))) distance -= 0.1f;
            Vector3 target = head.position + forward * distance;
            Transform t = canvas.transform;
            if (!now && Vector3.Distance(t.position, target) < 0.3f * distance) return;
            t.position = now ? target : Vector3.Lerp(t.position, target, 4f * Time.deltaTime);
            t.rotation = Quaternion.LookRotation(t.position - head.position);
            t.localScale = Vector3.one * (0.0006f * Vector3.Distance(t.position, head.position));
        }

        // ---------------------------------------------------------------- words and colours

        private static void Fill(RectTransform bar, float width, float share)
        {
            bar.gameObject.SetActive(share > 0f);
            bar.sizeDelta = new Vector2(Mathf.Max(28f, width * Mathf.Clamp01(share)), bar.sizeDelta.y);
        }

        private static string Paint(string text, Color color) => "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";

        private static string Material(FireClass kind)
        {
            switch (kind)
            {
                case FireClass.A: return "ของแข็งทั่วไป";
                case FireClass.B: return "ของเหลวไวไฟ";
                case FireClass.C: return "ไฟฟ้า";
                default: return "น้ำมันปรุงอาหาร";
            }
        }

        private static string ShortThai(ExtinguisherType type)
        {
            switch (type)
            {
                case ExtinguisherType.Water: return "น้ำ";
                case ExtinguisherType.Foam: return "โฟม";
                case ExtinguisherType.DryChemicalABC: return "ผงเคมีแห้ง";
                case ExtinguisherType.CO2: return "CO2";
                case ExtinguisherType.CleanAgent: return "สารสะอาด";
                default: return "เคมีเปียก";
            }
        }

        private static string StepName(PassStep step)
        {
            switch (step)
            {
                case PassStep.Pull: return "P  ดึงสลัก";
                case PassStep.Aim: return "A  เล็งฐานไฟ";
                case PassStep.Squeeze: return "S  บีบคัน";
                default: return "S  ส่ายซ้าย-ขวา";
            }
        }

        private static string EffectName(SprayEffect effect)
        {
            switch (effect)
            {
                case SprayEffect.Effective: return "ใช้ได้";
                case SprayEffect.Ineffective: return "ไม่ได้ผล";
                case SprayEffect.Reignite: return "ไฟกลับมา";
                case SprayEffect.Spread: return "ไฟลาม";
                default: return "อันตราย";
            }
        }

        private static Color EffectColor(SprayEffect effect)
        {
            switch (effect)
            {
                case SprayEffect.Effective: return Ui.Good;
                case SprayEffect.Ineffective: return Ui.Hex("#7C8791");
                case SprayEffect.Reignite: return Ui.Hex("#A8721B");
                case SprayEffect.Spread: return Ui.Hex("#C7531F");
                default: return Ui.Bad;
            }
        }
    }
}
