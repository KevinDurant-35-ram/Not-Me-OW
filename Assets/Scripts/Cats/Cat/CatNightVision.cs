using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Lights out: only cats look at this screen, and cats see in the dark. Lifts the old blackout to a readable blue night.</summary>
    public class CatNightVision : MonoBehaviour
    {
        public Light sun, fill;
        public UnityEngine.Rendering.Volume volume;
        UnityEngine.Rendering.Universal.Vignette vignette;
        void Start() { if (volume != null) volume.profile.TryGet(out vignette); }
        void OnEnable() => GameEventBus.Subscribe<BlackoutEvent>(On);
        void OnDisable() => GameEventBus.Unsubscribe<BlackoutEvent>(On);
        /// <summary>The old final-rush pulse floods half a screen with red; keep it at the rim.</summary>
        void LateUpdate()
        {
            var ms = MatchStateController.Instance;
            if (vignette == null || ms == null || !ms.FinalStretch) return;
            float p = 0.5f + 0.5f * Mathf.Sin(Time.time * (ms.TimeRemaining < 5f ? 12f : 7f));
            vignette.color.Override(new Color(0.5f, 0.12f, 0.08f)); vignette.intensity.Override(0.24f + 0.05f * p);
        }

        void On(BlackoutEvent e)
        {
            if (HouseLook.Night(e.active) || !e.active) return;                         // the lighting controller restores everything itself
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.5f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.33f, 0.39f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.23f, 0.36f);
            if (fill != null) fill.intensity = 0.75f;
        }
    }
}
