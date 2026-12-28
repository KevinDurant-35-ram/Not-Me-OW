using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SixtyFun
{
    /// <summary>
    /// Pitch / trailer capture: F9 = clean HUD-free capture, F10 = dramatic 0.35x slow-mo on appliance dunks & punts.
    /// </summary>
    public class TrailerCaptureTools : MonoBehaviour
    {
        public static bool HudHidden { get; private set; }
        public static bool SlowMoEnabled { get; private set; }
        public static event Action<bool> HudVisibilityChanged;

        public float slowMoScale = 0.35f;
        public float slowMoRealSeconds = 1.6f;
        float slowUntil;
        bool weSlowed;

        void OnEnable() { GameEventBus.Subscribe<PestDisposedEvent>(OnDisposed); }
        void OnDisable() { GameEventBus.Unsubscribe<PestDisposedEvent>(OnDisposed); }

        void OnDisposed(PestDisposedEvent e)
        {
            if (!SlowMoEnabled || e.method == DisposalMethod.ScruffShake) return;
            slowUntil = Time.realtimeSinceStartup + slowMoRealSeconds;
        }

        public static void SetHudHidden(bool hidden)
        {
            HudHidden = hidden;
            HudVisibilityChanged?.Invoke(hidden);
        }

        public static void SetSlowMo(bool on) => SlowMoEnabled = on;

        void Update()
        {
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.f9Key.wasPressedThisFrame) SetHudHidden(!HudHidden);
                if (k.f10Key.wasPressedThisFrame)
                {
                    SlowMoEnabled = !SlowMoEnabled;
                    if (!HudHidden) GameEventBus.Banner(SlowMoEnabled ? "TRAILER SLOW-MO: ON" : "TRAILER SLOW-MO: OFF", new Color(0.7f, 0.85f, 1f), 0.8f);
                }
            }

            var ms = MatchStateController.Instance;
            bool playing = ms != null && ms.Phase == MatchPhase.Playing;
            bool want = playing && SlowMoEnabled && Time.realtimeSinceStartup < slowUntil;
            if (want) { Time.timeScale = slowMoScale; weSlowed = true; }
            else if (weSlowed) { if (playing) Time.timeScale = 1f; weSlowed = false; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { HudHidden = false; SlowMoEnabled = false; HudVisibilityChanged = null; }
    }
}
