using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// The small stuff between the big strips: flakes in the colours of this very wallpaper and crumbs of this very plaster. They burst out with the tear, flutter down and lie on the floor for a moment.
    /// One particle system per storey, no objects made while playing.
    /// </summary>
    public class PaperBits : MonoBehaviour
    {
        static PaperBits inst;
        readonly ParticleSystem[] storey = new ParticleSystem[2]; Material mat; Mesh flake; readonly Dictionary<Texture, Color[]> prints = new Dictionary<Texture, Color[]>();

        /// <summary>Wreckage makes it once its walls are mapped: reading the colours of a print is slow, so it happens before the shift.</summary>
        public static void Make(GameObject on, List<Panel> all)
        {
            var shader = Resources.Load<Shader>("Cats/PaperBits"); if (shader == null) return;
            var b = inst = on.AddComponent<PaperBits>(); b.mat = new Material(shader) { name = "PaperBits" };
            b.flake = new Mesh { name = "Flake", vertices = new[] { new Vector3(-0.5f, -0.6f, 0.12f), new Vector3(0.45f, -0.5f, -0.05f), new Vector3(-0.35f, 0.05f, -0.1f), new Vector3(0.55f, 0.1f, 0.1f), new Vector3(-0.1f, 0.65f, 0.16f) }, triangles = new[] { 0, 2, 1, 1, 2, 3, 2, 4, 3 } }; b.flake.RecalculateNormals();
            for (int i = 0; i < 2; i++) b.storey[i] = b.Build(i == 0 ? 0.02f : 3.069f, i);
            foreach (var p in all) foreach (var q in p.pieces) b.Read(q.paper);
        }
        void OnDestroy() { if (inst == this) inst = null; if (mat != null) Destroy(mat); if (flake != null) Destroy(flake); }

        ParticleSystem Build(float floor, int i)
        {
            var go = new GameObject("PaperBits" + i) { layer = 2 }; go.transform.SetParent(transform, false); var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
            var ground = new GameObject("Ground").transform; ground.SetParent(go.transform, false); ground.position = Vector3.up * floor;
            var m = ps.main; m.playOnAwake = false; m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 420; m.gravityModifier = 0.5f; m.startRotation3D = true;
            var e = ps.emission; e.enabled = false; var sh = ps.shape; sh.enabled = false;
            var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.limit = 100f; drag.drag = 2.6f; drag.multiplyDragByParticleSize = false;                    // paper: fast out, then it floats
            var n = ps.noise; n.enabled = true; n.strength = 0.35f; n.frequency = 1.1f; n.quality = ParticleSystemNoiseQuality.Low;
            var spin = ps.rotationBySpeed; spin.enabled = true; spin.separateAxes = true; spin.range = new Vector2(0.15f, 2f);                                              // it tumbles only while it flies
            spin.x = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 11f)); spin.y = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 7f)); spin.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 5f));
            var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.04f, 1f), new Keyframe(0.88f, 1f), new Keyframe(1f, 0f)));
            var c = ps.collision; c.enabled = true; c.type = ParticleSystemCollisionType.Planes; c.AddPlane(ground); c.dampen = 0.75f; c.bounce = 0.08f; c.radiusScale = 0.2f;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = flake; r.sharedMaterial = mat; r.enableGPUInstancing = false; r.alignment = ParticleSystemRenderSpace.World; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play(); return ps;
        }

        /// <summary>The print shrunk to 8 x 8: sixty-four colours that really are on this wall.</summary>
        Color[] Read(Texture t)
        {
            if (t == null) return null; if (prints.TryGetValue(t, out var got)) return got;
            var rt = RenderTexture.GetTemporary(8, 8, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var was = RenderTexture.active; Graphics.Blit(t, rt); RenderTexture.active = rt;
            var small = new Texture2D(8, 8, TextureFormat.RGBA32, false); small.ReadPixels(new Rect(0, 0, 8, 8), 0, 0); small.Apply(); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt);
            var c = prints[t] = small.GetPixels(); Destroy(small); return c;
        }

        /// <summary>The colour this wallpaper has from across the room.</summary>
        public static Color Tone(Panel p, Vector3 at)
        {
            var one = new Color(0.92f, 0.86f, 0.74f); if (inst == null || p == null || p.pieces.Count == 0) return one; var m = p.On(at); var piece = p.pieces[0]; foreach (var q in p.pieces) if (q.rect.Contains(m)) { piece = q; break; }
            var print = piece.paper != null ? inst.Read(piece.paper) : null; if (print == null) return one; Color c = Color.clear; foreach (var x in print) c += x; c /= print.Length; c *= piece.tint; return new Color(Mathf.Clamp01(c.r * piece.grade.x), Mathf.Clamp01(c.g * piece.grade.y), Mathf.Clamp01(c.b * piece.grade.z));
        }

        /// <param name="wide">Spread along the surface, metres.</param>
        /// <param name="crumbs">Share of plaster among the paper, 0..1.</param>
        public static void Burst(Panel p, Vector3 at, Vector3 dir, int count, float power = 1f, float wide = 0.12f, float crumbs = 0.3f)
        {
            if (inst == null || p == null || p.pieces.Count == 0 || Playtest.Greybox) return;
            var m = p.On(at); var piece = p.pieces[0]; foreach (var q in p.pieces) if (q.rect.Contains(m)) { piece = q; break; }
            var print = inst.Read(piece.paper); if (print == null) return; var ps = inst.storey[p.zone.WorldBounds.min.y > 1f ? 1 : 0]; var look = HouseLook.Instance != null ? HouseLook.Instance.data.Of(p.zone.room) : null; Color lime = look != null ? look.rawHi : new Color(0.62f, 0.58f, 0.55f);
            for (int i = 0; i < count; i++)
            {
                bool crumb = Random.value < crumbs; Color c = crumb ? Color.Lerp(lime, Color.white, Random.Range(0.05f, 0.3f)) : print[Random.Range(0, print.Length)] * piece.tint; if (!crumb) c = new Color(c.r * piece.grade.x, c.g * piece.grade.y, c.b * piece.grade.z); c.a = crumb ? 0f : 1f;
                float size = crumb ? Random.Range(0.008f, 0.018f) : Random.Range(0.02f, 0.05f);
                var e = new ParticleSystem.EmitParams
                {
                    position = at + p.n * 0.03f + (p.u * Random.Range(-1f, 1f) + p.v * Random.Range(-1f, 1f)) * wide, velocity = (dir * Random.Range(0.6f, 1.5f) + Random.insideUnitSphere * 0.9f) * power * (crumb ? 1.25f : 1f),
                    startColor = c, startSize = size, startLifetime = Random.Range(2.2f, 4.2f), rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f))
                };
                ps.Emit(e, 1);
            }
        }
        public static void Clear() { if (inst != null) foreach (var s in inst.storey) { s.Clear(); s.Play(); } }
    }
}
