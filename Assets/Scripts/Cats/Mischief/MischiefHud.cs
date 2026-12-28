using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun.Cats
{
    /// <summary>Two words over the bar while the claws are strong, and the stamp with what it cost him. The time left is on the floor under the cats, not here.</summary>
    public class MischiefHud : MonoBehaviour
    {
        Text shout, stamp; float shownAt = -9f, stampAt = -9f; bool on;
        void OnEnable() { Mischief.Opened += Open; Mischief.Closed += Close; }
        void OnDisable() { Mischief.Opened -= Open; Mischief.Closed -= Close; }

        bool Ready()
        {
            if (shout != null) return true; var hud = FindAnyObjectByType<CatsHud>(); if (hud == null || hud.TopPanel == null || CatsUi.Bold == null) return false; var c = new Vector2(0.5f, 1f);
            shout = CatsUi.Label(hud.TopPanel, "", CatsUi.Title + 8, CatsUi.Amber, TextAnchor.MiddleCenter, c, new Vector2(0f, -166f), new Vector2(620f, 50f), true); CatsUi.Rim(shout, 3f);
            stamp = CatsUi.Label(hud.TopPanel, "", 64, CatsUi.Brick, TextAnchor.MiddleCenter, c, new Vector2(0f, -178f), new Vector2(400f, 90f), true); CatsUi.Rim(stamp, 4f); stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 7f); return true;
        }
        static string Line(Trick t) => t switch { Trick.Glue => "Клей! Громи!", Trick.Slip => "Скользко! Громи!", Trick.Bucket => "Ведро! Громи!", Trick.Bonk => "Бдыщ! Громи!", Trick.Loaf => "Растаял! Громи!", Trick.Bell => "Звонок! Громи!", Trick.Paws => "Следы! Громи!", Trick.Elastic => "Улетел! Громи!", Trick.Phone => "Мама звонит! Громи!", Trick.Fan => "Листы! Громи!", Trick.Ladder => "Поехали! Громи!", Trick.Nerves => "Нервы лопнули! Громи!", _ => "Розовый! Громи!" };
        void Open(Trick t) { if (!Ready()) return; var p = CatsRound.Instance.painter; shout.text = Loc.T(p.State == PainterState.Breakdown ? "Он сорвался! Громи!" : Line(t)); on = true; shownAt = Time.time; }
        void Close(float cost) { on = false; if (!Ready()) return; int n = Mathf.RoundToInt(cost * 100f); if (n < 1) return; stamp.text = "−" + n + "%"; stampAt = Time.time; }

        void LateUpdate()
        {
            if (shout == null) return; on &= Mischief.Raging; float a = Time.time - shownAt; CatsUi.Show(shout, on);
            if (on) shout.rectTransform.localScale = Vector3.one * (1f + 0.5f * Mathf.Exp(-a * 9f) + 0.035f * Mathf.Sin(a * 11f));
            float s = Time.time - stampAt; bool show = s >= 0f && s < 1.5f && CatsRound.Instance.Phase == CatsPhase.Playing; CatsUi.Show(stamp, show); if (!show) return;
            stamp.rectTransform.localScale = Vector3.one * (1f + 1.2f * Mathf.Exp(-s * 22f)); var c = stamp.color; c.a = Mathf.Clamp01((1.5f - s) / 0.35f); stamp.color = c;
        }
    }
}
