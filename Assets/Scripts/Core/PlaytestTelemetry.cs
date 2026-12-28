using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// D2 / D3 playtest logger (lives on the MatchState object). Writes two CSVs per session under
    /// Application.persistentDataPath/Playtest:
    ///   *_raids.csv  one row per resolved raid: outcome (Full / Half / Lost), method, seconds from the warning and from the
    ///                raid start to the end, seconds the Painter spent on the raider after first stopping it, % restored / lost
    ///   *_shifts.csv one row per 60s shift: map, difficulty, greybox on/off, %, pass, grade, raids, "another shift?" answer
    /// Editor: Tools > 60s of Fun > Diagnostics > Playtest Report (D2 / D3) aggregates every session it finds.
    /// </summary>
    public class PlaytestTelemetry : MonoBehaviour
    {
        public static PlaytestTelemetry Instance { get; private set; }
        public static string Folder => Path.Combine(Application.persistentDataPath, "Playtest");
        public const string RaidHeader = "session,map,difficulty,greybox,round,t_in_round,pest,variant,room,outcome,method,warn_to_resolved_s,raid_to_resolved_s,engaged_s,percent";
        public const string ShiftHeader = "session,map,difficulty,greybox,round,total_rounds,percent,passed,grade,raids_started,repelled_full,half_saved,lost,want_more";

        public int RaidRows { get; private set; }
        public int ShiftRows { get; private set; }
        public string LastRaidRow { get; private set; }
        public string LastShiftRow { get; private set; }
        /// <summary>null = not asked / unanswered, true = YES (another shift), false = NO.</summary>
        public bool? PendingAnswer { get; private set; }
        public bool AwaitingAnswer => pendingShift != null;

        string session, raidPath, shiftPath;
        string pendingShift;
        int lostThisRound;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        void Awake() { Instance = this; session = DateTime.Now.ToString("yyyyMMdd_HHmmss", Inv); }
        void OnDestroy() { if (Instance == this) { Flush(); Instance = null; } }

        void OnEnable()
        {
            GameEventBus.Subscribe<RaidResolvedEvent>(OnRaid);
            GameEventBus.Subscribe<RoundEndedEvent>(OnRoundEnded);
            GameEventBus.Subscribe<PhaseChangedEvent>(OnPhase);
            GameEventBus.Subscribe<RoundStartedEvent>(OnRoundStarted);
        }
        void OnDisable()
        {
            GameEventBus.Unsubscribe<RaidResolvedEvent>(OnRaid);
            GameEventBus.Unsubscribe<RoundEndedEvent>(OnRoundEnded);
            GameEventBus.Unsubscribe<PhaseChangedEvent>(OnPhase);
            GameEventBus.Unsubscribe<RoundStartedEvent>(OnRoundStarted);
        }

        static string F(float v) => v.ToString("0.00", Inv);
        static string MapName => MapInfo.Instance != null ? MapInfo.Instance.id.ToString() : "Unknown";
        static string Difficulty => MatchStateController.Instance != null ? MatchStateController.Instance.difficulty.ToString() : "?";

        void OnRoundStarted(RoundStartedEvent e) { lostThisRound = 0; }

        void OnRaid(RaidResolvedEvent e)
        {
            var ms = MatchStateController.Instance;
            if (ms == null || !ms.IsPlaying && ms.Phase != MatchPhase.RoundResults) return;
            if (e.outcome == RaidOutcome.Lost) lostThisRound++;
            string row = string.Join(",", session, MapName, Difficulty, Playtest.Greybox ? "1" : "0", ms.Round.ToString(Inv), F(ms.Elapsed),
                e.raider != null ? e.raider.kind.ToString() : "?", e.variant.ToString(), e.room.ToString(), e.outcome.ToString(), e.method ?? "?",
                F(e.warnToResolved), F(e.raidToResolved), F(e.engaged), F(e.percent * 100f));
            LastRaidRow = row;
            RaidRows++;
            Append(ref raidPath, "_raids.csv", RaidHeader, row);
        }

        void OnRoundEnded(RoundEndedEvent e)
        {
            Flush();
            var ms = MatchStateController.Instance;
            var co = PestCoordinator.Instance;
            pendingShift = string.Join(",", session, MapName, Difficulty, Playtest.Greybox ? "1" : "0", e.round.ToString(Inv), (ms != null ? ms.TotalRounds : 1).ToString(Inv),
                F(e.percent * 100f), e.passed ? "1" : "0", MatchStateController.InspectionGrade(e.percent) ?? "-",
                (co != null ? co.RaidsStarted : 0).ToString(Inv), (co != null ? co.RaidsRepelled - co.RaidsHalfSaved : 0).ToString(Inv),
                (co != null ? co.RaidsHalfSaved : 0).ToString(Inv), lostThisRound.ToString(Inv));
            PendingAnswer = null;
        }

        /// <summary>"ANOTHER SHIFT?" answer from the results screen (Y / N or the buttons).</summary>
        public void Answer(bool wantMore)
        {
            if (pendingShift == null) return;
            PendingAnswer = wantMore;
            Flush();
        }

        void OnPhase(PhaseChangedEvent e)
        {
            if (e.phase != MatchPhase.RoundResults) Flush();   // left the results screen: record the shift (answered or not)
        }

        void Flush()
        {
            if (pendingShift == null) return;
            string row = pendingShift + "," + (PendingAnswer.HasValue ? (PendingAnswer.Value ? "yes" : "no") : "-");
            pendingShift = null;
            LastShiftRow = row;
            ShiftRows++;
            Append(ref shiftPath, "_shifts.csv", ShiftHeader, row);
        }

        void Append(ref string path, string suffix, string header, string row)
        {
            if (!Playtest.LogToDisk) return;
            try
            {
                if (path == null)
                {
                    Directory.CreateDirectory(Folder);
                    path = Path.Combine(Folder, "session_" + session + suffix);
                }
                if (!File.Exists(path)) File.WriteAllText(path, header + "\n", Encoding.UTF8);
                File.AppendAllText(path, row + "\n", Encoding.UTF8);
            }
            catch (Exception ex) { Debug.LogWarning("[60s] Playtest log failed: " + ex.Message); }
        }

        // ------------------------------------------------------------------ aggregation (used by the editor report)
        public static List<string[]> ReadAll(string suffix)
        {
            var rows = new List<string[]>();
            if (!Directory.Exists(Folder)) return rows;
            foreach (var f in Directory.GetFiles(Folder, "*" + suffix))
            {
                var lines = File.ReadAllLines(f);
                for (int i = 1; i < lines.Length; i++) if (lines[i].Length > 0) rows.Add(lines[i].Split(','));
            }
            return rows;
        }

        public static float Median(List<float> v)
        {
            if (v.Count == 0) return float.NaN;
            v.Sort();
            int n = v.Count;
            return n % 2 == 1 ? v[n / 2] : 0.5f * (v[n / 2 - 1] + v[n / 2]);
        }
    }
}
