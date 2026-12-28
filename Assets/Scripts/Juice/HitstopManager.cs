using UnityEngine;
using UnityEngine.InputSystem;

namespace SixtyFun
{
    /// <summary>
    /// v7 impact beats: every slapstick contact (boot strike, mallet bonk, wall splat) gets a short freeze-frame of
    /// 0.045-0.075s (clamped so nothing ever feels laggy), a gamepad rumble pulse and a camera trauma kick, all in one call.
    /// Freezing itself is delegated to FeelDirector (real-time based, safe with pause / draft / trailer slow-mo).
    /// </summary>
    [DefaultExecutionOrder(-89)]
    public class HitstopManager : MonoBehaviour
    {
        public const float MinStop = 0.045f, MaxStop = 0.075f;

        public static HitstopManager Instance { get; private set; }
        /// <summary>Diagnostics for the polish self-tests.</summary>
        public static int Count { get; private set; }
        public static float LastSeconds { get; private set; }
        public static float LastRumble { get; private set; }

        float rumbleUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Count = 0; LastSeconds = 0f; LastRumble = 0f; Instance = null; }

        static HitstopManager Ensure()
        {
            if (Instance != null) return Instance;
            var host = FeelDirector.Instance != null ? FeelDirector.Instance.gameObject : null;
            if (host == null) return null;
            Instance = SfUtil.GetOrAdd<HitstopManager>(host);
            return Instance;
        }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) { Instance = null; StopRumble(); } }

        /// <summary>Impact: freeze (clamped 0.045-0.075s), rumble (0..1) and camera trauma (0..1).</summary>
        public static void Hit(float seconds, float rumble = 0.5f, float trauma = 0f)
        {
            float s = Mathf.Clamp(seconds, MinStop, MaxStop);
            Count++;
            LastSeconds = s;
            LastRumble = rumble;
            if (Playtest.Greybox) return;   // D3: beats are still counted, never felt
            FeelDirector.HitStop(s);
            if (trauma > 0f) MatchStateController.Instance?.painter?.AddTrauma(trauma);
            var m = Ensure();
            if (m != null && rumble > 0f) m.Rumble(rumble, s + 0.12f);
        }

        void Rumble(float strength, float seconds)
        {
            if (SettingsManager.Instance != null && !SettingsManager.Instance.screenShake) return;
            var pad = Gamepad.current;
            if (pad == null) return;
            pad.SetMotorSpeeds(0.6f * strength, Mathf.Clamp01(strength));
            rumbleUntil = Time.realtimeSinceStartup + seconds;
        }

        void StopRumble()
        {
            var pad = Gamepad.current;
            if (pad != null) pad.SetMotorSpeeds(0f, 0f);
            rumbleUntil = 0f;
        }

        void Update()
        {
            if (rumbleUntil > 0f && Time.realtimeSinceStartup >= rumbleUntil) StopRumble();
        }

        void OnApplicationFocus(bool focus) { if (!focus) StopRumble(); }
    }
}
