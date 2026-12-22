using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using RuleCore = VRFireSafety.Core;

namespace FireSafetyTraining
{
    /// <summary>
    /// Local storage for the proposal's session records (section 5.2): one JSON file per session and an
    /// always-current CSV pair for the evaluator. Nothing is sent over the network.
    /// </summary>
    public static class ProposalDataStore
    {
        public static string RootFolder => Path.Combine(Application.persistentDataPath, "VRFireSafety");
        public static string SessionsFolder => Path.Combine(RootFolder, "sessions");
        public static string ExportsFolder => Path.Combine(RootFolder, "exports");

        /// <summary>Saves the session, then rewrites exports/sessions.csv and exports/events.csv from every saved session.</summary>
        private static readonly System.Text.RegularExpressions.Regex SessionIdPattern =
            new System.Text.RegularExpressions.Regex("^S-[0-9A-Za-z-]{1,40}$");

        public static bool TrySaveAndExport(RuleCore.SessionRecord record, out string message)
        {
            // The id becomes a file name: accept only the generated "S-..." form.
            if (record == null || record.session_id == null || !SessionIdPattern.IsMatch(record.session_id))
            {
                message = "รหัสรอบฝึกไม่ถูกต้อง ไม่ได้บันทึก";
                return false;
            }

            try
            {
                RuleCore.CsvExport.WriteAtomic(Path.Combine(SessionsFolder, record.session_id + ".json"), JsonUtility.ToJson(record, true));
            }
            catch (Exception e)
            {
                Debug.LogError("Saving session " + record.session_id + " failed: " + e);
                message = "บันทึกผลไม่สำเร็จ: " + e.Message;
                return false;
            }

            try
            {
                List<RuleCore.SessionRecord> all = LoadAll(out int damaged);
                RuleCore.CsvExport.WriteAtomic(Path.Combine(ExportsFolder, "sessions.csv"), RuleCore.CsvExport.BuildSessionsCsv(all));
                RuleCore.CsvExport.WriteAtomic(Path.Combine(ExportsFolder, "events.csv"), RuleCore.CsvExport.BuildEventsCsv(all));
                message = "บันทึกแล้ว และอัปเดต CSV ที่ " + ExportsFolder;
                if (damaged > 0) message += " (ข้ามไฟล์เสียหาย " + damaged + " ไฟล์)";
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("CSV export failed: " + e);
                message = "บันทึกผลแล้ว แต่อัปเดต CSV ไม่สำเร็จ: " + e.Message;
                return false;
            }
        }

        public static List<RuleCore.SessionRecord> LoadAll(out int damaged)
        {
            damaged = 0;
            var list = new List<RuleCore.SessionRecord>();
            if (!Directory.Exists(SessionsFolder)) return list;
            foreach (string file in Directory.GetFiles(SessionsFolder, "*.json"))
            {
                try
                {
                    var record = JsonUtility.FromJson<RuleCore.SessionRecord>(File.ReadAllText(file, Encoding.UTF8));
                    if (record == null || string.IsNullOrEmpty(record.session_id)) { damaged++; continue; }
                    list.Add(record);
                }
                catch (Exception e)
                {
                    damaged++;
                    Debug.LogWarning("Skipping damaged session file " + file + ": " + e.Message);
                }
            }
            list.Sort((a, b) => string.CompareOrdinal(a.start_time, b.start_time));
            return list;
        }
    }
}
