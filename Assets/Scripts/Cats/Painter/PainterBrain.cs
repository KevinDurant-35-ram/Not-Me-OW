using UnityEngine;

namespace SixtyFun.Cats
{
    public enum PainterState { Work, Admire, Suspicious, Investigate, LookAround, Doubt, Chase, Windup, Grab, Miss, ReachUp, Spray, Carry, Stuff, DustOff, Tired, ToFuse, FixFuse, NoRoller, FetchRoller, Gagged, Scripted, Scold, Hurl, Dive, Charmed, Answer, Pinked, Breakdown, Errand, Taping, Socking, Trail, Tug, Plea, Phone, Papers, Climb, Riding, Teased }

    /// <summary>
    /// The nasty painter. A flat state machine on purpose: every state is one thing the players can see and name.
    /// Rules: he acts only on what his senses reported; the same trigger gives the same answer; every chase ends.
    /// </summary>
    public partial class PainterBrain : MonoBehaviour, IRoundResettable
    {
        public PainterBody body;
        public PainterSenses senses;
        public PainterWork work;
        public Transform spawn;

        public PainterState State { get; private set; } = PainterState.Work;
        public PlayerCat Target { get; private set; }
        public Gag? CurrentGag { get; private set; }
        public float Anger { get; private set; }                  // 0..2
        public bool HasRoller { get; private set; } = true;
        public Vector3 HeadPoint => body.HeadPoint;
        public Transform HatBone => body.Hat;
        public float Speed => body.Speed;
        public float StateTime => t;
        public PlayerCat Carrying { get; private set; }
        /// <summary>The cat is on its way from the hands into this. Share 0..1 grows until the clip lets go.</summary>
        public Vector3? StuffAt => State == PainterState.Stuff && Carrying != null && jail != null ? jail.DunkPoint : (Vector3?)null;
        public float StuffShare => Mathf.Pow(Mathf.Clamp01(t / (9f / 30f / 1.35f)), 3f);
        /// <summary>He carries them in turns: at arm's length, then under the arm like a roll of wallpaper.</summary>
        bool underArm;
        public int Catches { get; private set; }
        /// <summary>Second wind after locking a cat up.</summary>
        public bool Cheered => Time.time < cheeredUntil;
        public float BusySeconds { get; private set; }
        /// <summary>Seconds per state this shift (balance diagnostics).</summary>
        public readonly float[] Spent = new float[System.Enum.GetValues(typeof(PainterState)).Length];
        public float WalkSeconds { get; private set; }
        /// <summary>The roller can be snatched: he works, or stands with his back turned to the world.</summary>
        public bool RollerExposed => HasRoller && (State == PainterState.Work || State == PainterState.Admire || State == PainterState.LookAround || State == PainterState.Doubt || State == PainterState.DustOff);
        public bool CanBeGagged => State != PainterState.Gagged && State != PainterState.Breakdown && State != PainterState.Climb && State != PainterState.Riding && State != PainterState.Scripted && Time.time > immuneUntil;
        /// <summary>For the HUD: 0 calm, 1 "?", 2 "!".</summary>
        public int Alert => State == PainterState.Chase || State == PainterState.Windup || State == PainterState.ReachUp || State == PainterState.Spray || State == PainterState.Grab || State == PainterState.Scold || State == PainterState.Hurl || State == PainterState.Dive ? 2
                          : State == PainterState.Suspicious || State == PainterState.Investigate || State == PainterState.LookAround || State == PainterState.Doubt || State == PainterState.NoRoller ? 1 : 0;

        CatsConfig C => CatsConfig.I;
        MatchStateController MS => MatchStateController.Instance;
        float t, immuneUntil, lostFor, chaseFor, sprayAt, gagLeft, cheeredUntil, tempGuess, calmUntil, deafUntil, wanderT;
        Vector3 suspect; Noise suspectKind; PlayerCat suspectBy; bool suspectSeen;
        SandboxAppliance jail;
        int gagPhase;
        Vector3 wander;
        bool puddleImmune => Time.time < immuneUntil;

        /// <summary>0..1.2: he never quite forgets what has been ruined this shift. Anger cools down to this, not to zero.</summary>
        float grudge; int outbursts; float glanceAt, glanceT = 9f, hurlAt, diveAt, steamAt; CatchScene scene; Vector3 diveDir;

        void Start() { MS?.RegisterResettable(this); CatsBus.Did += OnDid; }
        void OnDestroy() { MS?.UnregisterResettable(this); CatsBus.Did -= OnDid; }

        void OnDid(Feat f, PlayerCat c, float n)
        {
            if (f != Feat.Damage || State == PainterState.Scripted) return;
            grudge = Mathf.Min(1.2f, grudge + n * C.grudgePerMetre); Anger = Mathf.Min(2f, Anger + n * C.grudgePerMetre);
        }

        public void ResetForRound(bool full)
        {
            if (Carrying != null && Carrying.Held) Carrying.Fly(transform.position + Vector3.up, Vector3.up * 2f);
            Carrying = null;
            System.Array.Clear(paintedBy, 0, paintedBy.Length);
            Target = null; CurrentGag = null; Anger = 0f; HasRoller = true; Catches = 0; BusySeconds = WalkSeconds = 0f; System.Array.Clear(Spent, 0, Spent.Length); System.Array.Clear(TeaseSpent, 0, TeaseSpent.Length);
            noTea = noPhoto = rideAgain = hurry = 0f; charmAgain = immuneUntil = cheeredUntil = sprayAt = calmUntil = deafUntil = 0f; lostFor = chaseFor = errandAt = 0f; jail = null; errandDue = false; vow = Vow.None; climbNext = CatsConfig.I.ladderFirst; stuck = null;
            senses.Reset(); work.Reset(); senses.Around = false; grudge = 0f; outbursts = 0; glanceT = 9f; glanceAt = Time.time + 5f; hurlAt = diveAt = steamAt = 0f; if (scene != null) { scene.Cancel(); scene = null; }
            body.Teleport(spawn.position, spawn.rotation);
            body.Hold(Tool.Roller);
            Go(PainterState.Work);
        }

