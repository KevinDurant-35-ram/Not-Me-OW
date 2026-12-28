using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Impact beats for split screen: camera shake by distance, a short freeze of the characters at the spot, gamepad rumble.
    /// The clock never stops: a hit of one cat must not hold up the other player.
    /// </summary>
    public class CatsFeel : MonoBehaviour
    {
        static CatsFeel inst;
        readonly float[] rumbleUntil = new float[2]; readonly float[] rumbleSize = new float[2];
        const float Near = 1.7f;

        void Awake() => inst = this;

        public static void Hit(Vector3 at, float strength, float freeze = 0f, PlayerCat by = null)
        {
            if (inst == null) return;
            foreach (var c in CatCamera.All) if (c != null) c.Shake(strength / (1f + 0.12f * (c.transform.position - at).sqrMagnitude));
            var r = CatsRound.Instance; if (r == null) return;
            freeze = Mathf.Min(0.09f, freeze);
            foreach (var c in r.cats)
            {
                if (by != null ? c != by : (c.transform.position - at).sqrMagnitude > Near * Near) continue;
                if (freeze > 0f) c.Clips.Hold(freeze);
                Rumble(c, strength, strength * 0.8f, 0.1f + strength * 0.2f);
            }
            if (freeze > 0f && by == null && r.painter != null && (r.painter.HeadPoint - at).sqrMagnitude < Near * Near) r.painter.body.Clips.Hold(freeze);
        }

        /// <summary>Only the pad of the cat it happened to. A stronger rumble is not cut short by a weaker one.</summary>
        public static void Rumble(PlayerCat c, float low, float high, float seconds)
        {
            if (inst == null || c == null || !(c.Input is GamepadInput g) || !g.Connected) return;
            if (SettingsManager.Instance != null && !SettingsManager.Instance.screenShake) return;
            int i = c.slot; if (Time.unscaledTime < inst.rumbleUntil[i] && low + high < inst.rumbleSize[i]) return;
            inst.rumbleSize[i] = low + high; inst.rumbleUntil[i] = Time.unscaledTime + seconds;
            g.pad.SetMotorSpeeds(Mathf.Clamp01(low), Mathf.Clamp01(high));
        }

        void Update()
        {
            var r = CatsRound.Instance; if (r == null) return;
            for (int i = 0; i < 2; i++) if (rumbleUntil[i] > 0f && (Time.unscaledTime > rumbleUntil[i] || Time.timeScale == 0f)) Stop(r, i);
        }

        void Stop(CatsRound r, int i)
        {
            rumbleUntil[i] = 0f;
            if (i < r.allCats.Length && r.allCats[i] != null && r.allCats[i].Input is GamepadInput g && g.Connected) g.pad.SetMotorSpeeds(0f, 0f);
        }

        void OnDisable() { foreach (var p in UnityEngine.InputSystem.Gamepad.all) p.ResetHaptics(); }
    }
}
