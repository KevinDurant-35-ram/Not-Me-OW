using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SixtyFun
{
    /// <summary>
    /// Golden-hour lighting rig + Blow-the-Fuse blackout + final-15s red vignette pulse.
    /// Blackout: interior lamps die, ambient drops, pest eyes glow, Painter headlamp switches on,
    /// fuse box sparks until flipped (or the timer runs out).
    /// </summary>
    public class ApartmentLightingController : MonoBehaviour, IRoundResettable
    {
        public static ApartmentLightingController Instance { get; private set; }

        public Light sun;
        public List<Light> interiorLights = new List<Light>();
        public List<Renderer> bulbRenderers = new List<Renderer>();
        public Light headlamp;
        /// <summary>v8 5.6: shadowless counter-light; turns into cool moonlight during a blackout.</summary>
        public Light fill;
        /// <summary>v8 5.6: painted window backdrop ring (unlit); dimmed during a blackout.</summary>
        public Renderer backdrop;
        public Volume volume;
        public Transform fuseSparkPoint;

        public bool Blackout { get; private set; }
        public float BlackoutRemaining => blackoutTimer;
        public int BlackoutsThisRound { get; private set; }

        float blackoutTimer, sparkTimer;
        float sunBase = 1f;
        Color skyBase, equatorBase, groundBase;
        readonly List<float> lightBase = new List<float>();
        Vignette vignette;
        ColorAdjustments colorAdjust;
        float vignetteBase = 0.22f;
        float exposureBase;
        float fillBase; Color fillColorBase;
        // v8 5.6 blackout lift: keep silhouettes readable (was ambient x0.14, exposure -0.6)
        const float BlackoutAmbient = 0.22f, BlackoutExposure = -0.3f;
        /// <summary>How much darker the corners get in a blackout; the new look lets the moon do the work.</summary>
        [System.NonSerialized] public float blackoutVignette = 0.15f;
        static readonly Color Moon = new Color(0.07f, 0.09f, 0.16f);
        static readonly Color MoonFill = new Color(0.5f, 0.62f, 1f);
        static readonly Color BackdropNight = new Color(0.42f, 0.47f, 0.62f);
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            Instance = this;
            mpb = new MaterialPropertyBlock();
            skyBase = RenderSettings.ambientSkyColor;
            equatorBase = RenderSettings.ambientEquatorColor;
            groundBase = RenderSettings.ambientGroundColor;
            if (sun != null) sunBase = sun.intensity;
            lightBase.Clear();
            foreach (var l in interiorLights) lightBase.Add(l != null ? l.intensity : 0f);
            if (volume != null && volume.profile != null)
            {
                var prof = volume.profile; // runtime instance
                prof.TryGet(out vignette);
                prof.TryGet(out colorAdjust);
                if (vignette != null) vignetteBase = vignette.intensity.value;
                if (colorAdjust != null) exposureBase = colorAdjust.postExposure.value;
            }
            if (headlamp != null) headlamp.enabled = false;
            if (fill != null) { fillBase = fill.intensity; fillColorBase = fill.color; }
        }

        void Start() { MatchStateController.Instance?.RegisterResettable(this); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void ResetForRound(bool full)
        {
            if (Blackout) SetBlackout(false, false);
            BlackoutsThisRound = 0;
        }

        public void StartBlackout(float seconds)
        {
            blackoutTimer = seconds;
            BlackoutsThisRound++;
            if (!Blackout) SetBlackout(true, false);
        }

        public void EndBlackout(bool byPainter)
        {
            if (!Blackout) return;
            SetBlackout(false, byPainter);
        }

        void SetBlackout(bool on, bool byPainter)
        {
            Blackout = on;
            float k = on ? BlackoutAmbient : 1f;
            Color moon = on ? Moon : Color.black;
            RenderSettings.ambientSkyColor = skyBase * k + moon;
            RenderSettings.ambientEquatorColor = equatorBase * k + moon * 0.7f;
            RenderSettings.ambientGroundColor = groundBase * k + moon * 0.4f;
            if (sun != null) sun.intensity = on ? sunBase * 0.3f : sunBase;
            if (fill != null)
            {
                fill.color = on ? MoonFill : fillColorBase;
                fill.intensity = on ? Mathf.Max(0.3f, fillBase) : fillBase;
            }
            if (backdrop != null)
            {
                backdrop.GetPropertyBlock(mpb);
                if (on) mpb.SetColor(BaseColorId, BackdropNight); else mpb.Clear();
                backdrop.SetPropertyBlock(mpb);
                mpb.Clear();
            }
            for (int i = 0; i < interiorLights.Count; i++) if (interiorLights[i] != null) interiorLights[i].enabled = !on;
            foreach (var r in bulbRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                if (on) mpb.SetColor(EmissionId, Color.black); else mpb.Clear();
                r.SetPropertyBlock(mpb);
            }
            if (headlamp != null) headlamp.enabled = on;
            var ms = MatchStateController.Instance;
            if (ms != null) foreach (var p in ms.Pests) if (p != null && p.Anim != null) p.Anim.SetEyeGlow(on);
            if (colorAdjust != null) colorAdjust.postExposure.Override(on ? exposureBase + BlackoutExposure : exposureBase);
            AudioManager.Play(on ? Sfx.FuseDown : Sfx.BreakerClunk, fuseSparkPoint != null ? fuseSparkPoint.position : (Vector3?)null);
            GameEventBus.Publish(new BlackoutEvent { active = on });
            if (on) GameEventBus.Banner("BLACKOUT!  FLIP THE FUSE BOX [E]", new Color(1f, 0.85f, 0.3f), 1.2f);
            else if (byPainter) GameEventBus.Banner("POWER RESTORED!", new Color(0.55f, 1f, 0.8f), 1f);
        }

        void Update()
        {
            if (Blackout)
            {
                blackoutTimer -= Time.deltaTime;
                sparkTimer -= Time.deltaTime;
                if (sparkTimer <= 0f && fuseSparkPoint != null)
                {
                    sparkTimer = Random.Range(0.35f, 0.8f);
                    JuiceVfxPool.Play(Vfx.Sparks, fuseSparkPoint.position, Quaternion.LookRotation(fuseSparkPoint.forward));
                }
                if (blackoutTimer <= 0f) SetBlackout(false, false);
            }

            if (vignette != null)
            {
                var ms = MatchStateController.Instance;
                bool final = ms != null && ms.FinalStretch;
                float pulse = final ? 0.5f + 0.5f * Mathf.Sin(Time.time * (ms.TimeRemaining < 5f ? 14f : 8f)) : 0f;
                vignette.color.Override(Color.Lerp(new Color(0.18f, 0.1f, 0.06f), new Color(0.85f, 0.08f, 0.06f), final ? 0.6f + 0.4f * pulse : 0f));
                vignette.intensity.Override(final ? vignetteBase + 0.12f + 0.1f * pulse : (Blackout ? vignetteBase + blackoutVignette : vignetteBase));
            }
        }
    }
}