        void Go(PainterState s) { var was = State; State = s; t = 0f; if (was == PainterState.Teased && was != s) LeaveMicro(); if (Is(was) && was != s) LeaveAct(was); if (IsBig(was) && was != s) { Touching = 0; if (!(was == PainterState.Climb && s == PainterState.Riding)) LeaveBig(was); } }

        // ------------------------------------------------------------------ tick
        void Update()
        {
            if (State == PainterState.Scripted) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (MS == null || !MS.IsPlaying) { if (Acting || IsBig(State) || Micros) Go(PainterState.Work); body.Halt(); if (State != PainterState.Scripted) body.Clips.Play("Idle"); return; }
            t += dt;
            Anger = Mathf.MoveTowards(Anger, grudge, dt / 14f); Temper();
            Spent[(int)State] += dt;
            if (State != PainterState.Work) BusySeconds += dt; else if (!work.Working) WalkSeconds += dt;
            senses.Tick(dt);
            senses.Blind = CurrentGag == Gag.Bucket || State == PainterState.Gagged;
            if (State != PainterState.Gagged && State != PainterState.Climb && State != PainterState.Riding) CheckTraps();
            if (CanBreak) BreakDown();
            WatchLaces(dt);
            React();
            switch (State)
            {
                case PainterState.Work: TickWork(dt); break;
                case PainterState.Admire: if (Tempted()) break; if (t > (MicroPranks.Open(Micro.Scratch) ? C.microAdmire : C.admireSeconds)) Go(PainterState.Work); break;
                case PainterState.Suspicious: TickSuspicious(); break;
                case PainterState.Investigate: TickInvestigate(); break;
                case PainterState.LookAround: if (t > 1.45f) { deafUntil = Time.time + C.falseAlarmCalm; Calm(); } break;
                case PainterState.Doubt: if (t > 1.2f) { deafUntil = Time.time + (Mischief.On ? C.fooledDeaf : C.falseAlarmCalm); Calm(); } break;
                case PainterState.Chase: TickChase(dt); break;
                case PainterState.Windup: TickWindup(dt); break;
                case PainterState.ReachUp: TickReachUp(); break;
                case PainterState.Carry: TickCarry(dt); break;
                case PainterState.Scold: if (scene == null || scene.Done || Carrying == null || !Carrying.Held) { scene = null; Go(PainterState.Carry); } break;
                case PainterState.Hurl: if (t < 0.3f && Target != null) body.FaceTo(Target.transform.position, 500f); break;
                case PainterState.Dive: TickDive(dt); break;
                case PainterState.ToFuse: TickToFuse(); break;
                case PainterState.FixFuse: if (t > 1.1f) { ApartmentLightingController.Instance.EndBlackout(true); Calm(); } break;
                case PainterState.NoRoller: if (t > 0.95f) { if (suspectSeen && Target != null && Target.Free) StartChase(Target); else Go(PainterState.FetchRoller); } break;
                case PainterState.FetchRoller: TickFetch(); break;
                case PainterState.Tired: if (t > 1.2f) { calmUntil = Time.time + 1.5f; Calm(); } break;
                case PainterState.Gagged: TickGag(dt); break;
                case PainterState.Charmed: case PainterState.Answer: case PainterState.Pinked: case PainterState.Breakdown: TickActs(dt); break;
                case PainterState.Errand: TickErrand(dt); break;
                case PainterState.Taping: TickTaping(dt); break; case PainterState.Socking: TickSocking(dt); break; case PainterState.Trail: TickTrail(dt); break; case PainterState.Tug: TickTug(dt); break; case PainterState.Plea: TickPlea(dt); break;
                case PainterState.Phone: TickPhone(dt); break; case PainterState.Papers: TickPapers(dt); break; case PainterState.Climb: TickClimb(dt); break; case PainterState.Riding: TickRiding(dt); break; case PainterState.Teased: TickMicro(dt); break;
            }
            body.Tick(dt);
            Mime();
        }

        void Calm()
        {
            Target = null; lostFor = chaseFor = 0f; if (errandDue) { errandDue = false; errandAt = 0f; body.Hold(Tool.None); Go(PainterState.Errand); return; }
            Go(HasRoller ? PainterState.Work : PainterState.FetchRoller);
        }

        // ------------------------------------------------------------------ perception -> intention
        void React()
        {
            bool open = State == PainterState.Work || State == PainterState.Admire || State == PainterState.Suspicious || State == PainterState.Investigate
                     || State == PainterState.LookAround || State == PainterState.Doubt || State == PainterState.DustOff || State == PainterState.FetchRoller || State == PainterState.ToFuse;
            if (!open) { if (State != PainterState.Gagged) senses.HasNoise = false; return; }

            // 1. a guilty cat in plain sight
            PlayerCat g = null; float bd = float.MaxValue;
            foreach (var c in CatsRound.Instance.cats)
            {
                if (!c.Free || senses.seen01[c.slot] < 1f) continue;
                bool guilty = Time.time < c.GuiltUntil || c.Paw.Loot != null || (c.Dirty && !c.Innocent);
                float d = Vector3.Distance(c.transform.position, transform.position);
                if (Cheered && d > C.hummingSight) continue;                 // humming to himself
                if (guilty && d < bd) { bd = d; g = c; }
            }
            if (g != null && Time.time > calmUntil) { if (Time.time >= g.GuiltUntil && g.Paw.Loot == null) CaughtInAnothersPaint(g); Anger = Mathf.Min(2f, Anger + 0.35f); Spot(g); return; }

            // 2. the lights
            if (ApartmentLightingController.Instance != null && ApartmentLightingController.Instance.Blackout && State != PainterState.ToFuse)
            {
                senses.HasNoise = false;
                Go(PainterState.ToFuse);
                Yell("КТО ВЫКЛЮЧИЛ СВЕТ?!", Sfx.Sting);
                return;
            }
            if (State == PainterState.ToFuse) { senses.HasNoise = false; return; }

            // 3. a noise
            if (Time.time < calmUntil || Time.time < deafUntil || (Cheered && senses.HasNoise && senses.NoiseKind != Noise.Door)) senses.HasNoise = false;
            if (!senses.HasNoise) return;
            senses.HasNoise = false;
            if ((State == PainterState.Suspicious || State == PainterState.Investigate) && senses.NoiseKind == Noise.Scratch) { suspect = senses.NoiseAt; suspectBy = senses.NoiseBy; return; }
            suspect = senses.NoiseAt; suspectKind = senses.NoiseKind; suspectBy = senses.NoiseBy;
            if (State != PainterState.Suspicious) AudioManager.Play(Sfx.ReadyPing, transform.position, 1f, 0.8f);
            body.Stop();
            Go(PainterState.Suspicious);
            body.Clips.Play("Suspicious", 0.08f, 1.25f, true);
        }

