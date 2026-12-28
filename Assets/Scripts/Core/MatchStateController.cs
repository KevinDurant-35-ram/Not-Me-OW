using System;
using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    public enum MatchPhase { MainMenu, Onboarding, Playing, RoundResults, CardDraft, ShiftResults, Paused, Tutorial }

    public interface IRoundResettable
    {
        /// <param name="fullRematch">true = brand-new shift (clear everything), false = next round of the same shift.</param>
        void ResetForRound(bool fullRematch);
    }

    [Serializable]
    public class ComedyStats
    {
        public int baskets, spins, frozen, timeouts, chandeliers, homeRuns, outtaHere, shakes, paintAssists, trickShots, zonesFinished, combos;
        public void Clear() { baskets = spins = frozen = timeouts = chandeliers = homeRuns = outtaHere = shakes = paintAssists = trickShots = zonesFinished = combos = 0; }
        public void Add(ComedyStats o)
        {
            baskets += o.baskets; spins += o.spins; frozen += o.frozen; timeouts += o.timeouts; chandeliers += o.chandeliers; homeRuns += o.homeRuns;
            outtaHere += o.outtaHere; shakes += o.shakes; paintAssists += o.paintAssists; trickShots += o.trickShots; zonesFinished += o.zonesFinished; combos += o.combos;
        }
        public int Disposals => baskets + spins + frozen + timeouts + chandeliers + homeRuns + outtaHere + shakes;
    }

    /// <summary>Who has been the Painter, and how they scored. In 1v3 online every friend takes a turn.</summary>
    [Serializable]
    public class PainterRotation
    {
        public List<string> players = new List<string> { "Player 1", "Cat Bot", "Bird Bot", "Mouse Bot" };
        public List<float> bestShiftAverage = new List<float> { 0, 0, 0, 0 };
        public int painterIndex;
        public string CurrentPainter => players[Mathf.Clamp(painterIndex, 0, players.Count - 1)];
        public void Record(float avg) { if (painterIndex < bestShiftAverage.Count) bestShiftAverage[painterIndex] = Mathf.Max(bestShiftAverage[painterIndex], avg); }
        public void AdvanceForOnline() { painterIndex = (painterIndex + 1) % players.Count; }
    }

    /// <summary>
    /// Authoritative match state: phase machine, round clock, global progress, modifier stack, draft, scores,
    /// awards and the registry of everything that resets. All mutations go through here so a netcode host can own it.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class MatchStateController : MonoBehaviour
    {
        public static MatchStateController Instance { get; private set; }
        public static GameBalanceConfig Balance => Instance != null && Instance.balance != null ? Instance.balance : GameBalanceConfig.Fallback;

        [Header("Data")]
        public GameBalanceConfig balance;
        public List<ModifierCardSO> cardPool = new List<ModifierCardSO>();
        public DifficultyPreset difficulty = DifficultyPreset.Chaotic;

        [Header("Wiring")]
        public PainterController painter;
        public Transform painterSpawn;
        public MonoBehaviour commandSourceBehaviour;   // IPainterCommandSource (LocalPainterInput by default)

        [Header("Runtime (read-only)")]
        public MatchModifierContext Modifiers = new MatchModifierContext();
        public PainterRotation rotation = new PainterRotation();
        public ComedyStats roundStats = new ComedyStats();
        public ComedyStats shiftStats = new ComedyStats();
        public List<float> roundPercents = new List<float>();
        public bool autoAdvanceResults = true;
        public bool suppressAutoStart;               // self-tests drive the flow manually

        public MatchPhase Phase { get; private set; } = MatchPhase.MainMenu;
        public int Round { get; private set; }
        public int TotalRounds { get; private set; } = 4;
        public float TimeRemaining { get; private set; }
        public float GlobalProgress { get; private set; }
        public float PhaseTimer => phaseTimer;
        public CardDraftController Draft { get; private set; }
        /// <summary>v7 between-shift upgrade tree (replaces the painter card draft).</summary>
        public UpgradeTreeController Upgrades { get; private set; }
        /// <summary>v7.5 room completion celebrations ("LIVING ROOM DONE!").</summary>
        public RoomCompletionTracker Rooms { get; private set; }
        /// <summary>D2 / D3 playtest logger (raid costs, shift results, "another shift?").</summary>
        public PlaytestTelemetry Telemetry { get; private set; }
        public float InTheZoneUntil { get; private set; }
        public bool InTheZone => Time.time < InTheZoneUntil;
        public bool IsPlaying => Phase == MatchPhase.Playing;
        public bool IsLive => Phase == MatchPhase.Playing || Phase == MatchPhase.Tutorial;
        public float Elapsed => Duration - TimeRemaining;
        /// <summary>Length of the round being played; Balance.roundDuration unless SetDuration has said otherwise.</summary>
        public float Duration { get; private set; } = 60f;
        /// <summary>This round lasts so long, counted from now.</summary>
        public void SetDuration(float seconds) { Duration = TimeRemaining = Mathf.Max(0.01f, seconds); }
        public bool FinalStretch => IsPlaying && TimeRemaining <= 15f;
        public float LastResetDurationMs { get; private set; }

        public IPainterCommandSource Input => commandSourceBehaviour as IPainterCommandSource;

        readonly List<RenovationZone> zones = new List<RenovationZone>();
        readonly List<PestBaseAI> pests = new List<PestBaseAI>();
        readonly List<IRoundResettable> resettables = new List<IRoundResettable>();
        readonly List<float> recentDisposals = new List<float>(8);
        public IReadOnlyList<RenovationZone> Zones => zones;
        public IReadOnlyList<PestBaseAI> Pests => pests;

        MatchPhase phaseBeforePause;
        float phaseTimer;
        static readonly string[] Weekdays = { "MONDAY", "TUESDAY", "WEDNESDAY", "THURSDAY", "FRIDAY" };
        public static string DayName(int round) => Weekdays[Mathf.Clamp(round - 1, 0, Weekdays.Length - 1)];

        void Awake()
        {
            Instance = this;
            Application.runInBackground = true; // party game: keep simulating while streaming / alt-tabbed
            if (balance == null) balance = GameBalanceConfig.Fallback;
            if (cardPool == null || cardPool.Count == 0) cardPool = ModifierCardSO.CreateRuntimeDefaults();
            Draft = new CardDraftController(Environment.TickCount);
            Upgrades = SfUtil.GetOrAdd<UpgradeTreeController>(gameObject);
            Rooms = SfUtil.GetOrAdd<RoomCompletionTracker>(gameObject);
            Telemetry = SfUtil.GetOrAdd<PlaytestTelemetry>(gameObject);
            Playtest.Load();
            if (commandSourceBehaviour == null) commandSourceBehaviour = GetComponent<LocalPainterInput>() ?? gameObject.AddComponent<LocalPainterInput>();
            var sm = SettingsManager.Instance;
            if (sm != null) difficulty = sm.difficulty;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            if (!suppressAutoStart) GoToMainMenu();
        }

        // ------------------------------------------------------------------ registry
        public void RegisterZone(RenovationZone z) { if (!zones.Contains(z)) zones.Add(z); RegisterResettable(z); }
        public void UnregisterZone(RenovationZone z) { zones.Remove(z); UnregisterResettable(z); }
        public void RegisterPest(PestBaseAI p) { if (!pests.Contains(p)) pests.Add(p); }
        public void UnregisterPest(PestBaseAI p) { pests.Remove(p); }
        public void RegisterResettable(IRoundResettable r) { if (r != null && !resettables.Contains(r)) resettables.Add(r); }
        public void UnregisterResettable(IRoundResettable r) { resettables.Remove(r); }

        // ------------------------------------------------------------------ flow
        void SetPhase(MatchPhase p)
        {
            Phase = p;
            bool lockCursor = p == MatchPhase.Playing || p == MatchPhase.Tutorial;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
            if (p != MatchPhase.Paused) Time.timeScale = 1f;
            if (painter != null)
            {
                painter.ControlsEnabled = p == MatchPhase.Playing || p == MatchPhase.Tutorial;
                painter.MenuOrbit = p == MatchPhase.MainMenu;
            }
            GameEventBus.Publish(new PhaseChangedEvent { phase = p });
        }

        public void GoToMainMenu()
        {
            ResetWorld(true);
            Modifiers.Clear();
            Round = 0;
            TimeRemaining = Duration = Balance.roundDuration;
            SetPhase(MatchPhase.MainMenu);
        }

        /// <summary>rounds = 4 for the full "workweek" shift, 1 for Quick Round.</summary>
        public void StartMatch(int rounds, bool skipOnboarding)
        {
            TotalRounds = Mathf.Max(1, rounds);
            Round = 0;
            Modifiers.Clear();
            shiftStats.Clear();
            roundPercents.Clear();
            recentDisposals.Clear();
            if (skipOnboarding) BeginNextRound(true);
            else
            {
                ResetWorld(true);
                phaseTimer = OnboardingAutoStart;
                SetPhase(MatchPhase.Onboarding);
            }
        }

        public const float OnboardingAutoStart = 15f;
        public void SkipOnboarding() { if (Phase == MatchPhase.Onboarding) BeginNextRound(true); }

        /// <summary>Guided interactive training: no clock, scripted pests, step-by-step objectives (TutorialController).</summary>
        public void StartTutorial()
        {
            TotalRounds = 1;
            Round = 0;
            Modifiers.Clear();
            roundStats.Clear();
            recentDisposals.Clear();
            ResetWorld(true);
            Upgrades?.GrantTrainingKit();
            TimeRemaining = Balance.roundDuration;
            SetPhase(MatchPhase.Tutorial);
        }

        public const string TutorialDoneKey = "60sOfFun.TutorialDone";
        public static bool TutorialCompleted
        {
            get => PlayerPrefs.GetInt(TutorialDoneKey, 0) == 1;
            set { PlayerPrefs.SetInt(TutorialDoneKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        void BeginNextRound(bool fullReset)
        {
            Round++;
            ResetWorld(fullReset);
            roundStats.Clear();
            InTheZoneUntil = 0f;
            TimeRemaining = Duration = Balance.roundDuration;
            RecomputeProgress();
            SetPhase(MatchPhase.Playing);
            GameEventBus.Publish(new RoundStartedEvent { round = Round, total = TotalRounds });
            GameEventBus.Banner(TotalRounds > 1 ? "SHIFT " + Round + ": " + DayName(Round) : "QUICK ROUND!", new Color(1f, 0.83f, 0.36f), 1.2f);
        }

        void ResetWorld(bool full)
        {
            float t0 = Time.realtimeSinceStartup;
            for (int i = resettables.Count - 1; i >= 0; i--)
            {
                var r = resettables[i];
                if (r == null || (r is UnityEngine.Object o && o == null)) { resettables.RemoveAt(i); continue; }
                try { r.ResetForRound(full); } catch (Exception e) { Debug.LogException(e); }
            }
            if (painter != null && painterSpawn != null) painter.Teleport(painterSpawn.position, painterSpawn.eulerAngles.y);
            RecomputeProgress();
            LastResetDurationMs = (Time.realtimeSinceStartup - t0) * 1000f;
        }

        /// <summary>Test / replay hook: jump the round clock (e.g. to 0:35 for the Blow-the-Fuse trigger).</summary>
        public void DebugSetTimeRemaining(float t) { if (Phase == MatchPhase.Playing) TimeRemaining = Mathf.Max(0.01f, t); }

        public void EndRoundNow()
        {
            if (Phase != MatchPhase.Playing) return;
            TimeRemaining = 0f;
            EndRound();
        }

        void EndRound()
        {
            RecomputeProgress();
            float pct = GlobalProgress;
            bool passed = pct >= Balance.passThreshold - 0.0001f;
            roundPercents.Add(pct);
            shiftStats.Add(roundStats);
            phaseTimer = Balance.roundResultsSeconds;
            SetPhase(MatchPhase.RoundResults);
            GameEventBus.Publish(new RoundEndedEvent { round = Round, percent = pct, passed = passed });
        }

        public void ContinueFromResults()
        {
            if (Phase != MatchPhase.RoundResults) return;
            if (Round < TotalRounds) StartDraft();
            else EndShift();
        }

        void StartDraft()
        {
            Draft.Begin(cardPool, Modifiers, Balance.draftSeconds, Upgrades);
            SetPhase(MatchPhase.CardDraft);
            GameEventBus.Publish(new DraftStartedEvent { draft = Draft, nextRound = Round + 1 });
        }

        public void PickDraftCard(int index) { if (Phase == MatchPhase.CardDraft) Draft.Pick(index); }
        /// <summary>v7 upgrade tree: choose a node (can be changed until NEXT SHIFT).</summary>
        public void PickUpgrade(UpgradeNodeSO n) { if (Phase == MatchPhase.CardDraft) Draft.PickUpgrade(n); }
        /// <summary>v7 NEXT SHIFT -> button / Space.</summary>
        public void ConfirmDraft() { if (Phase == MatchPhase.CardDraft && Draft.HasPick) CompleteDraft(); }

        public void FinishDraftNow()
        {
            if (Phase != MatchPhase.CardDraft) return;
            if (!Draft.HasPick) Draft.Pick(0);
            CompleteDraft();
        }

        void CompleteDraft()
        {
            Draft.Active = false;
            if (Draft.TreeMode) { if (Draft.pickedUpgrade != null) Upgrades.Unlock(Draft.pickedUpgrade.id); }
            else Modifiers.Add(Draft.picked);
            Modifiers.Add(Draft.pestCard);
            GameEventBus.Publish(new CardDraftedEvent { painterCard = Draft.picked, pestCard = Draft.pestCard, upgrade = Draft.pickedUpgrade });
            BeginNextRound(false);
        }

        void EndShift()
        {
            float avg = 0f;
            foreach (var p in roundPercents) avg += p;
            avg = roundPercents.Count > 0 ? avg / roundPercents.Count : 0f;
            rotation.Record(avg);
            SetPhase(MatchPhase.ShiftResults);
            GameEventBus.Publish(new ShiftEndedEvent { average = avg, passed = avg >= Balance.passThreshold });
        }

        /// <summary>Instant [R] rematch: same length shift, fresh everything (&lt;0.4s).</summary>
        public void Rematch() => StartMatch(TotalRounds, true);

        public void TogglePause()
        {
            if (Phase == MatchPhase.Playing)
            {
                phaseBeforePause = Phase;
                SetPhase(MatchPhase.Paused);
                Time.timeScale = 0f;
            }
            else if (Phase == MatchPhase.Paused)
            {
                Time.timeScale = 1f;
                SetPhase(phaseBeforePause);
            }
        }

        // ------------------------------------------------------------------ tick
        void Update()
        {
            var cmd = Input != null ? Input.Read() : default;
            switch (Phase)
            {
                case MatchPhase.MainMenu:
                    break;
                case MatchPhase.Onboarding:
                    phaseTimer -= Time.unscaledDeltaTime;
                    if (phaseTimer <= 0f || (OnboardingAutoStart - phaseTimer > 0.6f && (cmd.continuePressed || cmd.primaryPressed))) BeginNextRound(true);
                    break;
                case MatchPhase.Playing:
                    TimeRemaining -= Time.deltaTime;
                    RecomputeProgress();
                    if (cmd.pausePressed) TogglePause();
                    else if (TimeRemaining <= 0f) { TimeRemaining = 0f; EndRound(); }
                    break;
                case MatchPhase.Paused:
                    if (cmd.pausePressed) TogglePause();
                    break;
                case MatchPhase.Tutorial:
                    RecomputeProgress();
                    if (cmd.pausePressed) GoToMainMenu();
                    break;
                case MatchPhase.RoundResults:
                    phaseTimer -= Time.unscaledDeltaTime;
                    if (cmd.rematchPressed) Rematch();
                    else if (cmd.continuePressed || (autoAdvanceResults && phaseTimer <= 0f)) ContinueFromResults();
                    break;
                case MatchPhase.CardDraft:
                    if (cmd.draftPick > 0) Draft.Pick(cmd.draftPick - 1);
                    if (Draft.TreeMode && cmd.continuePressed && Draft.HasPick) { CompleteDraft(); break; }
                    if (Draft.Tick(Time.unscaledDeltaTime)) CompleteDraft();
                    break;
                case MatchPhase.ShiftResults:
                    if (cmd.rematchPressed) Rematch();
                    break;
            }
        }

        /// <summary>Sum of zone weights (m²): converts a zone-local change into a global-progress delta.</summary>
        public float TotalWeight { get; private set; } = 1f;

        public void RecomputeProgress()
        {
            if (zones.Count == 0) { GlobalProgress = 0f; return; }
            float s = 0f, w = 0f;
            for (int i = 0; i < zones.Count; i++) { float zw = Mathf.Max(0.01f, zones[i].weight); s += zones[i].BarValue * zw; w += zw; }
            GlobalProgress = s / w;   // area-weighted: a whole wall counts more than a narrow strip
            TotalWeight = w;
        }

        // ------------------------------------------------------------------ scoring hooks
        public void RecordDisposal(PestBaseAI pest, DisposalMethod method, string label, float ko, bool trickShot)
        {
            switch (method)
            {
                case DisposalMethod.LaundryBasket: roundStats.baskets++; break;
                case DisposalMethod.WashingMachine: roundStats.spins++; break;
                case DisposalMethod.Fridge: roundStats.frozen++; break;
                case DisposalMethod.Closet: roundStats.timeouts++; break;
                case DisposalMethod.Chandelier: roundStats.chandeliers++; break;
                case DisposalMethod.FrontDoorPunt: roundStats.homeRuns++; break;
                case DisposalMethod.WindowYeet: roundStats.outtaHere++; break;
                case DisposalMethod.ScruffShake: roundStats.shakes++; break;
            }
            if (trickShot) roundStats.trickShots++;
            if (IsFullFinisher(method) && painter != null)
            {
                // v7 / v7.5: every FULL finisher (dunk, front-door punt, window yeet) is a hustle reward (Mega-Squash adds
                // more when the pest was bonked first). The vertical shake and a plain boot kick are not.
                float mul = Balance.dunkBoostMultiplier + (UpgradeTreeController.MegaSquash && pest != null && pest.TimesBonked > 0 ? Balance.megaSquashBoostBonus : 0f);
                painter.GrantSpeedBoost(Balance.dunkBoostSeconds, mul);
            }
            Vector3 pos = pest != null ? pest.transform.position : Vector3.zero;
            GameEventBus.Publish(new PestDisposedEvent { pest = pest, method = method, label = label, ko = ko, position = pos, trickShot = trickShot });
            GameEventBus.Banner(trickShot ? "TRICK SHOT! " + label : label, new Color(1f, 0.95f, 0.85f), trickShot ? 1.25f : 1.1f);
            if (method != DisposalMethod.BootKick && method != DisposalMethod.CatShake)
            {
                FeelDirector.HitStop(trickShot ? 0.12f : 0.08f);   // v7 choreographies own their own impact beats
                FeelDirector.Punch(new Vector2(1.6f, 0f), 4f, 0.15f);
            }
            FeelDirector.Popup(pos + Vector3.up * 0.9f, "KO " + Mathf.RoundToInt(ko) + "s", new Color(1f, 0.85f, 0.4f), 1.1f);

            float now = Time.time;
            recentDisposals.Add(now);
            for (int i = recentDisposals.Count - 1; i >= 0; i--) if (now - recentDisposals[i] > Balance.comboWindowSeconds) recentDisposals.RemoveAt(i);
            if (recentDisposals.Count >= 2)
            {
                roundStats.combos++;
                string combo = recentDisposals.Count >= 3 ? "PEST CONTROL!" : "DOUBLE WHAMMY!";
                InTheZoneUntil = now + Balance.inTheZoneSeconds;
                GameEventBus.Publish(new ComboEvent { count = recentDisposals.Count, label = combo });
                GameEventBus.Banner(combo + "  IN THE ZONE +25%", new Color(1f, 0.42f, 0.38f), 1.35f);
            }
        }

        /// <summary>v7.5: appliance dunks, HOME RUN punts and OUTTA HERE yeets end a raid with 100% of its damage undone.</summary>
        public static bool IsFullFinisher(DisposalMethod m) => m <= DisposalMethod.WindowYeet;

        /// <summary>v7.5 inspection rank (null below the pass line): B 75-89%, A 90-99%, S 100%.</summary>
        public static string InspectionGrade(float pct)
        {
            if (pct >= 0.995f) return "GRADE S · MIRACLE FINISH";
            if (pct >= 0.895f) return "GRADE A · PRO PAINTER";
            if (pct >= Balance.passThreshold - 0.0001f) return "GRADE B · PASSED";
            return null;
        }

        public void RecordZoneFinished(RenovationZone z) { roundStats.zonesFinished++; }
        public void RecordPaintAssist() { roundStats.paintAssists++; }

        public float RenovationSpeedMultiplier()
        {
            float m = Modifiers.RenovationSpeedMultiplier;
            if (InTheZone) m *= 1f + Balance.inTheZoneBonus;
            if (SupplyStack.Instance != null && SupplyStack.Instance.Chewed) m *= Balance.supplyChewSpeedMultiplier;
            return m;
        }

        public Vector3 DifficultyScales => Balance.Difficulty(difficulty);
    }
}
