using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun
{
    /// <summary>
    /// The snappy 12-second between-round draft overlay: 3 bold Painter upgrade cards fly in (pick with 1/2/3 or click),
    /// then the Pests' chaos card gets slammed on screen with a red rubber stamp. Countdown bar auto-picks at 0.
    /// </summary>
    public class CardDraftUi : MonoBehaviour
    {
        CanvasGroup group;
        Text header, timerText, pestTitle, pestRule;
        Image timerFill, pestIcon, pestStamp;
        RectTransform pestCard;
        readonly RectTransform[] cards = new RectTransform[3];
        readonly Image[] frames = new Image[3], icons = new Image[3];
        readonly Text[] titles = new Text[3], rules = new Text[3];
        CardDraftController draft;
        float t;
        bool slammed;
        public bool Visible => group != null && group.gameObject.activeSelf;

        static readonly Vector2 C = new Vector2(0.5f, 0.5f);

        public void Build(StylizedUiController ui)
        {
            var rt = (RectTransform)transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            group = gameObject.AddComponent<CanvasGroup>();
            UiKit.Img(transform, null, new Color(0.06f, 0.05f, 0.08f, 0.82f), C, Vector2.zero, new Vector2(4000, 4000), "Shade").raycastTarget = true;
            header = UiKit.Txt(transform, "SHIFT 2: TUESDAY — PICK YOUR UPGRADE", 56, UiSpritePainter.Mustard, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(-170, -90), new Vector2(1500, 80));
            UiKit.Txt(transform, "PRESS 1 / 2 / 3 OR CLICK", 26, UiSpritePainter.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(-170, -150), new Vector2(900, 40));
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var frame = UiKit.Img(transform, "card_frame", Color.white, C, new Vector2(-640 + i * 360, -20), new Vector2(320, 450), "Card" + i);
                frame.raycastTarget = true;
                var btn = frame.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => { MatchStateController.Instance?.PickDraftCard(idx); AudioManager.Play(Sfx.CardFlip, null, 1f); });
                frame.gameObject.AddComponent<UiHoverPunch>();
                cards[i] = frame.rectTransform; frames[i] = frame;
                UiKit.Txt(frame.transform, (i + 1).ToString(), 40, UiSpritePainter.Charcoal, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -42), new Vector2(80, 50), false);
                icons[i] = UiKit.Img(frame.transform, "star", Color.white, C, new Vector2(0, 70), new Vector2(170, 170), "Icon");
                titles[i] = UiKit.Txt(frame.transform, "TITLE", 30, UiSpritePainter.Charcoal, TextAnchor.MiddleCenter, C, new Vector2(0, -60), new Vector2(290, 80), false, "Title");
                rules[i] = UiKit.Txt(frame.transform, "rule", 22, UiSpritePainter.Charcoal, TextAnchor.UpperCenter, C, new Vector2(0, -150), new Vector2(280, 110), false, "Rule");
            }
            var pc = UiKit.Img(transform, "card_frame", new Color(1f, 0.82f, 0.78f), C, new Vector2(620, -20), new Vector2(330, 450), "PestCard");
            pestCard = pc.rectTransform;
            UiKit.Txt(pc.transform, "PESTS PLAY", 26, UiSpritePainter.Charcoal, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -42), new Vector2(300, 50), false);
            pestIcon = UiKit.Img(pc.transform, "star", Color.white, C, new Vector2(0, 70), new Vector2(170, 170), "Icon");
            pestTitle = UiKit.Txt(pc.transform, "CHAOS", 30, UiSpritePainter.Red, TextAnchor.MiddleCenter, C, new Vector2(0, -60), new Vector2(300, 80), false);
            pestRule = UiKit.Txt(pc.transform, "rule", 22, UiSpritePainter.Charcoal, TextAnchor.UpperCenter, C, new Vector2(0, -150), new Vector2(290, 110), false);
            pestStamp = UiKit.Img(pc.transform, "stamp_fail", Color.white, C, new Vector2(0, 40), new Vector2(300, 100), "Stamp");
            UiKit.Txt(pestStamp.transform, "CHAOS!", 54, UiSpritePainter.Red, TextAnchor.MiddleCenter, C, Vector2.zero, new Vector2(290, 90), false);
            var bar = UiKit.Img(transform, "bar_bg", Color.white, new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(1100, 36), "Timer");
            timerFill = UiKit.Img(bar.transform, "bar_fill", UiSpritePainter.Mustard, new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(1088, 24), "Fill");
            timerFill.rectTransform.pivot = new Vector2(0, 0.5f);
            timerText = UiKit.Txt(transform, "12", 40, UiSpritePainter.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(200, 60));
            Hide();
        }

        public void Show(CardDraftController d, int nextRound)
        {
            draft = d;
            t = 0f;
            slammed = false;
            header.text = "SHIFT " + nextRound + ": " + MatchStateController.DayName(nextRound) + " — PICK YOUR UPGRADE";
            for (int i = 0; i < 3; i++)
            {
                bool has = i < d.offers.Count;
                cards[i].gameObject.SetActive(has);
                if (!has) continue;
                var c = d.offers[i];
                frames[i].color = Color.Lerp(Color.white, c.accent, 0.35f);
                icons[i].sprite = UiKit.S(string.IsNullOrEmpty(c.iconName) ? "star" : c.iconName);
                titles[i].text = c.title;
                rules[i].text = c.rule;
                cards[i].localScale = Vector3.zero;
            }
            bool hasPest = d.pestCard != null;
            pestCard.gameObject.SetActive(hasPest);
            if (hasPest)
            {
                pestIcon.sprite = UiKit.S(string.IsNullOrEmpty(d.pestCard.iconName) ? "star" : d.pestCard.iconName);
                pestTitle.text = d.pestCard.title;
                pestRule.text = d.pestCard.rule;
                pestCard.localScale = Vector3.zero;
                pestStamp.gameObject.SetActive(false);
            }
            UiKit.Show(group, true);
            AudioManager.Play(Sfx.CardFlip, null, 1f);
        }

        public void Hide() { UiKit.Show(group, false); draft = null; }

        static float Overshoot(float x)
        {
            x = Mathf.Clamp01(x);
            const float s = 1.9f;
            x -= 1f;
            return x * x * ((s + 1f) * x + s) + 1f;
        }

        void Update()
        {
            if (!Visible || draft == null) return;
            float dt = Time.unscaledDeltaTime;
            t += dt;
            for (int i = 0; i < 3; i++)
            {
                if (!cards[i].gameObject.activeSelf) continue;
                float entry = Mathf.Clamp01((t - i * 0.10f) / 0.36f);
                bool picked = draft.picked != null && i < draft.offers.Count && draft.offers[i] == draft.picked;
                float target = draft.picked == null ? 1f : picked ? 1.12f + Mathf.Sin(t * 10f) * 0.03f : 0.88f;
                var hp = cards[i].GetComponent<UiHoverPunch>();
                if (hp != null) hp.enabled = draft.picked == null && entry >= 1f;
                if (entry < 1f) cards[i].localScale = Vector3.one * Overshoot(entry);
                else if (draft.picked != null) cards[i].localScale = Vector3.one * Mathf.Lerp(cards[i].localScale.x, target, 1f - Mathf.Exp(-12f * dt));
                cards[i].localRotation = Quaternion.Euler(0, 0, (i - 1) * -3f);
                frames[i].color = new Color(frames[i].color.r, frames[i].color.g, frames[i].color.b, draft.picked != null && !picked ? 0.55f : 1f);
            }
            if (pestCard.gameObject.activeSelf)
            {
                float k = Overshoot((t - 0.9f) / 0.25f);
                pestCard.localScale = Vector3.one * Mathf.Max(0f, k);
                pestCard.localRotation = Quaternion.Euler(0, 0, 4f);
                if (!slammed && t > 1.4f)
                {
                    slammed = true;
                    pestStamp.gameObject.SetActive(true);
                    AudioManager.Play(Sfx.Stamp, null, 1f);
                    AudioManager.Play(Sfx.CatYowl, null, 0.4f, 1.2f);
                }
                if (slammed) pestStamp.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, Mathf.Clamp01((t - 1.4f) / 0.15f));
                pestStamp.rectTransform.localRotation = Quaternion.Euler(0, 0, -14f);
            }
            float total = MatchStateController.Balance.draftSeconds;
            timerFill.rectTransform.sizeDelta = new Vector2(1088f * Mathf.Clamp01(draft.timeLeft / total), 24);
            timerText.text = Mathf.CeilToInt(Mathf.Max(0f, draft.timeLeft)).ToString();
        }
    }
}
