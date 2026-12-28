using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// The Painter's right-hand tool + context interaction (v3):
    ///  LMB   context-smart renovation tool picked from what you aim at and the zone's current stage:
    ///        roller (base coat / paint / varnish), paste brush (hang wallpaper strips), HAMMER (click per nail strike),
    ///        PUTTY KNIFE (hold on a crack), MOP (tile floors) - or the PAINT BAZOOKA when drafted.
    ///  RMB   left-hand item (spray bottle or a punishment gadget - see PainterGadgets, keys 2-6 / wheel)
    ///  Q     industrial vacuum (when drafted)
    ///  E     context interact: grab pests, latches, traps, tape, fuse box, glue bucket (hold-to-use supported)
    /// Reliability: floors are workable from further away (floorReach) and through small props lying on them; tiny
    /// interactables (mousetraps) and work spots (nails, cracks) are aim-assisted.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class PainterToolSystem : MonoBehaviour
    {
        public PainterController Painter;
        public PestGrabSystem Grab;
        public PainterViewmodelRig Viewmodel;
        public PainterGadgets Gadgets;
        public float reach = 3.3f;
        public float interactReach = 2.8f;
        public float sprayRange = 4.6f;
        public float sprayAngle = 20f;
        public float vacuumRange = 6f;
        public float vacuumAngle = 24f;

        public RenovationZone AimedZone { get; private set; }
        public WorkSpot AimedSpot { get; private set; }
        public IInteractable AimedInteractable { get; private set; }
        public PestBaseAI AimedPest { get; private set; }
        public SandboxAppliance AimedAppliance { get; private set; }
        public Collider AimCollider { get; private set; }
        public float AimDistance { get; private set; }
        public Vector3 AimPoint { get; private set; }
        public WorkTool ContextTool { get; private set; } = WorkTool.Roller;
        public bool IsPainting { get; private set; }
        public bool IsVacuuming { get; private set; }
        public string CurrentPrompt { get; private set; }
        public float HoldProgress { get; private set; }
        public float LastWorkDelta { get; private set; }

        float sprayCd, bazookaCd, paintSfxTimer, vacFxTimer, rollerCoatCd, strikeCd;
        IInteractable holdTarget;
        AudioSource vacuumLoop;
        string lastPrompt;
        float lastHold = -1f;
        readonly Collider[] overlap = new Collider[48];
        readonly RaycastHit[] castHits = new RaycastHit[16];
        static readonly Color Mint = new Color(0.5f, 0.88f, 0.75f);

        public Transform CamT => Painter != null && Painter.Cam != null ? Painter.Cam.transform : transform;
        MatchStateController MS => MatchStateController.Instance;
        GameBalanceConfig B => MatchStateController.Balance;
        bool Has(ModifierId id) => MS != null && MS.Modifiers.Has(id);

        void Awake()
        {
            if (Painter == null) Painter = GetComponent<PainterController>();
            if (Grab == null) Grab = GetComponent<PestGrabSystem>();
            if (Viewmodel == null) Viewmodel = GetComponentInChildren<PainterViewmodelRig>();
            if (Gadgets == null) Gadgets = GetComponent<PainterGadgets>();
            if (GetComponent<BootKickController>() == null) gameObject.AddComponent<BootKickController>();   // v7 (older scenes)
            // the Painter's own CharacterController must never block its aim (steep looks down at floors / traps / pests)
            if (Painter != null) Painter.gameObject.layer = 2;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            sprayCd -= dt; bazookaCd -= dt; rollerCoatCd -= dt; strikeCd -= dt;
            if (Painter == null || !Painter.ControlsEnabled)
            {
                StopVacuum();
                IsPainting = false;
                Gadgets?.Idle();
                SetPrompt(null, 0f);
                return;
            }
            var cmd = Painter.Commands;
            UpdateAim();

            bool holding = Grab != null && Grab.Holding;
            Gadgets?.Tick(cmd, holding);
            if (holding)
            {
                StopVacuum();
                IsPainting = false;
                Grab.HandleHeldInput(cmd, this);
                SetPrompt(Grab.HeldPrompt(this), 0f);
                return;
            }

            HandleInteract(cmd, dt);

            bool vac = cmd.vacuumHeld && Has(ModifierId.IndustrialVacuum);
            if (vac) DoVacuum(dt); else StopVacuum();

            IsPainting = false;
            if (!vac)
            {
                if (Has(ModifierId.PaintBazooka)) { if (cmd.primaryHeld && bazookaCd <= 0f) FireBazooka(); }
                else if (!ToolStolen) DoWork(cmd, dt);
            }

            if (Viewmodel != null)
            {
                Viewmodel.SetPainting(IsPainting);
                Viewmodel.SetVacuum(IsVacuuming);
                Viewmodel.SetMainTool(Has(ModifierId.PaintBazooka) ? PainterViewmodelRig.VmTool.Bazooka : PainterViewmodelRig.FromWorkTool(ContextTool));
            }
            UpdatePrompt();
        }

        // ------------------------------------------------------------------ aim
        void UpdateAim()
        {
            var cam = CamT;
            AimedZone = null; AimedSpot = null; AimedInteractable = null; AimedPest = null; AimedAppliance = null; AimCollider = null;
            AimDistance = 99f;
            AimPoint = cam.position + cam.forward * reach;
            float floorReach = B.floorReach;
            if (Physics.Raycast(cam.position, cam.forward, out var hit, 12f, SfLayers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                AimCollider = hit.collider;
                AimDistance = hit.distance;
                AimPoint = hit.point;
                var z = hit.collider.GetComponent<RenovationZone>();
                if (z != null && hit.distance <= (z.IsFloor ? floorReach : reach)
                    && (z.IsFloor || Vector3.Dot(hit.normal, z.Normal) > 0.9f)) AimedZone = z;
                // floor work through small things lying on it (traps, buckets, decals, puddles)
                if (AimedZone == null && hit.point.y < 0.4f && hit.distance <= floorReach)
                {
                    int n = Physics.RaycastNonAlloc(new Ray(hit.point + Vector3.up * 0.45f, Vector3.down), castHits, 1f, SfLayers.WorldMask, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++)
                    {
                        var fz = castHits[i].collider.GetComponent<RenovationZone>();
                        if (fz != null && fz.IsFloor) { AimedZone = fz; break; }
                    }
                }
                if (hit.distance <= interactReach + (hit.collider.GetComponentInParent<ChandelierFan>() != null ? 1.2f : 0f))
                {
                    AimedInteractable = hit.collider.GetComponentInParent<IInteractable>();
                    AimedAppliance = hit.collider.GetComponentInParent<SandboxAppliance>();
                    AimedPest = hit.collider.GetComponentInParent<PestBaseAI>();
                }
            }
            if (AimedPest == null && Physics.SphereCast(cam.position, 0.28f, cam.forward, out var ph, interactReach, 1 << SfLayers.Pest, QueryTriggerInteraction.Collide))
                AimedPest = ph.collider.GetComponentInParent<PestBaseAI>();
            if (AimedInteractable == null || !AimedInteractable.CanInteract(this)) AssistInteractable(cam);
            AimedSpot = FindSpot(cam);

            if (AimedSpot != null) ContextTool = AimedSpot.kind == SpotKind.Nail ? WorkTool.Hammer : WorkTool.PuttyKnife;
            else if (AimedZone != null && !AimedZone.IsFinished) ContextTool = AimedZone.RequiredTool;
            if (AimedZone != null) AimedZone.Highlight = 1f;
        }

        /// <summary>Aim assist for small interactables (mousetraps!): a fat sphere cast picks the first usable one.</summary>
        void AssistInteractable(Transform cam)
        {
            int n = Physics.SphereCastNonAlloc(cam.position, 0.3f, cam.forward, castHits, interactReach, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var it = castHits[i].collider.GetComponentInParent<IInteractable>();
                if (it == null || !it.CanInteract(this)) continue;
                if (it is SandboxAppliance && (Grab == null || !Grab.Holding)) continue;
                float d = castHits[i].distance;
                if (d < best) { best = d; AimedInteractable = it; }
            }
        }

        /// <summary>Nearest workable nail / crack to where you're looking (no colliders needed).</summary>
        WorkSpot FindSpot(Transform cam)
        {
            WorkSpot best = null;
            float bestScore = float.MaxValue;
            var all = WorkSpot.All;
            for (int i = 0; i < all.Count; i++)
            {
                var s = all[i];
                if (s == null || !s.Workable) continue;
                Vector3 wp = s.WorkPoint;
                Vector3 to = wp - cam.position;
                float dist = to.magnitude;
                float maxReach = s.kind == SpotKind.Nail ? B.floorReach - 1f : reach + 0.4f;
                if (dist > maxReach) continue;
                float ang = Vector3.Angle(cam.forward, to);
                float tol = Mathf.Rad2Deg * Mathf.Atan2(s.kind == SpotKind.Nail ? 0.3f : 0.3f, dist) + 2f;
                if (ang > tol) continue;
                if (Physics.Linecast(cam.position, wp + (cam.position - wp).normalized * 0.12f, out var block, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore)
                    && block.collider.GetComponent<RenovationZone>() == null) continue;
                float score = ang + dist * 0.5f;
                if (score < bestScore) { bestScore = score; best = s; }
            }
            return best;
        }

        // ------------------------------------------------------------------ interact
        void HandleInteract(PainterCommands cmd, float dt)
        {
            if (AimedPest != null && Grab != null && Grab.CanGrab(AimedPest))
            {
                HoldProgress = 0f; holdTarget = null;
                if (cmd.interactPressed) Grab.TryGrab(AimedPest);
                return;
            }
            var it = AimedInteractable;
            if (it == null || !it.CanInteract(this)) { HoldProgress = 0f; holdTarget = null; return; }
            if (it.HoldSeconds <= 0f)
            {
                if (cmd.interactPressed) it.Interact(this);
                HoldProgress = 0f;
                return;
            }
            if (cmd.interactHeld)
            {
                if (holdTarget != it) { holdTarget = it; HoldProgress = 0f; }
                HoldProgress += dt / it.HoldSeconds;
                if (HoldProgress >= 1f) { it.Interact(this); HoldProgress = 0f; holdTarget = null; }
            }
            else { HoldProgress = 0f; holdTarget = null; }
        }

        void UpdatePrompt()
        {
            string p = null;
            if (AimedPest != null && Grab != null && Grab.CanGrab(AimedPest)) p = AimedPest.isDecoy ? "[E] GRAB...?" : "[E] GRAB!";
            else if (AimedInteractable != null) p = AimedInteractable.GetPrompt(this);
            if (p == null && AimedSpot != null)
                p = AimedSpot.kind == SpotKind.Nail
                    ? "[LMB] HAMMER  (" + AimedSpot.Strikes + "/" + Mathf.Max(1, B.nailHits) + ")"
                    : "[LMB] HOLD: FILL THE CRACK";
            if (p == null && AimedZone != null && !AimedZone.IsFinished)
            {
                if (Has(ModifierId.PaintBazooka)) p = "[LMB] BLAST!";
                else if (AimedZone.Damage > 0.01f && (!AimedZone.SpotStage || AimedZone.StageADone)) p = "[LMB] SPOT-FIX";
                else if (AimedZone.SpotStage && !AimedZone.StageADone) p = AimedZone.StageLabel;
                else p = "[LMB] " + AimedZone.StageLabel;
            }
            SetPrompt(p, HoldProgress);
        }

        void SetPrompt(string p, float hold)
        {
            CurrentPrompt = p;
            if (p == lastPrompt && Mathf.Abs(hold - lastHold) < 0.01f) return;
            lastPrompt = p; lastHold = hold;
            GameEventBus.Publish(new PromptEvent { text = p, holdProgress = hold });
        }

        // ------------------------------------------------------------------ renovation work
        void DoWork(PainterCommands cmd, float dt)
        {
            if (AimedSpot != null)
            {
                if (AimedSpot.kind == SpotKind.Nail)
                {
                    bool strike = cmd.primaryPressed || (cmd.primaryHeld && strikeCd <= -0.12f);
                    if (strike && strikeCd <= 0f) StrikeNail(AimedSpot);
                }
                else if (cmd.primaryHeld)
                {
                    IsPainting = true;
                    AimedSpot.Smear(dt);
                }
                return;
            }
            if (cmd.primaryHeld) DoRenovate(dt);
        }

        /// <summary>v9 (T4): the cat stole the roller - no renovation until it is stopped (any stun / trap / grab) or gives up.</summary>
        public bool ToolStolen { get; private set; }
        public int TheftsSuffered { get; private set; }
        public void SetToolStolen(bool on)
        {
            if (on && !ToolStolen) TheftsSuffered++;
            ToolStolen = on;
            Viewmodel?.SetToolStolen(on);
        }

        public void StrikeNail(WorkSpot s)
        {
            strikeCd = B.hammerCooldown;
            Viewmodel?.PlayStrike();
            Painter?.AddTrauma(0.05f);
            FeelDirector.Punch(new Vector2(-1.4f, Random.Range(-0.4f, 0.4f)));
            s.Strike(CamT.position);
        }

        void DoRenovate(float dt)
        {
            var z = AimedZone;
            if (z == null || (z.SpotStage && !z.StageADone)) return;
            IsPainting = true;
            float mul = MS != null ? MS.RenovationSpeedMultiplier() : 1f;
            z.LastWorkPoint = AimPoint; z.LastWorkTime = Time.time;
            int stripsBefore = z.StripsHung;
            LastWorkDelta = z.ApplyWork(dt, mul);
            int stripsAfter = z.StripsHung;
            if (stripsAfter > stripsBefore)
            {
                // a fresh wallpaper strip slaps onto the wall
                Vector3 sp = z.StripPosition(stripsAfter - 1);
                AudioManager.Play(Sfx.WallpaperSlap, sp, 1f);
                FeelDirector.Punch(new Vector2(0.5f, 0f));
                JuiceVfxPool.Play(Vfx.PaintSplat, sp, Quaternion.LookRotation(z.Normal), new Color(1f, 0.97f, 0.88f), 0.5f);
                Painter?.AddTrauma(0.04f);
            }
            paintSfxTimer -= dt;
            if (paintSfxTimer <= 0f)
            {
                paintSfxTimer = ContextTool == WorkTool.Mop ? 0.42f : 0.3f;
                AudioManager.Play(ContextTool == WorkTool.Mop ? Sfx.MopSlosh : ContextTool == WorkTool.PasteBrush ? Sfx.BrushSweep : Sfx.RollerSquelch, AimPoint, 0.55f);
                if (Random.value < 0.35f)
                {
                    if (ContextTool == WorkTool.Mop) JuiceVfxPool.Play(Vfx.Suds, AimPoint + Vector3.up * 0.03f, Quaternion.identity, null, 0.7f);
                    else JuiceVfxPool.Play(Vfx.PaintSplat, AimPoint, Quaternion.LookRotation(z.Normal), z.StageADone ? z.cleanTint * 0.95f : z.midTint, 0.35f);
                }
            }
            // two-way paint: swiping a pest with the roller drenches it
            if (rollerCoatCd <= 0f && ContextTool == WorkTool.Roller)
            {
                float r = MS != null ? MS.Modifiers.RollerRadius + 0.3f : 0.45f;
                int n = Physics.OverlapSphereNonAlloc(AimPoint, r, overlap, 1 << SfLayers.Pest, QueryTriggerInteraction.Collide);
                for (int i = 0; i < n; i++)
                {
                    var p = overlap[i].GetComponentInParent<PestBaseAI>();
                    if (p != null && p.IsActiveInWorld && p.Coat != null && !p.Coat.Coated) { p.Coat.Coat(z.cleanTint, B.paintCoatSeconds); rollerCoatCd = 0.8f; }
                }
            }
        }

        // ------------------------------------------------------------------ bazooka
        public void FireBazooka()
        {
            bazookaCd = B.bazookaCooldown;
            var cam = CamT;
            Vector3 impact = cam.position + cam.forward * 14f;
            Vector3 normal = -cam.forward;
            if (Physics.Raycast(cam.position, cam.forward, out var hit, 16f, SfLayers.WorldMask, QueryTriggerInteraction.Ignore)) { impact = hit.point; normal = hit.normal; }
            BlastAt(impact, normal);
            Painter.ApplyRecoil(-cam.forward * 3.2f);
            Painter.AddTrauma(0.35f);
            Viewmodel?.PlayRecoil();
            AudioManager.Play(Sfx.BazookaThump, null, 1f);
        }

        /// <summary>Paint blast + physical kickback at a point. Public so tests / replays can trigger it.</summary>
        public int BlastAt(Vector3 impact, Vector3 normal)
        {
            var b = B;
            float r = b.bazookaRadius;
            int affected = 0;
            foreach (var z in RenovationZone.All)
            {
                if (z == null) continue;
                float d = z.DistanceTo(impact);
                if (d > r) continue;
                float fall = 1f - d / r;
                if (z.AddInstantProgress(b.bazookaShotProgress * (0.45f + 0.55f * fall))) affected++;
            }
            int n = Physics.OverlapSphereNonAlloc(impact, r, overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = overlap[i];
                var pest = c.GetComponentInParent<PestBaseAI>();
                Vector3 dir = (c.transform.position - impact); dir.y = Mathf.Max(0.2f, dir.y); dir.Normalize();
                if (pest != null)
                {
                    if (pest.Coat != null) pest.Coat.Coat(Mint, b.paintCoatSeconds);
                    pest.ApplyKnockback(dir * b.bazookaKickback * 0.6f);
                    continue;
                }
                var bucket = c.GetComponentInParent<KnockablePaintBucket>();
                if (bucket != null) { bucket.Knock(dir * b.bazookaKickback * 0.5f); continue; }
                var glue = c.GetComponentInParent<GlueBucket>();
                if (glue != null) { glue.Bump(dir); continue; }
                if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic)
                    c.attachedRigidbody.AddExplosionForce(b.bazookaKickback, impact, r, 0.4f, ForceMode.Impulse);
            }
            JuiceVfxPool.Play(Vfx.BigSplat, impact + normal * 0.1f, Quaternion.LookRotation(normal), Mint);
            JuiceVfxPool.Play(Vfx.Shockwave, impact + normal * 0.05f);
            EmergentMessSystem.Instance?.Splat(impact, normal, Mint, 0.9f);
            AudioManager.Play(Sfx.PaintSplat, impact, 1f, 0.8f);
            return affected;
        }

        // ------------------------------------------------------------------ spray (left-hand default item)
        public bool TrySpray()
        {
            if (sprayCd > 0f) return false;
            sprayCd = 0.45f;
            var cam = CamT;
            Viewmodel?.PlaySpray();
            AudioManager.Play(Sfx.SprayClick, null, 0.8f);      // plastic trigger, then the wet burst
            AudioManager.Play(Sfx.SprayPssht, null, 0.9f);
            JuiceVfxPool.Play(Vfx.SprayMist, cam.position + cam.forward * 0.6f - cam.up * 0.15f, Quaternion.LookRotation(cam.forward));
            if (MS == null) return true;
            foreach (var p in MS.Pests)
            {
                if (p == null || !p.IsActiveInWorld) continue;
                Vector3 c = p.CenterPosition;
                Vector3 to = c - cam.position;
                if (to.magnitude > sprayRange || Vector3.Angle(cam.forward, to) > sprayAngle) continue;
                if (Physics.Linecast(cam.position, c, out var block, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore)
                    && block.collider.GetComponentInParent<PestBaseAI>() == null) continue;
                ApplySpray(p);
            }
            return true;
        }

        public void ApplySpray(PestBaseAI p)
        {
            var b = B;
            if (p.isDecoy) { p.Poof(); return; }
            switch (p.kind)
            {
                case PestKind.Cat:
                    p.Stun(b.waterWetStunSeconds, "SOAKED!");
                    FeelDirector.Popup(p.CenterPosition + Vector3.up * 0.45f, "SOAKED!", new Color(0.6f, 0.85f, 1f), 1.1f);
                    break;
                case PestKind.Bird:
                    var bird = p as BirdPestAI;
                    if (bird != null && (!bird.IsFlying || bird.transform.position.y < 2.1f)) { bird.Swat(b.swatStunSeconds); FeelDirector.Popup(p.CenterPosition + Vector3.up * 0.4f, "SPLASHED!", new Color(0.6f, 0.85f, 1f), 1.1f); }
                    break;
                case PestKind.Mouse:
                    p.Stun(1.4f, "FLINCH");
                    break;
            }
            JuiceVfxPool.Play(Vfx.SprayMist, p.CenterPosition, Quaternion.LookRotation(Vector3.up), null, 0.6f);
        }

        // ------------------------------------------------------------------ vacuum
        void DoVacuum(float dt)
        {
            IsVacuuming = true;
            var cam = CamT;
            if (vacuumLoop == null) vacuumLoop = AudioManager.PlayLoop(Sfx.VacuumHum, transform.position, 0.55f);
            if (vacuumLoop != null) vacuumLoop.transform.position = transform.position;
            vacFxTimer -= dt;
            if (vacFxTimer <= 0f) { vacFxTimer = 0.3f; JuiceVfxPool.Play(Vfx.VacuumSwirl, cam.position + cam.forward * 1.6f - cam.up * 0.3f, Quaternion.LookRotation(cam.forward), null, 1f, 0.35f); }
            if (AimedZone != null && AimedZone.IsFloor) AimedZone.RepairSabotage(1.8f * dt);
            if (MS == null) return;
            foreach (var p in MS.Pests)
            {
                if (p == null || !p.IsActiveInWorld) continue;
                bool small = p.kind == PestKind.Mouse || (p is BirdPestAI bird && !bird.IsFlying);
                if (!small) continue;
                Vector3 to = p.CenterPosition - cam.position;
                if (to.magnitude > vacuumRange || Vector3.Angle(cam.forward, to) > vacuumAngle) continue;
                p.ApplyVacuumPull(transform.position, dt);
                Vector3 flat = p.transform.position - transform.position; flat.y = 0f;
                if (flat.magnitude < 1.3f)
                {
                    if (p.isDecoy) { p.Poof(); continue; }
                    Grab?.TryGrab(p, true);
                    GameEventBus.Banner("SHHHLOOP!", new Color(0.85f, 0.9f, 1f), 0.9f);
                    break;
                }
            }
        }

        void StopVacuum()
        {
            IsVacuuming = false;
            if (vacuumLoop != null) { AudioManager.StopLoop(vacuumLoop); vacuumLoop = null; }
        }

        void OnDisable() => StopVacuum();
    }
}
