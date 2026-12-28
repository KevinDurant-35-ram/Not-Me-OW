using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    public enum SpotKind { Nail, Crack }

    /// <summary>
    /// Discrete renovation work point that gates a zone's first stage:
    ///  Nail  - a loose nail sticking out of the floorboards. Each hammer strike sinks it a step (tonk, chips, shake);
    ///          the last strike drives it home (THUNK). Pests can pry it back up.
    ///  Crack - a crack in the plaster. Hold LMB with the putty knife to smear a putty patch over it.
    /// Spots need no colliders: PainterToolSystem picks the spot nearest the aim point (aim assist).
    /// </summary>
    public class WorkSpot : MonoBehaviour
    {
        public SpotKind kind;
        public RenovationZone zone;
        public Transform nailVisual;
        public Renderer crackRenderer;
        public Transform puttyBlob;
        public Vector3 surfaceNormal = Vector3.up;

        public bool Done { get; private set; }
        public float Progress { get; private set; }
        public bool Workable => zone != null && !Done && !zone.StageADone;
        public int Strikes { get; private set; }
        public Vector3 WorkPoint => transform.position + surfaceNormal * (kind == SpotKind.Nail ? 0.03f : 0.02f);

        public static readonly List<WorkSpot> All = new List<WorkSpot>();

        float smearSfx, wobble, popAnim;
        Vector3 blobFull;
        MaterialPropertyBlock mpb;
        Renderer[] nailRends;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        GameBalanceConfig B => MatchStateController.Balance;

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            if (puttyBlob != null) { blobFull = puttyBlob.localScale; puttyBlob.localScale = Vector3.zero; }
            if (nailVisual != null) nailRends = nailVisual.GetComponentsInChildren<Renderer>(true);
        }

        void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
            zone?.RegisterSpot(this);
        }

        void OnDisable()
        {
            All.Remove(this);
            zone?.UnregisterSpot(this);
        }

        public void SetDone(bool done)
        {
            Done = done;
            Progress = done ? 1f : 0f;
            Strikes = 0;
            popAnim = 0f;
        }

        /// <summary>One hammer blow. Returns true if this blow drove the nail home.</summary>
        public bool Strike(Vector3 from)
        {
            if (kind != SpotKind.Nail || !Workable) return false;
            int hits = Mathf.Max(1, B.nailHits);
            Strikes++;
            Progress = Mathf.Min(1f, Progress + 1f / hits);
            wobble = 1f;
            AudioManager.Play(Sfx.HammerTonk, transform.position, 1f, 0.9f + Progress * 0.4f);
            JuiceVfxPool.Play(Vfx.WoodChips, transform.position + Vector3.up * 0.04f, Quaternion.LookRotation(Vector3.up), null, 0.6f);
            if (Progress >= 0.999f) { Complete(); return true; }
            return false;
        }

        /// <summary>Putty knife smear (hold). Returns true when the crack is fully patched.</summary>
        public bool Smear(float dt)
        {
            if (kind != SpotKind.Crack || !Workable) return false;
            Progress = Mathf.Min(1f, Progress + dt / Mathf.Max(0.05f, B.puttySeconds));
            smearSfx -= dt;
            if (smearSfx <= 0f) { smearSfx = 0.18f; AudioManager.Play(Sfx.PuttySmear, transform.position, 0.6f); }
            if (Progress >= 0.999f) { Complete(); return true; }
            return false;
        }

        void Complete()
        {
            Done = true;
            Progress = 1f;
            if (kind == SpotKind.Nail)
            {
                AudioManager.Play(Sfx.NailHome, transform.position, 1f);
                FeelDirector.Popup(transform.position + Vector3.up * 0.35f, "NAILED!", new Color(1f, 0.85f, 0.5f), 0.95f);
                FeelDirector.HitStop(0.035f);
                FeelDirector.Punch(new Vector2(-0.8f, 0f), 1.5f);
                JuiceVfxPool.Play(Vfx.Stars, transform.position + Vector3.up * 0.08f, Quaternion.identity, new Color(1f, 0.95f, 0.7f), 0.5f);
            }
            else
            {
                AudioManager.Play(Sfx.GlueSquelch, transform.position, 0.8f, 1.3f);
                FeelDirector.Popup(WorkPoint + surfaceNormal * 0.2f, "FILLED!", new Color(1f, 0.97f, 0.85f), 0.95f);
                JuiceVfxPool.Play(Vfx.PaintSplat, WorkPoint, Quaternion.LookRotation(surfaceNormal), new Color(1f, 0.98f, 0.9f), 0.4f);
            }
            zone?.OnSpotChanged();
        }

        /// <summary>A pest pried the nail back up / re-cracked the patch.</summary>
        public void Undo(PestKind by)
        {
            if (!Done) return;
            Done = false;
            Progress = 0f;
            popAnim = 1f;
            AudioManager.Play(kind == SpotKind.Nail ? Sfx.NailPop : Sfx.Scratch, transform.position, 0.9f);
            JuiceVfxPool.Play(Vfx.DustPuff, WorkPoint, Quaternion.identity, null, 0.5f);
            zone?.OnSpotChanged();
        }

        void Update()
        {
            if (mpb == null) mpb = new MaterialPropertyBlock(); // survives a hot reload mid-play
            // v6 simple work: nails / cracks are not part of the loop - keep them out of sight
            bool simple = RenovationZone.Simple;
            if (nailVisual != null && nailVisual.gameObject.activeSelf == simple) nailVisual.gameObject.SetActive(!simple);
            if (simple)
            {
                if (crackRenderer != null && crackRenderer.enabled) crackRenderer.enabled = false;
                if (puttyBlob != null) puttyBlob.localScale = Vector3.zero;
                return;
            }
            float dt = Time.deltaTime;
            wobble = Mathf.MoveTowards(wobble, 0f, dt * 5f);
            popAnim = Mathf.MoveTowards(popAnim, 0f, dt * 3f);
            bool attention = Workable && zone != null && !zone.StageADone;
            if (nailVisual != null)
            {
                float h = Mathf.Lerp(0.045f, 0.0015f, Progress) + popAnim * 0.05f;
                nailVisual.localPosition = new Vector3(0f, h, 0f);
                nailVisual.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 50f) * 8f * wobble + (Done ? 0f : 6f), 0f, Mathf.Cos(Time.time * 43f) * 6f * wobble);
                if (nailRends != null)
                {
                    float pulse = attention ? 0.25f + 0.25f * Mathf.Sin(Time.time * 6f) : 0f;
                    foreach (var r in nailRends)
                    {
                        if (r == null) continue;
                        r.GetPropertyBlock(mpb);
                        mpb.SetColor(EmissionId, new Color(1f, 0.75f, 0.25f) * pulse);
                        r.SetPropertyBlock(mpb);
                    }
                }
            }
            if (kind == SpotKind.Crack)
            {
                bool paintedOver = zone != null && zone.StageADone && zone.stageB > 0.05f;
                if (crackRenderer != null && crackRenderer.enabled != !paintedOver) crackRenderer.enabled = !paintedOver;
                if (puttyBlob != null)
                {
                    float k = paintedOver ? 0f : Mathf.SmoothStep(0f, 1f, Progress);
                    puttyBlob.localScale = blobFull * k;
                }
                if (crackRenderer != null && attention)
                {
                    crackRenderer.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", Color.Lerp(new Color(0.25f, 0.18f, 0.12f, 0.95f), new Color(0.7f, 0.35f, 0.15f, 0.95f), 0.5f + 0.5f * Mathf.Sin(Time.time * 6f)));
                    crackRenderer.SetPropertyBlock(mpb);
                }
            }
        }
    }
}