        readonly PlayerCat[] paintedBy = new PlayerCat[4]; readonly float[] paintedUntil = new float[4];

        /// <summary>A chain spilled a bucket over this cat: if its dirty paws are all he has against it, it was framed (ToyBucket reports, chains only).</summary>
        public void PaintedBy(PlayerCat victim, PlayerCat by) { paintedBy[victim.slot] = by; paintedUntil[victim.slot] = Time.time + C.dirtyPawSeconds; }

        void CaughtInAnothersPaint(PlayerCat c)
        {
            var by = paintedBy[c.slot]; paintedBy[c.slot] = null;
            if (by == null || by == c || Time.time > paintedUntil[c.slot]) return;
            CatsBus.Do(Feat.Framed, by); framedVictim = c;
        }

        void Spot(PlayerCat c)
        {
            AudioManager.Play(Sfx.Sting, transform.position, 0.9f);
            StartChase(c);
        }

        void StartChase(PlayerCat c)
        {
            Target = c; lostFor = chaseFor = 0f;
            body.Face.Shout(0.5f);
            Go(PainterState.Chase);
        }

        void Yell(string s, Sfx sfx)
        {
            CatsBus.Say(HeadPoint + Vector3.up * 0.75f, s, new Color(0.94f, 0.56f, 0.47f));
            AudioManager.Play(sfx, transform.position);
            body.Face.Shout(0.7f);
        }

