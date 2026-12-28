using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// D2 / D3 aggregation over every playtest session in Application.persistentDataPath/Playtest:
    ///  D2 raid cost: median seconds (warning -> end, raid start -> end, first stop -> end) per finisher method, outcome mix.
    ///  D3 greybox vs full: share of "ANOTHER SHIFT? YES" answers and average % per mode.
    /// Output: Temp/60s_Playtest_Report.md (+ console).
    /// </summary>
    public static class PlaytestReport
    {
        public const string ReportPath = "Temp/60s_Playtest_Report.md";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        [MenuItem("Tools/60s of Fun/Diagnostics/Playtest Report (D2 + D3)", priority = 41)]
        public static void Menu()
        {
            string text = Build(PlaytestTelemetry.ReadAll("_raids.csv"), PlaytestTelemetry.ReadAll("_shifts.csv"));
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ReportPath, text, Encoding.UTF8);
            Debug.Log("[60s] Playtest report: " + Path.GetFullPath(ReportPath) + "\n" + text);
        }

        [MenuItem("Tools/60s of Fun/Diagnostics/Open Playtest Log Folder", priority = 42)]
        public static void OpenFolder()
        {
            Directory.CreateDirectory(PlaytestTelemetry.Folder);
            EditorUtility.RevealInFinder(PlaytestTelemetry.Folder);
        }

        static float P(string s) => float.TryParse(s, NumberStyles.Float, Inv, out var v) ? v : float.NaN;
        static string S(float v) => float.IsNaN(v) ? "—" : v.ToString("0.0", Inv);

        public static string Build(List<string[]> raids, List<string[]> shifts)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Playtest report (D2 raid cost · D3 greybox)");
            sb.AppendLine();
            sb.AppendLine("Sessions: " + raids.Select(r => r[0]).Concat(shifts.Select(r => r[0])).Distinct().Count() + " · raids: " + raids.Count + " · shifts: " + shifts.Count);
            sb.AppendLine();
            // ---- D2
            sb.AppendLine("## D2 · Cost of repelling a raid (seconds, median)");
            sb.AppendLine();
            sb.AppendLine("| Method | Raids | Warning → end | Raid start → end | First stop → end | Restored % (median) |");
            sb.AppendLine("| --- | --- | --- | --- | --- | --- |");
            foreach (var g in raids.GroupBy(r => r[10]).OrderByDescending(g => g.Count()))
            {
                var warn = g.Select(r => P(r[11])).Where(v => !float.IsNaN(v)).ToList();
                var raid = g.Select(r => P(r[12])).Where(v => !float.IsNaN(v)).ToList();
                var eng = g.Select(r => P(r[13])).Where(v => !float.IsNaN(v) && v >= 0f).ToList();
                var pct = g.Select(r => P(r[14])).Where(v => !float.IsNaN(v)).ToList();
                sb.AppendLine("| " + g.Key + " | " + g.Count() + " | " + S(PlaytestTelemetry.Median(warn)) + " | " + S(PlaytestTelemetry.Median(raid)) + " | " + S(PlaytestTelemetry.Median(eng)) + " | " + S(PlaytestTelemetry.Median(pct)) + " |");
            }
            sb.AppendLine();
            int full = raids.Count(r => r[9] == "Full"), half = raids.Count(r => r[9] == "Half"), lost = raids.Count(r => r[9] == "Lost");
            sb.AppendLine("Outcomes: Full " + full + " · Half (shake) " + half + " · Lost (timeout) " + lost);
            var finishers = raids.Where(r => r[9] != "Lost").Select(r => P(r[13])).Where(v => !float.IsNaN(v) && v >= 0f).ToList();
            sb.AppendLine("Median 'first stop → end' over every repelled raid: **" + S(PlaytestTelemetry.Median(finishers)) + " s** (C2 target ≤ 4 s)");
            sb.AppendLine();
            // ---- D3
            sb.AppendLine("## D3 · Greybox vs full polish");
            sb.AppendLine();
            sb.AppendLine("| Mode | Shifts | Answered | Want another shift | Avg % |");
            sb.AppendLine("| --- | --- | --- | --- | --- |");
            foreach (var mode in new[] { "0", "1" })
            {
                var m = shifts.Where(r => r[3] == mode).ToList();
                var ans = m.Where(r => r[13] == "yes" || r[13] == "no").ToList();
                float yes = ans.Count > 0 ? 100f * ans.Count(r => r[13] == "yes") / ans.Count : float.NaN;
                float avg = m.Count > 0 ? m.Average(r => P(r[6])) : float.NaN;
                sb.AppendLine("| " + (mode == "1" ? "Greybox (no fun points)" : "Full polish") + " | " + m.Count + " | " + ans.Count + " | " + S(yes) + "% | " + S(avg) + " |");
            }
            sb.AppendLine();
            sb.AppendLine("Reading: if 'want another shift' drops to ~0 in greybox, feedback point 1 is confirmed (the fun is in the packaging).");
            return sb.ToString();
        }
    }
}
