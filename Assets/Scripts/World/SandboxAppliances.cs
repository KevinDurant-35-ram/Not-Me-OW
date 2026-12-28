using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    public enum ApplianceKind { LaundryBasket, WashingMachine, Fridge, Closet, Chandelier }

    /// <summary>
    /// Base for every household appliance that can swallow ANY pest: [E]-stuff (0.45s) or a thrown trick-shot dunk.
    /// The appliance owns the live physical gag for the KO duration, then spits the pest back out.
    /// Concrete appliances: LaundryBasket, WashingMachine, RetroFridge, LinenCloset, ChandelierFan (one file each so scenes serialize).
    /// </summary>
    public abstract class SandboxAppliance : MonoBehaviour, IInteractable, IRoundResettable
    {
        public ApplianceKind kind;
        public Transform holdPoint;
        public float dunkRadius = 0.55f;

        public static readonly List<SandboxAppliance> All = new List<SandboxAppliance>();

        public PestBaseAI Occupant { get; protected set; }
        public float Remaining => timer;
        public float OccupiedTime => occupiedTime;
        public int TimesUsed { get; private set; }
        public Vector3 DunkPoint => holdPoint != null ? holdPoint.position : transform.position + Vector3.up * 0.5f;

        protected float timer, occupiedTime;

        public abstract string Verb { get; }
        public abstract DisposalMethod Method { get; }
        public abstract string Label(PestBaseAI p);
        public virtual float KoSeconds => MatchStateController.Balance.applianceKoSeconds;
        public virtual float ScaleFor(PestKind k) => k == PestKind.Cat ? 0.55f : k == PestKind.Bird ? 0.7f : 1f;

        protected virtual void Awake() { }
        protected virtual void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }
        protected virtual void Start() { MatchStateController.Instance?.RegisterResettable(this); }

        // ---- IInteractable: appliances only talk while you're holding a pest
        public string GetPrompt(PainterToolSystem p)
        {
            if (p == null || p.Grab == null || !p.Grab.Holding) return null;
            return Occupant == null ? "[E] " + Verb : "OCCUPIED!";
        }
        public bool CanInteract(PainterToolSystem p) => p != null && p.Grab != null && p.Grab.Holding && Occupant == null;
        public float HoldSeconds => 0f;
        public void Interact(PainterToolSystem p) => p.Grab.StuffInto(this);

        public bool CanAccept(PestBaseAI pest) => Occupant == null && pest != null && !pest.isDecoy;

        public void Accept(PestBaseAI pest, bool trickShot)
        {
            if (!CanAccept(pest)) return;
            Occupant = pest;
            timer = KoSeconds;
            occupiedTime = 0f;
            TimesUsed++;
            pest.EnterAppliance(this, holdPoint != null ? holdPoint : transform, ScaleFor(pest.kind));
            OnAccepted(pest);
            JuiceVfxPool.Play(Vfx.Pow, DunkPoint + Vector3.up * 0.35f, Quaternion.identity, new Color(1f, 0.85f, 0.3f), 1f);
            MatchStateController.Instance?.RecordDisposal(pest, Method, Label(pest), KoSeconds, trickShot);
        }

        protected virtual void Update()
        {
            if (Occupant != null)
            {
                timer -= Time.deltaTime;
                occupiedTime += Time.deltaTime;
                OnOccupiedTick(Time.deltaTime);
                if (timer <= 0f) Release();
            }
            else OnIdleTick(Time.deltaTime);
            TickInvite(Time.unscaledDeltaTime);
        }

        // ---- v7.5 "invite": while the Painter carries a pest, nearby FREE appliances breathe a soft mint glow
        /// <summary>0..1 how strongly this appliance is inviting a dunk right now (HUD / tests read it).</summary>
        public float Invite { get; private set; }
        public const float InviteRange = 9f;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        Renderer[] inviteRends;
        MaterialPropertyBlock inviteMpb;
        PestGrabSystem grabRef;
        bool inviteShown;

        void TickInvite(float dt)
        {
            var ms = MatchStateController.Instance;
            var painter = ms != null ? ms.painter : null;
            if (painter != null && grabRef == null) grabRef = painter.GetComponent<PestGrabSystem>();
            var grab = painter != null ? grabRef : null;
            bool want = Occupant == null && grab != null && grab.Holding && ms.IsLive
                        && (painter.transform.position - transform.position).sqrMagnitude < InviteRange * InviteRange;
            Invite = Mathf.MoveTowards(Invite, want ? 1f : 0f, dt * 3f);
            if (Invite <= 0f && !inviteShown) return;
            if (inviteRends == null)
            {
                // only parts that do not glow on their own (never fight the "__emit" bulbs / dials)
                var list = new List<Renderer>();
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer || r.sharedMaterial == null || !r.sharedMaterial.HasProperty(EmissionId)) continue;
                    Color e = r.sharedMaterial.GetColor(EmissionId);
                    if (e.maxColorComponent < 0.01f) list.Add(r);
                }
                inviteRends = list.ToArray();
                inviteMpb = new MaterialPropertyBlock();
            }
            float pulse = Invite * (0.16f + 0.1f * Mathf.Sin(Time.unscaledTime * 4.2f));
            Color glow = new Color(0.2f, 0.72f, 0.54f) * pulse;   // paint mint, gentle
            foreach (var r in inviteRends)
            {
                if (r == null) continue;
                r.GetPropertyBlock(inviteMpb);
                inviteMpb.SetColor(EmissionId, glow);
                r.SetPropertyBlock(inviteMpb);
            }
            inviteShown = Invite > 0f;
        }

        /// <summary>Not free before this many seconds have passed (the cats tutorial waits for the rescuer).</summary>
        public void KeepFor(float seconds) => timer = Mathf.Max(timer, seconds);

        public void Release()
        {
            var p = Occupant;
            Occupant = null;
            if (p != null) { OnReleased(p); p.Character?.OnLeftAppliance(kind); }   // v9: leaves offended, in costume
        }

        public void ResetForRound(bool full)
        {
            Occupant = null;
            timer = 0f;
            ResetVisuals();
        }

        protected abstract void OnAccepted(PestBaseAI p);
        protected abstract void OnOccupiedTick(float dt);
        protected abstract void OnReleased(PestBaseAI p);
        protected virtual void OnIdleTick(float dt) { }
        protected abstract void ResetVisuals();

        protected Vector3 FrontPoint(float dist, float height) => transform.position + transform.forward * dist + Vector3.up * height;
    }
}