        // ------------------------------------------------------------------ calm states
        void TickWork(float dt)
        {
            bool cheered = Cheered;
            Glance(dt);
            work.Tick(dt, (C.walkSpeed + Anger * 0.3f) * (cheered ? 1.35f : 1f), HasRoller, (cheered ? C.secondWind : 1f) * (Mischief.On ? C.mischiefWork : 1f) * (MicroPranks.On ? C.microWork : 1f) * CatsHouse.WorkRate);
            if (cheered && Mathf.Repeat(Time.time, 0.9f) < dt) { JuiceVfxPool.Play(Vfx.Stars, HeadPoint + Vector3.up * 0.5f, Quaternion.identity, new Color(1f, 0.85f, 0.4f), 0.5f); if (Mathf.Repeat(Time.time, 2.7f) < dt) CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Ля-ля-ля…", new Color(0.96f, 0.93f, 0.86f)); }
            if (Tempted() || GoUp() || TeaTime() || work.JustFinished && PhotoTime()) return;
            if (work.JustFinished && (cheered || ++finished % Mathf.Max(1, C.admireEvery) != 0)) return;
            if (work.JustFinished)
            {
                body.Halt(); Go(PainterState.Admire);
                body.Clips.Play(!Mischief.On ? "Admire" : M.Stage == 0 ? "AngerHum" : M.Stage == 1 ? "AngerGrumble" : "AngerBoil", 0.1f, Mischief.On ? 1f : 1.3f, true);
                AudioManager.Play(Sfx.UiConfirm, transform.position, 0.6f, 0.8f);
            }
        }

        void TickSuspicious()
        {
            body.FaceTo(suspect, 150f);
            if (t < 0.62f) return;
            Go(PainterState.Investigate);
        }

        void TickInvestigate()
        {
            body.Hold(HasRoller ? Tool.Roller : Tool.None);
            bool there = body.MoveTo(suspect, C.walkSpeed + 0.5f + Anger * 0.4f, 1.3f) || t > 6f || body.Stuck;
            body.Locomotion(Anger > 0.8f ? "Stomp" : "Hurry");
            if (!there) return;
            body.ClearStuck(); body.Stop();
            // who is here? A meow or a slammed door is no crime; torn wallpaper and spilled paint are
            bool crime = suspectKind == Noise.Scratch || suspectKind == Noise.Knock || suspectKind == Noise.Rescue;
            PlayerCat nearest = null, angel = null; float bd = C.blameRadius, ad = C.blameRadius;
            foreach (var c in CatsRound.Instance.cats)
            {
                if (!c.Free || !senses.CanSee(c, true)) continue;
                float d = Vector3.Distance(c.transform.position, suspect);
                if (c.Innocent && Time.time > c.GuiltUntil && !(Mischief.On && M.ByFreshHole(c.transform.position))) { if (d < ad) { ad = d; angel = c; } }
                else if (d < bd) { bd = d; nearest = c; }
            }
            if (crime && nearest != null && C.blameNearest)
            {
                Anger = Mathf.Min(2f, Anger + 0.3f);
                nearest.GuiltUntil = Time.time + C.guiltSeconds;
                if (suspectBy != null && suspectBy != nearest) { CatsBus.Do(Feat.Framed, suspectBy); framedVictim = nearest; }
                Yell("ТЫ!", Sfx.Sting);
                StartChase(nearest);
                return;
            }
            if (angel != null)
            {
                suspect = angel.transform.position;
                Go(PainterState.Doubt);
                body.Clips.Play("Doubt", 0.1f, 1f, true);
                CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Хм… милашка.", new Color(0.96f, 0.93f, 0.86f));
                AudioManager.Play(Sfx.StarTwinkle, angel.transform.position);
                CatsBus.Do(Feat.Fooled, angel);
                return;
            }
            Go(PainterState.LookAround);
            body.Clips.Play("LookAround", 0.1f, 1f, true);
        }
        PlayerCat framedVictim;

        // ------------------------------------------------------------------ the chase
        void TickChase(float dt)
        {
            if (Target == null || !Target.Free) { EndChase(Target != null && Target.InVent); return; }
            chaseFor += dt;
            body.Hold(Tool.None);
            bool see = senses.CanSee(Target, chaseFor < 0.4f || lostFor < 0.4f);
            lostFor = see ? 0f : lostFor + dt;
            if (see) Target.GuiltUntil = Mathf.Max(Target.GuiltUntil, Time.time + 1.2f);
            Vector3 at = lostFor < 0.5f ? Target.transform.position : senses.lastSeen[Target.slot];
            if (lostFor > C.loseSightSeconds) { var gone = Target; Vector3 ran = Target.Velocity; ran.y = 0f; at += Vector3.ClampMagnitude(ran, 4f) * 0.35f; EndChase(true); if (!gone.InVent) Search(at, gone); return; }
            if (chaseFor > C.maxChaseSeconds)
            {
                body.Halt(); Go(PainterState.Tired); body.Clips.Play("Tantrum", 0.1f, 1.1f, true);
                Yell("Ну погоди…", Sfx.Whoosh); CatsBus.Do(Feat.Escaped, Target); Target.Zoom("УШЁЛ!"); Target = null;
                return;
            }
            float speed = C.chaseSpeed + Anger * 0.5f * C.angerSpeedBonus;
            Vector3 d = Target.transform.position - transform.position; float up = d.y; d.y = 0f; float flat = d.magnitude;
            if (flat < 1.6f) at += Target.Velocity * 0.12f;
            body.MoveTo(at, speed, 0.4f);
            body.Locomotion("Run");
            if (Time.time < Target.Untouchable || !see) return;
            float reach = Target.Paw.Scratching ? C.clawsStuckReach : 1f;
            if (Mathf.Abs(up) < 0.45f && flat < C.grabRange * reach) { Go(PainterState.Windup); body.Clips.Play("Windup", 0.06f, 1f, true); AudioManager.Play(Sfx.BootWindup, transform.position, 0.8f); return; }
            if (up >= 0.45f && up < C.reachHeight && flat < 1.15f) { body.Halt(); Go(PainterState.ReachUp); return; }
            // the tricks of a man who is slower than a cat. Both are announced, both cost him time when they miss
            float ahead = Vector3.Angle(transform.forward, d);
            if (Mathf.Abs(up) < 0.4f && flat > 1.5f && flat < 2.7f && ahead < 16f && chaseFor > 1f && Time.time > diveAt && Target.Velocity.magnitude > 2.2f) { Leap(d); return; }
            if (Mathf.Abs(up) < 1.3f && flat > 2.7f && flat < 6.5f && ahead < 28f && chaseFor > 0.35f && Time.time > hurlAt) { Hurl(); return; }
            // out of reach: on a shelf, or behind furniture
            bool blocked = body.Speed < 0.6f && chaseFor > 0.8f;
            if (Time.time > sprayAt && flat < C.sprayRange && (up >= 0.45f && (blocked || up >= C.reachHeight || flat > 1.1f && chaseFor > 1.2f))) Spray();
        }

        /// <summary>He lost sight of the cat but not of the idea: goes where it was running and looks around there.</summary>
        void Search(Vector3 at, PlayerCat c)
        {
            if (State != PainterState.LookAround || !body.Sample(at, 1.5f, out var on)) return;
            suspect = on; suspectKind = Noise.Knock; suspectBy = c; Go(PainterState.Investigate); CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Далеко не уйдёшь…", new Color(0.94f, 0.56f, 0.47f)); AudioManager.Play(Sfx.PigeonSquawk, transform.position, 0.8f, 0.7f);
        }

        void Hurl()
        {
            hurlAt = Time.time + C.hurlCooldown; body.Halt(); body.Hold(Tool.None); Go(PainterState.Hurl); var prey = Target;
            CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "ТАПОК!", new Color(1f, 0.85f, 0.45f)); AudioManager.Play(Sfx.BootWindup, transform.position, 0.8f, 1.2f);
            body.Clips.Act("Hurl", 9, () =>
            {
                if (State != PainterState.Hurl) return;
                AudioManager.Play(Sfx.StickSwish, transform.position, 1f, 0.9f); AudioManager.Play(Sfx.PigeonSquawk, transform.position, 1f, 0.8f);
                if (prey != null) Slipper.Throw(this, HeadPoint + transform.forward * 0.35f, prey, C.hurlSpeed);
            }, () => { if (State != PainterState.Hurl) return; if (Target != null && Target.Free) Go(PainterState.Chase); else EndChase(false); }, 0.06f, 0.8f, 20);
        }

        void Leap(Vector3 d)
        {
            diveAt = Time.time + C.diveCooldown; body.Halt(); Go(PainterState.Dive); diveDir = (d + Target.Velocity * 0.18f).normalized; diveDir.y = 0f; transform.rotation = Quaternion.LookRotation(diveDir);
            CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "И-И-ЭХ!", new Color(1f, 0.85f, 0.45f)); AudioManager.Play(Sfx.PigeonSquawk, transform.position, 1f, 1.1f); AudioManager.Play(Sfx.Whoosh, transform.position, 0.8f, 0.7f);
            body.Clips.Act("Dive", 17, () =>
            {
                if (State != PainterState.Dive) return;
                AudioManager.Play(Sfx.Thud, transform.position, 1f, 0.6f); AudioManager.Play(Sfx.Bonk, transform.position, 0.5f, 0.8f); JuiceVfxPool.Play(Vfx.DustPuff, transform.position + diveDir * 0.5f, Quaternion.identity, null, 1.7f);
                CatsFeel.Hit(transform.position, 0.5f); CatsBus.Say(transform.position + Vector3.up * 0.9f, "ПЛЮХ!", new Color(1f, 0.85f, 0.45f));
            }, () => { if (State == PainterState.Dive) AfterDive(); }, 0.05f, 1f);
        }

