using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// The scenes of the angry painter (CatsConfig.mischief): he melts at a cat on his paper, runs to a bell nobody rang, paints the wall pink, and breaks down.
    /// Each scene is one state cut into steps. Whatever ends it, a gag, the clock or a reset, goes through Go() and LeaveAct() puts everything back.
    /// </summary>
    public partial class PainterBrain
    {
        static Mischief M => Mischief.Instance;
        static bool Is(PainterState s) => s == PainterState.Charmed || s == PainterState.Answer || s == PainterState.Pinked || s == PainterState.Breakdown;
        /// <summary>Busy with one of the four scenes: he neither sees nor hears cats.</summary>
        public bool Acting => Is(State);
        public int ActStep => step;
        public PlayerCat Partner => partner;
        /// <summary>What his palms rest on in this step: 1 the cat's back, 2 the wall, 3 a rag on the wall.</summary>
        public int Touching { get; private set; }
        public Vector3 TouchAt { get; private set; } public Vector3 TouchN { get; private set; }

        int step; float st, actHold, charmAgain, wasClip; string wasName; PlayerCat partner; bool rewarded, repeat; Vector3 spot, face; RenovationZone pinkZone;
        int petFx, actFx, wetFx; GameObject crumpled, ragGo, pinkRoller; Vector3 hatV; float hatFly = -1f, wailAt, cooAt;
        static readonly Color Soft = new Color(0.96f, 0.93f, 0.86f), Loud = new Color(0.94f, 0.56f, 0.47f);

        void Step(int s) { step = s; st = 0f; wasClip = -1f; wasName = null; }

        /// <summary>Did the clip on screen pass this frame (30 a second) since the last look? Works for loops too.</summary>
        bool At(string clip, int frame)
        {
            if (body.Clips.Current != clip) return false; float now = body.Clips.ClipTime, f = frame / 30f, from = wasName == clip ? wasClip : -0.0001f;
            if (!body.Clips.Looping) return from < f && now >= f;
            float len = body.Clips.Length; return Mathf.FloorToInt((now - f) / len) > Mathf.FloorToInt((from - f) / len);
        }

        bool Turn(Vector3 dir, float rate = 420f) { dir.y = 0f; if (dir.sqrMagnitude < 0.001f) return true; body.FaceTo(transform.position + dir, rate); return Vector3.Angle(transform.forward, dir) < 4f; }

        /// <summary>The last small step into place: the exact distance the clip was drawn for.</summary>
        void Settle(Vector3 to, float speed) { Vector3 d = to - transform.position; d.y = 0f; float m = Mathf.Min(d.magnitude, speed * Time.deltaTime); if (m > 0.001f) body.Slide(d.normalized * m); }

        void TickActs(float dt)
        {
            st += dt; Touching = 0; body.Stop(); senses.HasNoise = false;
            switch (State) { case PainterState.Charmed: TickCharmed(dt); break; case PainterState.Answer: TickAnswer(dt); break; case PainterState.Pinked: TickPinked(dt); break; case PainterState.Breakdown: TickBreakdown(dt); break; }
            if (Acting) { wasName = body.Clips.Current; wasClip = body.Clips.ClipTime; Hands(); }
        }

        /// <summary>Everything a scene borrowed goes back, however it ended.</summary>
        void LeaveAct(PainterState was)
        {
            MischiefFx.Stop(petFx); MischiefFx.Stop(actFx); MischiefFx.Stop(wetFx); petFx = actFx = wetFx = 0; Touching = 0;
            if (ragGo != null) ragGo.SetActive(false); PinkRoller(false);
            if (was == PainterState.Breakdown) { HatVisible(true); if (crumpled != null) crumpled.SetActive(false); hatFly = -1f; }
            if (was == PainterState.Pinked && M != null) { M.PourDone(12f); }
            if (partner != null) partner.LieFacing = null; partner = null; body.Face.pupils = 1f;
        }

        // ------------------------------------------------------------------ is there a reason to start one?
        /// <summary>While he hangs paper: a cat on it, or pink paint in his tray. True = he is busy with that now.</summary>
        bool Tempted()
        {
            if (!Mischief.On) return false; if (Tracks()) return true;
            if (M.Poured && Time.time - M.WorkedAt < 2f && M.LastZone != null && (transform.position - M.WorkedFrom).magnitude < 1.6f)
            {
                float h = M.Hold(Trick.Pink); if (h <= 0f) { M.Refuse(Trick.Pink, "Знаю я этот фокус!"); M.PourDone(12f); Go(PainterState.Doubt); body.Clips.Play("ShakeFist", 0.1f, 1.2f, true); return true; }
                Go(PainterState.Pinked); partner = M.PouredBy; actHold = C.pinkSeconds * h; repeat = h < 1f; pinkZone = M.LastZone; spot = M.LastWall; face = M.LastN; body.Halt(); Step(0); return true;
            }
            if (Time.time < charmAgain) return false;
            foreach (var c in CatsRound.Instance.cats)
            {
                if (!c.Free || !c.Innocent || c.InnocentFor < 0.25f || Time.time < c.GuiltUntil || M.CleanFor(c) < C.loafCleanSeconds || !M.AtWork(c.transform.position)) continue;
                Vector3 gap = c.transform.position - transform.position; if (Mathf.Abs(gap.y) > 0.5f || new Vector2(gap.x, gap.z).magnitude > 1.9f) continue;                      // he has come to his place and there it lies
                if (!Beside(c.transform.position, transform.position, out var stand)) continue;
                float h = M.Hold(Trick.Loaf); if (h <= 0f) { charmAgain = Time.time + 6f; M.Refuse(Trick.Loaf, "Знаю я этот фокус!"); return false; }
                Go(PainterState.Charmed); partner = c; actHold = C.loafSeconds * h; rewarded = false; spot = stand; body.Halt(); body.Hold(Tool.None); Step(0); arrived = false; return true;
            }
            return false;
        }
        bool arrived;

        /// <summary>The nearest free place exactly an arm away from this cat.</summary>
        public bool Beside(Vector3 cat, Vector3 from, out Vector3 stand)
        {
            stand = from; float best = 9f; foreach (float r in new[] { 0.6f, 0.66f, 0.54f }) if (best > 8f) for (int i = 0; i < 24; i++)
            {
                Vector3 q = cat + Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward * r; q.y = cat.y; if (!body.Sample(q, 0.12f, out var on) || new Vector2(on.x - q.x, on.z - q.z).magnitude > 0.06f) continue;
                float d = (on - from).magnitude; if (d < best) { best = d; stand = on; }
            }
            return best < 9f;
        }

        /// <summary>Somebody is at the door. False = he does not care (busy, or knows better).</summary>
        public bool HearBell(PlayerCat by)
        {
            bool open = State == PainterState.Work || State == PainterState.Admire || State == PainterState.Suspicious || State == PainterState.Investigate || State == PainterState.LookAround || State == PainterState.Doubt || State == PainterState.DustOff;
            if (!Mischief.On || !open || !HasRoller) return false;
            float h = M.Hold(Trick.Bell); if (h <= 0f) { M.Refuse(Trick.Bell, "Больше не открою!"); return false; }
            Target = null; Go(PainterState.Answer); partner = by; repeat = h < 1f; body.Halt(); body.Hold(Tool.None); Step(0); body.Clips.Play("HatOn", 0.1f, 1.5f, true);
            CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Кто там?", Soft); CatsFoley.Voice("Painter_Hm", 1f); Reward(Trick.Bell, Feat.Rang); return true;
        }

        void Reward(Trick k, Feat f, bool open = true) { rewarded = M.Landed(k, partner, open); if (partner != null) CatsBus.Do(f, partner); }

        // ------------------------------------------------------------------ A. a cat on the wallpaper
        void TickCharmed(float dt)
        {
            var c = partner; bool there = c != null && c.Free && c.Innocent; Vector3 d = c != null ? c.transform.position - transform.position : transform.forward; d.y = 0f; Vector3 dir = d.sqrMagnitude > 0.01f ? d.normalized : transform.forward;
            if (step < 3 && !there) { if (step < 2) { Calm(); return; } Snap(); }
            if (step < 3) { c.LieFacing = Vector3.Cross(dir, Vector3.up); }
            if (step == 0 && !arrived)
            {   // round the cat to the side where there is room to squat
                arrived = body.MoveTo(spot, 3f, 0.09f) || st > 1.6f || body.Stuck; body.ClearStuck(); body.Locomotion("Walk"); if (!arrived) return; body.Halt(); Step(0);
            }
            if (step < 3) { Turn(d, 480f); Settle(spot, 1.2f); }
            switch (step)
            {
                case 0:                                                                                 // shoo! ...oh
                    body.Clips.Play("ShooCat", 0.12f, 1f);
                    if (At("ShooCat", 4) || At("ShooCat", 12)) { DemoSound.Play("Shoo_Swish", body.GripPoint); MischiefFx.PlayAt("shoo", body.GripPoint); }
                    if (At("ShooCat", 18)) { CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Кыш… ну ладно.", Soft); CatsFoley.Voice("Painter_Sigh", 1f); }
                    if (body.Clips.Current == "ShooCat" && body.Clips.Finished) { Step(1); body.Clips.Play("PetStart", 0.1f, 1f, true); }
                    break;
                case 1:
                    if (!body.Clips.Finished) break;
                    Step(2); body.Clips.Play("PetCat", 0.1f, 1f, true); petFx = MischiefFx.Play("pet_loop", M.Back(c)); cooAt = 0f; Reward(Trick.Loaf, Feat.Charmed, !CatsRound.Instance.Solo); break;
                case 2:
                    Touching = 1; if (At("PetCat", 0) || At("PetCat", 20) || At("PetCat", 40)) DemoSound.Play("Fur_Pat", c.Mid);
                    if (Time.time > cooAt) { cooAt = Time.time + 3f; CatsFoley.Voice("Painter_Coo", 0.9f); }
                    if (st > actHold) Snap();
                    break;
                default: if (body.Clips.Finished) { charmAgain = Time.time + 5f; Calm(); } break;
            }
        }

        void Snap()
        {
            MischiefFx.Stop(petFx); petFx = 0; if (partner != null) partner.LieFacing = null; MischiefFx.Play("pet_break", M.Top); CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Эй, я же на работе!", Loud); CatsFoley.Voice("Painter_Shout", 0.9f); body.Face.Shout(0.5f);
            if (rewarded && CatsRound.Instance.Solo) M.Open(Trick.Loaf);                                   // alone: the cat walks away to do it itself, and he is not after it
            Step(3); body.Clips.Play("PetSnap", 0.1f, 1f, true);
        }

        // ------------------------------------------------------------------ B. nobody at the door
        float bellSpeed;                                                  // from any corner of the house in about three and a half seconds
        void TickAnswer(float dt)
        {
            var door = SwingingFrontDoor.Instance; if (door == null || door.insidePoint == null) { Calm(); return; } Vector3 into = door.insidePoint.position - door.transform.position; into.y = 0f; into.Normalize();
            Vector3 stand = door.transform.position + into * 0.62f; stand.y = door.insidePoint.position.y;
            switch (step)
            {
                case 0: Turn(door.transform.position - transform.position, 300f); if (st > 0.45f) { bellSpeed = Mathf.Clamp(body.PathLength(stand) / 3.4f, C.bellRun * 0.8f, C.bellRun * 1.4f); Step(1); } break;
                case 1:
                    bool near = body.MoveTo(stand, bellSpeed, 0.16f); body.Locomotion("Hurry"); if (body.Stuck || st > 7f) { body.ClearStuck(); Calm(); return; }
                    if (near) { body.Halt(); Step(2); } break;
                case 2:
                    Settle(stand, 1.5f); if (!Turn(-into, 620f) && st < 0.5f) { body.Clips.Play("Idle", 0.1f); break; }
                    Step(3); body.Clips.Play(repeat ? "Peephole" : "DoorPeek", 0.1f, 1f, true); if (!repeat) DemoSound.Play("Door_Rush", door.transform.position + Vector3.up); break;
                case 3:
                    Settle(stand, 0.6f);
                    if (repeat) { Touching = body.Clips.ClipTime > 0.33f && body.Clips.ClipTime < 1.05f ? 2 : 0; TouchAt = door.transform.position; TouchN = into; if (At("Peephole", 10)) DemoSound.Play("Peep_Cover", HeadPoint); }
                    else { if (At("DoorPeek", 6)) door.OpenFor(1.65f); if (At("DoorPeek", 34)) { MischiefFx.Play("door_nobody", M.Top); CatsFoley.Voice("Painter_Hm", 0.9f); } if (At("DoorPeek", 55)) DemoSound.Play("Door_Slow", door.transform.position + Vector3.up); }
                    if (repeat && At("Peephole", 26)) MischiefFx.Play("door_nobody", M.Top);
                    if (body.Clips.Finished) Calm(); break;
            }
        }

        // ------------------------------------------------------------------ C. pink?!
        void PinkRoller(bool on)
        {
            if (pinkRoller == null) { if (!on || M == null) return; var root = body.ToolRoot(Tool.Roller); pinkRoller = Mischief.Spawn(M.Kit.roller, root.parent, "RollerPink"); pinkRoller.transform.SetLocalPositionAndRotation(root.localPosition, root.localRotation); pinkRoller.transform.localScale = root.localScale; SfUtil.SetLayerRecursive(pinkRoller, gameObject.layer); }
            pinkRoller.SetActive(on); foreach (var r in body.ToolRoot(Tool.Roller).GetComponentsInChildren<Renderer>(true)) r.enabled = !on;
        }
        /// <summary>The roller is really on the wall, not only in the air before it (PainterLife).</summary>
        public bool Rolling => State == PainterState.Pinked && (step == 1 || step == 2);

        void TickPinked(float dt)
        {
            Vector3 side = Vector3.Cross(Vector3.up, face), foot = spot; foot.y = transform.position.y + 0.12f; int lanes = repeat ? 1 : 2; Vector3 Lane(int i) => foot + side * ((i - (lanes - 1) * 0.5f) * 0.56f);
            if (pinkZone == null) { Calm(); return; }
            switch (step)
            {
                case 0:
                    body.Hold(Tool.Roller); Vector3 tray = M.TrayAt - transform.position; Turn(Quaternion.Euler(0f, -14f, 0f) * tray, 520f); body.Clips.Play("DipRoller", 0.12f, 1f);
                    if (At("DipRoller", 7)) { DemoSound.Play("Roller_Dip", M.TrayAt); PinkRoller(true); }
                    if (body.Clips.Current == "DipRoller" && body.Clips.Finished) { Step(1); M.swaths[0].Lay(Lane(0), face); wetFx = MischiefFx.Play("roller_spatter", body.Grip); DemoSound.Play("Paint_Roll", spot); }
                    break;
                case 1: case 2:
                    int lane = step - 1; Turn(-face, 700f); Settle(Lane(lane) + face * 0.72f, 3f); body.Clips.Play("RollWall", 0.12f, 1.2f); M.swaths[lane].Reveal(Mathf.Clamp01((st - 0.08f) / 0.72f));
                    if (st < 0.88f) break;
                    if (lane + 1 < lanes) { Step(2); M.swaths[1].Lay(Lane(1), face); DemoSound.Play("Paint_Roll", spot); break; }
                    MischiefFx.Stop(wetFx); wetFx = 0; Step(3); body.Clips.Play("PinkShock", 0.1f, 1f, true); MischiefFx.Play("pink_shock", M.Top); break;
                case 3:
                    Settle(foot + face * 0.80f, 1f); Turn(-face, 500f);
                    if (At("PinkShock", 14)) { DemoSound.Play("Pink_Drip", body.GripPoint); CatsFoley.Voice("Painter_Pink", 1f, true); }
                    if (At("PinkShock", 30)) { CatsBus.Say(HeadPoint + Vector3.up * 0.75f, "РОЗОВЫЙ?!", new Color(1f, 0.55f, 0.75f)); body.Face.Shout(0.7f, 1.2f); Reward(Trick.Pink, Feat.Pinked); }
                    if (!body.Clips.Finished) break;
                    if (M.BreakDue) { Soak(foot); BreakDown(); return; }                        // that was the last straw: no scrubbing, he snaps right here
                    Step(4); body.Hold(Tool.None); PinkRoller(false); body.Clips.Play("ScrubWall", 0.12f, 1f, true); Rag(); actFx = MischiefFx.Play("scrub", ragGo.transform); break;
                case 4:
                    float k = Mathf.Clamp01(st / Mathf.Max(0.5f, actHold)); int at = lanes == 1 || k < 0.5f ? 0 : 1; Settle(Lane(at) + face * 0.66f, 1.6f); Turn(-face, 500f); Touching = 3; TouchAt = spot; TouchN = face;
                    for (int i = 0; i < lanes; i++) M.swaths[i].Wipe(Mathf.Clamp01(k * lanes - i));
                    if (At("ScrubWall", 0)) DemoSound.Play("Rag_Scrub", spot);
                    if (k < 1f) break;
                    // the wall is soaked through: a piece of it gives up together with the paint
                    Soak(foot); Calm(); break;
            }
        }

        void Soak(Vector3 foot) { if (partner == null) return; partner.Wreck(pinkZone, C.pinkRuin); var p = Wreckage.Wall(transform.position + Vector3.up * 0.3f, 1.4f); if (p != null && p.zone == pinkZone) Wreckage.Rip(p, p.Closest(foot + Vector3.up * 0.8f), partner, RipSize.Strip); }

        void Rag() { if (ragGo == null) ragGo = Mischief.Spawn(M.Kit.rag, null, "Rag"); ragGo.SetActive(true); }

        // ------------------------------------------------------------------ the breakdown
        bool CanBreak => Mischief.On && M.BreakDue && !Acting && Carrying == null && State != PainterState.Gagged && State != PainterState.Dive && State != PainterState.Hurl && State != PainterState.Grab && State != PainterState.Scold && State != PainterState.Stuff && State != PainterState.FixFuse && State != PainterState.Taping && State != PainterState.Teased && !IsBig(State) && MS.TimeRemaining > 3f;

        void BreakDown()
        {
            Target = null; Go(PainterState.Breakdown); body.Halt(); body.Hold(Tool.None); M.BreakStarted(); M.OpenFor(C.breakSeconds + 1.6f); Step(0); body.Clips.Play("AngerFreeze", 0.08f, 1f, true); MischiefFx.Play("breakdown_start", M.Top); CatsBus.Do(Feat.Broke, null);
            if (!Wreckage.SeatByWall(transform.position, body, out spot, out face)) { bool here = (M.LastWall - transform.position).magnitude < 2.2f && Mathf.Abs(M.LastWall.y - transform.position.y) < 2f; face = here ? M.LastN : -transform.forward; spot = here ? new Vector3(M.LastWall.x, transform.position.y, M.LastWall.z) + face * Wreckage.SeatOff : transform.position; }
        }

        void TickBreakdown(float dt)
        {
            HatTick(dt);
            switch (step)
            {
                case 0: if (st < 0.5f) break; Step(1); body.Clips.Play("HatThrow", 0.1f, 1f, true); DemoSound.Play("Hat_Crumple", HeadPoint); break;
                case 1:
                    if (At("HatThrow", 9)) { HatVisible(false); if (crumpled == null) crumpled = Mischief.Spawn(M.Kit.hat, null, "HatCrumpled"); crumpled.SetActive(true); hatFly = -1f; }
                    if (At("HatThrow", 20)) { DemoSound.Play("Hat_Throw", HeadPoint); hatFly = 0f; hatV = transform.forward * 1.5f + Vector3.up * 3.1f; }
                    if (body.Clips.Finished) Step(2); break;
                case 2:                                                                                 // to the only one who understands
                    bool there = body.MoveTo(spot, 2.6f, 0.2f); body.Locomotion("Walk"); if (!there && !body.Stuck && st < 3f) break;
                    body.ClearStuck(); body.Halt(); Step(3); break;
                case 3: Settle(spot, 1.6f); body.Clips.Play("Idle", 0.12f); if (!Turn(-face, 560f) && st < 0.6f) break; Step(4); body.Clips.Play("SitToWall", 0.12f, 1f, true); break;
                case 4: Settle(spot, 1.2f); if (At("SitToWall", 16)) DemoSound.Play("Sit_Down", transform.position); if (!body.Clips.Finished) break; Step(5); body.Clips.Play("WallTalk", 0.1f, 1f, true); actFx = MischiefFx.Play("breakdown_loop", M.Top); wailAt = 0f; CatsBus.Say(HeadPoint + Vector3.up * 0.6f, "Вы одни меня понимаете", Soft); break;
                case 5:
                    Touching = 2; TouchAt = spot - face * Wreckage.SeatOff; TouchN = face; if (At("WallTalk", 10) || At("WallTalk", 46)) DemoSound.Play("Wall_Stroke", HeadPoint);
                    if (Time.time > wailAt) { wailAt = Time.time + 2.4f; CatsFoley.Voice("Painter_Wail", 1f); }
                    if (t < C.breakSeconds - 0.6f) break;
                    MischiefFx.Stop(actFx); actFx = 0; Step(6); body.Clips.Play("CalmDown", 0.15f, 1f, true); CatsFoley.Voice("Painter_Calm", 1f, true); break;
                case 6: if (At("CalmDown", 25)) { CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Я спокоен", Soft); MischiefFx.Play("breakdown_end", M.Top); } if (!body.Clips.Finished) break; Step(7); body.Clips.Play("HatOn", 0.1f, 1f, true); break;
                default:
                    if (At("HatOn", 10)) { if (crumpled != null) crumpled.SetActive(false); hatFly = -1f; HatVisible(true); AudioManager.Play(Sfx.Pop, HeadPoint, 0.5f, 1.2f); }
                    if (!body.Clips.Finished) break;
                    M.CloseSoon(0f); M.Calmed(); Anger = Mathf.Min(Anger, 0.8f); immuneUntil = Time.time + 2f; Calm(); break;
            }
        }

        void HatTick(float dt)
        {
            if (crumpled == null || !crumpled.activeSelf) return; var h = crumpled.transform;
            if (hatFly < 0f) { if (step == 7) { h.position = Vector3.MoveTowards(h.position, body.GripPoint, 9f * dt); } return; }                  // in his hands: Hands() holds it
            float floor = transform.position.y + 0.02f; if (h.position.y <= floor && hatV.y <= 0f) { if (hatFly > 0f && hatV.sqrMagnitude > 0f) AudioManager.Play(Sfx.ClothRustle, h.position, 0.5f, 0.9f); hatV = Vector3.zero; hatFly = step == 7 ? -1f : hatFly; return; }
            hatFly += dt; hatV += Vector3.down * 9.8f * dt; h.position += hatV * dt; h.Rotate(260f * dt, 120f * dt, 0f, Space.World); if (h.position.y < floor) { h.position = new Vector3(h.position.x, floor, h.position.z); h.rotation = Quaternion.Euler(0f, h.eulerAngles.y, 8f); }
        }

        /// <summary>What is between his palms, after the pose of this frame is final (PainterLife calls it).</summary>
        public void Hands()
        {
            if (body.Life == null) return; Vector3 mid = body.Life.BetweenPalms;
            if (State == PainterState.Breakdown && step == 1 && hatFly < 0f && crumpled != null && crumpled.activeSelf) { crumpled.transform.SetPositionAndRotation(mid - Vector3.up * 0.08f, transform.rotation); crumpled.transform.localScale = Vector3.one * (0.85f + 0.1f * Mathf.Sin(Time.time * 40f)); }
            if (Touching == 3 && ragGo != null && ragGo.activeSelf) { Vector3 on = mid - face * Vector3.Dot(mid - spot, face) + face * 0.012f; ragGo.transform.SetPositionAndRotation(on, Quaternion.LookRotation(Vector3.up, face)); }
        }

        /// <summary>His face in a scene. False = the ordinary rules.</summary>
        bool MimeAct(CharacterFace f)
        {
            if (!Acting) return false; Vector3? look = null; float pupils = 1f;
            switch (State)
            {
                case PainterState.Charmed: f.mood = step == 0 ? (body.Clips.ClipTime < 0.6f ? Mood.Suspicious : Mood.Melting) : step < 3 ? Mood.Melting : Mood.Grumpy; if (step == 0 && partner != null) look = partner.Mid; break;
                case PainterState.Answer: f.mood = step < 3 ? Mood.Happy : body.Clips.ClipTime < 1.1f ? Mood.Happy : body.Clips.ClipTime < 1.8f ? Mood.Confused : Mood.Grumpy; if (repeat && step == 3) f.mood = Mood.Suspicious; break;
                case PainterState.Pinked: f.mood = step < 3 ? Mood.Happy : step == 3 ? (body.Clips.ClipTime < 0.23f ? Mood.Happy : body.Clips.ClipTime < 1f ? Mood.Confused : Mood.Alarmed) : Mood.Offended; if (step == 3 && body.Clips.ClipTime > 0.9f) pupils = 0.55f; break;
                case PainterState.Breakdown: f.mood = step < 2 ? Mood.Furious : step < 6 ? Mood.Weepy : body.Clips.Current == "CalmDown" && body.Clips.ClipTime < 0.65f ? Mood.Weepy : Mood.Happy; pupils = step < 2 ? 0.5f : 1f; break;
            }
            f.pupils = pupils; f.lookAt = look; f.lookWeight = 0.5f; return true;
        }
    }
}
