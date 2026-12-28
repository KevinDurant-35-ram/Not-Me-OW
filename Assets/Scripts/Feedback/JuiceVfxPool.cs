using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    public enum Vfx
    {
        PaintSplat, BigSplat, GlueSplash, SoapBubbles, Feathers, Fur, Steam, Sparks, Stars, DustPuff, FrostMist,
        WaterGeyser, SprayMist, VacuumSwirl, Confetti, Shockwave, VeggieBubbles, Smoke, Pow,
        WoodChips, Suds, SoundWave, NetBurst, LaserSpark, Dizzy
    }

    /// <summary>
    /// Ring-buffer pooled, multi-layer particle effects built in code at boot from the procedural VfxAtlas
    /// (blobs + droplets + mist, tumbling feathers, wobbling bubbles, twinkles, comic POW bursts, flat shock rings...).
    /// Zero Instantiate/Destroy during play => zero GC spikes during the 3-pest climax.
    /// </summary>
    public class JuiceVfxPool : MonoBehaviour
    {
        public static JuiceVfxPool Instance { get; private set; }
        public Material alphaMaterial;
        public Material additiveMaterial;
        public int instancesPerEffect = 6;

        class Fx { public ParticleSystem root; public ParticleSystem[] tint; public ParticleSystem[] looped; }

        readonly Dictionary<Vfx, Fx[]> pools = new Dictionary<Vfx, Fx[]>();
        readonly Dictionary<Vfx, int> cursor = new Dictionary<Vfx, int>();
        readonly List<ParticleSystem> tmpTint = new List<ParticleSystem>(4);
        readonly List<ParticleSystem> tmpLoop = new List<ParticleSystem>(4);
        static Texture2D softDot;

        void Awake()
        {
            Instance = this;
            if (alphaMaterial == null) alphaMaterial = VfxAtlas.MakeMaterial(false);
            if (additiveMaterial == null) additiveMaterial = VfxAtlas.MakeMaterial(true);
            foreach (Vfx v in System.Enum.GetValues(typeof(Vfx)))
            {
                int n = v == Vfx.PaintSplat || v == Vfx.DustPuff || v == Vfx.Stars ? instancesPerEffect * 2 : instancesPerEffect;
                var arr = new Fx[n];
                for (int i = 0; i < n; i++) arr[i] = Build(v, i);
                pools[v] = arr;
                cursor[v] = 0;
            }
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Kept for legacy callers (decals): a soft round dot.</summary>
        public static Texture2D SoftDot()
        {
            if (softDot != null) return softDot;
            const int S = 64;
            softDot = new Texture2D(S, S, TextureFormat.RGBA32, false) { name = "SoftDot", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f)) / (S / 2f);
                    softDot.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1f - Mathf.SmoothStep(0.55f, 1f, d))));
                }
            softDot.Apply();
            return softDot;
        }

        public static ParticleSystem Play(Vfx v, Vector3 pos, Quaternion rot = default, Color? color = null, float scale = 1f, float duration = 0f)
        {
            var inst = Instance;
            if (inst == null || Playtest.Greybox || !inst.pools.TryGetValue(v, out var arr)) return null;   // D3: no comic VFX
            int c = inst.cursor[v];
            inst.cursor[v] = (c + 1) % arr.Length;
            var fx = arr[c];
            var ps = fx.root;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.transform.SetPositionAndRotation(pos, rot == default ? Quaternion.identity : rot);
            ps.transform.localScale = Vector3.one * scale;
            foreach (var t in fx.tint)
            {
                var main = t.main;
                main.startColor = color.HasValue ? new ParticleSystem.MinMaxGradient(color.Value) : DefaultColor(v);
            }
            float d = duration > 0f ? duration : DefaultDuration(v);
            foreach (var l in fx.looped) { var m = l.main; m.duration = d; }
            ps.Play(true);
            return ps;
        }

        static float DefaultDuration(Vfx v) => v == Vfx.SoapBubbles || v == Vfx.Steam || v == Vfx.FrostMist || v == Vfx.VeggieBubbles || v == Vfx.VacuumSwirl || v == Vfx.Dizzy ? 1.2f : 0.3f;

        static ParticleSystem.MinMaxGradient DefaultColor(Vfx v)
        {
            switch (v)
            {
                case Vfx.PaintSplat: case Vfx.BigSplat: return new Color(0.36f, 0.72f, 0.62f);
                case Vfx.GlueSplash: return new Color(1f, 0.96f, 0.8f);
                case Vfx.SoapBubbles: return new ParticleSystem.MinMaxGradient(new Color(0.8f, 0.95f, 1f, 0.9f), new Color(1f, 0.85f, 1f, 0.9f));
                case Vfx.Feathers: return new ParticleSystem.MinMaxGradient(new Color(0.96f, 0.97f, 1f), new Color(0.3f, 0.48f, 1f));
                case Vfx.Fur: return new Color(0.96f, 0.6f, 0.22f);
                case Vfx.Steam: return new Color(1f, 1f, 1f, 0.6f);
                case Vfx.Sparks: return new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.45f), new Color(1f, 0.55f, 0.12f));
                case Vfx.Stars: return new Color(1f, 0.88f, 0.3f);
                case Vfx.DustPuff: return new Color(0.74f, 0.69f, 0.70f, 0.62f);
                case Vfx.FrostMist: return new Color(0.82f, 0.95f, 1f, 0.75f);
                case Vfx.WaterGeyser: case Vfx.SprayMist: return new Color(0.62f, 0.87f, 1f, 0.85f);
                case Vfx.VacuumSwirl: return new Color(0.9f, 0.92f, 1f, 0.7f);
                case Vfx.Confetti: return Color.white;
                case Vfx.Shockwave: return new Color(1f, 0.92f, 0.78f, 0.55f);
                case Vfx.VeggieBubbles: return new Color(1f, 0.62f, 0.25f, 0.9f);
                case Vfx.Smoke: return new Color(0.50f, 0.48f, 0.58f, 0.72f);
                case Vfx.Pow: return new Color(1f, 0.85f, 0.3f);
                case Vfx.Suds: return new Color(0.92f, 0.97f, 1f, 0.9f);
                case Vfx.SoundWave: return new Color(1f, 0.95f, 0.7f, 0.9f);
                case Vfx.NetBurst: return new Color(1f, 0.9f, 0.55f);
                case Vfx.LaserSpark: return new Color(1f, 0.2f, 0.15f);
                case Vfx.Dizzy: return new Color(1f, 0.9f, 0.35f);
            }
            return Color.white;
        }

        // ======================================================================== builder helpers
        ParticleSystem Sys(GameObject go, bool additive, int f0, int f1)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = additive ? additiveMaterial : alphaMaterial;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = additive ? -10f : 0f;
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 160;
            main.duration = 0.3f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var em = ps.emission; em.rateOverTime = 0f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.1f;
            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.mode = ParticleSystemAnimationMode.Grid;
            tsa.numTilesX = VfxAtlas.Tiles; tsa.numTilesY = VfxAtlas.Tiles;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            // startFrame is NORMALIZED over the whole sheet (0..1), not a frame index
            float n = VfxAtlas.Tiles * VfxAtlas.Tiles;
            tsa.startFrame = new ParticleSystem.MinMaxCurve((f0 + 0.02f) / n, (f1 + 0.98f) / n);
            tsa.cycleCount = 1;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(0.75f);
            return ps;
        }

        static Gradient Fade(float holdUntil, float startAlpha = 1f)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(startAlpha, 0f), new GradientAlphaKey(1f, Mathf.Min(0.15f, holdUntil)), new GradientAlphaKey(0.9f, holdUntil), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        static void Burst(ParticleSystem ps, int n, float delay = 0f) { var em = ps.emission; em.SetBursts(new[] { new ParticleSystem.Burst(delay, (short)n) }); }
        static void Rate(ParticleSystem ps, float r) { var em = ps.emission; em.rateOverTime = r; }
        static void Life(ParticleSystem ps, float a, float b) { var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(a, b); }
        static void Speed(ParticleSystem ps, float a, float b) { var m = ps.main; m.startSpeed = new ParticleSystem.MinMaxCurve(a, b); }
        static void SizeR(ParticleSystem ps, float a, float b) { var m = ps.main; m.startSize = new ParticleSystem.MinMaxCurve(a, b); }
        static void Grav(ParticleSystem ps, float g) { var m = ps.main; m.gravityModifier = g; }
        static void Shape(ParticleSystem ps, ParticleSystemShapeType t, float radius, float angle = 25f)
        { var s = ps.shape; s.shapeType = t; s.radius = radius; s.angle = angle; }
        static void Grow(ParticleSystem ps, float from, float to, bool easeOut = true)
        {
            var s = ps.sizeOverLifetime; s.enabled = true;
            var c = easeOut ? new AnimationCurve(new Keyframe(0, from, 0, (to - from) * 2.5f), new Keyframe(1, to, 0, 0)) : AnimationCurve.Linear(0, from, 1, to);
            s.size = new ParticleSystem.MinMaxCurve(1f, c);
        }
        static void PopIn(ParticleSystem ps) { var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.2f), new Keyframe(0.15f, 1.15f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0.85f))); }
        static void Spin(ParticleSystem ps, float degPerSec) { var r = ps.rotationOverLifetime; r.enabled = true; r.z = new ParticleSystem.MinMaxCurve(-degPerSec * Mathf.Deg2Rad, degPerSec * Mathf.Deg2Rad); }
        static void Noise(ParticleSystem ps, float strength, float freq) { var n = ps.noise; n.enabled = true; n.strength = strength; n.frequency = freq; n.scrollSpeed = 0.5f; n.quality = ParticleSystemNoiseQuality.Low; }
        static void Drag(ParticleSystem ps, float d) { var l = ps.limitVelocityOverLifetime; l.enabled = true; l.drag = d; l.multiplyDragByParticleSize = false; l.limit = 100f; }
        static void Stretch(ParticleSystem ps, float velScale, float lengthScale = 1f) { var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = velScale; r.lengthScale = lengthScale; }
        static void Flat(ParticleSystem ps) { ps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard; }
        static void Fixed(ParticleSystem ps, ParticleSystem.MinMaxGradient c) { var m = ps.main; m.startColor = c; }
        static void Orbit(ParticleSystem ps, float y, float radial = 0f)
        {
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local;
            v.orbitalX = 0f; v.orbitalY = y; v.orbitalZ = 0f; v.radial = radial;
            v.x = 0f; v.y = 0f; v.z = 0f;
        }
        static ParticleSystem.MinMaxGradient RandomOf(params Color[] cols)
        {
            var g = new Gradient();
            var ck = new GradientColorKey[cols.Length];
            for (int i = 0; i < cols.Length; i++) ck[i] = new GradientColorKey(cols[i], cols.Length == 1 ? 0f : i / (float)(cols.Length - 1));
            g.SetKeys(ck, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            g.mode = GradientMode.Fixed;
            return new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
        }

        // ======================================================================== effects
        Fx Build(Vfx v, int index)
        {
            var rootGo = new GameObject("VFX_" + v + "_" + index);
            rootGo.transform.SetParent(transform, false);
            tmpTint.Clear(); tmpLoop.Clear();
            ParticleSystem root = null;
            ParticleSystem L(string n, bool add, int f0, int f1, bool tint)
            {
                GameObject go = rootGo;
                if (root != null) { go = new GameObject(n); go.transform.SetParent(rootGo.transform, false); }
                var ps = Sys(go, add, f0, f1);
                if (root == null) root = ps; // root layer lives on the root object so ps.Play(true) drives every layer
                if (tint) tmpTint.Add(ps);
                return ps;
            }

            Color white = Color.white;
            switch (v)
            {
                case Vfx.PaintSplat:
                {
                    var a = L("Blobs", false, VfxAtlas.Blob, VfxAtlas.Blob, true);
                    Burst(a, 12); Life(a, 0.35f, 0.7f); Speed(a, 1.5f, 3.8f); SizeR(a, 0.07f, 0.17f); Grav(a, 1.7f); Shape(a, ParticleSystemShapeType.Hemisphere, 0.06f); Spin(a, 200f); PopIn(a);
                    var b = L("Drops", false, VfxAtlas.Dot, VfxAtlas.Dot, true);
                    Burst(b, 10); Life(b, 0.3f, 0.55f); Speed(b, 2.5f, 5.5f); SizeR(b, 0.035f, 0.06f); Grav(b, 2.2f); Shape(b, ParticleSystemShapeType.Hemisphere, 0.05f); Stretch(b, 0.07f);
                    var c = L("Mist", false, VfxAtlas.Puff, VfxAtlas.Puff, true);
                    Burst(c, 3); Life(c, 0.25f, 0.4f); Speed(c, 0.2f, 0.6f); SizeR(c, 0.18f, 0.3f); Grow(c, 0.6f, 1.4f); var cm = c.colorOverLifetime; cm.color = Fade(0.2f, 0.6f);
                    break;
                }
                case Vfx.BigSplat:
                {
                    var a = L("Blobs", false, VfxAtlas.Blob, VfxAtlas.Blob, true);
                    Burst(a, 34); Life(a, 0.5f, 1f); Speed(a, 3f, 8f); SizeR(a, 0.12f, 0.32f); Grav(a, 1.9f); Shape(a, ParticleSystemShapeType.Sphere, 0.25f); Spin(a, 260f); PopIn(a);
                    var b = L("Drops", false, VfxAtlas.Dot, VfxAtlas.Dot, true);
                    Burst(b, 26); Life(b, 0.4f, 0.8f); Speed(b, 5f, 10f); SizeR(b, 0.04f, 0.08f); Grav(b, 2.2f); Stretch(b, 0.06f);
                    var c = L("Pow", false, VfxAtlas.Burst, VfxAtlas.Burst, true);
                    Burst(c, 1); Life(c, 0.22f, 0.22f); Speed(c, 0f, 0f); SizeR(c, 1.3f, 1.3f); PopIn(c); var cr = c.main; cr.startRotation = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
                    var d = L("Ring", false, VfxAtlas.Ring, VfxAtlas.Ring, true);
                    Burst(d, 1); Life(d, 0.35f, 0.35f); Speed(d, 0f, 0f); SizeR(d, 0.4f, 0.4f); Grow(d, 0.3f, 7f); Flat(d);
                    break;
                }
                case Vfx.GlueSplash:
                {
                    var a = L("Globs", false, VfxAtlas.Blob, VfxAtlas.Blob, true);
                    Burst(a, 14); Life(a, 0.5f, 0.8f); Speed(a, 1f, 2.4f); SizeR(a, 0.09f, 0.2f); Grav(a, 2.2f); Shape(a, ParticleSystemShapeType.Hemisphere, 0.08f); Spin(a, 90f); PopIn(a);
                    var b = L("Strings", false, VfxAtlas.Droplet, VfxAtlas.Droplet, true);
                    Burst(b, 8); Life(b, 0.4f, 0.6f); Speed(b, 1.5f, 3f); SizeR(b, 0.05f, 0.09f); Grav(b, 2.5f); Stretch(b, 0.12f);
                    break;
                }
                case Vfx.SoapBubbles:
                {
                    var a = L("Bubbles", false, VfxAtlas.Bubble, VfxAtlas.Bubble, true);
                    Rate(a, 16f); Life(a, 1.1f, 2.2f); Speed(a, 0.1f, 0.5f); SizeR(a, 0.05f, 0.17f); Grav(a, -0.06f); Shape(a, ParticleSystemShapeType.Sphere, 0.25f); Noise(a, 0.35f, 0.8f); PopIn(a);
                    var b = L("Glints", true, VfxAtlas.Twinkle, VfxAtlas.Twinkle, false);
                    Rate(b, 5f); Life(b, 0.4f, 0.7f); Speed(b, 0.1f, 0.3f); SizeR(b, 0.05f, 0.1f); Shape(b, ParticleSystemShapeType.Sphere, 0.3f); PopIn(b); Fixed(b, white);
                    tmpLoop.Add(a); tmpLoop.Add(b);
                    break;
                }
                case Vfx.Feathers:
                {
                    var a = L("Feathers", false, VfxAtlas.Feather, VfxAtlas.Feather, true);
                    Burst(a, 16); Life(a, 1f, 1.9f); Speed(a, 1f, 3.2f); SizeR(a, 0.07f, 0.14f); Grav(a, 0.22f); Spin(a, 260f); Noise(a, 0.7f, 1.2f); Drag(a, 2.2f);
                    var b = L("Puff", false, VfxAtlas.Puff, VfxAtlas.Puff, false);
                    Burst(b, 4); Life(b, 0.3f, 0.5f); Speed(b, 0.4f, 1f); SizeR(b, 0.15f, 0.28f); Grow(b, 0.6f, 1.3f); Fixed(b, new Color(1f, 1f, 1f, 0.7f));
                    break;
                }
                case Vfx.Fur:
                {
                    var a = L("Tufts", false, VfxAtlas.Wisp, VfxAtlas.Wisp, true);
                    Burst(a, 14); Life(a, 0.7f, 1.3f); Speed(a, 1f, 2.6f); SizeR(a, 0.06f, 0.12f); Grav(a, 0.3f); Spin(a, 200f); Noise(a, 0.5f, 1.4f); Drag(a, 2f);
                    var b = L("Pow", false, VfxAtlas.Burst, VfxAtlas.Burst, false);
                    Burst(b, 1); Life(b, 0.18f, 0.18f); Speed(b, 0f, 0f); SizeR(b, 0.6f, 0.6f); PopIn(b); Fixed(b, new Color(1f, 0.95f, 0.8f));
                    break;
                }
                case Vfx.Steam:
                {
                    var a = L("Puffs", false, VfxAtlas.Puff, VfxAtlas.Puff, true);
                    Rate(a, 16f); Life(a, 0.9f, 1.5f); Speed(a, 0.5f, 1.3f); SizeR(a, 0.14f, 0.26f); Grav(a, -0.12f); Shape(a, ParticleSystemShapeType.Cone, 0.08f, 14f);
                    Grow(a, 0.6f, 2.2f); Spin(a, 40f); Noise(a, 0.25f, 0.7f); var am = a.colorOverLifetime; am.color = Fade(0.4f, 0.0f);
                    tmpLoop.Add(a);
                    break;
                }
                case Vfx.Sparks:
                {
                    var a = L("Sparks", true, VfxAtlas.Dot, VfxAtlas.Dot, true);
                    Burst(a, 22); Life(a, 0.2f, 0.5f); Speed(a, 2.5f, 6.5f); SizeR(a, 0.03f, 0.06f); Grav(a, 1.6f); Shape(a, ParticleSystemShapeType.Cone, 0.02f, 40f); Stretch(a, 0.05f, 1.5f);
                    var b = L("Flash", true, VfxAtlas.Dot, VfxAtlas.Dot, false);
                    Burst(b, 1); Life(b, 0.08f, 0.1f); Speed(b, 0f, 0f); SizeR(b, 0.45f, 0.45f); Fixed(b, new Color(1f, 0.85f, 0.5f));
                    var c = L("Twinkle", true, VfxAtlas.Twinkle, VfxAtlas.Twinkle, false);
                    Burst(c, 3); Life(c, 0.15f, 0.25f); Speed(c, 0.5f, 1.5f); SizeR(c, 0.1f, 0.16f); PopIn(c); Fixed(c, new Color(1f, 0.95f, 0.7f));
                    break;
                }
                case Vfx.Stars:
                {
                    var a = L("Stars", true, VfxAtlas.Star, VfxAtlas.Star, true);
                    Burst(a, 7); Life(a, 0.55f, 0.85f); Speed(a, 0.6f, 1.4f); SizeR(a, 0.06f, 0.11f); Shape(a, ParticleSystemShapeType.Circle, 0.12f); Spin(a, 360f); PopIn(a); Orbit(a, 3f);
                    var b = L("Twinkles", true, VfxAtlas.Twinkle, VfxAtlas.Twinkle, false);
                    Burst(b, 5); Life(b, 0.25f, 0.45f); Speed(b, 0.3f, 0.9f); SizeR(b, 0.05f, 0.1f); PopIn(b); Fixed(b, white);
                    break;
                }
                case Vfx.DustPuff:
                {
                    var a = L("Puffs", false, VfxAtlas.Puff, VfxAtlas.Puff, true);
                    Burst(a, 9); Life(a, 0.45f, 0.85f); Speed(a, 0.6f, 1.5f); SizeR(a, 0.1f, 0.22f); Shape(a, ParticleSystemShapeType.Circle, 0.08f); Grow(a, 0.5f, 1.8f); Drag(a, 4f); Spin(a, 60f);
                    var sh = a.shape; sh.rotation = new Vector3(90f, 0f, 0f);
                    var b = L("Grit", false, VfxAtlas.Chunk, VfxAtlas.Chunk, true);
                    Burst(b, 6); Life(b, 0.3f, 0.5f); Speed(b, 1f, 2.2f); SizeR(b, 0.015f, 0.03f); Grav(b, 2f); Shape(b, ParticleSystemShapeType.Hemisphere, 0.05f);
                    break;
                }
                case Vfx.FrostMist:
                {
                    var a = L("Mist", false, VfxAtlas.Puff, VfxAtlas.Puff, true);
                    Rate(a, 10f); Life(a, 1f, 1.6f); Speed(a, 0.1f, 0.4f); SizeR(a, 0.2f, 0.42f); Grav(a, 0.06f); Shape(a, ParticleSystemShapeType.Sphere, 0.3f); Grow(a, 0.7f, 1.6f); Noise(a, 0.2f, 0.6f);
                    var b = L("Flakes", false, VfxAtlas.Snowflake, VfxAtlas.Snowflake, false);
                    Rate(b, 7f); Life(b, 0.8f, 1.4f); Speed(b, 0.2f, 0.6f); SizeR(b, 0.04f, 0.08f); Grav(b, 0.08f); Spin(b, 90f); Shape(b, ParticleSystemShapeType.Sphere, 0.35f); Fixed(b, new Color(0.9f, 0.98f, 1f));
                    var c = L("Sparkle", true, VfxAtlas.Twinkle, VfxAtlas.Twinkle, false);
                    Rate(c, 4f); Life(c, 0.3f, 0.5f); SizeR(c, 0.05f, 0.09f); Shape(c, ParticleSystemShapeType.Sphere, 0.35f); PopIn(c); Fixed(c, new Color(0.8f, 0.95f, 1f));
                    tmpLoop.Add(a); tmpLoop.Add(b); tmpLoop.Add(c);
                    break;
                }
                case Vfx.WaterGeyser:
                {
                    var a = L("Jet", false, VfxAtlas.Dot, VfxAtlas.Dot, true);
                    Burst(a, 46); Life(a, 0.6f, 1.1f); Speed(a, 4f, 7.5f); SizeR(a, 0.05f, 0.11f); Grav(a, 1.4f); Shape(a, ParticleSystemShapeType.Cone, 0.07f, 11f); Stretch(a, 0.05f);
                    var b = L("Crown", false, VfxAtlas.Crown, VfxAtlas.Crown, true);
                    Burst(b, 2); Life(b, 0.3f, 0.4f); Speed(b, 0f, 0f); SizeR(b, 0.45f, 0.6f); PopIn(b); var bm = b.main; bm.startRotation = 0f;
                    var c = L("Mist", false, VfxAtlas.Puff, VfxAtlas.Puff, false);
                    Burst(c, 6); Life(c, 0.5f, 0.9f); Speed(c, 0.6f, 1.6f); SizeR(c, 0.15f, 0.3f); Grow(c, 0.6f, 1.6f); Fixed(c, new Color(0.85f, 0.95f, 1f, 0.6f));
                    break;
                }
                case Vfx.SprayMist:
                {
                    var a = L("Droplets", false, VfxAtlas.Dot, VfxAtlas.Dot, true);
                    Burst(a, 28); Life(a, 0.22f, 0.42f); Speed(a, 5f, 8.5f); SizeR(a, 0.02f, 0.05f); Grav(a, 0.4f); Shape(a, ParticleSystemShapeType.Cone, 0.01f, 9f); Stretch(a, 0.04f);
                    var b = L("Mist", false, VfxAtlas.Puff, VfxAtlas.Puff, true);
                    Burst(b, 7); Life(b, 0.3f, 0.55f); Speed(b, 2.5f, 5f); SizeR(b, 0.08f, 0.16f); Shape(b, ParticleSystemShapeType.Cone, 0.01f, 12f); Grow(b, 0.5f, 2.2f); Drag(b, 5f);
                    var bm = b.colorOverLifetime; bm.color = Fade(0.2f, 0.7f);
                    break;
                }
                case Vfx.VacuumSwirl:
                {
                    var a = L("Swirl", false, VfxAtlas.Swirl, VfxAtlas.Swirl, true);
                    Rate(a, 14f); Life(a, 0.3f, 0.45f); Speed(a, -3f, -2f); SizeR(a, 0.25f, 0.45f); Shape(a, ParticleSystemShapeType.Cone, 0.4f, 25f); Spin(a, 720f); Grow(a, 1.2f, 0.3f, false);
                    var b = L("Dust", false, VfxAtlas.Dot, VfxAtlas.Dot, true);
                    Rate(b, 40f); Life(b, 0.25f, 0.4f); Speed(b, -6f, -3.5f); SizeR(b, 0.02f, 0.05f); Shape(b, ParticleSystemShapeType.Cone, 0.6f, 30f); Stretch(b, 0.04f);
                    tmpLoop.Add(a); tmpLoop.Add(b);
                    break;
                }
                case Vfx.Confetti:
                {
                    var a = L("Confetti", false, VfxAtlas.Confetti, VfxAtlas.Confetti, false);
                    Burst(a, 30); Life(a, 0.8f, 1.35f); Speed(a, 2f, 4.6f); SizeR(a, 0.035f, 0.07f); Grav(a, 0.7f); Shape(a, ParticleSystemShapeType.Hemisphere, 0.1f); Spin(a, 720f); Drag(a, 2.5f); Noise(a, 0.4f, 1.5f);
                    Fixed(a, RandomOf(new Color(0.93f, 0.88f, 0.76f), new Color(0.27f, 0.45f, 0.46f), new Color(0.72f, 0.52f, 0.54f), new Color(0.80f, 0.70f, 0.44f), new Color(0.42f, 0.50f, 0.66f)));      // snips of the house's own wallpapers
                    var b = L("Twinkles", true, VfxAtlas.Twinkle, VfxAtlas.Twinkle, false);
                    Burst(b, 10); Life(b, 0.3f, 0.6f); Speed(b, 1f, 2.5f); SizeR(b, 0.06f, 0.12f); PopIn(b); Fixed(b, new Color(1f, 0.95f, 0.7f));
                    var c = L("Ring", false, VfxAtlas.Ring, VfxAtlas.Ring, false);
                    Burst(c, 1); Life(c, 0.35f, 0.35f); Speed(c, 0f, 0f); SizeR(c, 0.3f, 0.3f); Grow(c, 0.4f, 3f); Fixed(c, new Color(1f, 0.93f, 0.78f, 0.34f));
                    break;
                }
                case Vfx.Shockwave:
                {
                    var a = L("Ring", false, VfxAtlas.Ring, VfxAtlas.Ring, true);
                    Burst(a, 1); Life(a, 0.42f, 0.42f); Speed(a, 0f, 0f); SizeR(a, 0.5f, 0.5f); Grow(a, 0.3f, 9f); Flat(a);
                    var b = L("Dust", false, VfxAtlas.Puff, VfxAtlas.Puff, false);
                    Burst(b, 10); Life(b, 0.4f, 0.7f); Speed(b, 2f, 4f); SizeR(b, 0.15f, 0.3f); Shape(b, ParticleSystemShapeType.Circle, 0.2f); Drag(b, 5f); Grow(b, 0.6f, 1.8f); Fixed(b, new Color(0.76f, 0.71f, 0.72f, 0.55f));
                    var bs = b.shape; bs.rotation = new Vector3(90f, 0f, 0f);
                    break;
                }
                case Vfx.VeggieBubbles:
                {
                    var a = L("Bubbles", false, VfxAtlas.Bubble, VfxAtlas.Bubble, true);
                    Rate(a, 10f); Life(a, 0.4f, 0.8f); Speed(a, 0.4f, 1f); SizeR(a, 0.03f, 0.07f); Shape(a, ParticleSystemShapeType.Cone, 0.1f, 15f); PopIn(a);
                    var b = L("Chunks", false, VfxAtlas.Chunk, VfxAtlas.Chunk, false);
                    Rate(b, 7f); Life(b, 0.5f, 0.9f); Speed(b, 0.9f, 2f); SizeR(b, 0.025f, 0.05f); Grav(b, 1f); Spin(b, 300f); Shape(b, ParticleSystemShapeType.Cone, 0.1f, 22f);
                    Fixed(b, RandomOf(new Color(1f, 0.48f, 0.18f), new Color(0.3f, 0.72f, 0.32f), new Color(1f, 0.85f, 0.4f)));
                    tmpLoop.Add(a); tmpLoop.Add(b);
                    break;
                }
                case Vfx.Smoke:
                {
                    var a = L("Smoke", false, VfxAtlas.Puff, VfxAtlas.Puff, true);
                    Burst(a, 16); Life(a, 0.5f, 0.9f); Speed(a, 0.4f, 1.4f); SizeR(a, 0.12f, 0.3f); Grow(a, 0.5f, 1.8f); Spin(a, 90f); Drag(a, 3f);
                    var b = L("Sparkles", true, VfxAtlas.Twinkle, VfxAtlas.Twinkle, false);
                    Burst(b, 8); Life(b, 0.3f, 0.6f); Speed(b, 0.8f, 2f); SizeR(b, 0.05f, 0.1f); PopIn(b); Fixed(b, new Color(1f, 0.86f, 0.62f));
                    break;
                }
                // ---- v3 work tools
                case Vfx.WoodChips:
                {
                    var a = L("Chips", false, VfxAtlas.Chunk, VfxAtlas.Chunk, false);
                    Burst(a, 12); Life(a, 0.35f, 0.65f); Speed(a, 1.6f, 3.6f); SizeR(a, 0.02f, 0.045f); Grav(a, 2.4f); Shape(a, ParticleSystemShapeType.Cone, 0.03f, 50f); Spin(a, 720f);
                    Fixed(a, RandomOf(new Color(0.78f, 0.55f, 0.32f), new Color(0.92f, 0.74f, 0.5f), new Color(0.6f, 0.4f, 0.22f)));
                    var b = L("Dust", false, VfxAtlas.Puff, VfxAtlas.Puff, false);
                    Burst(b, 3); Life(b, 0.25f, 0.45f); Speed(b, 0.3f, 0.8f); SizeR(b, 0.07f, 0.13f); Grow(b, 0.6f, 1.6f); Drag(b, 4f); Fixed(b, new Color(0.88f, 0.8f, 0.68f, 0.7f));
                    var c = L("Flash", true, VfxAtlas.Twinkle, VfxAtlas.Twinkle, false);
                    Burst(c, 1); Life(c, 0.08f, 0.1f); Speed(c, 0f, 0f); SizeR(c, 0.16f, 0.16f); PopIn(c); Fixed(c, new Color(1f, 0.95f, 0.8f));
                    break;
                }
                case Vfx.Suds:
                {
                    var a = L("Suds", false, VfxAtlas.Bubble, VfxAtlas.Bubble, true);
                    Burst(a, 9); Life(a, 0.5f, 1f); Speed(a, 0.3f, 0.9f); SizeR(a, 0.03f, 0.09f); Grav(a, -0.04f); Shape(a, ParticleSystemShapeType.Circle, 0.18f); PopIn(a); Drag(a, 3f);
                    var sh = a.shape; sh.rotation = new Vector3(90f, 0f, 0f);
                    var b = L("Splash", false, VfxAtlas.Dot, VfxAtlas.Dot, false);
                    Burst(b, 8); Life(b, 0.25f, 0.4f); Speed(b, 1.2f, 2.4f); SizeR(b, 0.02f, 0.04f); Grav(b, 2f); Shape(b, ParticleSystemShapeType.Hemisphere, 0.1f); Fixed(b, new Color(0.7f, 0.88f, 1f, 0.85f));
                    break;
                }
                // ---- v3 punishment gadgets
                case Vfx.SoundWave:
                {
                    var a = L("Rings", true, VfxAtlas.Ring, VfxAtlas.Ring, true);
                    Burst(a, 1); var em = a.emission; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1), new ParticleSystem.Burst(0.09f, 1), new ParticleSystem.Burst(0.18f, 1) });
                    Life(a, 0.45f, 0.45f); Speed(a, 0f, 0f); SizeR(a, 0.4f, 0.4f); Grow(a, 0.2f, 9f); var ac = a.colorOverLifetime; ac.color = Fade(0.25f, 0.9f);
                    var b = L("Notes", true, VfxAtlas.Burst, VfxAtlas.Burst, false);
                    Burst(b, 1); Life(b, 0.18f, 0.18f); Speed(b, 0f, 0f); SizeR(b, 0.7f, 0.7f); PopIn(b); Fixed(b, new Color(1f, 0.95f, 0.75f, 0.9f));
                    var c = L("Dust", false, VfxAtlas.Puff, VfxAtlas.Puff, false);
                    Burst(c, 12); Life(c, 0.35f, 0.6f); Speed(c, 3f, 6f); SizeR(c, 0.12f, 0.22f); Shape(c, ParticleSystemShapeType.Cone, 0.05f, 35f); Drag(c, 6f); Grow(c, 0.5f, 1.8f); Fixed(c, new Color(1f, 1f, 1f, 0.45f));
                    break;
                }
                case Vfx.NetBurst:
                {
                    var a = L("Fibres", false, VfxAtlas.Wisp, VfxAtlas.Wisp, false);
                    Burst(a, 14); Life(a, 0.4f, 0.8f); Speed(a, 1.2f, 3f); SizeR(a, 0.05f, 0.1f); Grav(a, 0.8f); Spin(a, 300f); Drag(a, 3f); Fixed(a, new Color(0.95f, 0.86f, 0.55f));
                    var b = L("Pow", false, VfxAtlas.Burst, VfxAtlas.Burst, true);
                    Burst(b, 1); Life(b, 0.2f, 0.2f); Speed(b, 0f, 0f); SizeR(b, 0.75f, 0.75f); PopIn(b);
                    var c = L("Ring", false, VfxAtlas.Ring, VfxAtlas.Ring, false);
                    Burst(c, 1); Life(c, 0.28f, 0.28f); Speed(c, 0f, 0f); SizeR(c, 0.3f, 0.3f); Grow(c, 0.5f, 4f); Flat(c); Fixed(c, new Color(1f, 0.95f, 0.8f, 0.8f));
                    break;
                }
                case Vfx.LaserSpark:
                {
                    var a = L("Sparks", true, VfxAtlas.Dot, VfxAtlas.Dot, true);
                    Burst(a, 6); Life(a, 0.12f, 0.25f); Speed(a, 0.6f, 1.6f); SizeR(a, 0.015f, 0.03f); Grav(a, 0.6f); Shape(a, ParticleSystemShapeType.Hemisphere, 0.02f); Stretch(a, 0.05f);
                    var b = L("Glow", true, VfxAtlas.Dot, VfxAtlas.Dot, true);
                    Burst(b, 1); Life(b, 0.1f, 0.12f); Speed(b, 0f, 0f); SizeR(b, 0.14f, 0.14f);
                    break;
                }
                case Vfx.Dizzy:
                {
                    var a = L("Stars", true, VfxAtlas.Star, VfxAtlas.Star, true);
                    Burst(a, 4); Rate(a, 6f); Life(a, 0.7f, 0.9f); Speed(a, 0f, 0.05f); SizeR(a, 0.07f, 0.11f); Shape(a, ParticleSystemShapeType.Circle, 0.22f); Spin(a, 300f); Orbit(a, 5f); PopIn(a);
                    var sh = a.shape; sh.rotation = new Vector3(90f, 0f, 0f); sh.radiusThickness = 0f;
                    var b = L("Twinkles", true, VfxAtlas.Twinkle, VfxAtlas.Twinkle, false);
                    Rate(b, 5f); Life(b, 0.3f, 0.5f); SizeR(b, 0.04f, 0.07f); Shape(b, ParticleSystemShapeType.Sphere, 0.25f); PopIn(b); Fixed(b, white);
                    tmpLoop.Add(a); tmpLoop.Add(b);
                    break;
                }
                case Vfx.Pow:
                {
                    var a = L("Burst", false, VfxAtlas.Burst, VfxAtlas.Burst, true);
                    Burst(a, 1); Life(a, 0.3f, 0.3f); Speed(a, 0f, 0f); SizeR(a, 0.9f, 0.9f); PopIn(a); var am = a.main; am.startRotation = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
                    var b = L("Stars", true, VfxAtlas.Star, VfxAtlas.Star, false);
                    Burst(b, 8); Life(b, 0.35f, 0.6f); Speed(b, 2f, 3.5f); SizeR(b, 0.07f, 0.13f); Spin(b, 400f); Drag(b, 3f); Fixed(b, new Color(1f, 0.95f, 0.6f));
                    var c = L("Ring", false, VfxAtlas.Ring, VfxAtlas.Ring, false);
                    Burst(c, 1); Life(c, 0.25f, 0.25f); Speed(c, 0f, 0f); SizeR(c, 0.3f, 0.3f); Grow(c, 0.5f, 5f); Fixed(c, new Color(1f, 1f, 1f, 0.9f));
                    break;
                }
            }
            return new Fx { root = root, tint = tmpTint.ToArray(), looped = tmpLoop.ToArray() };
        }

    }
}
