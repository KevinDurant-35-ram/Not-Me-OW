using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Reusable mousetrap: 5.5s clamp-stun (Mouse becomes grabbable). Decoys trip it and vanish.
    /// Re-arming is reliable: aim-assisted by PainterToolSystem (tiny prop), and any mouse already standing on the trap
    /// is ignored until it has walked away, so a reset never instantly re-snaps on the mouse that was just released.
    /// </summary>
    public class Mousetrap : MonoBehaviour, IInteractable, IRoundResettable
    {
        public Transform snapBar;
        public bool Armed { get; private set; } = true;
        public int TimesReset { get; private set; }
        public static readonly List<Mousetrap> All = new List<Mousetrap>();
        const float SnapRadius = 0.26f, ClearRadius = 0.6f;
        float barAngle, armedAt = -10f;
        readonly List<PestBaseAI> ignored = new List<PestBaseAI>(4);

        void Awake() { if (snapBar == null) snapBar = SfUtil.FindDeep(transform, "SnapBar_Pivot"); }
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void Start() { MatchStateController.Instance?.RegisterResettable(this); }
        public void ResetForRound(bool full) { Armed = true; barAngle = 0f; armedAt = -10f; ignored.Clear(); TimesReset = 0; }

        public string GetPrompt(PainterToolSystem p) => Armed ? null : "[E] RESET TRAP";
        public bool CanInteract(PainterToolSystem p) => !Armed;
        public float HoldSeconds => 0f;
        public void Interact(PainterToolSystem p) => Rearm();

        public void Rearm()
        {
            if (Armed) return;
            Armed = true;
            armedAt = Time.time;
            TimesReset++;
            // anything standing on the trap right now gets a free pass until it walks off
            ignored.Clear();
            var ms = MatchStateController.Instance;
            if (ms != null)
                foreach (var p in ms.Pests)
                    if (p is MousePestAI && p.isActiveAndEnabled && Flat(p.transform.position) < ClearRadius) ignored.Add(p);
            AudioManager.Play(Sfx.LatchClank, transform.position, 0.7f, 1.4f);
            JuiceVfxPool.Play(Vfx.Sparks, transform.position + Vector3.up * 0.05f, Quaternion.LookRotation(Vector3.up), new Color(1f, 0.9f, 0.6f), 0.4f);
        }

        float Flat(Vector3 p) { Vector3 d = p - transform.position; d.y = 0f; return d.magnitude; }

        void Update()
        {
            barAngle = Mathf.MoveTowards(barAngle, Armed ? 0f : 180f, Time.deltaTime * 2400f);
            if (snapBar) snapBar.localRotation = Quaternion.Euler(barAngle, 0, 0);
            if (!Armed) return;
            for (int i = ignored.Count - 1; i >= 0; i--)
                if (ignored[i] == null || Flat(ignored[i].transform.position) > ClearRadius) ignored.RemoveAt(i);
            var ms = MatchStateController.Instance;
            if (ms == null || Time.time - armedAt < 0.25f) return;
            var pests = ms.Pests;
            for (int i = 0; i < pests.Count; i++)
            {
                var m = pests[i] as MousePestAI;
                if (m == null || !m.CanBeTrapped || ignored.Contains(m)) continue;
                if (Flat(m.transform.position) < SnapRadius) { Snap(m); break; }
            }
        }

        public void Snap(MousePestAI m)
        {
            Armed = false;
            AudioManager.Play(Sfx.TrapSnap, transform.position, 1f);
            JuiceVfxPool.Play(Vfx.DustPuff, transform.position + Vector3.up * 0.05f, Quaternion.identity, null, 0.6f);
            if (m.isDecoy) { m.Poof(); return; }
            m.transform.position = new Vector3(transform.position.x, m.transform.position.y, transform.position.z);
            m.Clamp(MatchStateController.Balance.mousetrapClampSeconds);
            GameEventBus.Banner("SNAP!", SfUtil.PestColor(PestKind.Mouse), 0.9f);
        }
    }
}