        void TickDive(float dt)
        {
            const float Off = 0.24f, On = 0.57f;
            if (t > Off && t < 0.95f) body.Slide(diveDir * (t < On ? 7.2f : Mathf.Lerp(4.5f, 0f, (t - On) / 0.38f)) * dt);
            if (t < Off || t > On + 0.12f) return;
            foreach (var c in CatsRound.Instance.cats)
            {
                if (!c.Free || Time.time < c.Untouchable) continue;
                Vector3 to = c.transform.position - (transform.position + diveDir * 0.55f); if (Mathf.Abs(to.y) < 0.5f && new Vector2(to.x, to.z).magnitude < 0.55f) { Catch(c); return; }
            }
        }

        void AfterDive()
        {
            if (Target != null && Target.Free && senses.CanSee(Target, true)) { float keep = chaseFor; StartChase(Target); chaseFor = keep; } else EndChase(true);
        }

        /// <summary>While he works he looks over his shoulder now and then. A sniff warns the cats a moment before.</summary>
        void Glance(float dt)
        {
            glanceT += dt; senses.Around = glanceT > 0.45f && glanceT < 1.0f;
            if (Cheered || Time.time < glanceAt) return;
            glanceAt = Time.time + Random.Range(C.glanceEvery * 0.7f, C.glanceEvery * 1.3f) * Mathf.Lerp(1.15f, 0.6f, Mischief.On && M.Stage == 2 ? 1f : Anger * 0.5f); glanceT = 0f; AudioManager.Play(Sfx.ReadyPing, transform.position, 0.7f, 1f);
        }

        /// <summary>Boiling: steam, and once at each step a word about it.</summary>
        void Temper()
        {
            if (State == PainterState.Gagged || State == PainterState.Scold || Mischief.On) return;
            if (outbursts < 2 && grudge > (outbursts == 0 ? 0.55f : 1.1f) && (State == PainterState.Work || State == PainterState.Investigate)) { outbursts++; Yell(outbursts == 1 ? "МОИ ОБОИ!" : "НУ ВСЁ, ХВОСТАТЫЕ!", Sfx.PigeonSquawk); steamAt = 0f; }
            if (Anger < 1f || Time.time < steamAt) return;
            steamAt = Time.time + Mathf.Lerp(1.1f, 0.4f, Anger - 1f); foreach (float s in new[] { -1f, 1f }) JuiceVfxPool.Play(Vfx.SprayMist, HeadPoint + transform.right * 0.17f * s - Vector3.up * 0.12f, Quaternion.LookRotation(transform.right * s + Vector3.up * 0.7f), new Color(0.95f, 0.95f, 0.95f), 0.4f);
        }

        void EndChase(bool escaped)
        {
            if (escaped && Target != null) { CatsBus.Do(Feat.Escaped, Target); Target.Zoom("УШЁЛ!"); }
            bool vent = Target != null && Target.InVent;
            Target = null; body.Stop();
            if (vent) { Go(PainterState.Tired); body.Clips.Play("ShakeFist", 0.1f, 1.1f, true); AudioManager.Play(Sfx.PigeonSquawk, transform.position, 0.2f, 0.4f); }
            else { Go(PainterState.LookAround); body.Clips.Play("LookAround", 0.1f, 1f, true); }
        }

        bool InHands(PlayerCat c, float range, float height)
        {
            if (c == null || !c.Free || Time.time < c.Untouchable) return false;
            Vector3 d = c.transform.position - transform.position; float up = d.y; d.y = 0f;
            return d.magnitude < range && up > -0.45f && up < height && (d.magnitude < 0.4f || Vector3.Angle(transform.forward, d) < 75f) && senses.CanSee(c, true);
        }

        void TickWindup(float dt)
        {
            if (Target != null) { bool stuckCat = Target.Paw.Scratching; body.FaceTo(Target.transform.position, stuckCat ? 420f : 160f); body.MoveTo(Target.transform.position, stuckCat ? 4f : 1.5f, 0.5f); }
            if (t < C.grabWindup) return;
            body.Halt();
            if (InHands(Target, C.grabHitRange * (Target != null && Target.Paw.Scratching ? C.clawsStuckReach : 1f), 0.6f)) { Catch(Target); return; }
            Go(PainterState.Miss);
            body.Clips.Act("Miss", 2, null, AfterMiss, 0.04f, 0.92f);
            AudioManager.Play(Sfx.StickSwish, transform.position); AudioManager.Play(Sfx.Thud, transform.position, 0.6f);
        }

        void AfterMiss()
        {
            if (State != PainterState.Miss) return;
            if (Target != null && Target.Free && senses.CanSee(Target, true)) { float keep = chaseFor; StartChase(Target); chaseFor = keep; } else EndChase(true);
        }

        void TickReachUp()
        {
            if (Target == null || !Target.Free) { EndChase(true); return; }
            body.FaceTo(Target.transform.position);
            body.Clips.Play("ReachUp", 0.1f, 1.3f);
            Vector3 d = Target.transform.position - transform.position; d.y = 0f;
            if (d.magnitude > 1.7f || Target.transform.position.y - transform.position.y < 0.3f) { Go(PainterState.Chase); return; }
            if (t < C.reachUpSeconds) return;
            if (InHands(Target, 1.5f, C.reachHeight)) Catch(Target); else Go(PainterState.Chase);
        }

