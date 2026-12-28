using UnityEngine;
using UnityEngine.AI;

namespace SixtyFun
{
    public enum PestState { Active, Stunned, Stuck, Clamped, Grabbed, InAppliance, Thrown, Dizzy, Offstage, Frozen, Skidding, Swatted }

    /// <summary>
    /// Shared pest body: state machine for every slapstick interaction (stun, glue, clamp, grab, appliance, throw, punt,
    /// dizzy, ice-slide, varnish skid, vacuum pull, knockback) + NavMesh locomotion + intent polling from an IPestCommandSource.
    /// Subclasses only implement how they pursue an intent (TickActive).
    /// </summary>
    public abstract class PestBaseAI : MonoBehaviour, IRoundResettable
    {
        public PestKind kind;
        public bool isDecoy;
        public Transform spawnPoint;
        public float centerHeight = 0.22f;
        public float holdScale = 1f;
        public MonoBehaviour commandSourceBehaviour;

        public PestState State { get; protected set; } = PestState.Active;
        public PestIntent Intent { get; protected set; }
        public PestProceduralAnimator Anim { get; private set; }
        public PaintCoatedState Coat { get; private set; }
        public float StateTimer => stateTimer;
        public Vector3 CenterPosition => transform.position + Vector3.up * centerHeight * transform.localScale.y;
        public RoomId CurrentRoom => ApartmentRoom.Locate(transform.position);
        public SandboxAppliance CurrentAppliance { get; private set; }
        public int TimesKnockedOut { get; private set; }
        public float TotalSabotage { get; private set; }

        public virtual bool IsVulnerable => State == PestState.Stunned || State == PestState.Stuck || State == PestState.Clamped || State == PestState.Swatted || State == PestState.Frozen
                                            || (State == PestState.Dizzy && SoftKo);
        /// <summary>v7: knocked out (dizzy, repels raids) but still trivially grabbable / kickable (boot landings, nausea).</summary>
        public bool SoftKo { get; private set; }
        /// <summary>v7: dizzy because the Painter shook it up and down (figure-8 sway, green face, bubbles).</summary>
        public bool Nauseous { get; private set; }
        public PestLaunchPhysics Launch { get; private set; }
        public PestNauseaAnimator Nausea { get; private set; }
        /// <summary>v9 (T4): personality - taunts, smirks, costumes after a time-out, roller theft, small revenge.</summary>
        public PestCharacter Character { get; private set; }
        /// <summary>v9 (T4): seconds left of a taunt (it stands its ground, faces the Painter, smirks; no sabotage).</summary>
        public float TauntRemaining => tauntT;
        public int TimesTaunted { get; private set; }
        float tauntT;
        bool returnTaunt;
        public Vector3 BaseScale => baseScale;
        public float LastBonkTime { get; private set; } = -99f;
        public int TimesKicked { get; private set; }
        public int TimesShaken { get; private set; }
        public bool InBootFlight => State == PestState.Thrown && Launch != null && Launch.Active;
        public bool IsActiveInWorld => isActiveAndEnabled && (State == PestState.Active || State == PestState.Stunned || State == PestState.Stuck || State == PestState.Clamped ||
                                       State == PestState.Dizzy || State == PestState.Frozen || State == PestState.Skidding || State == PestState.Swatted);
        public float KoRemaining => State == PestState.Offstage || State == PestState.Dizzy ? stateTimer : State == PestState.InAppliance && CurrentAppliance != null ? CurrentAppliance.Remaining : 0f;

        protected NavMeshAgent agent;
        protected Rigidbody body;
        protected Collider col;
        protected Vector3 baseScale;
        protected float stateTimer, intentTimer, panicTimer, sabotageRate, sfxTimer;
        protected Vector3 ballisticVel;
        protected PestState landState = PestState.Stunned;
        protected float landStateSeconds = 2.5f;
        protected float noDunkUntil;
        protected Vector3 panicTarget;
        float offstageFlight;
        Vector3 offstagePark;
        bool visible = true;
        Renderer[] rends;
        static readonly RaycastHit[] hitBuf = new RaycastHit[8];

        protected virtual bool UsesAgent => true;
        protected IPestCommandSource Source => commandSourceBehaviour as IPestCommandSource;
        protected MatchStateController MS => MatchStateController.Instance;
        protected GameBalanceConfig B => MatchStateController.Balance;
        protected bool Playing => MS != null && MS.Phase == MatchPhase.Playing;
        protected bool Diorama => MS == null || MS.Phase == MatchPhase.MainMenu;
        public bool Harmless => !(Playing || (MS != null && MS.Phase == MatchPhase.Tutorial)) || isDecoy;

