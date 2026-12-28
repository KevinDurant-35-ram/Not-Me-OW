using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// What claws and paper do to each other while the button is held. Three verbs:
    /// Rake - on the spot, a phrase of short rips that grows and ends with a leap up the wall and a slide down on the claws;
    /// Zip - along the wall at a run, one long ribbon unzips behind the paw;
    /// Dig - the floor flies out between the hind legs.
    /// The paper always hangs on a real paw. Only the picture lives here: damage per second is counted by CatPaw and does not depend on any of this,
    /// and the cat's body in the world stays on the floor while its picture climbs, so the painter's reach is unchanged.
    /// </summary>
    public class ClawWork
    {
        const float Fresh = 0.9f;
        readonly PlayerCat cat;
        enum Do { None, Rake, Slide, Zip, Dig }
        Do now; float t, idle = 9f, height, run, tick, loud, markAt; int beat, paw, streak, strokes; float ceiling; bool first, ripped, strained; Panel wall; PaperStrip ribbon; Vector3 anchor, held; float ribbonTop, ribbonWide;

        /// <summary>On the way down the wall: the eyes show it was not quite planned.</summary>
        public bool Sliding => now == Do.Slide && height > 0.08f;
        bool Quick => cat.slot == 0;
        int Phrase => Quick ? 3 : 2;
        CatMotion M => cat.Motion;

        public ClawWork(PlayerCat c) { cat = c; }

        /// <summary>The button is up, or something took over: the paper lets go, the picture comes down.</summary>
        public void Stop(float dt)
        {
            idle += dt;
            if (now == Do.None) return;
            if (dt > 0f && strokes >= 4 && now != Do.Zip && now != Do.Dig) cat.Flick(wall);                         // a scrap always sticks to the paw
            strokes = 0; if (now == Do.Slide) PaperSound.SlideOff(cat);
            LetGo(wall != null ? wall.n * 1.2f + Vector3.up * 0.6f : Vector3.up, false);
            if (height > 0.15f) { M.Squash(-2f); }
            now = Do.None; height = 0f; M.Climb(0f, 14f); M.Grip(Vector3.zero, Vector3.zero, 0f); M.Strain(Vector3.zero); idle = 0f; run = 0f; wall = null;
        }

        void Begin(Do d) { now = d; t = 0f; ripped = strained = false; tick = loud = 0f; }

        // ------------------------------------------------------------------ on the spot
        public void Rake(float dt, Panel p, Vector3 hit)
        {
            if (p != wall) { LetGo(p.n, false); wall = p; if (now == Do.Rake || now == Do.Slide) Begin(Do.Rake); }
            if (now != Do.Rake && now != Do.Slide)
            {
                LetGo(p.n, false); first = true; beat = 0; if (idle > Fresh) streak = 0; Begin(Do.Rake);
                // the press itself is felt at once: the body slaps the wall
                M.Kick(-p.n * 1.5f + Vector3.up * 0.8f); M.Squash(-1.3f); cat.Punch(0.9f, 0f, 0f, 0.8f);
                AudioManager.Play(Sfx.Thud, hit, 0.3f, 1.8f); CatsFeel.Rumble(cat, 0.15f, 0.3f, 0.05f);
            }
            t += dt;
            if (now == Do.Slide) { Slide(dt, hit); return; }

            // hook, pull, rip, breathe. The first rip after a press is short: the answer must come before the finger expects it
            float len = (Quick ? 0.66f : 0.84f) * (first ? 0.4f : 1f), k = t / len; const float Hook = 0.16f, Snap = 0.56f, Down = 0.72f; bool left = paw % 2 == 0;
            // the clip has 12 frames per stroke: 0 reach, 3 hook, 7 hanging on the paper, 9 torn off, 12 the other paw is up
            float f = k < Hook ? Mathf.Lerp(0f, 3f, k / Hook) : k < Snap ? Mathf.Lerp(3f, 7f, Mathf.Pow((k - Hook) / (Snap - Hook), 0.7f)) + Mathf.Sin(t * 95f) * 0.22f * (k - Hook) : k < Down ? Mathf.Lerp(7f, 9f, (k - Snap) / (Down - Snap)) : Mathf.Lerp(9f, 12f, (k - Down) / (1f - Down));
            cat.Clips.Scrub("ScratchWall", (paw % 4 * 12f + Mathf.Min(f, 11.99f)) / 48f, 0.07f);
            Vector3 at = Flat(p, M.Paw(left)), out_ = p.n;
            if (t - dt <= 0f) { bool paper = Paper(p, at); if (paper) PaperSound.Hook(cat, at, 0.55f + 0.06f * Mathf.Min(streak, 5)); Mark(at, Vector3.up); Catch(p, at, paper ? 0.26f + 0.03f * Mathf.Min(streak, 4) : 0f); }
            if (k < Snap)
            {
                float pull = Mathf.Clamp01((k - Hook) / (Snap - Hook)); pull *= pull;
                if (!strained && k > Hook && !first && ribbon != null) { strained = true; PaperSound.Strain(cat, at, Mathf.Min(streak, 5) / 5f); }        // the ear hears it hold before the eye sees it go
                M.Strain(out_ * 0.12f * pull - Vector3.up * 0.045f * pull);                                    // hangs its weight on the paper
                Draw(p, at + out_ * (0.03f + 0.17f * pull), 0.15f * pull, 0.02f + 0.14f * pull);
            }
            else
            {
                M.Strain(Vector3.zero);
                if (!ripped)
                {
                    ripped = true; M.Slash(0.12f);
                    Wreckage.Rip(p, at, cat, RipSize.Small, held: ribbon != null, pitch: 1f + 0.07f * Mathf.Min(streak, 5));
                    float power = 0.7f + 0.12f * Mathf.Min(streak, 4); streak++;
                    M.Kick(out_ * 1.9f * power - Vector3.up * 1.3f * power + p.u * (left ? 0.7f : -0.7f)); M.Squash(-1.6f * power);
                    cat.Punch(1.3f * power, 0f, (left ? 1f : -1f) * 1.1f * power, 1.1f * power);
                }
                // the tear runs up from the paw while the paw goes down: the strip gets longer at both ends
                float go = Mathf.Clamp01((k - Snap) / 0.34f); if (ribbon != null) { Draw(p, at + out_ * (0.13f + 0.12f * go), 0.22f * go, Mathf.Lerp(0.09f, ribbonTop, go)); if (go >= 1f) LetGo(out_ * 1.7f + Vector3.up * 1.1f + p.u * (left ? 0.5f : -0.5f), ribbonTop > 0.7f); }
            }
            if (k < 1f) return;
            first = false; paw++; beat++; strokes++; Begin(Do.Rake);
            bool low = Around(p, hit, 0.2f, 1.0f), high = Around(p, hit, 1.0f, 2.2f);
            if (high && (beat >= Phrase || !low) && Above(p)) { beat = 0; Begin(Do.Slide); } else if (beat >= Phrase) beat = 0;
        }

        /// <summary>The end of the phrase: crouch, leap up the wall, hang by the claws, and all the way down with the paper.</summary>
        void Slide(float dt, Vector3 hit)
        {
            var p = wall; Vector3 n = p.n;
            float crouch = 0.13f, leap = 0.22f, hang = Quick ? 0.16f : 0.24f, slide = Quick ? 0.72f : 0.88f, rest = 0.24f, top = Mathf.Min(ceiling, Quick ? 0.95f : 1.1f);
            float a = t, was = height; float t1 = crouch, t2 = t1 + leap, t3 = t2 + hang, t4 = t3 + slide;
            // 48 frames: gather, leap, hang by both paws, all the way down with the hind paws pedalling, sit into the floor
            cat.Clips.Scrub("ScratchSlide", (a < t1 ? 7f * a / t1 : a < t2 ? 7f + 7f * (a - t1) / leap : a < t3 ? 14f + 6f * (a - t2) / hang : a < t4 ? 20f + 20f * (a - t3) / slide : 40f + 8f * Mathf.Clamp01((a - t4) / rest)) / 48f, 0.07f);
            if (a < t1) { M.Climb(-0.05f, 30f); if (a - dt <= 0f) { M.Squash(-2.4f); AudioManager.Play(Sfx.StickSwish, hit, 0.3f, 1.5f); } return; }
            if (a < t2)
            {
                float k = (a - t1) / leap; if (a - dt < t1) { M.Squash(4.2f); cat.Punch(-2f, 0f, 0f, 2f); AudioManager.Play(Sfx.Whoosh, hit, 0.45f, 1.45f); }
                height = top * (1f - (1f - k) * (1f - k)); M.Climb(height, 60f); Reach(p, hit, 1f); return;
            }
            if (a < t3)
            {
                height = top; M.Climb(height + Mathf.Sin(a * 90f) * 0.006f, 60f); Reach(p, hit, 1f);
                if (a - dt < t2)
                {
                    Vector3 at = Grip(p, hit); AudioManager.Play(Sfx.Thud, at, 0.32f, 1.6f); PaperSound.Hook(cat, at, 1f); PaperSound.Strain(cat, at, 1f); M.Kick(-n * 1.2f); M.Slash(slide + 0.1f); CatsFeel.Rumble(cat, 0.3f, 0.5f, 0.07f);
                    JuiceVfxPool.Play(Vfx.DustPuff, at, Quaternion.LookRotation(n), null, 0.35f); Catch(p, at + Vector3.up * 0.06f, 0.46f); markAt = height; tick = 0f; cat.Face.Shout(slide + 0.1f, 0.6f);
                }
                Draw(p, Grip(p, hit) + n * 0.05f, 0.03f, 0.02f); return;
            }
            if (a < t4)
            {
                float k = (a - t3) / slide; height = top * (1f - k * k); M.Climb(height, 70f); Reach(p, hit, 1f); M.Strain(n * 0.05f);
                Vector3 at = Grip(p, hit); tick -= dt; loud -= dt; if (!strained) { strained = true; PaperSound.Slide(cat, at); }
                if (tick <= 0f) { tick = 0.03f; Wreckage.Rip(p, at, cat, null, held: true, quiet: true, share: 0.03f / Mathf.Max(0.03f, t4 - a), narrow: true); }
                if (loud <= 0f) { loud = 0.07f; PaperBits.Burst(p, at, n * 1.1f + Vector3.up * 0.9f, 3, 1f + k, 0.1f); CatsFeel.Rumble(cat, 0.2f, 0.45f, 0.09f); }
                if (markAt - height > 0.2f) { markAt = height; Mark(at, Vector3.up); }
                Draw(p, at + n * (0.05f + 0.2f * k), 0.16f + 0.2f * k, 0.05f);
                return;
            }
            if (!ripped)
            {
                ripped = true; height = 0f; M.Climb(0f, 60f); M.Grip(Vector3.zero, Vector3.zero, 0f); M.Strain(Vector3.zero);
                Wreckage.Rip(p, hit, cat, RipSize.Strip, held: true, pitch: 0.9f);
                M.Squash(-4.6f); M.Kick(n * 1.4f - Vector3.up * 1.6f); cat.Punch(3.2f, 0f, 0f, -2.4f); streak = 0;
                AudioManager.Play(Sfx.Thud, hit, 0.7f, 1.15f); JuiceVfxPool.Play(Vfx.DustPuff, cat.transform.position, Quaternion.identity, null, 0.9f);
                LetGo(n * 0.5f + Vector3.down * 0.4f, true);                                                    // and the whole length folds over the cat
            }
            if (a > t4 + rest) { paw++; Begin(Do.Rake); }
        }

        // ------------------------------------------------------------------ at a run
        public void Zip(float dt, Panel p, Vector3 hit, bool right, float speed)
        {
            if (now != Do.Zip || p != wall) { if (now != Do.Zip) { M.Climb(0f, 14f); M.Grip(Vector3.zero, Vector3.zero, 0f); M.Strain(Vector3.zero); height = 0f; M.Kick(-p.n * 1.2f); cat.Punch(0.6f, 0f, right ? 1.4f : -1.4f, 1f); AudioManager.Play(Sfx.Thud, hit, 0.28f, 1.8f); run = 0f; } LetGo(p.n * 1.5f, false); wall = p; Begin(Do.Zip); }
            run += speed * dt; t += dt; tick -= dt; loud -= dt; markAt -= speed * dt; Vector3 at = Flat(p, hit), dir = Vector3.ProjectOnPlane(cat.Velocity, p.n); dir.y = 0f; dir.Normalize();
            if (markAt <= 0f) { markAt = 0.24f; Mark(at, dir); }
            bool sound = loud <= 0f, paper = Paper(p, at + dir * 0.3f); PaperSound.Unzip(cat, at, speed, run, paper || ribbon != null);
            if (tick <= 0f || sound) { tick = 0.05f; Wreckage.Rip(p, at - dir * 0.12f, cat, sound ? RipSize.Small : (RipSize?)null, held: true, quiet: !sound, flat: true, pitch: 1.05f + Mathf.Min(0.45f, run * 0.045f), volume: 0.34f); }
            if (sound) { loud = 0.13f; CatsFeel.Rumble(cat, 0.12f, 0.35f, 0.15f); M.Kick(p.n * 0.35f); }
            // the ribbon streams back from the claws and gets longer until its own weight tears it off
            if (ribbon == null && paper) { ribbon = Wreckage.Ribbon(p); ribbonWide = 0.24f; t = 0f; held = at; anchor = at; }
            if (ribbon != null)
            {
                float len = Mathf.Min(1.5f, 0.15f + t * speed * 0.75f); Vector3 back = -dir, tail = at + back * len + p.n * (0.14f + 0.34f * len + Mathf.Sin(Time.time * 17f) * 0.12f * len) + Vector3.up * (0.10f + Mathf.Sin(Time.time * 11f) * 0.08f) * len;
                ribbon.Stretch(at + p.n * 0.02f, tail, p.n, ribbonWide, 0.16f + Mathf.Sin(Time.time * 23f + 1f) * 0.16f, p.On(at), p, true);
                if (len >= 1.5f) PaperSound.Snap(at); if (len >= 1.5f) LetGo(back * 0.5f + dir * speed * 0.45f + p.n * 1.3f + Vector3.up * 0.9f, true);
            }
        }

        // ------------------------------------------------------------------ the floor
        public void Dig(float dt, Panel p, bool running)
        {
           
            if (now != Do.Dig || p != wall) { LetGo(Vector3.up, false); M.Climb(0f, 14f); M.Grip(Vector3.zero, Vector3.zero, 0f); M.Strain(Vector3.zero); height = 0f; wall = p; Begin(Do.Dig); M.Squash(-1.6f); run = 0f; }
            tick -= dt; run += dt; Vector3 f = cat.transform.forward, at = cat.transform.position + f * 0.2f;
            if (tick > 0f) return;
            tick = running ? 0.22f : Mathf.Lerp(0.24f, 0.13f, run / 1.2f); paw++;                              // the longer it digs the wilder it gets
            Wreckage.Rip(p, at, cat, RipSize.Small, held: true, pitch: 0.85f + Mathf.Min(0.35f, run * 0.15f), volume: 0.75f);
            JuiceVfxPool.Play(Vfx.WoodChips, cat.transform.position - f * 0.15f + Vector3.up * 0.08f, Quaternion.LookRotation(-f + Vector3.up * 0.9f), null, 0.75f);
            Wreckage.Toss(p, cat.transform.position - f * 0.12f + Vector3.up * 0.1f, -f * Random.Range(1.8f, 3.2f) + Vector3.up * Random.Range(2.2f, 3.4f) + cat.transform.right * Random.Range(-1f, 1f));
            if (paw % 2 == 0) JuiceVfxPool.Play(Vfx.DustPuff, cat.transform.position - f * 0.2f, Quaternion.identity, null, 0.4f);
            if (!running) { M.Kick(-Vector3.up * 1.1f + cat.transform.right * (paw % 2 == 0 ? 0.6f : -0.6f)); M.Squash(paw % 2 == 0 ? 1.1f : -1.1f); }
            cat.Punch(0.5f, 0f, paw % 2 == 0 ? 0.5f : -0.5f, 0.3f);
        }

        // ------------------------------------------------------------------ paper in the claws
        static Vector3 Flat(Panel p, Vector3 w) { var m = p.On(w); return p.World(new Vector2(Mathf.Clamp(m.x, 0.05f, p.size.x - 0.05f), Mathf.Clamp(m.y, 0.08f, p.size.y - 0.08f))); }
        Vector3 Grip(Panel p, Vector3 hit) => Flat(p, hit + Vector3.up * (height + 0.24f));
        void Reach(Panel p, Vector3 hit, float w) { Vector3 g = Grip(p, hit) + p.n * 0.045f; M.Grip(g - cat.transform.right * 0.075f, g + cat.transform.right * 0.075f, w); }
        void Mark(Vector3 at, Vector3 dir) { if (ClawMarks.Instance != null && Paper(wall, at)) ClawMarks.Instance.Add(at, wall.n, dir, wall.zone, wall); }
        static bool Paper(Panel p, Vector3 at) => p.Whole(p.On(at), 0.25f, 0.25f);
        static bool Around(Panel p, Vector3 hit, float lo, float hi) { var m = p.On(hit); return p.Whole(new Vector2(m.x, (lo + hi) * 0.5f), 0.22f, (hi - lo) * 0.5f); }

        /// <summary>Room for the leap: cabinets, shelves and slopes stop it, and a short hop is not worth it.</summary>
        bool Above(Panel p)
        {
            Vector3 from = cat.transform.position + p.n * 0.05f + Vector3.up * 0.4f; float want = 1.25f;
            ceiling = Physics.SphereCast(from, 0.13f, Vector3.up, out var h, want + 0.35f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore) ? h.distance - 0.32f : want;
            ceiling = Mathf.Min(ceiling, p.origin.y + p.size.y - cat.transform.position.y - 0.85f); return ceiling > 0.4f;
        }

        void Catch(Panel p, Vector3 at, float wide)
        {
            LetGo(p.n, false); if (wide <= 0f) return;
            ribbon = Wreckage.Ribbon(p); ribbonWide = wide; anchor = at; ribbonTop = Mathf.Clamp(0.45f + 0.14f * streak, 0.4f, Mathf.Max(0.4f, p.size.y - p.On(at).y - 0.05f));
        }

        /// <summary>From the edge that still holds on the wall down to the paw.</summary>
        void Draw(Panel p, Vector3 pawAt, float bow, float up) { if (ribbon != null) ribbon.Stretch(anchor + Vector3.up * up + p.n * 0.012f, pawAt, p.n, ribbonWide, bow, p.On(anchor + Vector3.up * up), p, false); }

        void LetGo(Vector3 v, bool big) { if (ribbon == null) return; Wreckage.Release(ribbon, wall, v, big); ribbon = null; }
    }
}