        void Spray()
        {
            sprayAt = Time.time + C.sprayCooldown;
            body.Halt(); body.Hold(Tool.Spray);
            Go(PainterState.Spray);
            var prey = Target;
            AudioManager.Play(Sfx.SprayClick, transform.position);
            body.Clips.Act("Spray", 9, () =>
            {
                if (State != PainterState.Spray) return;
                Vector3 nozzle = body.ToolRoot(Tool.Spray).position;
                Vector3 to = prey != null ? prey.Mid - nozzle : transform.forward;
                AudioManager.Play(Sfx.SprayPssht, nozzle);
                JuiceVfxPool.Play(Vfx.SprayMist, nozzle, Quaternion.LookRotation(to), new Color(0.7f, 0.9f, 1f), 1.6f);
                if (prey != null && senses.CanSee(prey) && to.magnitude < C.sprayRange + 0.6f && Vector3.Angle(transform.forward, new Vector3(to.x, 0f, to.z)) < 22f)
                {
                    prey.Soak(transform.position);
                    CatsBus.Do(Feat.Sprayed, prey);
                    CatsBus.Say(prey.Mid + Vector3.up * 0.5f, "ПШ-Ш-Ш!", new Color(0.7f, 0.9f, 1f));
                }
            }, () => { if (State == PainterState.Spray) { if (Target != null && Target.Free) Go(PainterState.Chase); else EndChase(false); } }, 0.06f, 1.1f, 25);
        }

        // ------------------------------------------------------------------ punishment
        void Catch(PlayerCat c)
        {
            Catches++; underArm = Catches % 2 == 0;
            Carrying = c; Target = null;
            body.Hold(Tool.None);
            bool loot = c.Paw.Loot is RollerLoot;
            c.Seize(body.CarrySocket);
            if (loot) { RollerLoot.Instance.ReturnToHand(); HasRoller = true; }
            bool framed = framedVictim == c; framedVictim = null;
            void Tell() { CatsBus.Do(Feat.Caught, c); if (framed) CatsBus.Say(c.Mid + Vector3.up * 0.7f, "ЭТО НЕ Я!", c.color); }
            CatsFeel.Hit(HeadPoint, 0.45f, 0.07f);
            Anger = Mathf.Max(0f, Anger - 0.7f);
            jail = null; float best = float.MaxValue;
            foreach (var a in SandboxAppliance.All)
            {
                if (a == null || a.Occupant != null || a is ChandelierFan) continue;
                float len = body.PathLength(Front(a));
                if (len < best) { best = len; jail = a; }
            }
            vow = V != null ? V.Swear(this) : Vow.None; scene = CatchScene.Begin(this, c, Tell);
            if (scene != null) { Go(PainterState.Scold); return; }
            Tell(); Go(PainterState.Grab);
            body.Clips.Act("Grab", 3, null, () => { if (State == PainterState.Grab) Go(PainterState.Carry); }, 0.03f, 1.6f);
        }

        static Vector3 Front(SandboxAppliance a) => a.transform.position + a.transform.forward * 0.95f;

        void TickCarry(float dt)
        {
            if (Carrying == null || !Carrying.Held) { Carrying = null; vow = Vow.None; Calm(); return; }
            if (CarryOut()) return;
            if (jail == null || jail.Occupant != null || t > C.maxCarrySeconds || body.Stuck)
            {
                // too far, too heavy, too wriggly: out of the hands it goes
                var c = Carrying;
                if (jail != null && jail.Occupant == null && body.Near(Front(jail), 2.2f)) { Stuff(); return; }
                Carrying = null; body.ClearStuck();
                c.Fly(body.CarrySocket.position, transform.forward * 5f + Vector3.up * 3.5f);
                CatsBus.Say(HeadPoint + Vector3.up * 0.6f, "Брысь!", new Color(0.94f, 0.56f, 0.47f));
                body.Clips.Play("Toss", 0.05f, 1.35f, true);
                Go(PainterState.DustOff); dustFor = 0.6f;
                return;
            }
            bool there = body.MoveTo(Front(jail), C.carrySpeed, 0.45f);
            body.Pace(underArm ? "CarryArm" : "Carry", underArm ? "HoldArm" : "Hold", 0.16f);
            if (there) Stuff();
        }
        float dustFor = 1.3f;

        void Stuff()
        {
            body.Halt(); Go(PainterState.Stuff);
            transform.rotation = Quaternion.LookRotation(new Vector3(jail.transform.position.x - transform.position.x, 0f, jail.transform.position.z - transform.position.z) + transform.forward * 0.01f);
            var c = Carrying; var a = jail;
            body.Clips.Act("Stuff", 9, () =>
            {
                if (State != PainterState.Stuff || c == null || !c.Held) return;
                Carrying = null;
                a.Accept(c, false);
                cheeredUntil = Time.time + C.secondWindSeconds + 2f;
                CatsBus.Say(a.DunkPoint + Vector3.up * 0.7f, a is WashingMachine ? "СТИРКА!" : a is RetroFridge ? "ОСТЫНЬ!" : a is LinenCloset ? "ТАЙМ-АУТ!" : a is Doorstep ? "ЗА ДВЕРЬ!" : "В КОРЗИНУ!", new Color(1f, 0.85f, 0.5f));
            }, () =>
            {
                if (State != PainterState.Stuff) return;
                Go(PainterState.DustOff); dustFor = 0.7f;
                body.Clips.Play("DustOff", 0.08f, 1.25f, true);
                AudioManager.Play(Sfx.WallpaperSlap, transform.position, 0.6f);
            }, 0.05f, 1.35f, 25);
        }

        // ------------------------------------------------------------------ lights out
        void TickToFuse()
        {
            if (!ApartmentLightingController.Instance.Blackout) { Calm(); return; }
            if (t < 0.6f) { body.Stop(); body.Clips.Play("Suspicious", 0.08f, 1.4f); return; }
            var fuse = CatsRound.Instance.fuse;
            body.Hold(Tool.None);
            bool there = body.MoveTo(fuse.Stand, C.darkSpeed, 0.35f);
            body.Pace("Fumble", "Idle", 0.15f);
            if (!there) return;
            transform.rotation = Quaternion.LookRotation(-fuse.transform.forward);
            Go(PainterState.FixFuse); body.Clips.Play("FixFuse", 0.1f, 1.6f);
            AudioManager.Play(Sfx.BreakerClunk, fuse.Point, 0.6f, 1.2f);
        }