        /// <summary>Set by the chaos director for TURBO / FRENZY raids.</summary>
        public float RaidSpeedMultiplier { get => raidSpeedMul > 0f ? raidSpeedMul : 1f; set => raidSpeedMul = value; }
        [System.NonSerialized] float raidSpeedMul = 1f;
        protected virtual float BaseSpeed => kind == PestKind.Cat ? B.catSpeed : kind == PestKind.Bird ? B.birdSpeed : B.mouseSpeed;
        public float Speed
        {
            get
            {
                float s = BaseSpeed * (MS != null ? MS.DifficultyScales.y : 1f);
                if (kind == PestKind.Cat && MS != null) s *= MS.Modifiers.CatSpeedMultiplier;
                if (isDecoy) s *= 1.25f;
                s *= RaidSpeedMultiplier;
                if (Diorama) s *= 0.55f;
                return s;
            }
        }

        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (body == null) body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            col = GetComponent<Collider>();
            Anim = GetComponent<PestProceduralAnimator>();
            if (Anim == null) Anim = gameObject.AddComponent<PestProceduralAnimator>();
            Coat = GetComponent<PaintCoatedState>();
            if (Coat == null) Coat = gameObject.AddComponent<PaintCoatedState>();
            Launch = SfUtil.GetOrAdd<PestLaunchPhysics>(gameObject);
            SfUtil.GetOrAdd<PestFoley>(gameObject);
            Nausea = SfUtil.GetOrAdd<PestNauseaAnimator>(gameObject);
            Character = SfUtil.GetOrAdd<PestCharacter>(gameObject);
            baseScale = transform.localScale;
            rends = GetComponentsInChildren<Renderer>(true);
            sabotageRate = Random.Range(B.sabotageRateMin, B.sabotageRateMax);
        }

        protected virtual void Start()
        {
            if (commandSourceBehaviour == null) commandSourceBehaviour = FindAnyObjectByType<PestCoordinator>();
            if (UsesAgent)
            {
                agent = GetComponent<NavMeshAgent>();
                if (agent == null) agent = gameObject.AddComponent<NavMeshAgent>();
                agent.agentTypeID = NavMeshBootstrap.PestAgentTypeId;
                agent.radius = kind == PestKind.Cat ? 0.18f : 0.1f;
                agent.height = 0.45f;
                agent.acceleration = 40f;
                agent.angularSpeed = 900f;
                agent.stoppingDistance = 0.15f;
                agent.autoBraking = true;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
                agent.baseOffset = 0f;
            }
            MS?.RegisterPest(this);
            MS?.RegisterResettable(this);
            ResetForRound(true);
        }

        protected virtual void OnDestroy() { MS?.UnregisterPest(this); MS?.UnregisterResettable(this); }

        public virtual void ResetForRound(bool full)
        {
            Launch?.Cancel();
            Nausea?.Stop();
            Detach();
            CurrentAppliance = null;
            Coat?.Clear();
            panicTimer = 0f;
            lureTimer = 0f;
            tauntT = 0f; returnTaunt = false;
            ballisticVel = Vector3.zero;
            SetVisible(true);
            Vector3 p = spawnPoint != null ? spawnPoint.position : transform.position;
            Place(p, spawnPoint != null ? spawnPoint.rotation : transform.rotation);
            SetState(PestState.Active, 0f);
            Anim?.SetEyeGlow(ApartmentLightingController.Instance != null && ApartmentLightingController.Instance.Blackout);
        }

        // ================================================================== state helpers
        protected void SetState(PestState s, float seconds)
        {
            State = s;
            if (s != PestState.Active) tauntT = 0f;
            BonkDizzy = false;
            SoftKo = false;
            Nauseous = false;
            if (s != PestState.Thrown && Launch != null && Launch.Active) Launch.Cancel();
            if (s != PestState.Stuck) Netted = false;
            stateTimer = seconds;
            bool agentOn = UsesAgent && (s == PestState.Active);
            SetAgentActive(agentOn);
        }

        protected void SetAgentActive(bool on)
        {
            if (agent == null) return;
            if (on)
            {
                if (!agent.enabled)
                {
                    var filter = new NavMeshQueryFilter { areaMask = NavMesh.AllAreas, agentTypeID = agent.agentTypeID };
                    if (NavMesh.SamplePosition(transform.position, out var hit, 2.5f, filter))
                    {
                        agent.enabled = true;
                        agent.Warp(hit.position);
                    }
                }
                if (agent.enabled && agent.isOnNavMesh) agent.isStopped = false;
            }
            else if (agent.enabled)
            {
                if (agent.isOnNavMesh) agent.ResetPath();
                agent.enabled = false;
            }
        }

