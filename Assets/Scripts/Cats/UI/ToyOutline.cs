using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Cream 3 px outline on the object a paw can use right now (both players share it).</summary>
    public class ToyOutline : MonoBehaviour
    {
        static readonly int Width = Shader.PropertyToID("_OutlineWidth"), Col = Shader.PropertyToID("_OutlineColor"), Mix = Shader.PropertyToID("_OutlineTintMix"), Ao = Shader.PropertyToID("_VertexAO");
        readonly Dictionary<GameObject, Renderer[]> cache = new Dictionary<GameObject, Renderer[]>();
        readonly HashSet<GameObject> lit = new HashSet<GameObject>(), want = new HashSet<GameObject>(), glowing = new HashSet<GameObject>();
        readonly List<GameObject> drop = new List<GameObject>();
        MaterialPropertyBlock mpb;

        void Awake() => mpb = new MaterialPropertyBlock();

        void LateUpdate()
        {
            var r = CatsRound.Instance; if (r == null) return;
            want.Clear();
            if (r.Phase == CatsPhase.Playing) foreach (var g in Coach.CatsCoach.Highlight) if (g != null) want.Add(g);
            if (r.Phase == CatsPhase.Playing)
                foreach (var c in r.cats)
                {
                    if (!c.Free) continue;
                    if (c.Paw.Current == CatPaw.Offer.Toy && c.Paw.Toy != null) want.Add(c.Paw.Toy.gameObject);
                    else if (c.Paw.Current == CatPaw.Offer.Rescue && c.Paw.Jail != null) want.Add(c.Paw.Jail.gameObject);
                }
            foreach (var g in want) if (lit.Add(g)) Set(g, true);
            drop.Clear();
            foreach (var g in lit) if (!want.Contains(g)) drop.Add(g);
            foreach (var g in drop) { lit.Remove(g); Set(g, false); }
            // what a hint points at breathes in amber; a toy that is merely in reach keeps the calm cream line
            foreach (var g in lit) if (Coach.CatsCoach.Highlight.Contains(g)) { glowing.Add(g); Set(g, true, 0.5f + 0.5f * Mathf.Sin(Time.time * 5.5f)); }
                               else if (glowing.Remove(g)) Set(g, true);
        }

        void Set(GameObject g, bool on, float pulse = -1f)
        {
            if (g == null) return;
            if (!cache.TryGetValue(g, out var rs)) cache[g] = rs = g.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var r in rs)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                if (on) { mpb.SetFloat(Width, pulse < 0f ? 2.8f : Mathf.Lerp(3.2f, 6.5f, pulse)); mpb.SetColor(Col, pulse < 0f ? CatsUi.Cream : Color.Lerp(CatsUi.Amber, Color.white, pulse * 0.6f)); mpb.SetFloat(Mix, 0f); }
                else mpb.Clear();
                r.SetPropertyBlock(mpb);
            }
        }
    }
}
