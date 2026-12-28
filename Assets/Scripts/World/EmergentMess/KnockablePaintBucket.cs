using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>Dynamic paint bucket: knocked over by pests, varnish skids or bazooka kickback, it floods the floor with wet paint
    /// and drenches any pest nearby (PaintCoatedState).</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class KnockablePaintBucket : MonoBehaviour, IRoundResettable
    {
        public Color paintColor = new Color(0.5f, 0.88f, 0.75f);
        public Transform paintSurface;
        public static readonly List<KnockablePaintBucket> All = new List<KnockablePaintBucket>();

        public bool Spilled { get; private set; }
        public Vector3 SpillPoint { get; private set; }
        public bool Knocked { get; private set; }
        Rigidbody rb;
        Vector3 startPos;
        Quaternion startRot;
        float knockedAt;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.mass = 2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            if (paintSurface == null) paintSurface = SfUtil.FindDeep(transform, "Paint_Surface");
            startPos = transform.position;
            startRot = transform.rotation;
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void Start() { MatchStateController.Instance?.RegisterResettable(this); }

        public void ResetForRound(bool full)
        {
            rb.isKinematic = true;
            transform.SetPositionAndRotation(startPos, startRot);
            Spilled = Knocked = false;
            if (paintSurface) paintSurface.gameObject.SetActive(true);
        }

        public void Knock(Vector3 impulse)
        {
            if (Spilled) return;
            if (!Knocked) { Knocked = true; knockedAt = Time.time; AudioManager.Play(Sfx.Thud, transform.position, 0.9f, 1.2f); }
            rb.isKinematic = false;
            rb.AddForce(impulse + Vector3.up * 1.2f, ForceMode.Impulse);
            rb.AddTorque(Vector3.Cross(Vector3.up, impulse.normalized) * 3f + Random.insideUnitSphere, ForceMode.Impulse);
        }

        void Update()
        {
            if (!Knocked || Spilled) return;
            if (Vector3.Angle(transform.up, Vector3.up) > 55f) Spill();
            else if (Time.time - knockedAt > 2.5f && rb.linearVelocity.sqrMagnitude < 0.01f) { Knocked = false; rb.isKinematic = true; }
        }

        public void Spill()
        {
            if (Spilled) return;
            Vector3 at = transform.position + transform.up * 0.35f;
            SpillAt(EmergentMessSystem.ProjectToFloor(at));
        }

        public void SpillAt(Vector3 at)
        {
            if (Spilled) return;
            Spilled = true;
            SpillPoint = at;
            if (paintSurface) paintSurface.gameObject.SetActive(false);
            EmergentMessSystem.Instance?.SpawnPaintPuddle(at, paintColor, 0.85f);
            JuiceVfxPool.Play(Vfx.BigSplat, at + Vector3.up * 0.1f, Quaternion.identity, paintColor, 0.7f);
            AudioManager.Play(Sfx.PaintSplat, at, 1f);
            var ms = MatchStateController.Instance;
            if (ms != null)
                foreach (var p in ms.Pests)
                    if (p != null && p.IsActiveInWorld && Vector3.Distance(p.transform.position, at) < 1.4f && p.Coat != null)
                        p.Coat.Coat(paintColor, MatchStateController.Balance.paintCoatSeconds);
            GameEventBus.Banner("PAINT SPILL!", paintColor, 0.85f);
        }
    }
}
