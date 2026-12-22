namespace VRFireSafety.Core
{
    /// <summary>
    /// Check lists and weights proposed in section 3.7 (pending expert review).
    /// Item ids are stable: they are written to the log and the CSV export.
    /// </summary>
    public static class StageScoring
    {
        // Fire stage components
        public const string FireAssess = "assess";
        public const string FireAlarmDecision = "alarm_decision";
        public const string FireEquipment = "equipment";
        public const string FireSequence = "sequence";
        public const string FireWarning = "warning";

        // Fire stage items
        public const string ItemFireClass = "fire_class";
        public const string ItemAlarm = "alarm_pressed";
        public const string ItemSafeDecision = "safe_decision";
        public const string ItemFirstExtinguisher = "first_extinguisher";
        public const string ItemHeedWarning = "heed_warning";

        // Evacuation stage components
        public const string EvacAssess = "assess";
        public const string EvacRoute = "route";
        public const string EvacSafety = "safety";
        public const string EvacWarning = "warning";
        public const string EvacGoal = "goal";

        // Evacuation stage items
        public const string ItemEvacAlarm = "alarm_raised";
        public const string ItemChoseFireExit = "chose_fire_exit";
        public const string ItemCrouchInSmoke = "crouch_in_smoke";
        public const string ItemNoReturn = "no_return";
        public const string ItemEvacHeedWarning = "heed_warning";
        public const string ItemReachAssembly = "reach_assembly";

        /// <summary>Fire stage: assess 20, alarm and safety decision 30, equipment 20, sequence 20, warning 10.</summary>
        public static ScoreSheet CreateFireSheet()
        {
            var sheet = new ScoreSheet();

            var assess = sheet.AddComponent(FireAssess, "ประเมินสถานการณ์", 20);
            assess.Items.Add(new ScoreItem
            {
                Id = ItemFireClass,
                Label = "ระบุประเภทไฟได้ถูกต้อง",
                FailFeedback = "ระบุประเภทไฟไม่ถูกต้อง ทบทวนตารางประเภทไฟในบทเรียน L0"
            });

            var alarm = sheet.AddComponent(FireAlarmDecision, "แจ้งเหตุและตัดสินใจด้านความปลอดภัย", 30);
            alarm.Items.Add(new ScoreItem
            {
                Id = ItemAlarm,
                Label = "กดปุ่มแจ้งเหตุก่อนลงมือดับไฟหรืออพยพ",
                FailFeedback = "ผู้พบเหตุคนแรกควรกดสัญญาณแจ้งเหตุก่อนลงมือดับไฟหรืออพยพ"
            });
            alarm.Items.Add(new ScoreItem
            {
                Id = ItemSafeDecision,
                Label = "เริ่มดับไฟโดยมีทางหนีอยู่ด้านหลัง หรือเลือกอพยพ",
                FailFeedback = "ก่อนฉีดควรยืนให้ทางออกอยู่ด้านหลังตนเอง เพื่อถอยออกได้ทันที"
            });

            var equipment = sheet.AddComponent(FireEquipment, "เลือกอุปกรณ์", 20);
            equipment.Items.Add(new ScoreItem
            {
                Id = ItemFirstExtinguisher,
                Label = "ถังที่ยืนยันครั้งแรกเหมาะกับประเภทไฟ",
                FailFeedback = "ถังที่เลือกครั้งแรกไม่เหมาะกับประเภทไฟ"
            });

            var sequence = sheet.AddComponent(FireSequence, "ทำตามลำดับ PASS", 20);
            for (int i = 0; i < PassSequence.StepCount; i++)
            {
                var step = (PassStep)i;
                sequence.Items.Add(new ScoreItem
                {
                    Id = PassSequence.ItemId(step),
                    Label = (i + 1) + ". " + PassSequence.ThaiName(step),
                    FailFeedback = "ขั้น \"" + PassSequence.ThaiName(step) + "\" ถูกข้ามหรือทำผิดลำดับ (ดึงสลัก → เล็งที่ฐานไฟ → บีบ → ส่าย)"
                });
            }

            var warning = sheet.AddComponent(FireWarning, "ตอบสนองคำเตือน", 10);
            warning.Items.Add(new ScoreItem
            {
                Id = ItemHeedWarning,
                Label = "ไม่ฝ่าฝืนคำเตือนให้อพยพ",
                FailFeedback = "เมื่อระบบเตือนให้อพยพ ต้องหยุดดับไฟและอพยพทันที"
            });
            return sheet;
        }

        /// <summary>Evacuation stage: assess 15, route 30, safety conditions 25, warning 15, goal 15.</summary>
        public static ScoreSheet CreateEvacuationSheet()
        {
            var sheet = new ScoreSheet();

            var assess = sheet.AddComponent(EvacAssess, "ประเมินสถานการณ์", 15);
            assess.Items.Add(new ScoreItem
            {
                Id = ItemEvacAlarm,
                Label = "แจ้งเหตุก่อนออกจากห้อง",
                FailFeedback = "ควรกดสัญญาณแจ้งเหตุก่อนออกจากห้อง เพื่อเตือนผู้อื่น"
            });

            var route = sheet.AddComponent(EvacRoute, "เลือกเส้นทาง", 30);
            route.Items.Add(new ScoreItem
            {
                Id = ItemChoseFireExit,
                Label = "เลือกไปทางบันไดหนีไฟ ไม่ไปทางที่มีไฟหรือควัน",
                FailFeedback = "ควรสังเกตป้ายทางหนีไฟ และเลือกเส้นทางที่ไม่มีไฟหรือควันตั้งแต่แรก"
            });

            var safety = sheet.AddComponent(EvacSafety, "ปฏิบัติตามเงื่อนไขความปลอดภัย", 25);
            safety.Items.Add(new ScoreItem
            {
                Id = ItemCrouchInSmoke,
                Label = "ก้มต่ำเมื่ออยู่ในโซนควัน",
                FailFeedback = "เมื่อมีควันให้ก้มต่ำหรือหมอบคลาน เพราะอากาศใกล้พื้นมีควันน้อยกว่า"
            });
            safety.Items.Add(new ScoreItem
            {
                Id = ItemNoReturn,
                Label = "ไม่ย้อนกลับเข้าห้องเดิมหลังออกมาแล้ว",
                FailFeedback = "ออกจากห้องแล้วห้ามย้อนกลับเข้าไป แม้ลืมสิ่งของ"
            });

            var warning = sheet.AddComponent(EvacWarning, "ตอบสนองคำเตือน", 15);
            warning.Items.Add(new ScoreItem
            {
                Id = ItemEvacHeedWarning,
                Label = "ถอยออกเมื่อได้รับคำเตือนเรื่องไฟหรือควัน",
                FailFeedback = "เมื่อได้รับคำเตือนว่าเส้นทางอันตราย ต้องถอยออกและใช้เส้นทางอื่น"
            });

            var goal = sheet.AddComponent(EvacGoal, "ถึงจุดหมาย", 15);
            goal.Items.Add(new ScoreItem
            {
                Id = ItemReachAssembly,
                Label = "ถึงจุดรวมพลภายในเวลาอ้างอิง",
                FailFeedback = "ยังไม่ถึงจุดรวมพลภายในเวลาอ้างอิง ลองฝึกเส้นทางนี้อีกครั้ง"
            });
            return sheet;
        }
    }
}
