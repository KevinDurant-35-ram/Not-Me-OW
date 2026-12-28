using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>Double-sash window. Open = Bird can fly in AND you can yeet pests out. Latch (0.35s) blocks the Bird,
    /// which pecks loudly for 5s before the latch pops.</summary>
    public class WindowLatch : MonoBehaviour, IInteractable, IRoundResettable
    {
        public RoomId room;
        public Transform sashL, sashR, latch;
        public Transform outsidePoint, insidePoint;
        public bool startsOpen = true;

        public bool IsOpen { get; private set; }
        public bool BeingPecked => Time.time - lastPeck < 0.3f;
        public static readonly List<WindowLatch> All = new List<WindowLatch>();

        float open01, peckAccum, lastPeck = -10f, peckSfxTimer;
        Vector3 basePos;

        void Awake()
        {
            if (sashL == null) sashL = SfUtil.FindDeep(transform, "Sash_L_Pivot");
            if (sashR == null) sashR = SfUtil.FindDeep(transform, "Sash_R_Pivot");
            if (latch == null) latch = SfUtil.FindDeep(transform, "Latch_Pivot");
            basePos = transform.localPosition;
            IsOpen = startsOpen;
            open01 = IsOpen ? 1f : 0f;
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void Start() { MatchStateController.Instance?.RegisterResettable(this); }

        public void ResetForRound(bool full) { IsOpen = startsOpen; peckAccum = 0f; open01 = IsOpen ? 1f : 0f; transform.localPosition = basePos; }

        public string GetPrompt(PainterToolSystem p) => IsOpen ? "[E] LATCH WINDOW" : "[E] OPEN WINDOW";
        public bool CanInteract(PainterToolSystem p) => true;
        public float HoldSeconds => IsOpen ? MatchStateController.Balance.windowLatchSeconds : 0f;

        public void Interact(PainterToolSystem p) => SetOpen(!IsOpen);

        public void SetOpen(bool open)
        {
            IsOpen = open;
            peckAccum = 0f;
            AudioManager.Play(Sfx.LatchClank, transform.position + Vector3.up * 0.75f);
        }

        /// <summary>Bird asks to pass. Returns true when it may fly through.</summary>
        public bool RequestPass(float dt)
        {
            if (IsOpen) return true;
            lastPeck = Time.time;
            peckAccum += dt;
            peckSfxTimer -= dt;
            if (peckSfxTimer <= 0f) { peckSfxTimer = 0.16f; AudioManager.Play(Sfx.Peck, transform.position + Vector3.up * 0.75f, 0.9f); }
            if (peckAccum >= MatchStateController.Balance.windowBlockSeconds)
            {
                SetOpen(true);
                GameEventBus.Banner("THE PIGEON PECKED THE LATCH OPEN!", SfUtil.PestColor(PestKind.Bird), 0.9f);
                JuiceVfxPool.Play(Vfx.Feathers, transform.position + Vector3.up * 0.75f);
                return true;
            }
            return false;
        }

        void Update()
        {
            open01 = Mathf.MoveTowards(open01, IsOpen ? 1f : 0f, Time.deltaTime * 4f);
            float e = Mathf.SmoothStep(0, 1, open01);
            if (sashL) sashL.localRotation = Quaternion.Euler(0, -75f * e, 0);
            if (sashR) sashR.localRotation = Quaternion.Euler(0, 75f * e, 0);
            if (latch) latch.localRotation = Quaternion.Euler(0, 0, 90f * Mathf.SmoothStep(0f, 1f, open01 * 3f));
            float knock = BeingPecked ? Mathf.Max(0f, peckSfxTimer / 0.16f) : 0f;
            transform.localPosition = basePos + transform.localRotation * Vector3.forward * (Mathf.Sin(knock * Mathf.PI * 2f) * knock * 0.012f);
        }
    }

}
