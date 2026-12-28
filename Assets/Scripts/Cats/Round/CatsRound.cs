using System;
using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun.Cats
{
    public enum CatsPhase { Join, Countdown, Playing, Finale, Results, Evening, Story }

    /// <summary>What one cat did this shift.</summary>
    public class CatTally { public float damage, jail; public int caught, rescued, framed, gags, escapes, fooled, stole; }

    /// <summary>Owner of the mode: joining, countdown, the shift (clock and zones stay in MatchStateController), finale, results, pause.</summary>
    [DefaultExecutionOrder(-50)]
    public class CatsRound : MonoBehaviour
    {
        public static CatsRound Instance { get; private set; }
        public CatsConfig config;
        public PlayerCat[] allCats;
        public CatCamera[] cameras;
        public PainterBrain painter;
        public ToyFuse fuse;
        public CatsFinale finale;

        /// <summary>Cats that take part right now.</summary>
        public PlayerCat[] cats { get; private set; } = Array.Empty<PlayerCat>();
        public CatsPhase Phase { get; private set; } = CatsPhase.Join;
        public readonly List<ICatInput> inputs = new List<ICatInput>();
        public float PhaseTime { get; private set; }
        public int Shift { get; private set; }
        public int CatWins { get; private set; }
        public bool CatsWon { get; private set; }
        public float FinalPercent { get; private set; }
        public CatTally[] tally = { new CatTally(), new CatTally() };
        public PrankList Pranks { get; private set; }
        public bool Paused => MS != null && MS.Phase == MatchPhase.Paused;
        public string PauseReason { get; private set; }
        public bool Solo => inputs.Count < 2;
        /// <summary>Editor tests feed their own inputs and skip the show.</summary>
        public bool Headless;
        /// <summary>A practice shift: same flat, same rules, the clock stands still (Coach/CatsLesson runs it).</summary>
        public bool Training { get; private set; }

        public event Action<CatsPhase> PhaseChanged;
        MatchStateController MS => MatchStateController.Instance;
        readonly Dictionary<Type, PlayerCat> lastUser = new Dictionary<Type, PlayerCat>();

        void Awake()
        {
            Instance = this;
            FeelDirector.HitStopEnabled = false;          // the old director freezes the whole game whenever a wall is finished
            Playtest.LogToDisk = false;
            Pranks = new PrankList();
            cats = allCats;
        }

        void OnEnable() { GameEventBus.Subscribe<RoundEndedEvent>(OnEnded); CatsBus.Did += OnDid; }
        void OnDisable() { GameEventBus.Unsubscribe<RoundEndedEvent>(OnEnded); CatsBus.Did -= OnDid; }
        void OnDestroy() { if (Instance == this) Instance = null; FeelDirector.HitStopEnabled = true; }

        void Start() { MS.autoAdvanceResults = false; Layout(); ToJoin(); }

        public void NoteToy(CatToy t, PlayerCat c) => lastUser[t.GetType()] = c;
        public PlayerCat LastToyUser(Type t) => lastUser.TryGetValue(t, out var c) ? c : cats.Length > 0 ? cats[0] : null;
        public PlayerCat FriendOf(PlayerCat c) { foreach (var o in cats) if (o != c) return o; return null; }

        /// <summary>A cutscene or the last screen has the picture (Story).</summary>
        public void StoryPhase() { Training = false; Set(CatsPhase.Story); }
        /// <summary>The evening has been told: on to the results.</summary>
        public void StoryDone() => Set(CatsPhase.Results);
        void Set(CatsPhase p) { Phase = p; PhaseTime = 0f; PhaseChanged?.Invoke(p); }

        // ------------------------------------------------------------------ join
        public void ToJoin()
        {
            Story.Instance?.Abort(); inputs.Clear(); broughtByMenu = false; Training = false;
            CatsHouse.Instance?.EndEvening(); finale.End();
            foreach (var c in allCats) { c.gameObject.SetActive(true); c.Input = null; }
            cats = allCats;
            MS.GoToMainMenu();
            Layout();
            foreach (var c in cameras) { c.Showcase = true; c.gameObject.SetActive(true); }
            Set(CatsPhase.Join);
        }

        public void Join(ICatInput i)
        {
            if (inputs.Count >= 2) return;
            allCats[inputs.Count].Input = i;
            var c = allCats[inputs.Count];
            inputs.Add(i); finale.Spare(inputs.Count == 1);            // alone means full screen in a moment
            c.Clips.Play(c.Own("Victory"), 0.1f, 1f, true); c.Face.Shout(0.6f);
            AudioManager.Play(Sfx.CatYowl, c.transform.position, 1f, c.slot == 0 ? 1.1f : 0.92f, true);
            AudioManager.Play(Sfx.UiConfirm);
        }

        public void Layout()
        {
            bool solo = Phase != CatsPhase.Join && inputs.Count == 1;
            for (int i = 0; i < cameras.Length; i++)
                cameras[i].GetComponent<Camera>().rect = solo ? new Rect(0f, 0f, 1f, 1f) : new Rect(i * 0.5f + (i == 1 ? 0.0012f : 0f), 0f, 0.4988f, 1f);
        }

        public void Begin(bool training = false)
        {
            if (inputs.Count == 0) return; if (Story.Instance != null && Story.Instance.Before(training)) return;      // something has to be told first; it calls Begin again
            Training = training;
            CatsHouse.Instance?.EndEvening(); finale.End();
            cats = inputs.Count == 1 ? new[] { allCats[0] } : allCats;
            allCats[1].gameObject.SetActive(inputs.Count > 1);
            cameras[1].gameObject.SetActive(inputs.Count > 1);
            PickCleanZones();
            if (training || Coach.CatsGuide.Due) Coach.CatsLesson.Prepare(cats[0]);
            MS.GoToMainMenu();                              // fresh flat behind the countdown
            foreach (var c in cameras) { c.Showcase = false; c.Snap(); }
            foreach (var c in cats) c.Clips.Play("Idle", 0.1f);
            if (!training) Shift++;
            tally = new[] { new CatTally(), new CatTally() };
            lastUser.Clear();
            Pranks.Roll(training ? 0 : config.pranksPerShift, inputs.Count > 1);
            if (training) { MS.StartMatch(1, true); Set(CatsPhase.Playing); }
            else Set(CatsPhase.Countdown);
            Layout();
        }

        /// <summary>Every shift starts with other rooms already renovated, so there is something to ruin at once.</summary>
        void PickCleanZones()
        {
            var z = new List<RenovationZone>(RenovationZone.All);
            foreach (var x in z) x.startsClean = false;
            // one near the cats' entrance for a quick first prank, the rest anywhere
            var near = z.Find(x => x.zoneId.StartsWith("Living"));
            int n = Mathf.Min(config.startCleanZones, z.Count);
            if (near != null && n > 0) { near.startsClean = true; z.Remove(near); n--; }
            for (; n > 0 && z.Count > 0; n--) { int i = UnityEngine.Random.Range(0, z.Count); z[i].startsClean = true; z.RemoveAt(i); }
        }

        public const float CountdownSeconds = 3.2f;

        // ------------------------------------------------------------------ flow
        void Update()
        {
            float dt = Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            PhaseTime += dt;
            switch (Phase)
            {
                case CatsPhase.Join:
                    if (Headless) break;
                    if (Menu.CatsMenuFlow.Busy) { PhaseTime = 0f; break; }          // the curtain is still down
                    if (Menu.CatsMenuFlow.First != null)
                    {
                        var f = Menu.CatsMenuFlow.First; Menu.CatsMenuFlow.First = null;
                        if (inputs.Count == 0 && f.Connected) { Join(f); broughtByMenu = true; PhaseTime = 0f; break; }
                    }
                    if (BackPressed()) { if (inputs.Count > 1 || inputs.Count == 1 && !broughtByMenu) ToJoin(); else Menu.CatsMenuFlow.ToMenu(); break; }
                    if (inputs.Count < 2) { var i = CatDevices.PollJoin(inputs); if (i != null) { Join(i); PhaseTime = 0f; break; } }
                    if (PhaseTime > 0.4f && Any(c => c.confirm)) Begin(!Coach.CatsGuide.Use && !Coach.CatsLesson.Seen);
                    else if (PhaseTime > 0.4f && Any(c => c.innocent)) { if (Coach.CatsGuide.Use) { Coach.CatsGuide.Again(); Begin(); } else Begin(true); }
                    break;
                case CatsPhase.Countdown:
                    if (PhaseTime >= CountdownSeconds || Headless) { MS.StartMatch(1, true); CatsHouse.Instance?.StartClock(); Set(CatsPhase.Playing); }
                    break;
                case CatsPhase.Playing:
                    if (!Paused) foreach (var c in cats) if (c.Jailed || c.Held) tally[c.slot].jail += Time.deltaTime;
                    if (!Headless) TickPause();
                    break;
                case CatsPhase.Finale:
                    if (finale.Done) { var h = CatsHouse.Instance; if (h != null && h.EveningDue) { if (Story.On) Story.Instance.Evening(h.Brought.Value, h.Stole, h.Finished, StoryDone); else { Set(CatsPhase.Evening); h.BeginEvening(); } } else Set(CatsPhase.Results); }
                    else if (PhaseTime > 1.5f && !Headless && Any(c => c.confirm)) finale.Skip();
                    break;
                case CatsPhase.Evening:
                    if (CatsHouse.Instance.EveningOver) Set(CatsPhase.Results);
                    else if (PhaseTime > 1.2f && Any(c => c.confirm)) CatsHouse.Instance.SkipEvening();
                    break;
                case CatsPhase.Results:
                    if (Headless || PhaseTime < 0.8f) break;
                    if (Any(c => c.confirm)) Begin();
                    else if (Any(c => c.meow)) ToJoin();
                    break;
            }
        }

        /// <summary>The only player here came in by pressing "Play": one step back is the menu, not an empty join screen.</summary>
        bool broughtByMenu;

        static bool EscPressed() { var k = UnityEngine.InputSystem.Keyboard.current; return k != null && k.escapeKey.wasPressedThisFrame; }

        static bool BackPressed()
        {
            if (EscPressed()) return true;
            foreach (var p in UnityEngine.InputSystem.Gamepad.all) if (p.buttonEast.wasPressedThisFrame) return true;
            return false;
        }

        bool Any(Func<CatCommands, bool> f) { foreach (var i in inputs) if (f(i.Read())) return true; return false; }

        void TickPause()
        {
            foreach (var i in inputs)
                if (!i.Connected && !Paused) { PauseReason = "Геймпад отключился"; MS.TogglePause(); return; }
            if (!Paused)
            {
                if (Any(c => c.pause) || Training && EscPressed()) { PauseReason = null; MS.TogglePause(); }
                return;
            }
            // the rest is up to the pause menu (Menu/CatsPause)
        }

        public bool AllConnected { get { foreach (var i in inputs) if (!i.Connected) return false; return true; } }
        public void Resume() { if (Paused && AllConnected) MS.TogglePause(); }
        /// <summary>The same shift from the start; in the lesson: straight to a real one.</summary>
        public void Restart() { if (!Paused || !AllConnected) return; MS.TogglePause(); if (Training) Coach.CatsLesson.Seen = true; else Shift--; Begin(); }
        public void Leave() { if (!Paused) return; MS.TogglePause(); ToJoin(); }
        public void LeaveToMenu() { if (!Paused) return; MS.TogglePause(); ToJoin(); Menu.CatsMenuFlow.ToMenu(); }

        void OnDid(Feat f, PlayerCat c, float n)
        {
            if (c == null || c.slot > 1 || Phase != CatsPhase.Playing) return;
            var t = tally[c.slot];
            switch (f)
            {
                case Feat.Damage: t.damage += n; break;
                case Feat.Caught: t.caught++; break;
                case Feat.Rescued: t.rescued++; break;
                case Feat.Framed: t.framed++; break;
                case Feat.Glued: case Feat.Slipped: case Feat.Bucketed: case Feat.Bonked: t.gags++; if (!Mischief.On) c.Zoom(); break;
                case Feat.Charmed: case Feat.Rang: case Feat.Pinked: case Feat.Tracked: case Feat.Snapped: case Feat.Smashed: case Feat.Called: case Feat.Blown: case Feat.Rolled: case Feat.Nerved: case Feat.Rode: case Feat.Parried: case Feat.Tripped: t.gags++; break;
                case Feat.Escaped: t.escapes++; break;
                case Feat.Fooled: t.fooled++; break;
                case Feat.Stole: t.stole++; break;
            }
            Pranks.On(f, n);
        }

        void OnEnded(RoundEndedEvent e)
        {
            if (Phase != CatsPhase.Playing) return;
            FinalPercent = e.percent; CatsWon = !e.passed;
            if (CatsWon) CatWins++;
            Pranks.Finish(tally); CatsHouse.Instance?.Settle(CatsWon);
            Set(CatsPhase.Finale);
            finale.Begin(CatsWon, e.percent);
        }

        /// <summary>One honest title per cat for the results screen.</summary>
        public string Title(int slot)
        {
            var t = tally[slot]; var o = tally[1 - slot];
            if (t.rescued >= 2) return "Служба спасения";
            if (t.framed >= 1) return "Лучший друг (нет)";
            if (t.caught >= 3) return "Постоянный клиент стиралки";
            if (t.gags >= 2) return "Мастер подстав";
            if (t.fooled >= 2) return "Сама невинность";
            if (t.escapes >= 3) return "Неуловимый";
            if (t.stole >= 1) return "Похититель валиков";
            if (t.damage > o.damage && t.damage > 10f) return "Главный по обоям";
            return t.caught == 0 ? "Чистые лапы" : "Группа поддержки";
        }
    }
}
