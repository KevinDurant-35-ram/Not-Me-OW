using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// A cat driven by a player. Inherits PestBaseAI only so the household appliances accept it; the whole Update is its own,
    /// so none of the old AI states (panic runs, taunts, long stuns) ever take the controls away.
    /// </summary>
    public class PlayerCat : PestBaseAI
    {
        public int slot;
        public string displayName = "Рыжий";
        public Color color = new Color(0.95f, 0.56f, 0.2f);
        public CatCamera cam;

        public ICatInput Input { get; set; }
        public CatCommands Cmd { get; private set; }
        public CharacterAnimator Clips { get; private set; }
        public CharacterFace Face { get; private set; }
        public CatPaw Paw { get; private set; }
        public CatMotion Motion { get; private set; }
        public CatLife Life { get; private set; }
        public Vector3 Velocity => vel;
        public bool Grounded { get; private set; }
        public bool Free => State == PestState.Active && !InVent && !Scripted && !Riding;
        public bool Jailed => State == PestState.InAppliance;
        public bool Held => State == PestState.Grabbed;
        public bool InVent { get; set; }
        /// <summary>Sitting on the painter's hat: the stick steers him (PainterBrain.Micro).</summary>
        public bool Riding { get; private set; }
        /// <summary>Under a cardboard box (ToyCarton): slow, and nobody to be seen.</summary>
        public bool Boxed { get; set; }
        /// <summary>Where the driver wants to go, on the floor, 0..1 long.</summary>
        public Vector3 Steer { get; private set; }
        /// <summary>Finale / menu: the round controller poses the cat.</summary>
        public bool Scripted { get; set; }
        public bool Innocent { get; private set; }
        public float InnocentFor { get; private set; }
        /// <summary>While the painter pets it, the cat lies with its head this way.</summary>
        public Vector3? LieFacing { get; set; }
        bool loaf;
        public bool Tumbling => Time.time < tumbleUntil;
        public bool Zooming => Time.time < zoomUntil;
        public bool Dirty => Time.time < dirtyUntil;
        /// <summary>Cannot be grabbed before this time.</summary>
        public float Untouchable { get; set; }
        /// <summary>The painter knows this one did it, until then.</summary>
        public float GuiltUntil { get; set; }
        /// <summary>Up is positive, metres per second.</summary>
        public float FallSpeed => Grounded ? 0f : fall;
        /// <summary>A push of this player's own camera.</summary>
        public void Punch(float pitch, float yaw, float roll, float zoom) { if (cam != null) cam.Punch(pitch, yaw, roll, zoom); }
        public Vector3 Mid => transform.position + Vector3.up * 0.22f;

        CatsConfig C => CatsConfig.I;
        protected override bool UsesAgent => false;

        CharacterController cc;
        Vector3 vel;
        float fall, jumpBuffer, coyote, meowUntil, zoomUntil, dirtyUntil, wetUntil, icyUntil, tumbleUntil, driftUntil, landUntil, unprinted, actUntil, airFor, showUntil;
        bool jumped, driftRight, shakeDue;
        Color dirtyColor;

        protected override void Awake()
        {
            // costumes of the old pests (sock, ice cap) look for this pivot
            var head = SfUtil.FindDeep(transform, "Head");
            if (head != null && SfUtil.FindDeep(transform, "Head_Pivot") == null)
            {
                var hp = new GameObject("Head_Pivot").transform;
                hp.SetPositionAndRotation(head.position, transform.rotation);
                hp.SetParent(head, true);
            }
            base.Awake();
            kind = PestKind.Cat; centerHeight = 0.22f; holdScale = 1f;
            Anim.enabled = false;
            foreach (var f in GetComponents<PestFoley>()) f.enabled = false;
            Nausea.enabled = false;
            cc = GetComponent<CharacterController>();
            Clips = GetComponent<CharacterAnimator>();
            Face = SfUtil.GetOrAdd<CharacterFace>(gameObject);
            Paw = SfUtil.GetOrAdd<CatPaw>(gameObject);
            Motion = SfUtil.GetOrAdd<CatMotion>(gameObject);
            Life = SfUtil.GetOrAdd<CatLife>(gameObject);
            Clips.PawDown += OnPaw;
        }

        public override void ResetForRound(bool full)
        {
            base.ResetForRound(full);
            vel = Vector3.zero; fall = 0f; InVent = Riding = Boxed = false; Innocent = false; InnocentFor = 0f;
            zoomUntil = dirtyUntil = wetUntil = icyUntil = tumbleUntil = driftUntil = meowUntil = GuiltUntil = Untouchable = actUntil = showUntil = 0f; shakeDue = false;
            Paw.Reset(); Life.Settle();
            Physics.SyncTransforms();
            Clips.Play("Idle", 0f);
        }

        // ------------------------------------------------------------------ what the world does to the cat
        public override void Glue(float seconds) { }                                    // glue slows a player down, never freezes them (see Move)
        public override void Freeze(float seconds) { icyUntil = Time.time + 1.6f; }     // the fridge's ice cube: skating, not waiting
        public override void OnPainted() { SetDirty(Coat != null ? Coat.PaintColor : Color.white); }

        public void SetDirty(Color c)
        {
            if (!C.dirtyPaws) return;
            dirtyColor = c; dirtyUntil = Time.time + C.dirtyPawSeconds;
        }

        public void Zoom(string why = null)
        {
            if (!C.zoomies) return;
            if (!Zooming)
            {
                AudioManager.Play(Sfx.SpeedBoost, transform.position, 0.6f, 1.2f);
                if (why != null) CatsBus.Say(Mid + Vector3.up * 0.4f, why, color);
            }
            zoomUntil = Time.time + C.zoomSeconds;
        }

        /// <summary>Spray bottle: knocked off the furniture, soaked and insulted.</summary>
        public void Soak(Vector3 from)
        {
            if (!Free) return;
            Vector3 d = transform.position - from; d.y = 0f;
            d = d.sqrMagnitude > 0.01f ? d.normalized : transform.forward;
            Paw.DropLoot(d * 2f + Vector3.up * 2f);
            vel = d * 4.5f; fall = 2.5f; Grounded = false; Innocent = false;
            wetUntil = Time.time + 3f; actUntil = 0f; tumbleUntil = Time.time + 0.45f;
            Clips.Play("PopOut", 0.05f, 1.2f, true); shakeDue = true;
            Face.Shout(0.5f);
            AudioManager.Play(Sfx.CatHiss, transform.position);
            AudioManager.Play(Sfx.Splash, transform.position, 0.7f, 1.2f);
            JuiceVfxPool.Play(Vfx.WaterGeyser, Mid, Quaternion.LookRotation(Vector3.up), null, 0.35f);
        }

        /// <summary>Where it was when the hands closed: from there the picture flies into them (PainterLife).</summary>
        public Vector3 SeizedAt { get; private set; }
        public Quaternion SeizedRot { get; private set; } = Quaternion.identity;
        PainterLife captor;

        /// <summary>The painter's hands close.</summary>
        public void Seize(Transform socket)
        {
            SeizedAt = transform.position; SeizedRot = transform.rotation;
            Innocent = false; actUntil = 0f;
            Paw.Interrupt();
            Paw.DropLoot(Vector3.up * 3f + transform.right * 1.5f);
            OnGrabbed(socket);
            SfUtil.SetLayerRecursive(gameObject, SfLayers.Pest);               // the base class moves held pests to the first-person layer
            transform.localPosition = new Vector3(0f, -0.26f, 0f);
            transform.localRotation = Quaternion.Euler(0f, 180f, 0f);          // dangles facing its captor
            captor = socket.GetComponentInParent<PainterLife>();
            Clips.Play(captor != null ? "HeldFront" : "Caught", 0.08f);
            Face.mood = Mood.Alarmed; Face.Shout(0.5f); Face.lookAt = null;
            AudioManager.Play(Sfx.CatYowl, transform.position, 1f, 1.15f);
            AudioManager.Play(Sfx.Grab, transform.position);
            JuiceVfxPool.Play(Vfx.Pow, Mid + Vector3.up * 0.2f, Quaternion.identity, new Color(1f, 0.85f, 0.3f), 0.8f);
        }

        /// <summary>Out of hands or an appliance and flying, controls already on.</summary>
        public void Fly(Vector3 from, Vector3 v)
        {
            Detach();
            Place(from, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            SetState(PestState.Active, 0f);
            Physics.SyncTransforms();
            cc.enabled = true;
            vel = new Vector3(v.x, 0f, v.z); fall = Mathf.Max(2.5f, v.y); Grounded = false;
            tumbleUntil = Time.time + 0.45f; Untouchable = Time.time + 1.5f; GuiltUntil = 0f;
            Clips.Play("PopOut", 0.04f, 1.1f, true); shakeDue = true;
        }

        /// <summary>Landed on his hat.</summary>
        public void Mount()
        {
            Riding = true; Innocent = false; Steer = Vector3.zero; Paw.Interrupt(); cc.enabled = false; vel = Vector3.zero; fall = 0f; Grounded = false; actUntil = showUntil = tumbleUntil = 0f; Clips.Play("RideHat", 0.08f); Motion.Squash(-4f); CatsFeel.Rumble(this, 0.4f, 0.4f, 0.12f);
        }
        void Drive()
        {
            Vector3 f = cam != null ? cam.Forward : Vector3.forward, r = Vector3.Cross(Vector3.up, f); Steer = Vector3.ClampMagnitude(f * Cmd.move.y + r * Cmd.move.x, 1f); Clips.Play("RideHat", 0.1f, 1f + Steer.magnitude); Face.mood = Mood.Smug; Face.lookAt = null;
            if (Cmd.meow && Time.time >= meowUntil) { meowUntil = Time.time + C.meowCooldown; Face.Shout(0.55f, 1.1f); AudioManager.Play(Sfx.CatYowl, transform.position, 1f, slot == 0 ? 1.1f : 0.92f, true); CatsBus.Say(Mid + Vector3.up * 0.45f, "ВПЕРЁД!", color); }
        }
        /// <summary>The seat moves: once a frame, after his head has its final place. Leans into the way it steers.</summary>
        public void Seat(Vector3 at, Quaternion man, float speed) { Vector3 l = Quaternion.Inverse(man) * Steer; transform.SetPositionAndRotation(at, man * Quaternion.Euler(8f * l.z, 0f, -11f * l.x)); }
        /// <summary>Off it, by itself or not.</summary>
        public void Dismount(Vector3 from, Vector3 v)
        {
            if (!Riding) return; Riding = false; Steer = Vector3.zero; Place(from, Quaternion.Euler(0f, transform.eulerAngles.y, 0f)); Physics.SyncTransforms(); cc.enabled = true; vel = new Vector3(v.x, 0f, v.z); fall = Mathf.Max(2f, v.y); Grounded = false; tumbleUntil = Time.time + 0.2f; Untouchable = Time.time + 1f; Clips.Play("PopOut", 0.05f, 1.2f, true);
        }

        /// <summary>Head first out of a vent. Only a picture: the controls are already on.</summary>
        public void Emerge()
        {
            Clips.Play("VentOut", 0f, 1.6f, true);
            showUntil = Time.time + 0.2f; shakeDue = true;
        }

        /// <summary>Both cats share the clips, except the endings: Tuxedo has his own.</summary>
        public string Own(string clip) => slot == 1 && Clips.Has(clip + "T") ? clip + "T" : clip;

        // ------------------------------------------------------------------ tick
        protected override void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (Scripted) return;
            Cmd = Input != null && Playing ? Input.Read() : default;
            if (Riding) { Drive(); return; }
            switch (State)
            {
                case PestState.Grabbed:
                    Clips.Play(captor != null ? captor.HeldClip : "Caught", 0.18f, captor != null ? captor.HeldSpeed : 1f); Face.mood = captor != null && captor.Struggle > 0.3f ? Mood.Alarmed : Mood.Offended;
                    if (Cmd.meow && Time.time >= meowUntil) { meowUntil = Time.time + C.meowCooldown; Face.Shout(0.45f); AudioManager.Play(Sfx.CatYowl, transform.position, 0.6f, slot == 0 ? 1.25f : 1.05f, true); }
                    return;
                case PestState.InAppliance:
                    Clips.Play("InAppliance"); Face.mood = Mood.Dizzy; Face.lookAt = null;
                    if (CurrentAppliance == null) Fly(transform.position, Vector3.up * 2f);
                    return;
                case PestState.Active: break;
                default: Fly(transform.position, ballisticVel); break;         // thrown out of an appliance: straight back in control
            }
            if (!InVent) Tick(dt);
        }

        protected override void TickActive(float dt) { }

        void Tick(float dt)
        {
            float now = Time.time;
            Life.Listen(Cmd);
            bool want = Cmd.innocent && Grounded && !Boxed && Paw.Loot == null && now > actUntil && now > tumbleUntil;
            if (want && !Innocent)
            {
                InnocentFor = 0f; loaf = Mischief.On && Mischief.Instance.AtWork(transform.position);
                Life.BeginInnocent();
                AudioManager.Play(Sfx.StarTwinkle, transform.position, 0.5f, 1.2f);
            }
            if (!want && loaf) { loaf = false; Face.drowse = 0f; }
            Innocent = want;
            InnocentFor = want ? InnocentFor + dt : 0f;

            if (Cmd.meow && now >= meowUntil && now > tumbleUntil)
            {
                meowUntil = now + C.meowCooldown;
                Face.Shout(0.55f, 1.1f); Motion.Squash(2.4f); Punch(-0.8f, 0f, 0f, -2.2f); CatsFeel.Rumble(this, 0.1f, 0.35f, 0.14f);
                if (vel.magnitude < 1.5f && Grounded && !Innocent) { Clips.Act("Meow", 0, null, null, 0.06f, 1.35f); actUntil = now + 0.42f; }
                else if (now > actUntil) Clips.Overlay("Meow", 1.35f, 0.05f, 0.42f, 0.18f);
                AudioManager.Play(Sfx.CatYowl, transform.position, 1f, slot == 0 ? 1.1f : 0.92f, true);
                JuiceVfxPool.Play(Vfx.SoundWave, Mid + transform.forward * 0.25f, Quaternion.LookRotation(transform.forward), color, 0.8f);
                CatsBus.Say(Mid + Vector3.up * 0.45f, "МЯУ!", color);
                CatsBus.Hear(transform.position, C.hearMeow, Noise.Meow, this);
            }

            Paw.Tick(dt, Cmd);
            if (State != PestState.Active || InVent) return;                   // a vent or a pair of hands took over this frame
            Move(dt, now);
            Look();
        }

        void Move(float dt, float now)
        {
            Vector3 f = cam != null ? cam.Forward : Vector3.forward, r = Vector3.Cross(Vector3.up, f);
            Vector3 wish = Vector3.ClampMagnitude(f * Cmd.move.y + r * Cmd.move.x, 1f);
            if (Innocent || Paw.Rooted) wish = Vector3.zero;
            bool inGlue = EmergentMessSystem.IsInGlue(transform.position, out _) && transform.position.y < 0.3f;
            float top = C.runSpeed * (Zooming ? C.zoomMultiplier : 1f) * (Paw.Loot != null ? Paw.Loot.Pace : 1f) * (inGlue ? 0.45f : 1f)
                      * (now < wetUntil ? 0.88f : 1f) * (Paw.Scratching ? 0.86f : 1f) * (now < actUntil ? 0.35f : 1f) * (Boxed ? 0.42f : 1f);

            // along the wall: the claws keep the cat on it
            if (Paw.Scratching && Paw.WallNormal.sqrMagnitude > 0.1f && wish.sqrMagnitude > 0.05f)
            {
                Vector3 along = Vector3.ProjectOnPlane(wish, Paw.WallNormal);
                if (along.magnitude > 0.35f * wish.magnitude) wish = along.normalized * wish.magnitude - Paw.WallNormal * 0.12f;
            }

            bool icy = now < icyUntil, tumbling = now < tumbleUntil;
            if (Grounded && vel.magnitude > 3.6f && wish.sqrMagnitude > 0.2f && Vector3.Angle(vel, wish) > 62f && now > driftUntil + 0.12f)
            {
                driftUntil = now + 0.26f; driftRight = Vector3.Cross(vel, wish).y > 0f; Punch(0.4f, 0f, driftRight ? -2f : 2f, 0f); Motion.Squash(-1.4f);
                AudioManager.Play(Sfx.StickSwish, transform.position, 0.35f, 1.5f);
                JuiceVfxPool.Play(Vfx.DustPuff, transform.position, Quaternion.identity, null, 0.45f);
            }
            float a = tumbling ? 4f : !Grounded ? C.airAccel : icy ? 6f : now < driftUntil ? C.driftAccel : C.accel;
            vel = Vector3.MoveTowards(vel, wish * top, a * dt);

            // ---- jump with buffer and coyote time
            jumpBuffer = Cmd.jump ? 0.13f : jumpBuffer - dt;
            coyote = Grounded ? 0.1f : coyote - dt;
            if (jumpBuffer > 0f && coyote > 0f && !tumbling && !Paw.Rooted)
            {
                jumpBuffer = coyote = 0f;
                fall = Mathf.Sqrt(2f * C.gravity * C.jumpHeight) * (inGlue ? 0.75f : 1f);
                Grounded = false; Innocent = false; actUntil = showUntil = 0f;
                jumped = true;                                                 // Pose() shows the squash while the cat is already rising
                Motion.Squash(5.4f); Punch(-1.4f, 0f, 0f, 1.6f);
                AudioManager.Play(Sfx.Whoosh, transform.position, 0.45f, 1.5f);
                JuiceVfxPool.Play(Vfx.DustPuff, transform.position, Quaternion.identity, null, 0.4f);
            }
            if (Grounded && fall < 0f) fall = -2f;
            fall = Mathf.Max(fall - C.gravity * dt * (fall < 0f ? 1.15f : 1f), -16f);

            if (!cc.enabled) cc.enabled = true;
            Vector3 before = transform.position;
            var flags = cc.Move((vel + Vector3.up * fall) * dt);
            bool was = Grounded;
            Grounded = (flags & CollisionFlags.Below) != 0;
            if ((flags & CollisionFlags.Above) != 0 && fall > 0f) fall = 0f;
            Vector3 real = (transform.position - before) / dt; real.y = 0f;
            if ((flags & CollisionFlags.Sides) != 0 && real.magnitude < vel.magnitude) vel = Vector3.Lerp(vel, real, 0.6f);
            airFor = Grounded ? 0f : airFor + dt;
            if (Grounded) jumped = false;
            if (Grounded && !was)
            {
                if (fall < -3f) { Motion.Land(-fall); Motion.Squash(fall * 0.8f); Punch(-fall * 0.24f, 0f, 0f, fall * 0.2f); }
                if (fall < -5f)
                {
                    landUntil = now + 0.16f;
                    if (!tumbling)
                    {
                        if (vel.magnitude < 2.5f) Clips.Play("Land", 0.04f, 1.4f, true);
                        else Clips.SetPhase(0.5f);                             // running: front paws first, straight into the gallop
                    }
                    AudioManager.Play(Sfx.Thud, transform.position, Mathf.Clamp(-fall * 0.045f, 0.3f, 0.6f), Mathf.Clamp(2.1f + fall * 0.06f, 1.2f, 1.8f));
                    JuiceVfxPool.Play(Vfx.DustPuff, transform.position, Quaternion.identity, null, Mathf.Clamp(-fall * 0.09f, 0.45f, 1.1f)); CatsFeel.Rumble(this, Mathf.Clamp01(-fall * 0.04f), 0.15f, 0.08f);
                }
                fall = -2f;
            }
            if (transform.position.y < -1.5f) Teleport(spawnPoint != null ? spawnPoint.position : Vector3.up * 0.1f, transform.rotation);

            // ---- facing
            Vector3 face = Paw.FaceDir ?? (vel.sqrMagnitude > 0.2f ? vel : Vector3.zero);
            face.y = 0f;
            if (face.sqrMagnitude > 0.01f && !tumbling)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(face), (Grounded ? 620f : 380f) * dt);

            Feet(dt);
            Pose(now, tumbling);
        }

        void Feet(float dt)
        {
            float v = vel.magnitude;
            if (transform.position.y > 0.12f || !Grounded) return;
            if (EmergentMessSystem.Instance != null && EmergentMessSystem.Instance.IsInPaintPuddle(transform.position, out var c)) SetDirty(c);
            if (!Dirty || v < 0.5f) return;
            unprinted += v * dt;
            if (unprinted > 0.6f) Print(0f, Random.value < 0.5f ? -0.07f : 0.07f);      // sliding or acting: no steps to wait for
        }

        /// <summary>A paw of the drawn gait touches the floor: 0 back left, 1 front left, 2 back right, 3 front right.</summary>
        void OnPaw(int paw)
        {
            if (!Free || !Grounded || vel.magnitude < 0.25f) return;
            bool left = paw < 2, front = (paw & 1) == 1; float stride = Clips.Stride;
            if (front && Clips.Current == (left ? "ScratchRunL" : "ScratchRun")) return;                             // that one is on the wall
            // two sounds per cycle: hind paws when walking, one hind and one front landing in the gallop. Short steps are quieter: same loudness per metre
            if (stride > 1f ? left : !front)
            {
                AudioManager.Play(Sfx.CatPaws, transform.position, 0.8f * Mathf.Clamp(Mathf.Sqrt(stride * 0.5f / 0.75f), 0.35f, 1f));
                if (Zooming) JuiceVfxPool.Play(Vfx.DustPuff, transform.position, Quaternion.identity, null, 0.35f);
            }
            if (Dirty && transform.position.y <= 0.12f && unprinted >= 0.2f) Print(front ? 0.11f : -0.1f, left ? -0.07f : 0.07f);
        }

        /// <summary>A coloured paw print. Damage follows the distance walked (0.14 m² per 0.28 m), however the steps fall.</summary>
        void Print(float ahead, float side)
        {
            float area = unprinted / 0.28f * 0.14f; unprinted = 0f; Revenge.Step(this, transform.position + transform.right * side + transform.forward * ahead, transform.eulerAngles.y);
            EmergentMessSystem.Instance?.PawPrint(transform.position + transform.right * side + transform.forward * ahead, -transform.eulerAngles.y, dirtyColor);
            foreach (var z in RenovationZone.All)
                if (z.IsFloor && z.Clean > 0.02f && Over(z)) { Wreck(z, area); break; }
        }

        /// <summary>Damage in m². Returns what was really ruined.</summary>
        public float Wreck(RenovationZone z, float area)
        {
            if (z == null || !Playing) return 0f;
            float before = z.Clean;
            z.ApplySabotage(area / Mathf.Max(0.1f, z.weight), PestKind.Cat);
            float done = (before - z.Clean) * z.weight;
            if (done > 0f) { Wreckage.Touch(z, transform.position + Vector3.up * 0.34f, this); CatsBus.Do(Feat.Damage, this, done); }
            return done;
        }

        void Pose(float now, bool tumbling)
        {
            float v = vel.magnitude;
            if (tumbling) { Face.mood = Mood.Dizzy; return; }
            var painter = CatsRound.Instance != null ? CatsRound.Instance.painter : null;
            bool hunted = painter != null && painter.Target == this;
            Clips.Gallop = Zooming ? "Zoom" : "Run";
            bool scared = Clips.Current == "Poke" && Clips.ClipTime > 0.2f && !Clips.Finished;     // he did not expect it to be that dark
            Face.mood = Innocent ? Mood.Innocent : scared ? Mood.Alarmed : now < wetUntil ? Mood.Offended : hunted || Paw.Rooted || Paw.Sliding ? Mood.Alarmed
                      : Paw.Scratching || Paw.Loot != null || Zooming ? Mood.Smug : Mood.Calm;
            if (now < actUntil || now < showUntil || Paw.Posing) return;
            if (Innocent) { if (loaf) Loaf(); else Life.Innocent(Time.deltaTime); return; }
            if (jumped || airFor > 0.06f)
            {
                float leave = Mathf.Sqrt(2f * C.gravity * C.jumpHeight);
                Clips.Scrub("Air", Mathf.InverseLerp(leave, -leave * 1.07f, fall), jumped && airFor < 0.06f ? 0.03f : 0.12f);
                return;
            }
            if (now < landUntil && v < 2.5f) return;
            if (shakeDue)                                                      // indignant: from the head to the tail, or just the head on the run
            {
                shakeDue = false;
                if (v < 0.4f) { Clips.Act("ShakeOff", 0, null, null, 0.08f, 1.2f); return; }
                Clips.Overlay("ShakeOff", 1.3f, 0.06f, 0.4f, 0.2f);
            }
            if (now < driftUntil && v > 2f) { Clips.Play(driftRight ? "DriftR" : "Drift", 0.06f); return; }
            bool calm = v < 0.18f && !hunted && Paw.Loot == null && !Zooming && now > wetUntil && (painter == null || painter.Alert < 2);
            if (Life.Idle(Time.deltaTime, calm)) return;
            // nothing pressed: let the meow, swat or landing play to its end instead of cutting it at the unlock
            if (v < 0.18f && !Clips.Looping && !Clips.Finished && !Clips.Scrubbing && Clips.Current != "SitDown") return;
            Clips.Locomote(v);
        }

        /// <summary>On his wallpaper it lies down like a loaf of bread, and lets itself be turned under his hand.</summary>
        void Loaf()
        {
            if (Clips.Current != "LoafDown" && Clips.Current != "Loaf") { Clips.Act("LoafDown", 8, () => Sound.DemoSound.Play("Loaf_Down", transform.position), null, 0.08f, 1f); Face.drowse = 0f; }
            else if (Clips.Current == "LoafDown" && Clips.Finished) Clips.Play("Loaf", 0.1f);
            Face.drowse = Mathf.MoveTowards(Face.drowse, LieFacing.HasValue ? 0.8f : 0.35f, Time.deltaTime);
            if (LieFacing.HasValue && LieFacing.Value.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(LieFacing.Value), 260f * Time.deltaTime);
        }

        void Look()
        {
            var p = CatsRound.Instance != null ? CatsRound.Instance.painter : null;
            Life.Attend(p, p != null && p.Target == this);
        }

        public void Act(string clip, int frame, System.Action mark, float seconds, float spd = 1f)
        {
            actUntil = Time.time + seconds;
            Clips.Act(clip, frame, mark, null, 0.05f, spd);
        }

        /// <summary>Done tearing: shakes the last scrap off a paw. Any step cuts it short.</summary>
        public void Flick(Panel from)
        {
            if (vel.magnitude > 0.6f || !Grounded || Time.time < actUntil || Cmd.innocent || Cmd.jump) return;
            Clips.Act("PawFlick", 11, () => { AudioManager.Play(Sfx.ClothRustle, transform.position, 0.4f, 1.5f); if (from != null) Wreckage.Toss(from, Motion.Paw(false), transform.right * 1.2f + Vector3.up * 1.6f + transform.forward * 0.8f); }, null, 0.12f, 1.15f); showUntil = Time.time + 0.15f;
        }

        /// <summary>A slipper: rolled over, insulted, and out of whatever it was doing. No longer than a blink of lost control.</summary>
        public void Slap(Vector3 v)
        {
            if (!Free) return;
            Vector3 d = new Vector3(v.x, 0f, v.z).normalized; Paw.Interrupt(); Paw.DropLoot(d * 2f + Vector3.up * 2.5f);
            vel = d * 5f; fall = 3.2f; Grounded = false; Innocent = false; actUntil = 0f; tumbleUntil = Time.time + 0.5f; Untouchable = Mathf.Max(Untouchable, Time.time + 0.5f);
            Clips.Play("PopOut", 0.05f, 1.2f, true); shakeDue = true; Face.Shout(0.5f); Punch(3f, 0f, 6f, -4f); CatsFeel.Hit(Mid, 0.5f, 0.06f, this);
            AudioManager.Play(Sfx.WallpaperSlap, transform.position, 1f, 1.3f); AudioManager.Play(Sfx.CatYowl, transform.position, 1f, 1.2f); JuiceVfxPool.Play(Vfx.Pow, Mid + Vector3.up * 0.15f, Quaternion.identity, new Color(1f, 0.85f, 0.3f), 0.9f);
            CatsBus.Say(Mid + Vector3.up * 0.5f, "ШЛЁП!", new Color(0.94f, 0.56f, 0.47f));
        }

        public void Show(bool on) { SetVisible(on); if (!on) cc.enabled = false; }

        public void Teleport(Vector3 p, Quaternion r)
        {
            cc.enabled = false;
            Place(p, r);
            Physics.SyncTransforms();
            cc.enabled = true;
            vel = Vector3.zero; fall = 0f;
        }

        public void Push(Vector3 v) { vel = v; }
        public bool Over(RenovationZone z)
            => InReachOfZone(z, 0f) && (!z.IsFloor || Mathf.Abs(transform.position.y - z.WorldBounds.max.y) < 0.16f);
    }
}