        // ------------------------------------------------------------------ no roller, no renovation
        public void RollerStolen(PlayerCat by)
        {
            HasRoller = false; Anger = Mathf.Min(2f, Anger + 0.6f);
            body.Hold(Tool.None); body.Halt();
            suspectSeen = true; Target = by;
            Go(PainterState.NoRoller);
            body.Clips.Play("NoRoller", 0.06f, 1.1f, true);
            Yell("МОЙ ВАЛИК!", Sfx.Sting);
        }

        void TickFetch()
        {
            var loot = RollerLoot.Instance;
            body.Hold(Tool.None);
            if (loot.State == RollerLoot.Where.InHand) { HasRoller = true; Calm(); return; }
            // he follows the dripping paint: knows roughly where, a second late
            tempGuess -= Time.deltaTime;
            if (tempGuess <= 0f || loot.State == RollerLoot.Where.Floor) { tempGuess = 1.1f; suspect = loot.Position; }
            bool there = body.MoveTo(suspect, C.chaseSpeed * 0.9f, 0.7f);
            body.Locomotion("Run");
            if (body.Stuck) { body.ClearStuck(); if (loot.State == RollerLoot.Where.Floor) there = true; }
            if (there && loot.State == RollerLoot.Where.Floor && body.Near(loot.Position, 1.3f))
            {
                if (TiedUp(loot)) return;
                loot.ReturnToHand(); HasRoller = true; body.Hold(Tool.Roller);
                CatsBus.Say(HeadPoint + Vector3.up * 0.6f, "Вот ты где!", new Color(0.96f, 0.93f, 0.86f));
                Calm();
            }
        }

        // ------------------------------------------------------------------ humiliated
        void CheckTraps()
        {
            if (puddleImmune || EmergentMessSystem.Instance == null || State == PainterState.Scripted) return;
            Vector3 p = transform.position;
            if (EmergentMessSystem.IsInGlue(p, out var puddle)) { gluePuddle = puddle; BecomeVictim(Gag.Glue, CatsRound.Instance.LastToyUser(typeof(ToyGlue))); }
            else if (body.Speed > 2.6f && EmergentMessSystem.Instance.IsInPaintPuddle(p, out _)) BecomeVictim(Gag.Slip, (C.chains ? ToyBucket.SpilledBy(p) : null) ?? CatsRound.Instance.LastToyUser(typeof(ToyBucket)));
        }
        GluePuddle gluePuddle;

        public void BecomeVictim(Gag g, PlayerCat by)
        {
            if (!CanBeGagged) return;
            float held = 1f; var trick = TrickOf(g);
            if (Mischief.On)
            {
                held = M.Hold(trick); if (held <= 0f) { immuneUntil = Time.time + C.gagImmunity; M.Refuse(trick, "Знаю я этот фокус!"); return; }
            }
            if (Carrying != null)
            {
                var c = Carrying; Carrying = null;
                c.Fly(body.CarrySocket.position, transform.forward * 4f + Vector3.up * 4f); c.Zoom("ВЫРВАЛСЯ!");
            }
            Target = null; CurrentGag = g; gagPhase = 0; cheeredUntil = 0f;
            body.Hold(Tool.None);
            Vector3 v = body.Velocity; body.Halt(); slide = v * 0.6f;
            Go(PainterState.Gagged);
            Anger = Mathf.Min(2f, Anger + 0.4f);
            body.Face.Shout(0.8f, 1.2f);
            switch (g)
            {
                case Gag.Glue: gagLeft = Mischief.On ? C.rageGlueSeconds * held : C.glueSeconds; slide = Vector3.zero; body.Clips.Play("StuckGlue", 0.08f, 1.5f); AudioManager.Play(Sfx.GlueSquelch, transform.position); break;
                case Gag.Slip: gagLeft = Mathf.Max(C.slipSeconds * held, Mathf.Min(1.75f, C.slipSeconds)); body.Clips.Play("Slip", 0.04f, 0.88f, true); AudioManager.Play(Sfx.SlideWhistle, transform.position); break;
                case Gag.Bonk: gagLeft = Mathf.Max(C.bonkSeconds * held, Mathf.Min(1.75f, C.bonkSeconds)); slide = -v * 0.3f; body.Clips.Play("Bonk", 0.03f, 0.88f, true); break;
                case Gag.Bucket: gagLeft = Mischief.On ? C.rageBucketSeconds * held : C.bucketSeconds; slide = Vector3.zero; break;
            }
            CatsBus.Say(HeadPoint + Vector3.up * 0.8f, g == Gag.Glue ? "ПРИЛИП!" : g == Gag.Slip ? "ВЖУХ!" : g == Gag.Bonk ? "БДЫЩ!" : "КТО ЗДЕСЬ?!", new Color(1f, 0.85f, 0.45f));
            CatsBus.Do(g == Gag.Glue ? Feat.Glued : g == Gag.Slip ? Feat.Slipped : g == Gag.Bonk ? Feat.Bonked : Feat.Bucketed, by);
            if (Mischief.On) M.Landed(trick, by);
        }
        Vector3 slide;
        static Trick TrickOf(Gag g) => g == Gag.Glue ? Trick.Glue : g == Gag.Slip ? Trick.Slip : g == Gag.Bonk ? Trick.Bonk : Trick.Bucket;

