using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Responsive first-person Painter: WASD + Shift sprint (+6 deg FOV kick), mouse look, glue squelch slow (-60%),
    /// Super-Slick Varnish sprint bonus on finished floors, camera trauma shake, recoil, and the main-menu diorama orbit.
    /// Reads intent from an IPainterCommandSource exactly once per frame and shares it via Commands.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(CharacterController))]
    public class PainterController : MonoBehaviour, IRoundResettable
    {
        public Camera Cam;
        public Transform head;
        public float eyeHeight = 1.65f;
        public Light headlamp;
        public MonoBehaviour commandSource;

        [Header("Menu Diorama")]
        public Vector3 orbitCenter = new Vector3(0, 1.9f, 0);
        public float orbitRadius = 1.1f;

        public bool ControlsEnabled { get; set; }
        public bool MenuOrbit { get; set; }
        public PainterCommands Commands { get; private set; }
        public Vector3 Velocity { get; private set; }
        public bool InGlue { get; private set; }
        public bool OnFinishedFloor { get; private set; }
        public bool Sprinting { get; private set; }
        public RoomId CurrentRoom { get; private set; } = RoomId.Hallway;
        public float Yaw => yaw;
        public float Pitch => pitch;
        public float SpeedMultiplierDebug { get; private set; } = 1f;

        CharacterController cc;
        float yaw, pitch, verticalVel, trauma, fovKick, bobPhase, glueSfxTimer;
        Vector2 punch, punchVel;
        float fovPunch, fovPunchVel, stepDist, landDip, landDipVel, airTime;
        bool wasGrounded = true;
        public int Footsteps { get; private set; }
        Vector3 recoil;
        Vector3 planarVel;
        float orbitT;
        bool wasInGlue;
        float bobSide, lastBob, speedBoostT, speedBoostMul = 1f;
        CinematicCameraRig rig;
        /// <summary>v7 cinematic camera choreography (boot kick, shake, horn blast) layered on the look.</summary>
        public CinematicCameraRig Rig => rig != null ? rig : (rig = SfUtil.GetOrAdd<CinematicCameraRig>(gameObject));
        /// <summary>v7 dunk reward: seconds of speed boost left (edge speed-lines + mint rim in the HUD).</summary>
        public float SpeedBoostRemaining => Mathf.Max(0f, speedBoostT);
        public float SpeedBoostMultiplier => SpeedBoostRemaining > 0f ? speedBoostMul : 1f;
        public int SpeedBoostsGranted { get; private set; }

        /// <summary>Dunking a pest = a short burst of hustle (stacks by refreshing, keeps the strongest multiplier).</summary>
        public void GrantSpeedBoost(float seconds, float multiplier)
        {
            if (seconds <= 0f) return;
            speedBoostMul = SpeedBoostRemaining > 0f ? Mathf.Max(speedBoostMul, multiplier) : multiplier;
            speedBoostT = Mathf.Max(speedBoostT, seconds);
            SpeedBoostsGranted++;
            AudioManager.Play(Sfx.SpeedBoost, null, 1f, Mathf.Lerp(1f, 1.12f, multiplier - 1f), true);
            Rig.Kick(fov: 3f);
        }

        IPainterCommandSource Source => commandSource as IPainterCommandSource;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            rig = SfUtil.GetOrAdd<CinematicCameraRig>(gameObject);
            if (Cam == null) Cam = GetComponentInChildren<Camera>();
            if (head == null && Cam != null) head = Cam.transform.parent != null && Cam.transform.parent != transform ? Cam.transform.parent : Cam.transform;
            if (commandSource == null) commandSource = FindAnyObjectByType<LocalPainterInput>();
            yaw = transform.eulerAngles.y;
        }

        void Start()
        {
            MatchStateController.Instance?.RegisterResettable(this);
        }

        public void ResetForRound(bool full)
        {
            verticalVel = 0f; trauma = 0f; planarVel = Vector3.zero; recoil = Vector3.zero;
            InGlue = false;
            speedBoostT = 0f; speedBoostMul = 1f;
        }

        public void Teleport(Vector3 pos, float newYaw)
        {
            cc.enabled = false;
            transform.position = pos;
            yaw = newYaw; pitch = 0f;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            cc.enabled = true;
            planarVel = Vector3.zero;
            if (Cam != null && !MenuOrbit) { Cam.transform.localPosition = Vector3.zero; Cam.transform.localRotation = Quaternion.identity; }
        }

        /// <summary>Directly aim the Painter (bots, replays, review shots, tests).</summary>
        public void SetLook(float newYaw, float newPitch)
        {
            yaw = newYaw;
            pitch = Mathf.Clamp(newPitch, -85f, 85f);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (head != null) head.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        public void AddTrauma(float t)
        {
            if (SettingsManager.Instance != null && !SettingsManager.Instance.screenShake) return;
            trauma = Mathf.Clamp01(trauma + t);
        }

        public void ApplyRecoil(Vector3 worldImpulse)
        {
            recoil += worldImpulse;
        }

        /// <summary>Spring-driven camera kick in degrees (x = pitch up, y = yaw right). Settles in ~0.25s.</summary>
        public void ViewPunch(Vector2 degrees)
        {
            if (SettingsManager.Instance != null && !SettingsManager.Instance.screenShake) degrees *= 0.35f;
            punchVel += degrees * 28f;
        }

        /// <summary>Momentary FOV kick (degrees, + = wider).</summary>
        public void FovPunch(float degrees) { fovPunchVel += degrees * 30f; }

        public Vector2 CurrentPunch => punch;

        float BaseFov => SettingsManager.Instance != null ? SettingsManager.Instance.fov : 85f;
        float Sensitivity => SettingsManager.Instance != null ? SettingsManager.Instance.mouseSensitivity : 0.12f;

        void Update()
        {
            var src = Source;
            Commands = src != null ? src.Read() : default;
            var b = MatchStateController.Balance;
            float dt = Time.deltaTime;

            if (MenuOrbit) { UpdateMenuOrbit(); return; }
            if (Cam != null && Cam.transform.parent == null) AttachCamera();

            var cmd = ControlsEnabled ? Commands : default;

            // ---- look
            yaw += cmd.look.x * Sensitivity;
            pitch = Mathf.Clamp(pitch - cmd.look.y * Sensitivity, -85f, 85f);
            transform.rotation = Quaternion.Euler(0, yaw, 0);

            // ---- ground probes
            CurrentRoom = ApartmentRoom.Locate(transform.position);
            InGlue = EmergentMessSystem.IsInGlue(transform.position, out _);
            OnFinishedFloor = false;
            var ms = MatchStateController.Instance;
            if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 0.8f, SfLayers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                var z = hit.collider.GetComponent<RenovationZone>();
                OnFinishedFloor = z != null && z.IsFloor && z.IsFinished;
            }

            // ---- move
            Sprinting = cmd.sprint && cmd.move.y > 0.1f;
            float speed = Sprinting ? b.painterSprintSpeed : b.painterWalkSpeed;
            if (Sprinting && OnFinishedFloor && ms != null && ms.Modifiers.Has(ModifierId.SuperSlickVarnish)) speed *= 1f + b.varnishSprintBonus;
            if (InGlue) speed *= 1f - b.gluePainterSlow;
            speed *= SpeedBoostMultiplier;
            SpeedMultiplierDebug = speed / b.painterWalkSpeed;
            Vector3 wish = (transform.right * cmd.move.x + transform.forward * cmd.move.y) * speed;
            float accel = cc.isGrounded ? 14f : 4f;
            planarVel = Vector3.MoveTowards(planarVel, wish, accel * speed * dt);
            if (cc.isGrounded)
            {
                verticalVel = -1f;
                if (cmd.jumpPressed) verticalVel = InGlue ? 3.2f : 4.2f;
            }
            verticalVel += Physics.gravity.y * dt;
            recoil = Vector3.MoveTowards(recoil, Vector3.zero, 18f * dt);
            Vector3 motion = (planarVel + recoil) * dt + Vector3.up * verticalVel * dt;
            cc.Move(motion);
            Velocity = planarVel;

            // ---- footsteps + landing (weight and rhythm)
            bool grounded = cc.isGrounded;
            if (grounded)
            {
                stepDist += planarVel.magnitude * dt;
                float stride = Sprinting ? 1.9f : 1.45f;
                if (stepDist >= stride && ControlsEnabled)
                {
                    stepDist = 0f;
                    Footsteps++;
                    AudioManager.Play(InGlue ? Sfx.GlueSquelch : Sfx.Step, transform.position, Sprinting ? 0.42f : 0.3f, Sprinting ? 1.08f : 1f);
                }
                if (!wasGrounded && airTime > 0.18f)
                {
                    landDipVel -= Mathf.Clamp(airTime, 0.2f, 0.8f) * 1.6f;
                    AudioManager.Play(Sfx.Step, transform.position, 0.55f, 0.75f);
                    ViewPunch(new Vector2(-1.2f, 0f));
                }
                airTime = 0f;
            }
            else airTime += dt;
            wasGrounded = grounded;

            if (InGlue && !wasInGlue) AudioManager.Play(Sfx.GlueSquelch, transform.position, 1f, 0.8f);
            if (InGlue && planarVel.sqrMagnitude > 0.5f)
            {
                glueSfxTimer -= dt;
                if (glueSfxTimer <= 0f) { glueSfxTimer = 0.45f; AudioManager.Play(Sfx.GlueSquelch, transform.position, 0.6f, 0.7f); }
            }
            wasInGlue = InGlue;

            // ---- camera feel
            float spd = planarVel.magnitude;
            // v7 beat-locked bob: the lowest point lands exactly on each footstep sound
            float strideLen = Sprinting ? 1.9f : 1.45f;
            Vector2 beat = CinematicCameraRig.BeatBob(stepDist / strideLen, Footsteps, 0.03f * Mathf.Clamp01(spd / b.painterWalkSpeed) * (cc.isGrounded ? 1f : 0f));
            bobSide = SfUtil.Damp(bobSide, beat.x, 14f, dt);
            float bob = SfUtil.Damp(lastBob, beat.y, 18f, dt); lastBob = bob;
            fovKick = SfUtil.Damp(fovKick, Sprinting && spd > b.painterWalkSpeed * 0.9f ? b.sprintFovKick : 0f, 8f, dt);
            // critically-damped-ish springs for view punch, FOV punch and landing dip (unscaled: still settle during hit-stop)
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (SpeedBoostRemaining > 0f) speedBoostT -= dt;
            Rig.SetSustainedFov(SpeedBoostRemaining > 0f ? b.dunkBoostFov : 0f);
            Rig.Tick(dt, udt);
            punchVel += (-punch * 260f - punchVel * 24f) * udt; punch += punchVel * udt;
            fovPunchVel += (-fovPunch * 220f - fovPunchVel * 22f) * udt; fovPunch += fovPunchVel * udt;
            landDipVel += (-landDip * 180f - landDipVel * 18f) * udt; landDip += landDipVel * udt;
            trauma = Mathf.Max(0f, trauma - dt * 1.6f);
            float shake = trauma * trauma;
            float t = Time.time * 25f;
            Vector3 shakeRot = new Vector3(Mathf.PerlinNoise(t, 0) - 0.5f, Mathf.PerlinNoise(0, t) - 0.5f, Mathf.PerlinNoise(t, t) - 0.5f) * 10f * shake;
            if (head != null)
            {
                var ro = Rig.PosOffset;
                head.localPosition = new Vector3(bobSide + ro.x, eyeHeight + bob + landDip * 0.08f + ro.y, ro.z);
                head.localRotation = Quaternion.Euler(pitch + shakeRot.x - punch.x - Rig.Pitch, shakeRot.y + punch.y, shakeRot.z + Mathf.Clamp(-cmd.look.x * 0.05f, -3f, 3f) + punch.y * 0.4f + Rig.Roll);
            }
            if (Cam != null) Cam.fieldOfView = BaseFov + fovKick + fovPunch + Rig.Fov;
        }

        void AttachCamera()
        {
            if (head == null) return;
            Cam.transform.SetParent(head, false);
            Cam.transform.localPosition = Vector3.zero;
            Cam.transform.localRotation = Quaternion.identity;
        }

        void UpdateMenuOrbit()
        {
            if (Cam == null) return;
            if (Cam.transform.parent != null) Cam.transform.SetParent(null, true);
            orbitT += Time.unscaledDeltaTime * 0.12f;
            // glide along the hallway spine, peeking into rooms
            Vector3 p = orbitCenter + new Vector3(Mathf.Sin(orbitT) * 2.2f, Mathf.Sin(orbitT * 0.7f) * 0.15f, Mathf.Cos(orbitT * 1.3f) * 0.35f);
            Vector3 look = new Vector3(Mathf.Sin(orbitT + 1.7f) * 6f, 1.1f, Mathf.Cos(orbitT * 0.8f) * 3.2f);
            Cam.transform.position = SfUtil.Damp(Cam.transform.position, p, 3f, Time.unscaledDeltaTime);
            Cam.transform.rotation = SfUtil.Damp(Cam.transform.rotation, Quaternion.LookRotation(look - p), 2.5f, Time.unscaledDeltaTime);
            Cam.fieldOfView = 70f;
        }
    }
}
