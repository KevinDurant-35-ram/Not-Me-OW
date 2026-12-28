using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Universal grab & carry: any vulnerable pest is snatched into the gloved hands (up to 4s of squirming) while the Painter
    /// stays 100% free to sprint and look. Disposal is freeform:
    ///  LMB  at Front Door = mop-stick slap "HOME RUN!" (hitstop) | at open Window = "OUTTA HERE!" | elsewhere = physical throw
    ///       (lands in an appliance => trick-shot dunk)
    ///  E    at any appliance = 0.45s stuff/dunk (12s KO + live gag + v7 speed boost)
    ///  E / RMB elsewhere = v7 Vertical Cartoon Shake (1.09s) -> drops nauseous for 5.5s (v7.5: ends the raid, 50% undo)
    ///  F    = slap-shot the pest straight out of your hands (BootKickController)
    /// </summary>
    [DefaultExecutionOrder(-30)]
    public class PestGrabSystem : MonoBehaviour, IRoundResettable
    {
        public PainterController painter;
        public PainterViewmodelRig viewmodel;
        public float grabRange = 2.9f;
        [Tooltip("Tutorial raises this so new players have time to walk to an appliance.")]
        public float holdTimeMultiplier = 1f;

        public PestBaseAI HeldPest { get; private set; }
        public bool Holding => HeldPest != null;
        public bool Busy => busyT > 0f;
        public float HoldRemaining => holdTimer;
        /// <summary>v7.5: full wriggle-free carry time of the current hold (the HUD's escape ring = HoldRemaining / HoldMax).</summary>
        public float HoldMax { get; private set; } = 4f;
        public float HoldFraction => Holding ? Mathf.Clamp01(holdTimer / Mathf.Max(0.01f, HoldMax)) : 0f;

        float holdTimer, busyT, hitstopUntil, struggleT = 0.6f;
        System.Action pendingAction;

        GameBalanceConfig B => MatchStateController.Balance;
        Transform Cam => painter != null && painter.Cam != null ? painter.Cam.transform : transform;

        void Awake()
        {
            if (painter == null) painter = GetComponent<PainterController>();
            if (viewmodel == null) viewmodel = GetComponentInChildren<PainterViewmodelRig>();
        }

        void Start() { MatchStateController.Instance?.RegisterResettable(this); }

        public void ResetForRound(bool full)
        {
            HeldPest = null;
            busyT = 0f;
            pendingAction = null;
            viewmodel?.SetHolding(false);
            viewmodel?.CancelCatShake();
        }

        public bool CanGrab(PestBaseAI p)
        {
            if (Holding || p == null || !p.IsVulnerable) return false;
            return Vector3.Distance(p.CenterPosition, Cam.position) <= grabRange + 0.4f;
        }

        public bool TryGrab(PestBaseAI p, bool force = false)
        {
            if (Holding || p == null) return false;
            if (!force && !CanGrab(p)) return false;
            if (p.isDecoy)
            {
                p.Poof();
                GameEventBus.Banner("IT WAS A DECOY!", SfUtil.PestColor(PestKind.Mouse), 0.9f);
                return false;
            }
            if (viewmodel == null || viewmodel.HoldAnchor == null) return false;
            HeldPest = p;
            holdTimer = B.grabHoldMaxSeconds * holdTimeMultiplier;
            HoldMax = holdTimer;
            p.OnGrabbed(viewmodel.HoldAnchor);
            viewmodel.SetHolding(true);
            AudioManager.Play(Sfx.Grab, null, 1f);
            AudioManager.Play(p.kind == PestKind.Cat ? Sfx.CatYowl : p.kind == PestKind.Bird ? Sfx.PigeonSquawk : Sfx.MouseSqueak, null, 0.8f);
            painter?.AddTrauma(0.15f);
            GameEventBus.Banner("GOTCHA!", new Color(1f, 0.83f, 0.36f), 0.8f);
            return true;
        }

        public string HeldPrompt(PainterToolSystem t)
        {
            if (!Holding) return null;
            if (Busy) return null;
            if (t.AimedAppliance != null) return t.AimedAppliance.Occupant == null ? "[E] DUNK!" : "FULL!";
            if (IsAimingAtDoor(t)) return "[LMB] HOME RUN!";
            if (AimedOpenWindow(t) != null) return "[LMB] YEET!";
            return "[E] SHAKE!";
        }

        public void HandleHeldInput(PainterCommands cmd, PainterToolSystem t)
        {
            if (Busy) return;
            if (cmd.interactPressed && t.AimedAppliance != null && t.AimedAppliance.CanAccept(HeldPest)) { StuffInto(t.AimedAppliance); return; }
            if (cmd.primaryPressed) { ThrowOrPunt(t); return; }
            if (cmd.secondaryPressed || (cmd.interactPressed && t.AimedAppliance == null)) { ScruffShake(); return; }
        }

        bool IsAimingAtDoor(PainterToolSystem t)
        {
            var door = SwingingFrontDoor.Instance;
            if (door == null) return false;
            if (t.AimCollider != null && t.AimCollider.GetComponentInParent<SwingingFrontDoor>() == door && t.AimDistance < 8f) return true;
            Vector3 to = door.transform.position + Vector3.up * 1.1f - Cam.position;
            return to.magnitude < 7f && Vector3.Angle(Cam.forward, to) < 12f;
        }

        WindowLatch AimedOpenWindow(PainterToolSystem t)
        {
            foreach (var w in WindowLatch.All)
            {
                if (w == null || !w.IsOpen) continue;
                bool hit = t.AimCollider != null && t.AimCollider.GetComponentInParent<WindowLatch>() == w && t.AimDistance < 8f;
                Vector3 to = w.transform.position + Vector3.up * 0.75f - Cam.position;
                if (hit || (to.magnitude < 7f && Vector3.Angle(Cam.forward, to) < 11f)) return w;
            }
            return null;
        }

        // ------------------------------------------------------------------ disposals
        public void StuffInto(SandboxAppliance a)
        {
            if (!Holding || a == null || !a.CanAccept(HeldPest)) return;
            var p = HeldPest;
            viewmodel?.PlayStuff();
            AudioManager.Play(Sfx.Whoosh, null, 0.6f);
            StartBusy(B.stuffSeconds, () =>
            {
                Release();
                a.Accept(p, false);
                painter?.AddTrauma(0.25f);
            });
        }

        public void ThrowOrPunt(PainterToolSystem t)
        {
            if (!Holding) return;
            var p = HeldPest;
            if (t != null && IsAimingAtDoor(t)) { Punt(p); return; }
            var w = t != null ? AimedOpenWindow(t) : null;
            if (w != null) { YeetOutWindow(p, w); return; }
            Release();
            viewmodel?.PlayThrow();
            Vector3 v = Cam.forward * 11f + Vector3.up * 2.5f;
            p.Throw(v, Cam.position + Cam.forward * 0.8f);
            AudioManager.Play(Sfx.Whoosh, null, 0.9f);
        }

        public void Punt(PestBaseAI p)
        {
            var door = SwingingFrontDoor.Instance;
            Release();
            viewmodel?.PlaySlapThrough();   // v9: the mop stick sends it out the door (no boot)
            hitstopUntil = Time.realtimeSinceStartup + B.puntHitstopSeconds;
            Time.timeScale = 0f;
            Vector3 outside = door != null && door.outsidePoint != null ? door.outsidePoint.position : Cam.position + Cam.forward * 8f;
            Vector3 dir = (outside - Cam.position); dir.y = 0f; dir.Normalize();
            p.LaunchOffstage(Cam.position + Cam.forward * 0.9f, dir * 15f + Vector3.up * 3.5f, B.puntKoSeconds, outside);
            door?.Kick();
            AudioManager.Play(Sfx.StickSlap, null, 1f);
            JuiceVfxPool.Play(Vfx.Pow, Cam.position + Cam.forward * 1.1f - Cam.up * 0.2f, Quaternion.identity, new Color(1f, 0.6f, 0.3f), 0.8f);
            AudioManager.Play(Sfx.SlideWhistle, null, 0.8f);
            JuiceVfxPool.Play(p.kind == PestKind.Bird ? Vfx.Feathers : Vfx.Fur, Cam.position + Cam.forward * 1.2f, Quaternion.identity, SfUtil.PestColor(p.kind));
            painter?.AddTrauma(0.5f);
            MatchStateController.Instance?.RecordDisposal(p, DisposalMethod.FrontDoorPunt, "HOME RUN!", B.puntKoSeconds, false);
        }

        public void YeetOutWindow(PestBaseAI p, WindowLatch w)
        {
            Release();
            viewmodel?.PlayThrow();
            Vector3 outside = w.outsidePoint != null ? w.outsidePoint.position + Vector3.up * 1.5f : w.transform.position - w.transform.forward * 6f + Vector3.up * 2f;
            Vector3 dir = (outside - Cam.position).normalized;
            p.LaunchOffstage(Cam.position + Cam.forward * 0.8f, dir * 14f + Vector3.up * 2f, B.puntKoSeconds, outside);
            AudioManager.Play(Sfx.Whoosh, null, 1f);
            AudioManager.Play(p.kind == PestKind.Cat ? Sfx.CatYowl : p.kind == PestKind.Bird ? Sfx.PigeonSquawk : Sfx.MouseSqueak, w.transform.position, 1f, 1.15f);
            JuiceVfxPool.Play(p.kind == PestKind.Bird ? Vfx.Feathers : Vfx.Fur, w.transform.position + Vector3.up * 0.8f, Quaternion.identity, SfUtil.PestColor(p.kind));
            painter?.AddTrauma(0.3f);
            MatchStateController.Instance?.RecordDisposal(p, DisposalMethod.WindowYeet, "OUTTA HERE!", B.puntKoSeconds, false);
        }

        /// <summary>v7 Vertical Cartoon Shake (kept under the old name): snatch, 4 pumps, drop nauseous.</summary>
        public void ScruffShake()
        {
            if (!Holding || Busy) return;
            var p = HeldPest;
            var b = B;
            ShakesStarted++;
            viewmodel?.PlayCatShake(p, b.shakeSnatchSeconds, b.shakeSeconds);
            painter?.Rig.Play(CatShakeChoreography.CameraMove(b.shakeSnatchSeconds, b.shakeSeconds));
            AudioManager.Play(p.kind == PestKind.Cat ? Sfx.ShakeWarble : p.kind == PestKind.Bird ? Sfx.PigeonSquawk : Sfx.MouseSqueak, null, 1f, p.kind == PestKind.Cat ? 1f : 1.2f);
            StartBusy(b.shakeSnatchSeconds + b.shakeSeconds, () =>
            {
                Release();
                Vector3 drop = transform.position + transform.forward * 0.9f;
                p.DropNauseous(drop, b.nauseaSeconds);
                AudioManager.Play(Sfx.Boing, p.transform.position, 0.5f, 0.8f);
                MatchStateController.Instance?.RecordDisposal(p, DisposalMethod.CatShake, "SHAKEN!", b.nauseaSeconds, false);
                // v7.5 emergency compromise: the shake ends the raid but only gives HALF of its damage back (no boost)
                PestCoordinator.Instance?.ResolveRaidOf(p, PestCoordinator.HalfRestore);
            });
        }

        public int ShakesStarted { get; private set; }

        /// <summary>Boot kick out of your hands: lets go of the pest without any landing logic (the kick launches it).</summary>
        public PestBaseAI ReleaseForKick()
        {
            if (!Holding || Busy) return null;
            var p = HeldPest;
            Release();
            return p;
        }

        void StartBusy(float seconds, System.Action then)
        {
            busyT = Mathf.Max(0.01f, seconds);
            pendingAction = then;
        }

        void Release()
        {
            HeldPest = null;
            viewmodel?.SetHolding(false);
        }

        void Update()
        {
            if (hitstopUntil > 0f && Time.realtimeSinceStartup >= hitstopUntil)
            {
                hitstopUntil = 0f;
                var ms = MatchStateController.Instance;
                if (ms == null || ms.Phase == MatchPhase.Playing) Time.timeScale = 1f;
            }
            if (busyT > 0f)
            {
                busyT -= Time.deltaTime;
                if (busyT <= 0f) { var a = pendingAction; pendingAction = null; a?.Invoke(); }
                return;
            }
            if (!Holding) return;
            if (HeldPest == null || HeldPest.State != PestState.Grabbed) { Release(); return; }
            holdTimer -= Time.deltaTime;
            // struggling in your hands: frantic little protests, faster as it is about to wriggle free
            struggleT -= Time.deltaTime;
            if (struggleT <= 0f)
            {
                struggleT = Mathf.Lerp(0.55f, 1.3f, Mathf.Clamp01(holdTimer / Mathf.Max(0.1f, B.grabHoldMaxSeconds))) * Random.Range(0.85f, 1.15f);
                var k = HeldPest.kind;
                AudioManager.Play(k == PestKind.Cat ? Sfx.CatYowl : k == PestKind.Bird ? Sfx.PigeonSquawk : Sfx.MouseSqueak, null, 0.45f, 1.08f);
            }
            if (holdTimer <= 0f)
            {
                var p = HeldPest;
                Release();
                p.EscapeFromGrab(transform.position + transform.forward * 0.8f);
                GameEventBus.Banner("IT WRIGGLED FREE!", SfUtil.PestColor(p.kind), 0.9f);
            }
        }
    }
}