        void TickGag(float dt)
        {
            gagLeft -= dt;
            if (slide.sqrMagnitude > 0.01f)
            {
                slide = Vector3.MoveTowards(slide, Vector3.zero, 5f * dt);
                if (body.Sample(transform.position + slide * dt, 0.4f, out var on)) transform.position = on;
            }
            switch (CurrentGag)
            {
                case Gag.Glue:
                    if (gagPhase == 0 && Mathf.Repeat(t, 0.6f) < dt) AudioManager.Play(Sfx.GlueSquelch, transform.position, 0.6f, 0.8f + t * 0.1f);
                    if (gagLeft <= 0f) { if (gluePuddle != null) gluePuddle.Despawn(); AudioManager.Play(Sfx.Pop, transform.position, 1f, 0.6f); Recover(); }
                    break;
                case Gag.Slip: case Gag.Bonk:
                    if (gagPhase == 0 && body.Clips.Finished)
                    {
                        gagPhase = 1; body.Clips.Play("SitDizzy", 0.1f);
                        AudioManager.Play(Sfx.Thud, transform.position); JuiceVfxPool.Play(Vfx.DustPuff, transform.position, Quaternion.identity, null, 1.2f);
                        JuiceVfxPool.Play(Vfx.Dizzy, HeadPoint + Vector3.up * 0.25f, Quaternion.identity, null, 1.4f, gagLeft);
                        CatsFeel.Hit(transform.position, 0.3f);
                    }
                    if (gagPhase == 1 && gagLeft < 0.62f) { gagPhase = 2; body.Clips.Play("GetUp", 0.08f, 1.1f, true); }
                    if (gagLeft <= 0f) Recover();
                    break;
                case Gag.Bucket:
                    if (gagLeft > 1f)
                    {
                        wanderT -= dt;
                        if (wanderT <= 0f) { wanderT = Random.Range(0.6f, 1.1f); wander = transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 2f; AudioManager.Play(Sfx.PotRattle, HeadPoint, 0.8f); }
                        body.MoveTo(wander, 1.7f, 0.2f);
                        body.Clips.Gait("BucketWalk", Mathf.Max(1.2f, body.Speed), 0.12f);
                    }
                    else { body.Stop(); body.Clips.Play("BucketPull", 0.1f, 1.6f); }
                    if (gagLeft <= 0f) Recover();
                    break;
            }
        }

        void Recover()
        {
            CurrentGag = null; gagPhase = 0;
            immuneUntil = Time.time + C.gagImmunity;
            senses.Blind = false;
            Go(PainterState.LookAround);
            body.Clips.Play("ShakeFist", 0.1f, 1f, true);
        }

        // ------------------------------------------------------------------ face
        void Mime()
        {
            var f = body.Face; if (MimeAct(f) || MimeMicro(f)) return;
            Vector3? look = null;
            switch (State)
            {
                case PainterState.Suspicious: case PainterState.Investigate: f.mood = Mood.Suspicious; look = suspect + Vector3.up * 0.3f; break;
                case PainterState.LookAround: f.mood = Anger > 1f ? Mood.Angry : Mood.Suspicious; break;
                case PainterState.Doubt: f.mood = Mood.Confused; look = suspect + Vector3.up * 0.3f; break;
                case PainterState.Chase: case PainterState.Windup: case PainterState.ReachUp: case PainterState.Spray: case PainterState.Grab: case PainterState.Miss: case PainterState.Tired: case PainterState.FetchRoller:
                    f.mood = Mood.Angry; if (Target != null) look = Target.Mid; break;
                case PainterState.Scold: return;                                                          // the scene has his face
                case PainterState.Hurl: f.mood = Mood.Angry; if (Target != null) look = Target.Mid; break;
                case PainterState.Dive: f.mood = t < 0.57f ? Mood.Angry : t < 1.3f ? Mood.Dizzy : Mood.Offended; break;
                // proud and looking ahead; at arm's length he keeps his face away from it; a kick, and he looks after all
                case PainterState.Carry: f.mood = Mood.Triumph; if (Carrying != null && body.Life.Struggle > 0.35f) { f.mood = Mood.Alarmed; look = Carrying.Mid; } else if (!underArm) look = HeadPoint + Quaternion.Euler(0f, 34f, 0f) * transform.forward * 3f; break;
                case PainterState.Stuff: case PainterState.DustOff: case PainterState.Taping: case PainterState.Socking: f.mood = Mood.Triumph; break; case PainterState.Trail: f.mood = Mood.Offended; break; case PainterState.Phone: f.mood = bigStep == 0 ? Mood.Happy : Mathf.Repeat(Time.time, 2.4f) < 1.2f ? Mood.Happy : Mood.Alarmed; foreach (var c in CatsRound.Instance.cats) if (c.Free && senses.CanSee(c, true)) look = c.Mid; break; case PainterState.Papers: case PainterState.Riding: f.mood = Mood.Alarmed; break; case PainterState.Tug: f.mood = t < 0.5f ? Mood.Happy : Mood.Confused; break;
                case PainterState.Admire: f.mood = Mischief.On && M.Stage > 0 ? Temperament : Mood.Triumph; break;
                case PainterState.ToFuse: case PainterState.NoRoller: case PainterState.FixFuse: case PainterState.Errand: case PainterState.Plea: if (State == PainterState.Plea && Target != null) look = Target.Mid; f.mood = Mood.Alarmed; break;
                case PainterState.Gagged: f.mood = CurrentGag == Gag.Glue || CurrentGag == Gag.Bucket ? Mood.Alarmed : Mood.Dizzy; break;
                default: f.mood = Cheered ? Mood.Happy : Mischief.On ? Temperament : Anger > 1f ? Mood.Angry : Mood.Calm; break;
            }
            // his eyes give him away: he glances at any cat he notices while working
            if (State == PainterState.Work && !work.Working)
                foreach (var c in CatsRound.Instance.cats) if (senses.seen01[c.slot] > 0.5f) look = c.Mid;
            if (State == PainterState.Work && glanceT < 1.05f) { f.mood = Mood.Suspicious; look = HeadPoint + (Quaternion.Euler(0f, glanceT < 0.7f ? 125f : -125f, 0f) * transform.forward) * 3f; }
            f.lookAt = look; f.lookWeight = State == PainterState.Suspicious ? 0.7f : 0.85f;
            if (State == PainterState.DustOff && t > dustFor) Calm();
        }

        static Mood Temperament => M.Stage == 0 ? Mood.Calm : M.Stage == 1 ? Mood.Grumpy : Mood.Boiling;

        public void HatVisible(bool on)
        {
            hat ??= SfUtil.FindDeep(transform, "Painter_Hat"); on &= !CatsHouse.Bare;
            if (hat != null) hat.gameObject.SetActive(on);
        }
        Transform hat;
        int finished;

        // ------------------------------------------------------------------ finale
        public void Script(bool on) { if (on) { Go(PainterState.Scripted); body.Halt(); Carrying = null; } else Go(PainterState.Work); }
    }
}
