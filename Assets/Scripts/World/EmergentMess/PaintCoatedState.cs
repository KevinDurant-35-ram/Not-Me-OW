using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// A pest drenched in paint for 5s: it panics in erratic arcs leaving splatters and - the positive backfire -
    /// every UNFINISHED zone it brushes gets +8% Clean Progress for the Painter.
    /// </summary>
    public class PaintCoatedState : MonoBehaviour
    {
        public bool Coated => remaining > 0f;
        public Color PaintColor { get; private set; }
        public float Remaining => remaining;
        public int AssistsGiven { get; private set; }

        float remaining, splatTimer, assistTimer;
        PestBaseAI pest;
        Renderer[] rends;
        MaterialPropertyBlock mpb;
        readonly Dictionary<RenovationZone, float> lastAssist = new Dictionary<RenovationZone, float>();
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            pest = GetComponent<PestBaseAI>();
            mpb = new MaterialPropertyBlock();
        }

        public void Coat(Color c, float seconds)
        {
            if (pest != null && pest.isDecoy) { pest.Poof(); return; }
            bool fresh = !Coated;
            remaining = Mathf.Max(remaining, seconds);
            PaintColor = c;
            Tint(true);
            if (fresh)
            {
                JuiceVfxPool.Play(Vfx.PaintSplat, transform.position + Vector3.up * 0.2f, Quaternion.identity, c);
                AudioManager.Play(Sfx.PaintSplat, transform.position);
                if (pest != null) { AudioManager.Play(pest.kind == PestKind.Cat ? Sfx.CatYowl : pest.kind == PestKind.Bird ? Sfx.PigeonSquawk : Sfx.MouseSqueak, transform.position); pest.OnPainted(); }
            }
        }

        public void Clear()
        {
            remaining = 0f;
            Tint(false);
            lastAssist.Clear();
        }

        void Tint(bool on)
        {
            if (rends == null) rends = GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends)
            {
                if (r == null || r is ParticleSystemRenderer) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].name.Contains("__eye")) continue;
                    r.GetPropertyBlock(mpb, i);
                    if (on) mpb.SetColor(BaseColorId, PaintColor); else mpb.Clear();
                    r.SetPropertyBlock(mpb, i);
                }
            }
        }

        void Update()
        {
            if (remaining <= 0f) return;
            remaining -= Time.deltaTime;
            if (remaining <= 0f) { Clear(); return; }
            if (pest == null || !pest.IsActiveInWorld) return;

            splatTimer -= Time.deltaTime;
            if (splatTimer <= 0f)
            {
                splatTimer = 0.28f;
                EmergentMessSystem.Instance?.Splat(EmergentMessSystem.ProjectToFloor(transform.position), Vector3.up, PaintColor, Random.Range(0.18f, 0.32f));
            }

            assistTimer -= Time.deltaTime;
            if (assistTimer > 0f) return;
            assistTimer = 0.2f;
            var zones = RenovationZone.All;
            Vector3 pos = transform.position;
            for (int i = 0; i < zones.Count; i++)
            {
                var z = zones[i];
                if (z == null || z.IsFinished) continue;
                bool touching;
                if (z.IsFloor)
                {
                    var b = z.WorldBounds;
                    touching = pos.x > b.min.x && pos.x < b.max.x && pos.z > b.min.z && pos.z < b.max.z && Mathf.Abs(pos.y - b.max.y) < 0.65f;
                }
                else touching = z.DistanceTo(pos + Vector3.up * 0.2f) < 0.65f;
                if (!touching) continue;
                if (lastAssist.TryGetValue(z, out float t) && Time.time - t < 1.2f) continue;
                lastAssist[z] = Time.time;
                z.AddInstantProgress(MatchStateController.Balance.paintCoatAssist);
                AssistsGiven++;
                MatchStateController.Instance?.RecordPaintAssist();
                GameEventBus.Publish(new PaintAssistEvent { zone = z, pest = pest });
                EmergentMessSystem.Instance?.Splat(z.IsFloor ? new Vector3(pos.x, z.WorldBounds.max.y, pos.z) : pos + Vector3.up * 0.3f, z.Normal, PaintColor, 0.45f);
                JuiceVfxPool.Play(Vfx.PaintSplat, pos + Vector3.up * 0.3f, Quaternion.identity, PaintColor, 0.8f);
                GameEventBus.Banner("+8% PAINT ASSIST!", PaintColor, 0.75f);
            }
        }
    }
}
