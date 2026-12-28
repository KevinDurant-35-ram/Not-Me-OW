using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun.Cats
{
    /// <summary>The house on the screen: a scrap in the corner with the five things (whose turn it is, what is already ours) during a shift, and the line of the evening.</summary>
    public class HouseHud : MonoBehaviour
    {
        RectTransform card, evening; readonly Image[] icons = new Image[CatsHouse.Days], ticks = new Image[CatsHouse.Days]; Text what, line, sub; float pop; bool wasHome;
        static readonly Vector2 TR = Vector2.one, BC = new Vector2(0.5f, 0f), ML = new Vector2(0f, 0.5f), MC = new Vector2(0.5f, 0.5f);

        bool Ready()
        {
            if (card != null) return true; var hud = FindAnyObjectByType<CatsHud>(); if (hud == null || hud.TopPanel == null || CatsUi.Bold == null) return false; var canvas = hud.TopPanel.parent;
            card = CatsUi.Rect(canvas, "House", TR, TR, new Vector2(-18f, -14f), new Vector2(250f, 82f)); CatsUi.Scrap(card); card.localRotation = Quaternion.Euler(0f, 0f, -1.2f);
            for (int i = 0; i < icons.Length; i++)
            {
                icons[i] = CatsUi.Img(CatsUi.Rect(card, "T" + i, ML, MC, new Vector2(36f + i * 44f, 13f), new Vector2(34f, 34f)), "i_" + CatsHouse.Icons[i], CatsUi.Charcoal);
                ticks[i] = CatsUi.Img(CatsUi.Rect(icons[i].rectTransform, "Ok", new Vector2(1f, 0f), MC, new Vector2(-2f, 3f), new Vector2(20f, 20f)), "i_check", CatsUi.Ink(CatsUi.Sage));
            }
            what = CatsUi.Label(card, "", CatsUi.Small, CatsUi.Charcoal, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 21f), new Vector2(240f, 22f), true);
            evening = CatsUi.Rect(canvas, "Evening", BC, BC, new Vector2(0f, 22f), new Vector2(560f, 98f)); CatsUi.Scrap(evening);
            line = CatsUi.Label(evening, "", CatsUi.Title, CatsUi.Charcoal, TextAnchor.MiddleCenter, MC, new Vector2(0f, 16f), new Vector2(900f, 40f), true); sub = CatsUi.Label(evening, "", CatsUi.Body - 2, CatsUi.Charcoal, TextAnchor.MiddleCenter, MC, new Vector2(0f, -20f), new Vector2(900f, 30f)); return true;
        }

        void LateUpdate()
        {
            var r = CatsRound.Instance; var h = CatsHouse.Instance; if (r == null || h == null || !Ready()) return;
            bool shift = CatsHouse.On && h.HasThing && (r.Phase == CatsPhase.Playing || r.Phase == CatsPhase.Countdown); CatsUi.Show(card, shift);
            bool eve = r.Phase == CatsPhase.Evening && h.Line != null; if (eve && !evening.gameObject.activeSelf) evening.localScale = Vector3.one * 1.25f; CatsUi.Show(evening, eve);
            if (eve)
            {
                line.text = Loc.T(h.Line); sub.text = Loc.T(h.Finished ? "Дом готов! Все пять вещей наши" : h.Stole ? "Утащили сами: коготь на память!" : "Маляр забыл её сам. В другой раз утащите!"); sub.color = h.Stole || h.Finished ? CatsUi.Ink(CatsUi.Sage) : CatsUi.Charcoal;
                evening.sizeDelta = new Vector2(Mathf.Max(CatsUi.Width(line), CatsUi.Width(sub)) + 80f, 98f); evening.localScale = Vector3.Lerp(evening.localScale, Vector3.one, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            }
            if (!shift) return; if (h.Home && !wasHome) pop = 1f; wasHome = h.Home; pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 2f); card.localScale = Vector3.one * (1f + 0.25f * pop);
            for (int i = 0; i < icons.Length; i++)
            {
                var t = (Thing)i; bool mine = h.Owned(t) || h.Home && h.Kind == t, now = h.Kind == t; var c = CatsUi.Charcoal; if (now && !mine) c = CatsUi.Ink(CatsUi.Brick); c.a = mine || now ? 1f : 0.3f; icons[i].color = c; CatsUi.Show(ticks[i], mine);
                icons[i].rectTransform.localScale = Vector3.one * (now && !mine ? 1.18f + 0.07f * Mathf.Sin(Time.time * 4f) : 1f);
            }
            string s = Loc.T(h.Home ? "Уже на чердаке!" : h.Loot != null && h.Loot.State == CatLoot.Where.Mouth ? "Неси на чердак!" : CatsHouse.Calls ? "Хватай сейчас!" : CatsHouse.Name(h.Kind)); if (what.text != s) what.text = s;
        }
    }
}
