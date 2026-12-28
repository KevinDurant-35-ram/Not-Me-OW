using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    public enum RaidVariant { Normal, Duo, Sneak, Turbo, Frenzy }

    /// <summary>
    /// CHAOS DIRECTOR (v6, v7.5 loop grammar): fast-paced but readable, and different every round.
    ///   v7.5 STOP vs CASH-IN: control tools (spray, mallet, horn, traps, glue, a boot kick that lands) only PAUSE a raid -
    ///   its damage stays "held hostage". Finishers (appliance, front door, open window, boot trick shots) end the raid and
    ///   undo 100% of it (+ breather); the vertical shake ends it but only gives 50% back (ResolveRaidOf).
    ///   Every raid is still telegraphed ("CAT RAID → KITCHEN!") and still repellable (dunk / punt / yeet / shake the raider
    ///   => its damage is UNDONE). What changed is the PACING, which now escalates through the shift:
    ///     0-22s   WARM-UP   one raid at a time, ~11s apart
    ///     22-42s  RUSH      up to TWO raids overlap, the gap shrinks toward ~6s
    ///     last 18s FINAL RUSH  banner + up to all THREE pests, FRENZY raids
    ///   Raid VARIANTS keep rounds fresh: DOUBLE TROUBLE (two pests, two rooms), SNEAK ATTACK (1s warning, room hidden),
    ///   TURBO (+35% speed, shorter), FRENZY (everyone, final rush only). Variants come from a shuffled deck so the same
    ///   one never repeats back-to-back.
    ///   FAIRNESS (rubber band): if you are behind the 75% curve the gaps grow and fewer raids overlap; if you are well
    ///   ahead the pests get bolder. Repelling a raid buys a short breather.
    /// Still implements IPestCommandSource, so online friends can replace it with zero gameplay rewrite.
    /// </summary>
    public class PestCoordinator : MonoBehaviour, IPestCommandSource, IRoundResettable
    {
        public enum Play { BaitAndFlank, EconomyChoke, SpreadOut, AllOutRaid }

        public class Raid
        {
            public PestBaseAI pest;
            public RaidState state;
            public RenovationZone zone;
            public RoomId room;
            public RaidVariant variant;
            public bool targetsSupplies;
            public readonly Dictionary<RenovationZone, float> damage = new Dictionary<RenovationZone, float>();
            public float warn, left;
            /// <summary>v7.5: full warning / raid lengths (the pip timer rings read left / duration).</summary>
            public float warnMax = 1f, duration = 1f;
            /// <summary>D2 timestamps (Time.time): telegraph, raid start, first time the raider was stopped (-1 = never).</summary>
            public float warnAt, raidAt = -1f, controlledAt = -1f;
            /// <summary>v7.5: the raid clock is frozen because the raider is incapacitated (stunned / stuck / clamped / dizzy / held).</summary>
            public bool Paused => state == RaidState.Raid && pest != null && pest.State != PestState.Active && pest.State != PestState.Skidding;
            /// <summary>Damage this raid has stolen so far, as a fraction of the whole flat (area-weighted).</summary>
            public float StolenFraction(float totalWeight)
            {
                float s = 0f;
                foreach (var kv in damage) if (kv.Key != null) s += kv.Value * Mathf.Max(0.01f, kv.Key.weight);
                return totalWeight > 0f ? s / totalWeight : 0f;
            }
        }

        /// <summary>v7.5 core-loop grammar: finishers undo 100% of the raid's damage, the vertical shake only 50%.</summary>
        public const float FullRestore = 1f, HalfRestore = 0.5f;
        public RaidOutcome LastOutcome { get; private set; }
        /// <summary>Apartment progress (0..1) the last resolved raid gave back (Full / Half) or kept (Lost).</summary>
        public float LastOutcomePercent { get; private set; }
        public int RaidsHalfSaved { get; private set; }

        public static PestCoordinator Instance { get; private set; }
        public Play CurrentPlay { get; private set; } = Play.SpreadOut;
        public RoomId PainterRoom { get; private set; } = RoomId.Hallway;
        public int PlaysCalled { get; private set; }
        public bool BlackoutFired { get; private set; }

        readonly List<Raid> raids = new List<Raid>();
        public IReadOnlyList<Raid> ActiveRaids => raids;

        /// <summary>Primary raid for single-raid UI / tests: an active raid first, else a warning.</summary>
        public Raid Primary
        {
            get
            {
                foreach (var r in raids) if (r.state == RaidState.Raid) return r;
                return raids.Count > 0 ? raids[0] : null;
            }
        }
        public RaidState State => Primary != null ? Primary.state : RaidState.Calm;
        public PestBaseAI Raider => Primary?.pest;
        public RenovationZone RaidZone => Primary?.zone;
        public RoomId RaidRoom => Primary != null ? Primary.room : lastRoom;
        public float RaidTimeLeft => Primary != null ? Primary.left : 0f;
        public float WarningLeft => Primary != null ? Primary.warn : 0f;
        public RaidVariant CurrentVariant => Primary != null ? Primary.variant : RaidVariant.Normal;
        public float TimeToNextRaid { get; private set; }
        public int RaidsStarted { get; private set; }
        public int RaidsRepelled { get; private set; }
        public bool FinalRush { get; private set; }
        /// <summary>0..1 how hard the director is pushing right now (UI / music can read it).</summary>
        public float Intensity { get; private set; }
        /// <summary>Pest that will raid next (shown in the HUD during the calm).</summary>
        public PestBaseAI NextRaider { get; private set; }

        RoomId lastRoom = RoomId.Living;
        RaidVariant lastVariant = RaidVariant.Normal;
        readonly List<RaidVariant> deck = new List<RaidVariant>();
        readonly Dictionary<PestBaseAI, PestIntent> intents = new Dictionary<PestBaseAI, PestIntent>();
        readonly Dictionary<PestBaseAI, float> intentTime = new Dictionary<PestBaseAI, float>();
        readonly List<PestKind> bag = new List<PestKind>();
        readonly Dictionary<PestBaseAI, float> strollUntil = new Dictionary<PestBaseAI, float>();
        readonly Dictionary<PestBaseAI, Vector3> strollTarget = new Dictionary<PestBaseAI, Vector3>();

        MatchStateController MS => MatchStateController.Instance;
        GameBalanceConfig B => MatchStateController.Balance;
        float DifficultyScale => MS != null ? MS.DifficultyScales.z / 7.5f : 1f;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnEnable() { GameEventBus.Subscribe<PestDisposedEvent>(OnDisposed); }
        void OnDisable() { GameEventBus.Unsubscribe<PestDisposedEvent>(OnDisposed); }

        // D2: remember how each pest was last disposed of, so a resolved raid knows its method
        readonly Dictionary<PestBaseAI, KeyValuePair<string, float>> lastDisposal = new Dictionary<PestBaseAI, KeyValuePair<string, float>>();
        void OnDisposed(PestDisposedEvent e) { if (e.pest != null) lastDisposal[e.pest] = new KeyValuePair<string, float>(e.method.ToString(), Time.time); }

        string MethodOf(PestBaseAI p)
        {
            if (p != null && lastDisposal.TryGetValue(p, out var m) && Time.time - m.Value < 1.5f) return m.Key;
            return "Scripted";
        }

        RaidResolvedEvent Resolved(Raid r, RaidOutcome o, float pct, string method)
        {
            float now = Time.time;
            return new RaidResolvedEvent
            {
                raider = r.pest, room = r.room, outcome = o, percent = pct, variant = r.variant, method = method,
                warnToResolved = now - r.warnAt, raidToResolved = r.raidAt >= 0f ? now - r.raidAt : 0f,
                engaged = r.controlledAt >= 0f ? now - r.controlledAt : -1f,
            };
        }

        /// <summary>D2: the last resolved raid (tests / telemetry).</summary>
        public RaidResolvedEvent LastResolved { get; private set; }
        void Start() { MS?.RegisterResettable(this); }

        public void ResetForRound(bool full)
        {
            foreach (var r in raids) if (r.pest != null) r.pest.RaidSpeedMultiplier = 1f;
            raids.Clear();
            intents.Clear(); intentTime.Clear(); strollUntil.Clear(); strollTarget.Clear();
            BlackoutFired = false;
            FinalRush = false;
            Intensity = 0f;
            TimeToNextRaid = B.firstRaidDelay;
            CurrentPlay = Play.SpreadOut;
            if (full) { RaidsStarted = 0; RaidsRepelled = 0; RaidsHalfSaved = 0; bag.Clear(); deck.Clear(); }
            LastOutcomePercent = 0f;
            NextRaider = PickRaider(null);
        }

        // ------------------------------------------------------------------ pacing
        /// <summary>Expected-progress rubber band: >1 = ease off (player behind), &lt;1 = push (player ahead).</summary>
        public float RubberBand
        {
            get
            {
                var ms = MS;
                if (ms == null || !B.chaosRubberBand) return 1f;
                float expected = B.passThreshold * Mathf.Clamp01(ms.Elapsed / (B.roundDuration * 0.9f));
                float d = ms.GlobalProgress - expected;
                return d < -0.12f ? 1.35f : d > 0.08f ? 0.8f : 1f;
            }
        }

        /// <summary>Seconds until the next raid starts, at this point of the round.</summary>
        public float NextIntervalSeconds()
        {
            var ms = MS;
            float k = ms != null ? Mathf.Clamp01(ms.Elapsed / Mathf.Max(1f, B.roundDuration)) : 0f;
            return Mathf.Lerp(B.chaosIntervalStart, B.chaosIntervalEnd, k) * DifficultyScale * RubberBand;
        }

        /// <summary>How many raids may run at once right now (escalates through the round).</summary>
        public int MaxConcurrent()
        {
            var ms = MS;
            if (ms == null) return 1;
            int n = ms.TimeRemaining <= B.finalRushAtRemaining ? 3 : ms.Elapsed >= B.chaosRushAfterSeconds ? 2 : 1;
            if (RubberBand > 1.01f) n--;
            return Mathf.Clamp(n, 1, 3);
        }

        void Update()
        {
            var ms = MS;
            if (ms == null || !ms.IsPlaying) return;
            if (ms.painter != null) PainterRoom = ms.painter.CurrentRoom;
            float dt = Time.deltaTime;

            // FINAL RUSH beat
            if (!FinalRush && ms.TimeRemaining <= B.finalRushAtRemaining && ms.TimeRemaining > 3f)
            {
                FinalRush = true;
                GameEventBus.Banner("FINAL RUSH!  ALL PESTS INCOMING!", UiSpritePainter.Coral, 1.25f);
                AudioManager.Play(Sfx.RaidAlert, null, 1f, 0.9f, true);
                TimeToNextRaid = Mathf.Min(TimeToNextRaid, 1.2f);
            }

            int limit = MaxConcurrent();
            Intensity = Mathf.MoveTowards(Intensity, Mathf.Clamp01((raids.Count + (FinalRush ? 1 : 0)) / 3f), dt * 0.8f);

            // Let the next approach build during a raid, while keeping a clear beat between waves.
            if (raids.Count >= limit && TimeToNextRaid > 1.8f)
                TimeToNextRaid = Mathf.Max(1.8f, TimeToNextRaid - dt * 0.65f);
            if (raids.Count < limit)
            {
                TimeToNextRaid -= dt;
                if (NextRaider == null || !Available(NextRaider) || IsRaiding(NextRaider)) NextRaider = PickRaider(null);
                if (TimeToNextRaid <= 0f && ms.TimeRemaining > 3.5f)
                {
                    if (!LaunchWave(limit - raids.Count)) TimeToNextRaid = 1.5f; // everyone is KO'd: try again shortly
                }
            }

            // per-raid lifecycle
            for (int i = raids.Count - 1; i >= 0; i--)
            {
                var r = raids[i];
                if (r.state == RaidState.Warning)
                {
                    if (r.pest == null || !r.pest.isActiveAndEnabled) { EndRaid(r, false, true); continue; }
                    if (KnockedOut(r.pest)) { EndRaid(r, true, false); continue; }
                    if (!Available(r.pest)) { if (r.controlledAt < 0f) r.controlledAt = Time.time; continue; }
                    r.warn -= dt;
                    if (r.warn <= 0f) BeginRaid(r);
                }
                else if (r.state == RaidState.Raid)
                {
                    if (r.pest == null || KnockedOut(r.pest)) { EndRaid(r, r.pest != null, false); continue; }
                    // the clock only runs while the raider is free to wreck stuff: every CONTROL tool (spray, mallet, horn,
                    // trap, glue, a boot kick that lands on the floor) pauses it - the damage stays held hostage until a
                    // FINISHER (appliance / door / window) or the shake cashes it in.
                    if (!r.Paused) r.left -= dt;
                    else if (r.controlledAt < 0f) r.controlledAt = Time.time;
                    if (!r.targetsSupplies && (r.zone == null || r.zone.Clean < 0.04f)) PickZone(r);
                    if (r.left <= 0f) EndRaid(r, false, false);
                }
            }

            CurrentPlay = raids.Count > 1 ? Play.SpreadOut : raids.Count == 1 ? Play.AllOutRaid : Play.SpreadOut;

            if (!BlackoutFired && ms.Modifiers.Has(ModifierId.BlowTheFuse) && ms.TimeRemaining <= B.blackoutTriggerAtRemaining)
            {
                BlackoutFired = true;
                ApartmentLightingController.Instance?.StartBlackout(B.blackoutSeconds);
            }
        }

        // ------------------------------------------------------------------ raid lifecycle
        /// <summary>v7.5: only a FULL finisher knocks a raider out of its raid (appliance dunk, door punt, window yeet, boot
        /// trick shot). Dizzy / stunned / stuck pests are merely CONTROLLED: the raid pauses but is not repelled.</summary>
        public static bool KnockedOut(PestBaseAI p) => p.State == PestState.InAppliance || p.State == PestState.Offstage;
        static bool Available(PestBaseAI p) => p != null && p.isActiveAndEnabled && !p.isDecoy && (p.State == PestState.Active || p.State == PestState.Skidding);
        bool IsRaiding(PestBaseAI p) { foreach (var r in raids) if (r.pest == p) return true; return false; }
        Raid RaidOf(PestBaseAI p) { foreach (var r in raids) if (r.pest == p) return r; return null; }

        PestBaseAI PickRaider(PestBaseAI exclude)
        {
            var ms = MS;
            if (ms == null) return null;
            if (bag.Count == 0) { bag.Add(PestKind.Cat); bag.Add(PestKind.Bird); bag.Add(PestKind.Mouse); }
            for (int tries = 0; tries < 3; tries++)
            {
                int k = Random.Range(0, bag.Count);
                foreach (var p in ms.Pests)
                    if (Available(p) && p != exclude && !IsRaiding(p) && p.kind == bag[k]) return p;
                // that pest is busy (KO'd / already raiding) - try another kind this time
                var kind = bag[k]; bag.RemoveAt(k); bag.Add(kind);
            }
            foreach (var p in ms.Pests) if (Available(p) && p != exclude && !IsRaiding(p)) return p;
            return null;
        }

        int FreePests() { int n = 0; var ms = MS; if (ms == null) return 0; foreach (var p in ms.Pests) if (Available(p) && !IsRaiding(p)) n++; return n; }

        RaidVariant DrawVariant(int slots)
        {
            int free = Mathf.Min(slots, FreePests());
            if (!B.chaosVariants || MS == null || MS.Elapsed < 8f || RubberBand > 1.01f) return RaidVariant.Normal;
            if (FinalRush && free >= 2 && lastVariant != RaidVariant.Frenzy) return RaidVariant.Frenzy;
            if (deck.Count == 0)
            {
                // weighted deck: plenty of normal raids, a sprinkle of spice
                deck.AddRange(new[] { RaidVariant.Normal, RaidVariant.Normal, RaidVariant.Normal, RaidVariant.Duo, RaidVariant.Duo, RaidVariant.Sneak, RaidVariant.Turbo, RaidVariant.Turbo });
                for (int i = deck.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); var t = deck[i]; deck[i] = deck[j]; deck[j] = t; }
            }
            for (int i = 0; i < deck.Count; i++)
            {
                var v = deck[i];
                if (v == lastVariant && v != RaidVariant.Normal) continue;
                if (v == RaidVariant.Duo && free < 2) continue;
                deck.RemoveAt(i);
                return v;
            }
            return RaidVariant.Normal;
        }

        bool LaunchWave(int slots)
        {
            if (slots <= 0) return false;
            var first = NextRaider != null && Available(NextRaider) && !IsRaiding(NextRaider) ? NextRaider : PickRaider(null);
            if (first == null) return false;
            var v = DrawVariant(slots);
            lastVariant = v;
            int count = v == RaidVariant.Duo ? 2 : v == RaidVariant.Frenzy ? Mathf.Min(3, slots) : 1;
            var used = new List<RoomId>();
            var pest = first;
            for (int i = 0; i < count && pest != null; i++)
            {
                var r = BeginWarning(pest, v, used);
                if (r != null)
                {
                    r.warn += i * 0.7f;
                    used.Add(r.room);
                }
                pest = PickRaider(null);
            }
            string label = v == RaidVariant.Duo ? "DOUBLE TROUBLE!" : v == RaidVariant.Frenzy ? "PEST FRENZY!" : null;
            if (label != null) GameEventBus.Banner(label + "  " + count + " RAIDS AT ONCE", UiSpritePainter.Coral, 1.2f);
            TimeToNextRaid = NextIntervalSeconds();
            NextRaider = PickRaider(null);
            return true;
        }

        /// <summary>Starts the warning for a given raider right now (tests / scripted moments).</summary>
        public void DebugStartRaid(PestBaseAI raider, RaidVariant variant = RaidVariant.Normal)
        {
            if (raider == null) return;
            var r = RaidOf(raider);
            if (r != null) raids.Remove(r);
            BeginWarning(raider, variant, null);
            TimeToNextRaid = Mathf.Max(TimeToNextRaid, NextIntervalSeconds());
        }

        Raid BeginWarning(PestBaseAI raider, RaidVariant variant, List<RoomId> avoidRooms)
        {
            var r = new Raid { pest = raider, variant = variant, state = RaidState.Warning };
            bag.Remove(raider.kind);
            var supplies = SupplyStack.Instance;
            r.targetsSupplies = raider.kind == PestKind.Mouse && supplies != null && !supplies.Chewed
                && (RaidsStarted + 1) % 2 == 0 && RubberBand <= 1f;
            if (r.targetsSupplies) r.room = ApartmentRoom.Locate(supplies.transform.position);
            else
            {
                r.room = PickRaidRoom(avoidRooms);
                PickZone(r);
            }
            r.warn = variant == RaidVariant.Sneak ? Mathf.Min(1f, B.raidWarningSeconds) : B.raidWarningSeconds;
            r.warnMax = Mathf.Max(0.1f, r.warn);
            r.warnAt = Time.time;
            raids.Add(r);
            lastRoom = r.room;
            PlaysCalled++;
            intents.Remove(raider);
            string who = raider.kind == PestKind.Cat ? "CAT" : raider.kind == PestKind.Bird ? "PIGEON" : "MOUSE";
            string text = variant == RaidVariant.Sneak ? "SNEAK ATTACK!  WHERE'S THE " + who + "?"
                        : variant == RaidVariant.Turbo ? "TURBO " + who + " → " + SfUtil.RoomName(r.room) + "!"
                        : who + " RAID → " + SfUtil.RoomName(r.room) + "!";
            if (variant != RaidVariant.Duo && variant != RaidVariant.Frenzy) GameEventBus.Banner(text, SfUtil.PestColor(raider.kind), 1.15f);
            // the tell: a 2D alarm-bell ping + the raider's own voice from WHERE it is (orient by ear)
            if (avoidRooms == null || avoidRooms.Count == 0)
                AudioManager.Play(Sfx.RaidAlert, null, 0.8f, variant == RaidVariant.Turbo ? 1.15f : 1f, true);
            AudioManager.Play(raider.kind == PestKind.Cat ? Sfx.CatYowl : raider.kind == PestKind.Bird ? Sfx.PigeonSquawk : Sfx.MouseSqueak, raider.transform.position, 1f, variant == RaidVariant.Turbo ? 1.12f : 1f, true);
            GameEventBus.Publish(new RaidEvent { state = RaidState.Warning, raider = raider, room = r.room, zone = r.zone });
            return r;
        }

        void BeginRaid(Raid r)
        {
            r.state = RaidState.Raid;
            RaidsStarted++;
            r.left = r.variant == RaidVariant.Turbo ? B.raidDurationSeconds * 0.7f : B.raidDurationSeconds;
            r.duration = Mathf.Max(0.1f, r.left);
            r.raidAt = Time.time;
            r.pest.RaidSpeedMultiplier = r.variant == RaidVariant.Turbo ? 1.35f : r.variant == RaidVariant.Frenzy ? 1.15f : 1f;
            intents.Remove(r.pest);
            AudioManager.Play(r.pest.kind == PestKind.Cat ? Sfx.Scratch : r.pest.kind == PestKind.Bird ? Sfx.PigeonSquawk : Sfx.Chew, r.pest.transform.position, 1f, 1f, true);
            GameEventBus.Publish(new RaidEvent { state = RaidState.Raid, raider = r.pest, room = r.room, zone = r.zone });
        }

        public void RecordRaidDamage(RenovationZone zone, PestKind by, float amount)
        {
            if (amount <= 0f) return;
            foreach (var raid in raids)
            {
                if (raid.state != RaidState.Raid || raid.pest == null || raid.pest.kind != by) continue;
                raid.damage.TryGetValue(zone, out float previous);
                raid.damage[zone] = previous + amount;
                break;
            }
        }

        public void ReduceRepairClaims(RenovationZone zone, float fractionRemaining)
        {
            foreach (var raid in raids)
                if (raid.damage.TryGetValue(zone, out float amount))
                    raid.damage[zone] = amount * fractionRemaining;
        }

        /// <summary>
        /// v7.5 partial cash-in: ends this pest's raid right now and gives back restoreFraction of the damage it did
        /// (the vertical shake = HalfRestore). Returns false when the pest is not raiding.
        /// </summary>
        public bool ResolveRaidOf(PestBaseAI pest, float restoreFraction)
        {
            var r = RaidOf(pest);
            if (r == null) return false;
            EndRaid(r, true, false, restoreFraction);
            return true;
        }

        static string Pct(float f) => (100f * f).ToString(f < 0.1f ? "0.#" : "0", System.Globalization.CultureInfo.InvariantCulture);

        void EndRaid(Raid r, bool repelled, bool cancelled, float restoreFraction = FullRestore)
        {
            var raider = r.pest;
            if (raider != null) raider.RaidSpeedMultiplier = 1f;
            raids.Remove(r);
            float totalW = MS != null ? Mathf.Max(0.01f, MS.TotalWeight) : 1f;
            if (repelled)
            {
                RaidsRepelled++;
                bool full = restoreFraction >= FullRestore - 0.001f;
                if (!full) RaidsHalfSaved++;
                float recoveredArea = 0f;
                foreach (var claim in r.damage)
                {
                    var z = claim.Key;
                    if (z == null || claim.Value <= 0.0001f) continue;
                    float before = z.Clean;
                    z.RepairSabotage(claim.Value * Mathf.Clamp01(restoreFraction), true);
                    recoveredArea += (z.Clean - before) * z.weight;
                    if (z.Clean > before)
                        FeelDirector.Popup(z.WorldBounds.center + z.Normal * 0.4f, full ? "REPAIRED!" : "HALF FIXED", full ? (Color)VintageUiStyleSheet.Mint : VintageUiStyleSheet.Mustard, 1.2f);
                }
                float pct = recoveredArea / totalW;
                LastOutcome = full ? RaidOutcome.Full : RaidOutcome.Half;
                LastOutcomePercent = pct;
                // the gag (SPIN CYCLE! / HOME RUN! / SHAKEN!) owns the toast; the payoff goes to the reclaim callout
                string reward = full ? "RAID REPELLED!" : "HALF SAVED";
                if (pct > 0.0001f) reward += "  +" + Pct(pct) + (full ? "% SAVED!" : "% HALF SAVED");
                if (full && r.targetsSupplies && SupplyStack.Instance != null && SupplyStack.Instance.ChewProgress > 0f)
                {
                    SupplyStack.Instance.RestoreSupplies();
                    reward += "  SUPPLIES SAVED!";
                }
                GameEventBus.Banner(reward, full ? (Color)VintageUiStyleSheet.Mint : VintageUiStyleSheet.Mustard, 1.15f);
                AudioManager.Play(Sfx.RaidRepelled, null, full ? 1f : 0.7f, full ? 1f : 0.88f, true);   // rewind-whoosh + chime: the damage snaps back
                if (full) TimeToNextRaid = Mathf.Max(0f, TimeToNextRaid) + B.chaosBreatherSeconds;   // finisher reward: a short breather
                else TimeToNextRaid = Mathf.Max(TimeToNextRaid, B.chaosBreatherSeconds);
                LastResolved = Resolved(r, LastOutcome, pct, MethodOf(raider));
                GameEventBus.Publish(LastResolved);
            }
            else if (!cancelled && raider != null)
            {
                TimeToNextRaid = Mathf.Max(TimeToNextRaid, B.chaosBreatherSeconds);
                string who = raider.kind == PestKind.Cat ? "THE CAT" : raider.kind == PestKind.Bird ? "THE PIGEON" : "THE MOUSE";
                GameEventBus.Banner(who + " GOT AWAY…", new Color(1f, 0.8f, 0.6f), 0.9f);
                LastOutcome = RaidOutcome.Lost;
                LastOutcomePercent = r.StolenFraction(totalW);
                raider.Character?.OnGotAway();   // v9 (T4): it got away with it - and lets you know
                LastResolved = Resolved(r, RaidOutcome.Lost, LastOutcomePercent, "Timeout");
                GameEventBus.Publish(LastResolved);
            }
            if (raider != null) intents.Remove(raider);
            if (raids.Count == 0 && TimeToNextRaid < 0.5f) TimeToNextRaid = NextIntervalSeconds();
            if (NextRaider == null || IsRaiding(NextRaider)) NextRaider = PickRaider(null);
            GameEventBus.Publish(new RaidEvent { state = RaidState.Calm, raider = raider, room = r.room, ended = true, repelled = repelled });
        }

        RoomId PickRaidRoom(List<RoomId> avoid)
        {
            // they go after your best work - but rarely right under your nose (and duo raids split up)
            RoomId best = RoomId.Living; float bestScore = -1f;
            foreach (var room in ApartmentRoom.All)
            {
                if (room == null) continue;
                float s = 0f;
                foreach (var z in RenovationZone.All) if (z != null && z.room == room.id) s += z.Clean * Mathf.Max(0.5f, z.weight * 0.1f);
                if (s <= 0.01f) continue;
                // Nearby trouble lets the player see the interruption and reach the culprit.
                if (MS.painter != null)
                {
                    float distance = Vector3.Distance(MS.painter.transform.position, room.transform.position);
                    s *= Mathf.Lerp(1.6f, 0.65f, Mathf.Clamp01(distance / 12f));
                }
                if (room.id == lastRoom) s *= 0.75f;
                if (avoid != null && avoid.Contains(room.id)) s *= 0.15f;
                foreach (var r in raids) if (r.room == room.id) s *= 0.4f;
                s *= Random.Range(0.8f, 1.2f);
                if (s > bestScore) { bestScore = s; best = room.id; }
            }
            return best;
        }

        void PickZone(Raid r)
        {
            if (r.pest == null) return;
            r.zone = ChooseZone(r.pest, r.room, RoomId.Outside, true) ?? ChooseZone(r.pest, r.room, RoomId.Outside, false);
            if (r.zone != null) r.room = r.zone.room;
        }

        // ------------------------------------------------------------------ intents
        public PestIntent GetIntent(PestBaseAI pest)
        {
            var ms = MS;
            if (ms != null && ms.Phase == MatchPhase.Tutorial && TutorialController.Instance != null) return TutorialController.Instance.GetIntent(pest);
            if (ms == null || !ms.IsPlaying) return new PestIntent { type = PestIntentType.Idle };
            var raid = RaidOf(pest);
            if (raid == null) return Calm(pest);
            if (intents.TryGetValue(pest, out var cur) && intentTime.TryGetValue(pest, out float t) && Time.time - t < 4f
                && (cur.type == PestIntentType.MoveTo) == (raid.state == RaidState.Warning))
            {
                bool valid = cur.type != PestIntentType.Sabotage || (cur.zone != null && cur.zone.Clean > 0.04f);
                if (cur.type == PestIntentType.ChewSupply && SupplyStack.Instance != null && SupplyStack.Instance.Chewed) valid = false;
                if (valid) return cur;
            }
            var intent = raid.state == RaidState.Warning ? Approach(raid) : Attack(raid);
            intents[pest] = intent;
            intentTime[pest] = Time.time;
            return intent;
        }

        /// <summary>Off-duty: no sabotage. The cat strolls between rooms you are NOT in, the mouse roams, the pigeon cruises.</summary>
        PestIntent Calm(PestBaseAI pest)
        {
            if (pest.kind != PestKind.Cat) return new PestIntent { type = PestIntentType.Idle };
            if (!strollUntil.TryGetValue(pest, out float until) || Time.time > until || !strollTarget.ContainsKey(pest))
            {
                strollUntil[pest] = Time.time + Random.Range(5f, 9f);
                var rooms = new List<ApartmentRoom>();
                foreach (var r in ApartmentRoom.All) if (r != null && r.id != PainterRoom) rooms.Add(r);
                var room = rooms.Count > 0 ? rooms[Random.Range(0, rooms.Count)] : null;
                strollTarget[pest] = room != null ? room.transform.position + new Vector3(Random.Range(-room.size.x, room.size.x) * 0.3f, 0f, Random.Range(-room.size.z, room.size.z) * 0.3f) : pest.transform.position;
            }
            return new PestIntent { type = PestIntentType.MoveTo, destination = strollTarget[pest] };
        }

        /// <summary>Test hook: cancel every raid and keep the flat calm for a while.</summary>
        public void DebugCalm(float seconds)
        {
            for (int i = raids.Count - 1; i >= 0; i--) EndRaid(raids[i], false, true);
            TimeToNextRaid = seconds;
        }

        /// <summary>Test hook: the raid clock runs out right now (the raider gets away).</summary>
        public void DebugExpireRaid() { var p = Primary; if (p != null && p.state == RaidState.Raid) p.left = 0f; }

        PestIntent Approach(Raid r)
        {
            if (r.targetsSupplies && SupplyStack.Instance != null)
            {
                var stack = SupplyStack.Instance;
                return new PestIntent { type = PestIntentType.MoveTo, destination = stack.chewPoint ? stack.chewPoint.position : stack.transform.position };
            }
            if (r.zone == null) return new PestIntent { type = PestIntentType.Idle };
            return new PestIntent { type = PestIntentType.MoveTo, destination = r.zone.GetAttackPoint(r.pest.transform.position), zone = r.zone };
        }

        PestIntent Attack(Raid r)
        {
            // the mouse sometimes goes for the supplies instead (economy raid)
            if (r.targetsSupplies)
                return new PestIntent { type = PestIntentType.ChewSupply };
            if (r.zone == null) PickZone(r);
            if (r.zone == null) return new PestIntent { type = PestIntentType.Idle };
            return new PestIntent { type = PestIntentType.Sabotage, zone = r.zone };
        }

        RenovationZone ChooseZone(PestBaseAI pest, RoomId prefer, RoomId avoid, bool roomOnly)
        {
            RenovationZone best = null; float bestScore = float.MinValue;
            foreach (var z in RenovationZone.All)
            {
                if (z == null || z.Clean < 0.06f) continue;
                if (roomOnly && z.room != prefer) continue;
                bool taken = false;
                foreach (var r in raids) if (r.pest != pest && r.zone == z) taken = true;
                float s = z.Clean * 2f;
                if (taken) s -= 1.5f;
                if (Time.time - z.LastWorkTime < 5f) s += 0.8f;
                if (z.room == prefer) s += 1.6f;
                if (z.room == avoid) s -= 2.2f;
                if (pest.kind == PestKind.Cat && z.surface == ZoneSurface.Wallpaper) s += 0.6f;
                if (pest.kind == PestKind.Bird && z.IsFloor) s += 0.5f;
                if (pest.kind == PestKind.Mouse && z.IsFloor) s += 0.8f;
                s -= Vector3.Distance(pest.transform.position, z.transform.position) * 0.06f;
                s += Random.value * 0.35f;
                if (s > bestScore) { bestScore = s; best = z; }
            }
            return best;
        }
    }
}
