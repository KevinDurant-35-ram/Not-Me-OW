using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// What a cat does when the player does nothing, and how it says what it feels: the innocent acts, idle habits, attention
    /// (ears first, head later), the language of ears and tail, and the two characters. Picture only: detection, noise and controls never ask it.
    /// Order: Animator, CatMotion, this, CharacterFace.
    /// </summary>
    [DefaultExecutionOrder(160)]
    public class CatLife : MonoBehaviour
    {
        /// <summary>One clip set, two cats.</summary>
        [System.Serializable]
        public class Character
        {
            public float headRate = 9f, headLag = 0.2f;        // how fast the head turns, and how long after the ears
            public float wobble = 1f;                          // looseness of ears and tail
            public float poise;                                // degrees: neck up, face level
            public float tailUp;                               // degrees added to the tail root when calm
            public float waddle;                               // degrees the head rolls with every step
            public float landDip = 0.24f, loose = 1f;          // how deep the knees give, how long the body keeps swinging after a turn
            public float haste = 1f;                           // speed of the idle and innocent clips
            public Vector2 patience = new Vector2(4f, 7f);     // quiet seconds before the next habit
            public float[] habits = { 1f, 1f, 1f, 1f, 1f, 1f }; // weights: look, stretch, ear, groom, sit, loaf
        }

        public static Character Ginger() => new Character { headRate = 15f, headLag = 0.1f, wobble = 1.45f, poise = -2f, tailUp = -8f, waddle = 4.5f, landDip = 0.31f, loose = 1.35f, haste = 1.15f, patience = new Vector2(3f, 5.5f), habits = new[] { 1.4f, 1f, 1.6f, 0.4f, 0.8f, 0.8f } };
        public static Character Tuxedo() => new Character { headRate = 5.5f, headLag = 0.3f, wobble = 0.65f, poise = 9f, tailUp = 10f, waddle = 0f, landDip = 0.18f, loose = 0.9f, haste = 0.88f, patience = new Vector2(4f, 7f), habits = new[] { 0.8f, 0.9f, 0.3f, 1.8f, 1.4f, 0.8f } };

        static readonly string[] Habits = { "IdleLook", "IdleStretch", "IdleEar", "IdleGroom", "Innocent", "InnocentLoaf" };
        static readonly string[] Acts = { "Innocent", "InnocentLick", "InnocentLoaf", "InnocentTilt" };
        const int FirstSeated = 2, Loaf = 5;                   // from here on the cat sits
        const int ActLick = 1, ActLoaf = 2, ActTilt = 3;
        const float StareSeconds = 2.2f;                       // looked at for this long: time to overdo it

        public Character self;
        /// <summary>0..1: how hard the painter has been staring during this innocent act.</summary>
        public float Stare01 => Mathf.Clamp01(stare / StareSeconds);

        PlayerCat cat;
        Transform neck, head, earL, earR; Vector3 headUp, headRight;            // in the head bone's own axes
        readonly Transform[] tail = new Transform[8];

        int habit = -1, lastHabit = -1, act = -1; float quiet, wait = 4f, left, stare, actFor;
        bool over;
        // attention
        Vector3 noiseAt; float noiseUntil, glanceUntil, nextGlance;
        Vector3 focus; bool focused; int focusKind; float focusFor;
        float earYawL, earYawR;
        // ears and tail
        float earPitch, tailPitch, hook, lashAmp, lashT, twitch, twitchT, twitchGoal, body, tipUp;

        void Awake()
        {
            cat = GetComponent<PlayerCat>();
            self = cat.slot == 1 ? Tuxedo() : Ginger();
            neck = Find("Neck"); head = Find("Head"); earL = Find("Ear.L"); earR = Find("Ear.R");
            for (int i = 0; i < tail.Length; i++) tail[i] = Find("Tail" + (i + 1));
            if (neck == null || head == null || earL == null || earR == null || tail[7] == null) { Debug.LogWarning("[Cats] CatLife: unexpected skeleton on " + name); enabled = false; return; }
            var back = Quaternion.Inverse(head.rotation); headUp = back * transform.up; headRight = back * transform.right;
        }

        void Start() { cat.Face.Wobble = self.wobble; cat.Motion.landDip = self.landDip; cat.Motion.loose = self.loose; }
        void OnEnable() => CatsBus.Heard += OnHeard;
        void OnDisable() => CatsBus.Heard -= OnHeard;
        Transform Find(string n) => SfUtil.FindDeep(transform, n);

        public void Settle()
        {
            habit = act = -1; quiet = stare = noiseUntil = 0f; over = focused = false; focusKind = 0; wait = Wait();
            cat.Face.drowse = cat.Face.overact = 0f;
        }

        float Wait() => Random.Range(self.patience.x, self.patience.y);

        // ------------------------------------------------------------------ nothing pressed
        static bool Any(in CatCommands c) => c.move.sqrMagnitude > 0.01f || c.jump || c.pawHeld || c.pawPressed || c.useHeld || c.usePressed || c.meow || c.innocent;

        /// <summary>First thing every frame: a button ends the habit before anything else looks at it.</summary>
        public void Listen(in CatCommands c)
        {
            if (!Any(c)) return;
            Drop(); wait = Wait();
        }

        bool InHabit => habit >= 0 && (cat.Clips.Current == Habits[habit] || cat.Clips.Current == "SitDown");

        void Drop()
        {
            if (InHabit) cat.Clips.Play("Idle", 0.1f);
            habit = -1; quiet = 0f; cat.Face.drowse = 0f;
        }

        /// <summary>Called while the cat stands. True = a habit is on screen, leave the clip alone.</summary>
        public bool Idle(float dt, bool calm)
        {
            if (!enabled) return false;
            if (habit >= 0 && !InHabit) { habit = -1; quiet = 0f; }            // something bigger took over
            if (!calm) { Drop(); return false; }
            var clips = cat.Clips;
            if (habit < 0)
            {
                quiet = clips.Current == "Idle" ? quiet + dt : 0f;
                if (quiet < wait) return false;
                Next(false); return true;
            }
            cat.Face.drowse = Mathf.MoveTowards(cat.Face.drowse, clips.Current == Habits[Loaf] ? 0.72f : clips.Current == "IdleGroom" ? 0.5f : 0f, dt * 0.6f);
            if (clips.Current == "SitDown") { if (clips.Finished) Begin(0.12f); return true; }
            left -= dt;
            if (clips.Looping ? left > 0f : !clips.Finished) return true;
            if (habit < FirstSeated) { clips.Play("Idle", 0.25f); habit = -1; quiet = 0f; wait = Wait(); return true; }
            Next(true); return true;
        }

        void Next(bool seated)
        {
            float sum = 0f; for (int i = 0; i < Habits.Length; i++) sum += Weight(i, seated);
            float r = Random.value * sum; int pick = 0;
            for (int i = 0; i < Habits.Length; i++) { float w = Weight(i, seated); if (w <= 0f) continue; pick = i; r -= w; if (r <= 0f) break; }
            habit = lastHabit = pick;
            if (pick >= FirstSeated && !seated) cat.Clips.Play("SitDown", 0.15f, self.haste, true);
            else Begin(pick < FirstSeated && seated ? 0.35f : pick == Loaf ? 0.4f : 0.18f);
        }

        float Weight(int i, bool seated) => i == lastHabit ? 0f : self.habits[i] * (seated && i < FirstSeated ? 0.5f : 1f);    // once down, it mostly stays down

        void Begin(float fade)
        {
            left = Random.Range(5f, 9f) * (habit == Loaf ? 1.6f : 1f);
            cat.Clips.Play(Habits[habit], habit == Loaf ? 0.4f : fade, self.haste, true);
        }

        // ------------------------------------------------------------------ I was just sitting here
        public void BeginInnocent()
        {
            habit = -1; stare = 0f; over = false;
            NextAct();
            cat.Clips.Play("SitDown", 0.08f, 1.3f, true);
        }

        /// <summary>Any act but the previous one.</summary>
        void NextAct() { act = act < 0 ? Random.Range(0, Acts.Length) : (act + Random.Range(1, Acts.Length)) % Acts.Length; actFor = 0f; }

        /// <summary>Every frame while the innocent button is held.</summary>
        public void Innocent(float dt)
        {
            if (!enabled || act < 0) { if (cat.Clips.Current != "SitDown" || cat.Clips.Finished) cat.Clips.Play("Innocent", 0.1f); return; }
            var clips = cat.Clips; actFor += dt; float at = AtInClip;
            stare = Mathf.Clamp(stare + (Watched() ? dt : -0.6f * dt), 0f, StareSeconds * 1.5f);
            if (stare >= StareSeconds) over = true; else if (stare <= 0.4f) { if (over) NextAct(); over = false; }
            if (!over && stare <= 0f && actFor > 8f) NextAct();
            if (clips.Current != "SitDown" || clips.Finished)
            {
                string clip = over ? cat.Own("InnocentOver") : Acts[act]; float pace = self.haste * (over ? 1f : 1f + 0.35f * Stare01);
                if (clips.Current != clip) clips.Play(clip, act == ActLoaf && !over ? 0.3f : 0.18f, pace); else clips.SetSpeed(pace);      // not Play: it would cut a meow short
            }
            // the eyes: huge, except when they close slowly on purpose
            float shut = 0f;
            if (!over && act == ActTilt) shut = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.1f, 0.75f, Mathf.Sin((at - 0.6f) * 2f * Mathf.PI / 1.6f)));      // 96 frames: closed twice, whenever the head is over
            else if (!over && act == ActLick && at < 1.4f) shut = 0.55f;
            else if (!over && act == ActLoaf) shut = 0.4f * (1f - Stare01);
            else if (over && cat.slot == 1) shut = 0.6f;
            cat.Face.drowse = Mathf.MoveTowards(cat.Face.drowse, shut, dt * 5f);
            cat.Face.overact = Stare01;
        }

        float AtInClip => cat.Clips.Length > 0f ? Mathf.Repeat(cat.Clips.ClipTime, cat.Clips.Length) : 0f;

        /// <summary>He is really looking this way. Reads his senses, never touches them.</summary>
        bool Watched()
        {
            var r = CatsRound.Instance; if (r == null || r.painter == null || r.painter.senses == null) return false;
            int i = System.Array.IndexOf(r.cats, cat);
            return i >= 0 && r.painter.senses.seen01[i] > 0.35f;
        }

        // ------------------------------------------------------------------ attention
        void OnHeard(Vector3 p, float radius, Noise kind, PlayerCat by)
        {
            if (by == cat || (p - transform.position).sqrMagnitude > radius * radius) return;
            noiseAt = p + Vector3.up * 0.25f; noiseUntil = Time.time + (kind == Noise.Scratch ? 0.9f : 1.7f);
        }

        /// <summary>Picks one thing worth looking at. Ears go at once, the head follows after a moment.</summary>
        public void Attend(PainterBrain p, bool hunted)
        {
            if (!enabled) return;
            var face = cat.Face; float now = Time.time, dt = Time.deltaTime;
            Vector3 me = transform.position; Vector3 at = Vector3.zero; int kind = 0; float weight = 0.5f;
            bool sly = cat.Clips.Current == "Nudge" && !cat.Clips.Finished;    // the bucket is moving all by itself: look him in the eye
            float d2 = p != null ? (p.transform.position - me).sqrMagnitude : 999f;
            var loot = RollerLoot.Instance; var paw = cat.Paw;

            if (p != null && (sly || cat.Innocent) && d2 < (sly ? 100f : 49f)) { kind = 1; at = p.HeadPoint; weight = InnocentLook(); }
            else if (paw.Scratching) kind = 0;
            else if (loot != null && loot.State == RollerLoot.Where.Air && (loot.transform.position - me).sqrMagnitude < 64f) { kind = 2; at = loot.transform.position; weight = 0.85f; }
            else if (hunted) { kind = 1; at = p.HeadPoint; }
            else if (now < noiseUntil) { kind = 3; at = noiseAt; weight = 0.65f; }
            else if (p != null && d2 < 20f) { kind = 1; at = p.HeadPoint; }
            else if (paw.Current == CatPaw.Offer.Toy && paw.Toy != null) { kind = 4; at = paw.Toy.Point; weight = 0.6f; }
            else if (Friend(now, out at)) { kind = 5; weight = 0.6f; }

            if (kind != focusKind) { focusKind = kind; focusFor = 0f; }
            focusFor += dt; focused = kind != 0; if (focused) focus = at;
            if (cat.Innocent) weight = Mathf.Min(weight, InnocentLook());
            // a habit has the head to itself, unless something really happens
            if (habit >= 0 && (kind == 4 || kind == 5)) weight = 0.15f;
            else if (habit >= 0 && habit != 4 && habit != Loaf) weight *= 0.3f;
            // behind the cat: that is what ears are for
            if (focused && Mathf.Abs(Bearing(at)) > (cat.Velocity.magnitude > 2f ? 125f : 155f)) weight *= 0.25f;
            bool turn = focused && (focusFor >= self.headLag || sly);
            face.lookAt = turn ? at : (Vector3?)null; face.lookWeight = weight; face.lookRate = turn ? self.headRate : 4f;
        }

        float InnocentLook()
        {
            if (!cat.Innocent) return 0.9f;
            if (over) return 0.3f;
            return act == ActLick && AtInClip < 1.4f ? 0.2f : act == ActTilt ? 0.7f : 0.9f;
        }

        /// <summary>Now and then, a look at the other one.</summary>
        bool Friend(float now, out Vector3 at)
        {
            at = Vector3.zero; var r = CatsRound.Instance; var f = r != null ? r.FriendOf(cat) : null;
            if (f == null || !f.gameObject.activeInHierarchy || f.InVent || (f.transform.position - transform.position).sqrMagnitude > 16f) return false;
            if (now > nextGlance) { glanceUntil = now + Random.Range(0.8f, 1.8f); nextGlance = glanceUntil + Random.Range(3f, 7f); }
            at = f.Mid + Vector3.up * 0.15f;
            return now < glanceUntil;
        }

        float Bearing(Vector3 at) { Vector3 d = transform.InverseTransformDirection(at - head.position); return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        // ------------------------------------------------------------------ ears and tail
        static float Ease(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);
        static void Turn(Transform t, float angle, Vector3 axis) { if (angle > 0.02f || angle < -0.02f) t.rotation = Quaternion.AngleAxis(angle, axis) * t.rotation; }

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0f || cat.Clips == null) return;
            bool own = cat.Free && !cat.Tumbling;                              // in hands, in a drum, on the stage of the finale: the clip has it all
            var clips = cat.Clips; var mood = cat.Face.mood; float speed = cat.Velocity.magnitude, fast = Mathf.InverseLerp(2f, 4.5f, speed);
            if (!cat.Innocent && !cat.Scripted) { cat.Face.overact = 0f; if (habit < 0) cat.Face.drowse = 0f; }
            bool moving = clips.Stepping || clips.Current == "Air";
            body = Mathf.MoveTowards(body, own && moving ? 1f : 0f, dt * 6f);

            // ---- what the mood says; the numbers sit on top of the clip
            float ear = 0f, root = 0f, tip = 0f, lash = 0f, nervous = 0f;
            bool hunting = cat.Paw.Current == CatPaw.Offer.Toy || cat.Paw.Current == CatPaw.Offer.Steal || focusKind == 2;
            if (own)
            {
                if (cat.Innocent) { ear = 6f; nervous = Time.time < cat.GuiltUntil ? 1f : 0.25f + 0.75f * Stare01; }      // the tail cannot lie
                else if (cat.Zooming) { ear = -16f; tip = 8f; }
                else if (mood == Mood.Offended) { ear = -26f; root = -30f; lash = 1f; }
                else if (mood == Mood.Alarmed) { ear = -44f; root = Mathf.Lerp(-72f, -22f, fast); tip = -8f; }
                else if (hunting) { ear = 14f; root = -14f; nervous = 1f; }
                else { root = self.tailUp; tip = 20f; if (focused) ear = 6f; }         // up, with a hook at the end
            }
            float k = Ease(10f, dt);
            earPitch = Mathf.Lerp(earPitch, ear, Ease(18f, dt)); tailPitch = Mathf.Lerp(tailPitch, root, Ease(7f, dt)); hook = Mathf.Lerp(hook, tip, Ease(6f, dt)); lashAmp = Mathf.Lerp(lashAmp, lash, k);
            lashT += dt * 9f;
            // the tip: still, still, then two quick flicks
            twitchT -= dt; if (twitchT <= 0f) { twitchGoal = twitchGoal != 0f ? 0f : (Random.value < 0.5f ? -1f : 1f); twitchT = twitchGoal != 0f ? 0.1f : Random.value < 0.5f ? 0.12f : Random.Range(0.4f, 1.3f); }
            twitch = Mathf.Lerp(twitch, twitchGoal * nervous, Ease(24f, dt));

            Vector3 right = transform.right, fwd = transform.forward, up = Vector3.up;
            Turn(tail[0], tailPitch * 0.6f * body, right); Turn(tail[1], tailPitch * 0.4f * body, right);
            for (int i = 0; i < tail.Length; i++)
            {
                float t = i / 7f;
                if (i >= 5) Turn(tail[i], hook * body * (1f - fast), right);
                float side = lashAmp * (6f + 12f * t) * Mathf.Sin(lashT - i * 0.55f) * body + (i >= 5 ? twitch * 17f : 0f);
                Turn(tail[i], side, cat.Innocent || habit >= FirstSeated ? up : fwd);
            }

            // ---- carriage: one cat looks down on you, the other falls over his own feet
            float poise = self.poise * body * (mood == Mood.Alarmed ? 0f : 1f - 0.5f * fast);
            Turn(neck, -poise, right); Turn(head, poise * 0.55f, right);
            if (self.waddle != 0f && clips.Stepping && speed > 0.3f)
            {
                float s = Mathf.Sin(clips.Phase * 2f * Mathf.PI) * self.waddle * body * (1f - 0.6f * fast);
                Turn(neck, -s * 0.8f, fwd); Turn(head, s * 1.4f, fwd);
            }

            // ---- ears: straight to the sound, each on its own
            float yaw = own && focused ? Bearing(focus) : 0f, l = 0f, r = 0f;
            if (own && focused) { l = Mathf.Clamp(yaw, -85f, 28f); r = Mathf.Clamp(yaw, -28f, 85f); if (cat.Face.lookAt.HasValue) { l *= 0.45f; r *= 0.45f; } }     // once the head is there the ears relax
            float quick = Ease(26f, dt); earYawL = Mathf.Lerp(earYawL, l, quick); earYawR = Mathf.Lerp(earYawR, r, quick);
            Vector3 top = head.rotation * headUp, across = head.rotation * headRight;
            Turn(earL, earYawL, top); Turn(earR, earYawR, top);
            Turn(earL, earPitch, across); Turn(earR, earPitch, across);
        }
    }
}
