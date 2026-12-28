using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v7 F / middle mouse launcher - since the v9 tone pass a hockey-style MOP-STICK SLAP SHOT (code names still say
    /// "Boot"; nothing on screen kicks an animal). The always-available slapstick launcher.
    /// Anticipation -> strike -> pinball launch. Contact resolves on the strike frame of the choreography:
    ///  - a pest in the cone (or the one in your hands) is launched at 14-18 m/s + lift across the flat
    ///    (PestLaunchPhysics: tumble, wall splats, ricochets, auto-dunk trick shots) and lands in a 5.5s heavy stun;
    ///  - otherwise the stick sweeps props (paint buckets, loose rigidbodies) or just whiffs (cheaper cooldown).
    /// Cooldown 4.5s (-30% with Spring-Loaded Sole). The HUD shows a radial sweep and pops when ready.
    /// </summary>
    [DefaultExecutionOrder(-33)]
    public class BootKickController : MonoBehaviour, IRoundResettable
    {
        public PainterController painter;
        public PainterToolSystem tools;
        public PestGrabSystem grab;
        public PainterViewmodelRig viewmodel;
        [Range(10f, 60f)] public float coneAngle = 34f;
        public float whiffCooldownFraction = 0.4f;

        public float CooldownRemaining => Mathf.Max(0f, cd);
        public float CooldownMax => cdMax > 0f ? cdMax : UpgradeTreeController.BootCooldown;
        /// <summary>1 = ready, 0 = just kicked.</summary>
        public float Ready01 => cdMax <= 0f ? 1f : 1f - Mathf.Clamp01(cd / cdMax);
        public bool IsReady => cd <= 0f && !Kicking;
        public bool Kicking => kickT >= 0f;
        public BootKickChoreography Choreo => viewmodel != null ? viewmodel.BootChoreo : null;
        public PestBaseAI LastTarget { get; private set; }
        public Vector3 LastLaunchVelocity { get; private set; }
        public int Kicks { get; private set; }
        public int KicksLanded { get; private set; }
        public int ReadyPings { get; private set; }
        public float LastContactTime { get; private set; } = -1f;
        public float LastImpactHitstop { get; private set; }
        /// <summary>Fired when the cooldown completes (HUD pop + mustard flash).</summary>
        public event System.Action BecameReady;

        float cd, cdMax, kickT = -1f;
        bool contactDone;
        PestBaseAI heldAtStart;
        static readonly Collider[] props = new Collider[16];

        GameBalanceConfig B => MatchStateController.Balance;
        MatchStateController MS => MatchStateController.Instance;
        Transform Cam => painter != null && painter.Cam != null ? painter.Cam.transform : transform;

        void Awake()
        {
            if (painter == null) painter = GetComponent<PainterController>();
            if (tools == null) tools = GetComponent<PainterToolSystem>();
            if (grab == null) grab = GetComponent<PestGrabSystem>();
            if (viewmodel == null) viewmodel = GetComponentInChildren<PainterViewmodelRig>();
        }

        void Start() { MS?.RegisterResettable(this); }

        public void ResetForRound(bool full)
        {
            cd = 0f; cdMax = 0f; kickT = -1f; contactDone = false; heldAtStart = null;
            Choreo.Cancel();
            viewmodel?.CancelBootKick();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (cd > 0f)
            {
                cd -= dt;
                if (cd <= 0f) { cd = 0f; ReadyPings++; BecameReady?.Invoke(); AudioManager.Play(Sfx.ReadyPing, null, 0.35f, 0.9f); }
            }
            if (kickT >= 0f)
            {
                kickT += dt;
                if (!contactDone && kickT >= BootKickChoreography.ContactTime) { contactDone = true; Contact(); }
                if (kickT >= BootKickChoreography.Duration) kickT = -1f;
            }
            if (painter == null || !painter.ControlsEnabled) return;
            if (painter.Commands.kickPressed) TryKick();
        }

        /// <summary>Start a kick now (respects cooldown). Public for tests / bots.</summary>
        public bool TryKick()
        {
            if (!IsReady) return false;
            if (grab != null && grab.Busy) return false;
            Kicks++;
            kickT = 0f;
            contactDone = false;
            heldAtStart = grab != null ? grab.HeldPest : null;
            cdMax = UpgradeTreeController.BootCooldown;
            cd = cdMax;
            viewmodel?.PlayBootKick();
            painter?.Rig.Play(BootKickChoreography.CameraMove());
            AudioManager.Play(Sfx.StickSwish, null, 0.75f, Random.Range(0.96f, 1.04f));
            return true;
        }

        PestBaseAI FindTarget()
        {
            if (MS == null) return null;
            var cam = Cam;
            PestBaseAI best = null;
            float bestScore = float.MaxValue;
            float range = B.bootRange;
            foreach (var p in MS.Pests)
            {
                if (p == null || p.isDecoy && !p.IsActiveInWorld) continue;
                if (!(p.IsActiveInWorld || p.State == PestState.Dizzy)) continue;
                if (p.InBootFlight) continue;
                Vector3 to = p.CenterPosition - cam.position;
                float d = to.magnitude;
                if (d > range + 0.4f) continue;
                Vector3 flatTo = new Vector3(to.x, 0f, to.z);
                Vector3 flatFwd = new Vector3(cam.forward.x, 0f, cam.forward.z);
                float ang = Vector3.Angle(flatFwd, flatTo);
                float tol = coneAngle + Mathf.Rad2Deg * Mathf.Atan2(0.35f, Mathf.Max(0.3f, d));
                if (ang > tol && d > 0.8f) continue;
                if (Physics.Linecast(cam.position, p.CenterPosition, out var block, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore)
                    && block.collider.GetComponentInParent<PestBaseAI>() == null) continue;
                float score = ang + d * 6f;
                if (score < bestScore) { bestScore = score; best = p; }
            }
            return best;
        }

        Vector3 LaunchDirection()
        {
            var cam = Cam;
            Vector3 f = cam.forward;
            Vector3 flat = new Vector3(f.x, 0f, f.z);
            if (flat.sqrMagnitude < 0.01f) flat = transform.forward;
            flat.Normalize();
            // aim matters a little: looking up lobs it higher
            float up = Mathf.Clamp(f.y, -0.1f, 0.5f);
            return (flat + Vector3.up * up * 0.6f).normalized;
        }

        void Contact()
        {
            LastContactTime = Time.time;
            var cam = Cam;
            var b = B;
            PestBaseAI target = null;
            Vector3 from;
            if (heldAtStart != null && grab != null && grab.HeldPest == heldAtStart)
            {
                target = grab.ReleaseForKick();
                from = cam.position + cam.forward * 0.9f - cam.up * 0.25f;
            }
            else
            {
                target = FindTarget();
                from = target != null ? target.CenterPosition : Vector3.zero;
            }

            Vector3 hitPoint = cam.position + cam.forward * 1.0f - cam.up * 0.35f;
            if (target == null)
            {
                bool props = KickProps(cam);
                cd = cdMax * (props ? 0.6f : whiffCooldownFraction);
                AudioManager.Play(props ? Sfx.StickSlap : Sfx.Whoosh, hitPoint, props ? 0.7f : 0.6f, props ? 1.1f : 1.3f);
                painter?.Rig.Kick(roll: 1.5f);
                LastTarget = null;
                return;
            }
            if (target.isDecoy) { target.Poof(); LastTarget = target; return; }

            float speed = Mathf.Lerp(b.bootLaunchSpeedMin, b.bootLaunchSpeedMax, Random.value) * UpgradeTreeController.BootLaunchMultiplier;
            Vector3 dir = LaunchDirection();
            Vector3 vel = dir * speed + Vector3.up * b.bootLift;
            target.BootLaunch(vel, UpgradeTreeController.BootRicochets, UpgradeTreeController.PinballChaos, b.bootStunSeconds);
            LastTarget = target;
            LastLaunchVelocity = vel;
            KicksLanded++;

            // ---- impact beat: hit-stop, starburst + radial ring, WHACK-BOING!
            Vector3 c = target.CenterPosition;
            HitstopManager.Hit(0.07f, 0.9f, 0.22f);
            LastImpactHitstop = HitstopManager.LastSeconds;
            JuiceVfxPool.Play(Vfx.Pow, c + Vector3.up * 0.1f, Quaternion.LookRotation(-cam.forward), new Color32(0xF3, 0xB7, 0x0A, 0xFF), 1.1f);
            JuiceVfxPool.Play(Vfx.Shockwave, c, Quaternion.LookRotation(cam.forward), new Color32(0xE2, 0x4E, 0x2B, 0xFF), 0.7f);
            JuiceVfxPool.Play(target.kind == PestKind.Bird ? Vfx.Feathers : Vfx.Fur, c, Quaternion.identity, SfUtil.PestColor(target.kind));
            // WHACK-BOING: the hit is 2D (it is YOUR boot, dead centre), the boing and the flying whoosh live on the pest
            AudioManager.Play(Sfx.StickSlap, null, 1f, 1f, true);
            AudioManager.Play(Sfx.Boing, c, 0.8f, Random.Range(0.95f, 1.08f), true);
            AudioManager.Play(Sfx.Whoosh, c, 0.7f, 0.85f, true);
            FeelDirector.Popup(c + Vector3.up * 0.5f, "SLAP SHOT!", new Color32(0xE2, 0x4E, 0x2B, 0xFF), 1.5f);
            MS?.RecordDisposal(target, DisposalMethod.BootKick, "SLAP SHOT!", b.bootStunSeconds, false);
        }

        bool KickProps(Transform cam)
        {
            Vector3 at = cam.position + cam.forward * 1.1f - Vector3.up * 1.1f;
            int n = Physics.OverlapSphereNonAlloc(at, 0.8f, props, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore);
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                var bucket = props[i].GetComponentInParent<KnockablePaintBucket>();
                if (bucket != null && !bucket.Spilled) { bucket.Knock(LaunchDirection() * 6f); any = true; continue; }
                var rb = props[i].attachedRigidbody;
                if (rb != null && !rb.isKinematic) { rb.AddForce(LaunchDirection() * 8f + Vector3.up * 2f, ForceMode.Impulse); any = true; }
            }
            if (any) HitstopManager.Hit(0.045f, 0.4f, 0.1f);
            return any;
        }

        /// <summary>Tests: skip the cooldown.</summary>
        public void DebugResetCooldown() { cd = 0f; }
    }
}
