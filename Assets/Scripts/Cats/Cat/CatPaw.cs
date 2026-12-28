using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Two buttons. Claws: wall or floor, nothing else. Use: throw the roller, pull a friend out, steal the roller, nearest toy, in this order; it works while the claws are busy too.
    /// </summary>
    public class CatPaw : MonoBehaviour
    {
        /// <summary>The old single button, for labs and film scenes in the editor that were written for it.</summary>
        public static bool OneButton;
        float askUntil;
        /// <summary>The player has just asked for a thing.</summary>
        public bool Asking => Time.time < askUntil;
        /// <summary>Clawing a spot where nothing is left to tear, for so long.</summary>
        public float DryFor { get; private set; }
        public enum Offer { None, Throw, Rescue, Steal, Toy, Scratch }

        PlayerCat cat;
        CatsConfig C => CatsConfig.I;

        public Offer Current { get; private set; }
        public CatToy Toy { get; private set; }
        public SandboxAppliance Jail { get; private set; }
        public float RescueProgress { get; private set; }
        public CatLoot Loot { get; set; }
        public bool Scratching { get; private set; }
        /// <summary>The wall or floor under the claws right now.</summary>
        public Panel Sheet => panel;
        public Vector3 WallNormal { get; private set; }
        public bool Rooted => RescueProgress > 0f || stare != null || rolls;
        bool rolls;
        StareDrop stare;
        public bool Posing { get; private set; }
        public Vector3? FaceDir { get; private set; }

        RenovationZone zone; Panel panel;
        float lastNoise, scanT, strikeUntil; ClawWork claws;
        public bool Sliding => claws != null && claws.Sliding;
        Vector3 lastPos;

        void Awake() { cat = GetComponent<PlayerCat>(); claws = new ClawWork(cat); }

        public void Reset()
        {
            Interrupt();
            if (Loot != null) { Loot.Holder = null; Loot = null; }
            lastPos = transform.position;
        }

        public void Interrupt()
        {
            rolls = false; if (stare != null) stare.LetGo(); stare = null; claws?.Stop(0f); Current = Offer.None; Toy = null; Jail = null; RescueProgress = 0f; Scratching = Posing = false; FaceDir = null; zone = null; strikeUntil = askUntil = DryFor = 0f;
        }

        public void DropLoot(Vector3 v) { if (Loot != null) Loot.Release(v); }

        public void Tick(float dt, CatCommands cmd)
        {
            Posing = false; FaceDir = null; if (cat.Boxed) { Interrupt(); lastPos = transform.position; return; }                 // no paws out of a box
            Vector3 step = transform.position - lastPos; step.y = 0f;
            float moved = step.magnitude > 1f ? 0f : step.magnitude;
            lastPos = transform.position;
            scanT -= dt;
            if (OneButton) { cmd.usePressed |= cmd.pawPressed; cmd.useHeld |= cmd.pawHeld; }
            if (scanT <= 0f && (!OneButton || !Scratching || panel != null && panel.floor) && RescueProgress <= 0f)
                { scanT = 0.08f; Scan(); }

            if (Current == Offer.Rescue && Jail != null && Jail.Occupant != null && cmd.useHeld) { Rescue(dt); return; }
            RescueProgress = 0f;
            rolls = Current == Offer.Toy && cmd.useHeld && Loot == null && Toy is ToyLadder lad && lad.CanUse(cat);
            if (rolls) { Posing = true; FaceDir = ((ToyLadder)Toy).Way; askUntil = 0f; claws.Stop(dt); cat.Clips.Gait("Walk", Mathf.Max(0.6f, ((ToyLadder)Toy).Speed), 0.12f); ((ToyLadder)Toy).Push(cat, dt); return; }
            var edge = Current == Offer.Toy && cmd.useHeld && Loot == null && !cat.Innocent && cat.Grounded ? Toy as StareDrop : null; if (stare != null && stare != edge) stare.LetGo(); stare = edge != null && edge.CanUse(cat) ? edge : null;
            if (stare != null)
            {   // slowly, and with the eyes on him
                Vector3 to = stare.Point - transform.position; to.y = 0f; if (to.sqrMagnitude > 0.01f) FaceDir = to; Posing = true; askUntil = 0f; claws.Stop(dt); cat.Clips.Scrub("Nudge", 0.15f + 0.5f * stare.Share + 0.04f * Mathf.Sin(Time.time * 12f), 0.1f); stare.Hold(cat, dt); return;
            }

            if (cmd.usePressed) askUntil = Time.time + (OneButton ? 0.001f : C.useEarly);
            if (Asking && Time.time >= strikeUntil)
            {
                Scan(); if (Current != Offer.None && Current != Offer.Scratch && Current != Offer.Rescue) askUntil = 0f;      // a press a moment too early still counts
                switch (Current)
                {
                    case Offer.Throw:
                        strikeUntil = Time.time + 0.35f;
                        cat.Act("Throw", 6, () => { if (Loot != null) Loot.Throw(cat); cat.Motion.Kick(transform.forward * 2f); cat.Punch(1.6f, 0f, 1.5f, 1.5f); CatsFeel.Rumble(cat, 0.3f, 0.4f, 0.08f); }, 0.35f, 1.3f); cat.Motion.Squash(-2f); claws.Stop(dt);
                        return;
                    case Offer.Steal:
                        cat.Push(transform.forward * 5f); cat.Motion.Slash(0.2f); cat.Motion.Squash(2.6f); cat.Punch(0f, 0f, 0f, 2f); claws.Stop(dt);
                        strikeUntil = Time.time + 0.32f;
                        cat.Act("Steal", 5, () => { if (cat.Free && RollerLoot.Instance != null) RollerLoot.Instance.TryStealBy(cat); }, 0.32f, 1.2f);
                        return;
                    case Offer.Toy:
                        var t = Toy;
                        Vector3 d = t.Point - transform.position; d.y = 0f;
                        if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(t.Backwards ? -d : d);
                        AudioManager.Play(Sfx.StickSwish, transform.position, 0.6f, 1.3f);
                        strikeUntil = Time.time + t.Lock;
                        cat.Act(t.Clip, t.Frame, () => Swat(t), t.Lock, t.Pace); cat.Motion.Slash(0.22f); cat.Motion.Squash(1.8f); claws.Stop(dt);
                        cat.Motion.Touch(t.Point, t.Frame / CharacterAnimator.Fps / t.Pace, t.Touch);
                        return;
                }
            }
            Scratch(dt, cmd, moved);
            if (!Scratching) claws.Stop(dt);
        }

        void Swat(CatToy t)
        {
            if (t == null || !cat.Free || !t.CanUse(cat)) return;
            if (CatsRound.Instance != null) CatsRound.Instance.NoteToy(t, cat);
            t.Use(cat);
            // the paw stops dead on the thing, the body runs into it, the view jolts the same way
            CatsFeel.Hit(t.Point, 0.24f, 0.05f, cat); cat.Motion.Kick(transform.forward * 1.6f - Vector3.up * 0.8f); cat.Motion.Squash(-2.6f); cat.Punch(1.8f, 0f, -1.8f, 2.2f);
            JuiceVfxPool.Play(Vfx.Pow, t.Point - transform.forward * 0.12f, Quaternion.identity, new Color(1f, 0.93f, 0.72f), 0.42f); JuiceVfxPool.Play(Vfx.DustPuff, t.Point, Quaternion.identity, null, 0.35f); AudioManager.Play(Sfx.StickSlap, t.Point, 0.55f, 1.25f);
        }

        void Rescue(float dt)
        {
            if (RescueProgress <= 0f) CatsBus.Hear(transform.position, 5f, Noise.Rescue, cat);
            RescueProgress += dt / C.rescueSeconds;
            FaceDir = Jail.DunkPoint - transform.position; Posing = true;
            cat.Clips.Scrub("Pull", RescueProgress, 0.08f);                    // four yanks, each one bigger than the last
            if (Time.time - lastNoise > 0.35f)
            {
                lastNoise = Time.time;
                AudioManager.Play(Sfx.ClothRustle, Jail.DunkPoint, 0.8f, 1.1f + RescueProgress * 0.4f);
                float pull = 0.6f + RescueProgress; cat.Motion.Kick(-transform.forward * 1.8f * pull); cat.Motion.Squash(2f * pull); cat.Punch(-1.4f * pull, 0f, 0f, 1.4f * pull); CatsFeel.Rumble(cat, 0.25f * pull, 0.4f * pull, 0.1f);
                JuiceVfxPool.Play(Vfx.DustPuff, Jail.DunkPoint, Quaternion.identity, null, 0.4f);
            }
            if (RescueProgress < 1f) return;
            var friend = Jail.Occupant as PlayerCat;
            Jail.Release();
            Interrupt(); CatsFeel.Hit(transform.position, 0.4f, 0.06f, cat); cat.Punch(2.6f, 0f, 0f, 3f); cat.Motion.Squash(-3f);
            CatsBus.Do(Feat.Rescued, cat);
            AudioManager.Play(Sfx.RaidRepelled, transform.position, 0.8f);
            JuiceVfxPool.Play(Vfx.Stars, transform.position + Vector3.up * 0.6f);
            CatsBus.Say(transform.position + Vector3.up * 0.8f, "СВОБОДА!", cat.color);
            cat.Zoom();
            if (friend != null) friend.Zoom();
        }

        // ------------------------------------------------------------------ offers
        void Scan()
        {
            Current = Offer.None; Toy = null; Jail = null;
            Vector3 p = transform.position;
            if (Loot is RollerLoot) foreach (var t in CatToy.All) if (t is ElasticHook hook && hook.CanUse(cat) && new Vector2(hook.Point.x - p.x, hook.Point.z - p.z).magnitude < hook.reach && hook.Point.y - p.y < hook.up && hook.Point.y - p.y > -hook.down) { Toy = hook; Current = Offer.Toy; return; }
            if (Loot != null) { Current = Offer.Throw; return; }
            foreach (var a in SandboxAppliance.All)
            {
                if (a == null || a.Occupant == null || a.Occupant == cat) continue;
                Vector3 d = a.DunkPoint - p;
                if (new Vector2(d.x, d.z).magnitude < 1.5f && Mathf.Abs(d.y) < 2.2f) { Jail = a; Current = Offer.Rescue; return; }
            }
            var his = MicroPranks.On ? MicroPranks.Instance.Close(cat) : null;      // his laces, his boots, his nose: before the roller, and before the can if they are nearer
            var can = Mischief.On ? Mischief.Instance.Can : null;             // the can stands by his elbow: close to it, it goes before the roller
            if (can != null && can.isActiveAndEnabled && can.CanUse(cat) && Mathf.Abs(can.Point.y - p.y) < 0.6f && new Vector2(can.Point.x - p.x, can.Point.z - p.z).magnitude < (his == null ? 0.5f : new Vector2(his.Point.x - p.x, his.Point.z - p.z).magnitude)) { Toy = can; Current = Offer.Toy; return; }
            var thing = CatsHouse.On ? CatsHouse.Instance.Loot : null;            // the thing of the shift at its feet: before the roller in his hand
            if (thing != null && thing.State == CatLoot.Where.Floor && (thing.transform.position - p).sqrMagnitude < 0.8f && thing.TryGetComponent<LootToy>(out var take) && take.CanUse(cat)) { Toy = take; Current = Offer.Toy; return; }
            if (his != null) { Toy = his; Current = Offer.Toy; return; }
            if (RollerLoot.Instance != null && RollerLoot.Instance.CanSteal(cat)) { Current = Offer.Steal; return; }
            float best = float.MaxValue;
            foreach (var t in CatToy.All)
            {
                if (t == null || !t.isActiveAndEnabled || !t.CanUse(cat)) continue;
                Vector3 d = t.Point - p; float flat = new Vector2(d.x, d.z).magnitude;
                if (flat > t.reach + C.useWider || d.y > t.up || d.y < -t.down) continue;
                float score = flat - Vector3.Dot(transform.forward, new Vector3(d.x, 0f, d.z).normalized) * 0.35f;
                if (score < best && Reachable(t)) { best = score; Toy = t; }
            }
            if (Toy != null) { Current = Offer.Toy; return; }
            if (Scratching || Revenge.Reach(cat) || FindZone() != null) Current = Offer.Scratch;
        }

        /// <summary>No swatting through walls.</summary>
        bool Reachable(CatToy t)
        {
            if (!Physics.Linecast(cat.Mid, t.Point, out var h, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore)) return true;
            return h.transform.IsChildOf(t.transform) || (h.point - t.Point).sqrMagnitude < 0.2f;
        }

        RenovationZone FindZone()
        {
            panel = Wreckage.Wall(transform.position + Vector3.up * 0.28f, 0.62f);
            if (panel == null && cat.Grounded) panel = Wreckage.Floor(transform.position);
            return panel?.zone;
        }

        // ------------------------------------------------------------------ claws
        void Scratch(float dt, CatCommands cmd, float moved)
        {
            Scratching = false; WallNormal = Vector3.zero;
            if (Time.time < strikeUntil) { zone = null; return; }              // a button kept down must not turn the strike into clawing
            if (!cmd.pawHeld || Loot != null || OneButton && Current == Offer.Rescue || cat.Innocent) { zone = null; DryFor = 0f; return; }
            if (Revenge.Reach(cat))
            {   // the plastic he has taped over the doorway
                Scratching = true; Posing = cat.Grounded; FaceDir = Revenge.Instance.FaceFilm(cat); zone = null; DryFor = 0f; cat.Clips.Scrub("ScratchWall", Mathf.Repeat(Time.time * 1.7f, 1f), 0.07f); Revenge.Instance.Tear(cat, dt); return;
            }
            if (Revenge.Socked(cat))
            {
                zone = null; if (FindZone() == null) return; Vector3 on = panel.floor ? transform.position : panel.Closest(transform.position + Vector3.up * 0.34f); if (cat.Velocity.magnitude < 1.8f && !panel.floor) { Scratching = true; Posing = cat.Grounded; FaceDir = -panel.n; cat.Clips.Scrub("ScratchWall", Mathf.Repeat(Time.time * 1.7f, 1f), 0.07f); }
                Revenge.Instance.Slip(cat, on); return;
            }
            // a paw pressed on the run starts on the floor: the wall takes over as soon as it is in reach
            if (zone == null || zone.Clean < 0.02f || !StillNear(zone) || panel.floor) zone = FindZone();
            if (zone == null) return;
            Scratching = true; if (Current == Offer.None || OneButton) Current = Offer.Scratch; Posing = cat.Grounded;
            float speed = cat.Velocity.magnitude;
            bool running = speed > 1.8f;
            float metres = running ? moved : C.standingScratchSpeed * dt;
            // only paper within reach can be ruined: on a bare spot the claws rattle on plaster and the bar stands still
            bool paper = Wreckage.Within(panel, panel.floor ? transform.position : panel.Closest(transform.position + Vector3.up * 0.34f), Mischief.Reach); DryFor = paper ? 0f : DryFor + dt;
            if (paper) cat.Wreck(zone, metres * C.clawSwath * (panel.floor ? C.floorScratchMultiplier : C.wallScratchMultiplier * (CatsRound.Instance != null && CatsRound.Instance.Solo ? Mischief.Solo : 1f)) * Mischief.Claws(cat));

            if (!panel.floor)
            {
                WallNormal = panel.n;
                Vector3 hit = panel.Closest(transform.position + Vector3.up * 0.34f);
                if (cat.Grounded) cat.Motion.Wall(hit, panel.n, running);
                bool right = Vector3.Dot(transform.right, -panel.n) > 0f;
                if (running) { claws.Zip(dt, panel, hit, right, speed); cat.Clips.Gait(right ? "ScratchRun" : "ScratchRunL", speed, 0.08f); }
                else if (cat.Grounded) { FaceDir = -panel.n; claws.Rake(dt, panel, hit); }
                else claws.Zip(dt, panel, hit, right, speed);                       // sliding along it in the air
            }
            else
            {
                claws.Dig(dt, panel, running);
                if (running) cat.Clips.Gait("Run", speed, 0.08f); else cat.Clips.Play("ScratchFloor", 0.08f, 2f);
            }
            if (Time.time - lastNoise > 0.45f)
            {
                lastNoise = Time.time;
                CatsBus.Commit(transform.position, cat);
                CatsBus.Hear(transform.position, C.hearScratch, Noise.Scratch, cat);
            }
        }

        bool StillNear(RenovationZone z) => panel != null && panel.zone == z && (panel.floor ? cat.Grounded && Wreckage.Under(panel, transform.position) : panel.Distance(transform.position + Vector3.up * 0.28f) < 0.8f);
    }
}
