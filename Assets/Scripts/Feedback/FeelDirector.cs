using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// One place for "game feel" beats so every system speaks the same language:
    ///  - HitStop: a few frames of near-freeze on impacts (bonk, nail home, dunk, wall finished) - real-time based,
    ///    never fights pause / draft / trailer slow-mo
    ///  - Punch: camera view-kick + FOV punch through PainterController springs
    ///  - Popup: floating world callouts ("+1%", "NAILED!", "BONK!") drawn by the HUD
    /// Static helpers are safe to call from anywhere (no-ops when the director is missing).
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class FeelDirector : MonoBehaviour
    {
        public static FeelDirector Instance { get; private set; }
        /// <summary>Global switch (self-tests turn hit-stop off so frame-stepped timings stay exact).</summary>
        public static bool HitStopEnabled = true;
        public float stopScale = 0.03f;

        public int HitStops { get; private set; }
        public bool InHitStop => stopUntil > 0f;
        float stopUntil;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { HitStopEnabled = true; }

        static bool GameRunning
        {
            get
            {
                var ms = MatchStateController.Instance;
                return ms != null && (ms.Phase == MatchPhase.Playing || ms.Phase == MatchPhase.Tutorial);
            }
        }

        /// <summary>Freeze the action for a beat (seconds of real time).</summary>
        public static void HitStop(float seconds)
        {
            var d = Instance;
            if (d == null) return;
            d.HitStops++;
            if (!HitStopEnabled || !GameRunning || Playtest.Greybox) return;
            if (Time.timeScale < 0.99f && d.stopUntil <= 0f) return; // paused / slow-mo / punt freeze already active
            d.stopUntil = Mathf.Max(d.stopUntil, Time.realtimeSinceStartup + Mathf.Min(seconds, 0.15f));
            Time.timeScale = d.stopScale;
        }

        /// <summary>Camera view-kick (degrees: x = pitch up, y = yaw) plus optional FOV punch.</summary>
        public static void Punch(Vector2 kick, float fov = 0f, float trauma = 0f)
        {
            var ms = MatchStateController.Instance;
            var p = ms != null ? ms.painter : null;
            if (p == null || Playtest.Greybox) return;
            p.ViewPunch(kick);
            if (fov != 0f) p.FovPunch(fov);
            if (trauma > 0f) p.AddTrauma(trauma);
        }

        public static void Popup(Vector3 pos, string text, Color color, float size = 1f)
        {
            if (Playtest.Greybox) return;   // D3: no world callouts
            GameEventBus.Publish(new PopupEvent { position = pos, text = text, color = color, size = size });
        }

        void Update()
        {
            if (stopUntil <= 0f) return;
            bool over = Time.realtimeSinceStartup >= stopUntil || !GameRunning;
            if (!over) return;
            stopUntil = 0f;
            if (GameRunning && Time.timeScale < 0.99f && Time.timeScale > 0f) Time.timeScale = 1f;
        }
    }
}