        protected void Place(Vector3 pos, Quaternion rot)
        {
            if (agent != null && agent.enabled) agent.enabled = false;
            transform.SetPositionAndRotation(pos, rot);
        }

        protected void SetVisible(bool v)
        {
            visible = v;
            if (rends == null) rends = GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends) if (r != null) r.enabled = v;
            if (col != null) col.enabled = v;
        }

        protected void Detach()
        {
            if (transform.parent != null) transform.SetParent(null, true);
            transform.localScale = baseScale;
            SfUtil.SetLayerRecursive(gameObject, SfLayers.Pest);
            if (col != null) col.enabled = true;
            Vector3 e = transform.eulerAngles;
            transform.rotation = Quaternion.Euler(0, e.y, 0);
        }

        protected Vector3 GroundPoint(Vector3 p)
        {
            // this pest's own NavMesh first, nearest first, never the walkable top of a ceiling / wardrobe; a point that is
            // only a hair off the mesh (wall erosion, a tiny trap) keeps its exact spot so placements stay where asked
            var q = new Vector3(p.x, 0.2f, p.z);
            var filter = new NavMeshQueryFilter { areaMask = NavMesh.AllAreas, agentTypeID = agent != null ? agent.agentTypeID : 0 };
            bool found = false; Vector3 best = Vector3.zero;
            foreach (float r in new[] { 0.6f, 1.5f, 3f })
                if (NavMesh.SamplePosition(q, out var hit, r, filter) && hit.position.y < 1.5f) { best = hit.position; found = true; break; }
            if (!found && NavMesh.SamplePosition(q, out var any, 3f, NavMesh.AllAreas) && any.position.y < 1.5f) { best = any.position; found = true; }
            if (!found) return new Vector3(p.x, 0f, p.z);
            Vector2 off = new Vector2(best.x - p.x, best.z - p.z);
            return off.sqrMagnitude < 0.45f * 0.45f ? new Vector3(p.x, best.y, p.z) : best;
        }

        // ================================================================== punishment gadgets (v3)
        /// <summary>True while the current stun came from a mallet bonk (plays the dizzy wobble instead of a shiver).</summary>
        public bool BonkDizzy { get; private set; }
        public bool Netted { get; private set; }
        public float LureRemaining => lureTimer;
        public Vector3 LurePoint => lurePoint;
        public int TimesBonked { get; private set; }
        public int TimesScared { get; private set; }
        protected float lureTimer;
        protected Vector3 lurePoint;

        /// <summary>Squeaky mallet: dizzy-stun (vulnerable, grabbable) with orbiting stars.</summary>
        public virtual void Bonk(float seconds)
        {
            if (!IsActiveInWorld || State == PestState.Frozen) return;
            Stun(seconds, "BONK");
            BonkDizzy = true;
            TimesBonked++;
            LastBonkTime = Time.time;
            lureTimer = 0f;
            JuiceVfxPool.Play(Vfx.Dizzy, CenterPosition + Vector3.up * (0.2f + centerHeight), Quaternion.identity, null, kind == PestKind.Cat ? 1.2f : 0.8f, seconds);
        }

        /// <summary>Air horn: bolt away from the noise for a while (interrupts sabotage).</summary>
        public virtual void Scare(Vector3 from, float seconds)
        {
            if (State != PestState.Active && State != PestState.Skidding) return;
            Vector3 away = transform.position - from; away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            panicTimer = Mathf.Max(panicTimer, seconds);
            panicTarget = transform.position + away.normalized * 4f;
            lureTimer = 0f;
            TimesScared++;
            Anim?.Kick(1f);
        }

        /// <summary>Net launcher: tangled = Stuck (vulnerable, grabbable). Birds drop out of the air.</summary>
        public virtual void Net(float seconds)
        {
            if (!IsActiveInWorld || State == PestState.Frozen) return;
            SetState(PestState.Stuck, seconds);
            Netted = true;
            lureTimer = 0f;
            panicTimer = 0f;
            Anim?.Kick(0.85f);
            ForceGround();
        }

        /// <summary>Laser pointer: the Cat can't resist chasing the red dot (only cats care).</summary>
        public virtual bool LureTo(Vector3 point, float seconds)
        {
            if (kind != PestKind.Cat || isDecoy || State != PestState.Active) return false;
            lurePoint = GroundPoint(point);
            lureTimer = Mathf.Max(lureTimer, seconds);
            return true;
        }

        protected virtual void TickLure(float dt)
        {
            Vector3 flat = lurePoint - transform.position; flat.y = 0f;
            if (flat.magnitude > 0.25f) { MoveTo(lurePoint, 1.35f); Anim?.SetMode(PestAnimMode.Run, 1.4f); }
            else { StopMoving(); FaceTowards(lurePoint + transform.forward, dt); Anim?.SetMode(PestAnimMode.Attack, 0f); }
        }

        // ================================================================== public slapstick API
        public virtual void Stun(float seconds, string reason)
        {
            if (!IsActiveInWorld || State == PestState.Frozen) return;
            SetState(PestState.Stunned, seconds);
            Anim?.Kick(0.75f);
            if (reason == "SOAKED!") { AudioManager.Play(Sfx.Splash, transform.position, 0.7f); AudioManager.Play(kind == PestKind.Cat ? Sfx.CatHiss : kind == PestKind.Bird ? Sfx.PigeonSquawk : Sfx.MouseSqueak, transform.position, 1f); JuiceVfxPool.Play(Vfx.WaterGeyser, CenterPosition, Quaternion.LookRotation(Vector3.up), null, 0.3f); }
            ForceGround();
        }

        public virtual void Glue(float seconds)
        {
            if (State != PestState.Active && State != PestState.Skidding) return;
            SetState(PestState.Stuck, seconds);
            Anim?.Kick(0.7f);
            ForceGround();
            AudioManager.Play(Sfx.GlueSquelch, transform.position, 1f, 1.2f);
            JuiceVfxPool.Play(Vfx.GlueSplash, transform.position + Vector3.up * 0.05f, Quaternion.identity, null, 0.6f);
            GameEventBus.Banner("STUCK IN GLUE!  [E] GRAB!", new Color(1f, 0.95f, 0.7f), 0.85f);
        }

        public virtual void Clamp(float seconds)
        {
            SetState(PestState.Clamped, seconds);
            AudioManager.Play(Sfx.MouseSqueak, transform.position, 1f, 1.3f);
        }

        public virtual void Freeze(float seconds)
        {
            Vector3 v = ballisticVel; v.y = 0f;
            SetState(PestState.Frozen, seconds);
            ballisticVel = v.sqrMagnitude > 0.1f ? v : transform.forward * 3f;
            ForceGround();
        }

        public virtual void OnPainted()
        {
            panicTimer = B.paintCoatSeconds;
            panicTarget = transform.position;
        }

        public void OnGrabbed(Transform anchor)
        {
            SetState(PestState.Grabbed, 0f);
            Anim?.Kick(1.4f);
            Coat?.Clear();
            transform.SetParent(anchor, false);
            transform.localScale = baseScale * holdScale;
            transform.localPosition = -Vector3.up * centerHeight * holdScale;
            transform.localRotation = Quaternion.identity;
            SfUtil.SetLayerRecursive(gameObject, SfLayers.Viewmodel);
            if (col != null) col.enabled = false;
        }

        public void EscapeFromGrab(Vector3 pos)
        {
            Detach();
            Place(GroundPoint(pos), transform.rotation);
            SetState(PestState.Active, 0f);
            panicTimer = 1.5f;
            panicTarget = transform.position;
            AudioManager.Play(kind == PestKind.Cat ? Sfx.CatYowl : kind == PestKind.Bird ? Sfx.PigeonSquawk : Sfx.MouseSqueak, transform.position, 1f, 1.2f);
        }

        public void Throw(Vector3 velocity, Vector3 from)
        {
            Detach();
            Place(from, Quaternion.LookRotation(new Vector3(velocity.x, 0, velocity.z).normalized + Vector3.forward * 0.001f));
            ballisticVel = velocity;
            landState = PestState.Stunned; landStateSeconds = 2.5f;
            noDunkUntil = 0f;
            SetState(PestState.Thrown, 3f);
        }

        public void ApplyKnockback(Vector3 impulse)
        {
            if (!IsActiveInWorld) return;
            ballisticVel = impulse + Vector3.up * 2f;
            landState = PestState.Dizzy; landStateSeconds = 0.8f;
            noDunkUntil = 0f;
            SetState(PestState.Thrown, 2f);
        }

        public void ApplyVacuumPull(Vector3 painterPos, float dt)
        {
            if (!IsActiveInWorld || State == PestState.Thrown) return;
            Vector3 d = painterPos - transform.position; d.y = 0f;
            Vector3 step = d.normalized * Mathf.Min(d.magnitude, 4.5f * dt);
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Move(step);
            else transform.position += step;
        }

        public void EnterAppliance(SandboxAppliance a, Transform anchor, float scale)
        {
            SetState(PestState.InAppliance, 0f);
            CurrentAppliance = a;
            Coat?.Clear();
            transform.SetParent(anchor, false);
            transform.localScale = baseScale * scale;
            transform.localPosition = -Vector3.up * centerHeight * scale;
            transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            SfUtil.SetLayerRecursive(gameObject, SfLayers.Pest);
            if (col != null) col.enabled = false;
            TimesKnockedOut++;
        }

        public void ExitAppliance(Vector3 pos, Vector3 vel)
        {
            CurrentAppliance = null;
            returnTaunt = true;
            Detach();
            Place(pos, transform.rotation);
            ballisticVel = vel;
            landState = PestState.Dizzy; landStateSeconds = 1.2f;
            noDunkUntil = Time.time + 1.5f;
            SetState(PestState.Thrown, 3f);
            JuiceVfxPool.Play(Vfx.Stars, CenterPosition + Vector3.up * 0.2f);
        }

        /// <summary>Front-door punt / window yeet: flies out of the apartment, out of play for koSeconds, then re-enters.</summary>
        public void LaunchOffstage(Vector3 from, Vector3 vel, float koSeconds, Vector3 parkPoint)
        {
            Detach();
            Place(from, transform.rotation);
            ballisticVel = vel;
            offstageFlight = 0f;
            offstagePark = parkPoint;
            SetState(PestState.Offstage, koSeconds);
            returnTaunt = true;
            if (col != null) col.enabled = false;
            TimesKnockedOut++;
        }

        // ================================================================== v7 boot kick / horn leap / nausea
        /// <summary>Heavy Work Boot: pinball flight across the flat, lands in a heavy (grabbable) stun.</summary>
        public void BootLaunch(Vector3 velocity, int ricochets, bool pinball, float stunSeconds)
        {
            Detach();
            panicTimer = 0f; lureTimer = 0f;
            Coat?.Clear();
            ballisticVel = velocity;
            SetState(PestState.Thrown, 6f);
            TimesKicked++;
            Launch.Begin(velocity, ricochets, pinball, stunSeconds);
        }

        /// <summary>Air Horn: synchronized panic-leap straight up, apex hang, drops dizzy.</summary>
        public void PanicLeap(float height, float hang, float dizzySeconds)
        {
            if (!IsActiveInWorld || State == PestState.Frozen) return;
            Detach();
            panicTimer = 0f; lureTimer = 0f;
            SetState(PestState.Thrown, 4f);
            TimesScared++;
            Anim?.Kick(1.35f);
            Launch.BeginLeap(height, hang, dizzySeconds);
        }

        /// <summary>Called by PestLaunchPhysics when a flight ends on the floor.</summary>
        public void LandFromLaunch(float seconds, bool grabbable)
        {
            Detach();
            Place(GroundPoint(transform.position), Quaternion.Euler(0, transform.eulerAngles.y, 0));
            ballisticVel = Vector3.zero;
            SetState(PestState.Dizzy, seconds);
            SoftKo = grabbable;
            BonkDizzy = true;
            Anim?.Kick(0.55f);
            AudioManager.Play(Sfx.Thud, transform.position, 0.9f, 1.1f);
            JuiceVfxPool.Play(Vfx.DustPuff, transform.position, Quaternion.identity, null, 0.8f);
            JuiceVfxPool.Play(Vfx.Dizzy, CenterPosition + Vector3.up * (0.2f + centerHeight), Quaternion.identity, null, kind == PestKind.Cat ? 1.2f : 0.8f, seconds);
        }

        /// <summary>Auto-dunk mid-flight: the appliance takes over (no landing state).</summary>
        public void ClearLaunchFlags() { Detach(); ballisticVel = Vector3.zero; }

        /// <summary>Vertical cartoon shake finished: drops rubbery and nauseous (dizzy KO, grabbable, cannot sabotage).</summary>
        public void DropNauseous(Vector3 pos, float seconds)
        {
            DropDizzy(pos, seconds);
            SoftKo = true;
            Nauseous = true;
            TimesShaken++;
            Anim?.Kick(0.6f);
            Nausea?.Begin(seconds);
        }

        public void DropDizzy(Vector3 pos, float seconds)
        {
            Detach();
            Place(GroundPoint(pos), transform.rotation);
            SetState(PestState.Dizzy, seconds);
            TimesKnockedOut++;
            JuiceVfxPool.Play(Vfx.Stars, CenterPosition + Vector3.up * 0.25f);
        }

        /// <summary>Scripted control (tutorial / cutscenes): hide off-stage for a while.</summary>
        public void SendOffstage(float seconds)
        {
            Detach();
            returnTaunt = false;
            SetVisible(false);
            offstageFlight = 99f;
            SetState(PestState.Offstage, seconds);
        }

        /// <summary>Scripted control: come back right now (at a given spot, or the usual entry point).</summary>
        public void ReturnNow(Vector3? at = null)
        {
            SetVisible(true);
            returnTaunt = false;
            Coat?.Clear();
            Quaternion rot;
            Vector3 p = at ?? RespawnPosition(out rot);
            rot = Quaternion.LookRotation(Vector3.forward);
            Place(UsesAgent ? GroundPoint(p) : p, rot);
            SetState(PestState.Active, 0f);
            intentTimer = 0f;
            JuiceVfxPool.Play(Vfx.DustPuff, transform.position + Vector3.up * 0.05f, Quaternion.identity, null, 0.8f);
            OnRespawned();
        }

        public virtual void Poof()
        {
            JuiceVfxPool.Play(Vfx.Smoke, CenterPosition, Quaternion.identity, null, 0.8f);
            AudioManager.Play(Sfx.Pop, transform.position, 1f, 1.3f);
            Detach();
            SetVisible(false);
            offstageFlight = 99f;
            SetState(PestState.Offstage, isDecoy ? 6f : 3f);
        }

        void ForceGround()
        {
            if (kind == PestKind.Bird) return;
            var p = transform.position;
            if (p.y > 0.05f && (agent == null || !agent.enabled)) transform.position = GroundPoint(p);
        }

        // ================================================================== tick
        protected virtual void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            stateTimer -= dt;
            var ms = MS;
            bool frozenPhase = ms != null && ms.Phase != MatchPhase.Playing && ms.Phase != MatchPhase.MainMenu && ms.Phase != MatchPhase.Tutorial;

            switch (State)
            {
                case PestState.Active:
                    if (frozenPhase) { if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = true; Anim?.SetMode(PestAnimMode.Idle, 0f); break; }
                    if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = false;
                    if (tauntT > 0f)
                    {
                        // v9 (T4): stands its ground and smirks at the Painter (the last word is always the pest's)
                        tauntT -= dt;
                        StopMoving();
                        var pc = ms != null ? ms.painter : null;
                        if (pc != null) FaceTowards(pc.transform.position, dt);
                        Anim?.SetMode(PestAnimMode.Taunt, 0f);
                        break;
                    }
                    intentTimer -= dt;
                    if (intentTimer <= 0f && Source != null) { intentTimer = 0.25f; Intent = Source.GetIntent(this); }
                    if (!isDecoy && kind != PestKind.Bird && EmergentMessSystem.IsInGlue(transform.position, out _))
                    {
                        Glue(ms != null ? ms.Modifiers.GlueStickSeconds : B.glueStickSeconds);
                        break;
                    }
                    if (lureTimer > 0f) { lureTimer -= dt; TickLure(dt); break; }
                    if (panicTimer > 0f || (Coat != null && Coat.Coated)) { panicTimer -= dt; TickPanic(dt); }
                    else TickActive(dt);
                    break;

                case PestState.Stunned:
                case PestState.Stuck:
                case PestState.Clamped:
                case PestState.Dizzy:
                case PestState.Swatted:
                    TickDisabled(dt);
                    if (stateTimer <= 0f) Recover();
                    break;

                case PestState.Frozen:
                    ballisticVel = Vector3.MoveTowards(ballisticVel, Vector3.zero, dt * 1.2f);
                    MoveWithCollision(ballisticVel * dt, false);
                    Anim?.SetMode(PestAnimMode.Frozen, 0f);
                    if (stateTimer <= 0f) Recover();
                    break;

                case PestState.Skidding:
                    TickSkid(dt);
                    break;

                case PestState.Thrown:
                    if (Launch != null && Launch.Active) Launch.Tick(dt);
                    else TickBallistic(dt);
                    break;

                case PestState.Offstage:
                    if (offstageFlight < 1.1f)
                    {
                        offstageFlight += dt;
                        ballisticVel += Physics.gravity * 0.35f * dt;
                        transform.position += ballisticVel * dt;
                        transform.Rotate(Vector3.right, 900f * dt, Space.Self);
                        Anim?.SetMode(PestAnimMode.Spin, 0f);
                        if (offstageFlight >= 1.1f) { SetVisible(false); transform.position = offstagePark; }
                    }
                    if (stateTimer <= 0f) Respawn();
                    break;

                case PestState.Grabbed:
                    Anim?.SetMode(PestAnimMode.Struggle, 0f);
                    break;

                case PestState.InAppliance:
                    Anim?.SetMode(PestAnimMode.Struggle, 0f);
                    if (CurrentAppliance == null) { Detach(); SetState(PestState.Dizzy, 1f); }
                    break;
            }
        }

        protected abstract void TickActive(float dt);

        protected virtual void TickDisabled(float dt)
        {
            PestAnimMode m = State == PestState.Dizzy || BonkDizzy ? PestAnimMode.Dizzy : State == PestState.Stunned ? PestAnimMode.Shiver : PestAnimMode.Wiggle;
            Anim?.SetMode(m, 0f);
        }

        protected virtual void TickPanic(float dt)
        {
            Vector3 flat = panicTarget - transform.position; flat.y = 0f;
            if (flat.magnitude < 0.5f || Random.value < dt * 1.5f)
                panicTarget = transform.position + Quaternion.Euler(0, Random.Range(-110f, 110f), 0) * transform.forward * Random.Range(1.5f, 3.5f);
            MoveTo(panicTarget, 1.2f);
            Anim?.SetMode(PestAnimMode.Run, 1.3f);
        }

        protected virtual void Recover()
        {
            Detach();
            SetState(PestState.Active, 0f);
            panicTimer = 0f;
            if (returnTaunt) { returnTaunt = false; Character?.OnReturned(); }
        }

        /// <summary>v9 (T4): stand still, face the Painter and smirk for a beat (no sabotage meanwhile).</summary>
        public void StartTaunt(float seconds)
        {
            if (State != PestState.Active || isDecoy) return;
            tauntT = Mathf.Max(tauntT, seconds);
            panicTimer = 0f;
            TimesTaunted++;
            StopMoving();
        }

        protected virtual void Respawn()
        {
            SetVisible(true);
            Coat?.Clear();
            Vector3 p = RespawnPosition(out Quaternion rot);
            Place(p, rot);
            SetState(PestState.Active, 0f);
            OnRespawned();
            if (returnTaunt) { returnTaunt = false; Character?.OnReturned(); }
        }

        protected virtual Vector3 RespawnPosition(out Quaternion rot)
        {
            rot = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;
            return spawnPoint != null ? spawnPoint.position : Vector3.zero;
        }

        protected virtual void OnRespawned() { }

        // ================================================================== physics-ish motion
        protected void TickBallistic(float dt)
        {
            ballisticVel += Physics.gravity * dt;
            Vector3 step = ballisticVel * dt;
            Anim?.SetMode(PestAnimMode.Spin, 0f);
            transform.Rotate(Vector3.right, 720f * dt, Space.Self);
            bool landed = MoveWithCollision(step, true);

            if (Time.time >= noDunkUntil)
            {
                foreach (var a in SandboxAppliance.All)
                {
                    if (a == null || !a.CanAccept(this)) continue;
                    if (Vector3.Distance(CenterPosition, a.DunkPoint) < a.dunkRadius)
                    {
                        Detach();
                        a.Accept(this, true);
                        return;
                    }
                }
            }
            if (landed || stateTimer <= 0f || transform.position.y < -1f)
            {
                Detach();
                Place(GroundPoint(transform.position), Quaternion.Euler(0, transform.eulerAngles.y, 0));
                ballisticVel = Vector3.zero;
                SetState(landState, landStateSeconds);
                Anim?.Kick(0.6f);
                AudioManager.Play(Sfx.Thud, transform.position, 0.7f, 1.3f);
                JuiceVfxPool.Play(Vfx.DustPuff, transform.position, Quaternion.identity, null, 0.6f);
                if (landState == PestState.Dizzy) JuiceVfxPool.Play(Vfx.Stars, CenterPosition + Vector3.up * 0.2f);
            }
        }

        /// <summary>Kinematic sweep. Returns true when we came to rest on a floor.</summary>
        protected bool MoveWithCollision(Vector3 step, bool bounce)
        {
            float dist = step.magnitude;
            if (dist < 1e-5f) return false;
            Vector3 origin = transform.position + Vector3.up * 0.12f;
            int mask = SfLayers.WorldMask & ~(1 << SfLayers.Pest);
            int n = Physics.SphereCastNonAlloc(origin, 0.1f, step / dist, hitBuf, dist + 0.02f, mask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; int bi = -1;
            for (int i = 0; i < n; i++)
            {
                if (hitBuf[i].collider.transform.IsChildOf(transform)) continue;
                if (hitBuf[i].distance < best && hitBuf[i].distance > 0f) { best = hitBuf[i].distance; bi = i; }
            }
            if (bi < 0) { transform.position += step; return false; }
            var h = hitBuf[bi];
            transform.position += step.normalized * Mathf.Max(0f, h.distance - 0.01f);
            var bucket = h.collider.GetComponentInParent<KnockablePaintBucket>();
            if (bucket != null) bucket.Knock(ballisticVel * 0.4f);
            if (h.normal.y > 0.6f)
            {
                if (!bounce || ballisticVel.magnitude < 3f) return true;
                ballisticVel = Vector3.Reflect(ballisticVel, h.normal) * 0.35f;
                return false;
            }
            ballisticVel = bounce ? Vector3.Reflect(ballisticVel, h.normal) * 0.4f : Vector3.ProjectOnPlane(ballisticVel, h.normal) * 0.5f;
            if (bounce && ballisticVel.magnitude > 2f) AudioManager.Play(Sfx.Thud, transform.position, 0.6f, 1.4f);
            return false;
        }

        // ================================================================== varnish skid
        public void Skid(Vector3 dir, float speed)
        {
            if (State != PestState.Active) return;
            ballisticVel = dir.normalized * speed; ballisticVel.y = 0f;
            SetState(PestState.Skidding, 1.1f);
            AudioManager.Play(Sfx.SlideWhistle, transform.position, 0.5f, 1.4f);
        }

        void TickSkid(float dt)
        {
            Anim?.SetMode(PestAnimMode.Frozen, 0f);
            ballisticVel = Vector3.MoveTowards(ballisticVel, Vector3.zero, dt * 3.5f);
            Vector3 before = ballisticVel;
            MoveWithCollision(ballisticVel * dt, false);
            bool slammed = before.magnitude > 2.5f && ballisticVel.magnitude < before.magnitude * 0.7f;
            foreach (var b in KnockablePaintBucket.All)
                if (b != null && !b.Spilled && Vector3.Distance(b.transform.position, transform.position) < 0.6f) { b.Knock(before * 0.8f); slammed = true; }
            if (slammed)
            {
                AudioManager.Play(Sfx.Thud, transform.position, 1f);
                JuiceVfxPool.Play(Vfx.Stars, CenterPosition + Vector3.up * 0.2f);
                GameEventBus.Banner("SLIPPED ON VARNISH!", new Color(1f, 0.85f, 0.4f), 0.85f);
                SetState(PestState.Stunned, 2f);
                return;
            }
            if (stateTimer <= 0f || ballisticVel.magnitude < 0.3f) Recover();
        }

        // ================================================================== locomotion helpers for subclasses
        protected void MoveTo(Vector3 dest, float speedMul = 1f)
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            agent.speed = Speed * speedMul;
            if ((agent.destination - dest).sqrMagnitude > 0.04f || !agent.hasPath) agent.SetDestination(dest);
        }

        protected bool Arrived(float tol)
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return true;
            return !agent.pathPending && agent.remainingDistance <= tol;
        }

        protected void StopMoving()
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.ResetPath();
        }

        protected float CurrentSpeed => agent != null && agent.enabled ? agent.velocity.magnitude : 0f;

        protected void FaceTowards(Vector3 p, float dt)
        {
            Vector3 d = p - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) return;
            transform.rotation = SfUtil.Damp(transform.rotation, Quaternion.LookRotation(d), 12f, dt);
        }

        /// <summary>Wreck a zone at this pest's personal 8-10%/s rate (difficulty-scaled). Harmless in menus / for decoys.</summary>
        protected void SabotageZone(RenovationZone z, float dt)
        {
            if (z == null || Harmless) return;
            float rate = sabotageRate * (MS != null ? MS.DifficultyScales.x : 1f);
            float before = z.Clean;
            z.ApplySabotage(rate * dt, kind);
            TotalSabotage += before - z.Clean;
            sfxTimer -= dt;
            if (sfxTimer <= 0f)
            {
                sfxTimer = 0.55f;
                AudioManager.Play(kind == PestKind.Cat ? Sfx.Scratch : kind == PestKind.Mouse ? Sfx.Chew : Sfx.Peck, transform.position, 0.7f);
            }
        }

        protected bool InReachOfZone(RenovationZone z, float reach)
        {
            if (z == null) return false;
            if (z.IsFloor)
            {
                var b = z.WorldBounds;
                Vector3 p = transform.position;
                return p.x > b.min.x - 0.1f && p.x < b.max.x + 0.1f && p.z > b.min.z - 0.1f && p.z < b.max.z + 0.1f;
            }
            return z.DistanceTo(transform.position + Vector3.up * 0.25f) < reach;
        }
    }
}
