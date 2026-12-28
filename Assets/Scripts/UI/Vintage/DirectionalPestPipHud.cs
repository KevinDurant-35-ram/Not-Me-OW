using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun
{
    /// <summary>
    /// v7 raid alerts without banners: one small ink-outlined pest-head pip per active raid, pinned to the screen edge in
    /// the direction of the raid (or hovering over the raider when it is on screen), with an arrow and a pulse.
    /// v7.5 tactical radar:
    ///  - a radial RAID CLOCK ring around each pip: pulsing mustard while incoming, depleting vermilion while raiding,
    ///    FROZEN MINT while the raider is incapacitated (stunned / stuck / clamped / dizzy / held) = "timer paused - finish it!";
    ///  - a one-word room label under the pip (KITCHEN, LIVING, BEDROOM, BATH, HALL, STUDY, KIDS) or ??? on a sneak attack;
    ///  - a tiny mint [E] grab cue when the raider is vulnerable.
    /// </summary>
    public class DirectionalPestPipHud : MonoBehaviour
    {
        class Pip
        {
            public RectTransform rt, arrowRt, labelRt, cueRt;
            public Image ring, head, arrow, clock, labelPill, cue;
            public Text label;
            public PestBaseAI pest;
            public float age, frozenFill = 1f;
            public string room;
        }

        public float edgePad = 70f;
        public int VisiblePips { get; private set; }
        public Vector2 LastPipPosition { get; private set; }
        // ---- v7.5 read-outs for tests (first visible pip)
        public string FirstLabel { get; private set; }
        public float FirstRingFill { get; private set; }
        public bool FirstRingFrozen { get; private set; }
        public Color FirstRingColor { get; private set; }
        public bool FirstGrabCue { get; private set; }

        readonly List<Pip> pips = new List<Pip>();
        Camera cam;
        RectTransform rt;

        public static readonly Color PausedMint = new Color32(0x6F, 0xE0, 0xC8, 0xFF);   // mint toward light cyan

        public void Build(Camera worldCamera)
        {
            cam = worldCamera;
            rt = (RectTransform)transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            for (int i = 0; i < 3; i++) pips.Add(MakePip(i));
        }

        Pip MakePip(int i)
        {
            var p = new Pip();
            var C = new Vector2(0.5f, 0.5f);
            p.rt = VintageUiStyleSheet.Rect(transform, "Pip" + i, C, Vector2.zero, new Vector2(64, 64));
            p.arrowRt = VintageUiStyleSheet.Rect(p.rt, "ArrowPivot", C, Vector2.zero, new Vector2(0, 0));
            p.arrow = VintageUiStyleSheet.Img(p.arrowRt, "Arrow", VintageUiSpriteForge.Get("arrow"), Color.white, C, new Vector2(0, 50), new Vector2(30, 30));
            p.clock = VintageUiStyleSheet.Img(p.rt, "RaidClock", VintageUiSpriteForge.Get("ring_bold"), VintageUiStyleSheet.Mustard, C, Vector2.zero, new Vector2(86, 86));
            p.clock.type = Image.Type.Filled; p.clock.fillMethod = Image.FillMethod.Radial360; p.clock.fillOrigin = (int)Image.Origin360.Top; p.clock.fillClockwise = false; p.clock.fillAmount = 1f;
            p.ring = VintageUiStyleSheet.Img(p.rt, "Ring", VintageUiSpriteForge.Get("badge"), VintageUiStyleSheet.Mustard, C, Vector2.zero, new Vector2(64, 64));
            VintageUiStyleSheet.HardShadow(p.ring, 0.75f);
            p.head = VintageUiStyleSheet.Img(p.rt, "Head", VintageUiSpriteForge.Get("cat"), Color.white, C, new Vector2(0, 1), new Vector2(48, 48));
            p.labelPill = VintageUiStyleSheet.Img(p.rt, "Room", VintageUiSpriteForge.Get("pill"), VintageUiStyleSheet.Cream, C, new Vector2(0, -56), new Vector2(92, 24), true);
            p.labelRt = p.labelPill.rectTransform;
            VintageUiStyleSheet.HardShadow(p.labelPill, 0.5f);
            p.label = VintageUiStyleSheet.Txt(p.labelRt, "Text", "", 15, VintageUiStyleSheet.Ink, TextAnchor.MiddleCenter, C, new Vector2(0, 1), new Vector2(90, 22));
            p.cue = VintageUiStyleSheet.Img(p.rt, "GrabCue", VintageUiSpriteForge.Get("keycap"), VintageUiStyleSheet.Mint, C, new Vector2(30, 28), new Vector2(28, 26), true);
            p.cueRt = p.cue.rectTransform;
            VintageUiStyleSheet.Txt(p.cueRt, "Legend", "E", 15, VintageUiStyleSheet.Cream, TextAnchor.MiddleCenter, C, new Vector2(0, 1), new Vector2(26, 24));
            p.cue.gameObject.SetActive(false);
            foreach (var g in p.rt.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            p.rt.gameObject.SetActive(false);
            return p;
        }

        static string Icon(PestKind k) => k == PestKind.Cat ? "cat" : k == PestKind.Bird ? "bird" : "mouse";

        /// <summary>One crisp word per room for the radar (and alert chips).</summary>
        public static string ShortRoom(RoomId r)
        {
            switch (r)
            {
                case RoomId.Kitchen: return "KITCHEN";
                case RoomId.Living: return "LIVING";
                case RoomId.Bedroom: return "BEDROOM";
                case RoomId.Bathroom: return "BATH";
                case RoomId.Hallway: return "HALL";
                case RoomId.Study: return "STUDY";
                case RoomId.Kids: return "KIDS";
                default: return "???";
            }
        }

        public static string RoomLabel(PestCoordinator.Raid r) => r.variant == RaidVariant.Sneak ? "???" : ShortRoom(r.room);

        static Vector3 TargetOf(PestCoordinator.Raid r)
        {
            if (r.pest != null && r.pest.isActiveAndEnabled) return r.pest.CenterPosition + Vector3.up * 0.35f;
            if (r.zone != null) return r.zone.WorldBounds.center;
            return Vector3.zero;
        }

        void LateUpdate()
        {
            var co = PestCoordinator.Instance;
            var ms = MatchStateController.Instance;
            if (cam == null) cam = Camera.main;
            bool live = co != null && cam != null && ms != null && ms.IsLive && !StylizedUiController.TrailerMode;
            int used = 0;
            if (live)
            {
                var raids = co.ActiveRaids;
                for (int i = 0; i < raids.Count && used < pips.Count; i++)
                {
                    var r = raids[i];
                    if (r == null || r.pest == null || r.state == RaidState.Calm) continue;
                    // the raider is in YOUR hands: the centre carry ring is its clock now (no pip over your own gloves)
                    if (r.pest.State == PestState.Grabbed) continue;
                    Place(pips[used], r, used == 0);
                    used++;
                }
            }
            for (int i = used; i < pips.Count; i++) if (pips[i].rt.gameObject.activeSelf) { pips[i].rt.gameObject.SetActive(false); pips[i].pest = null; }
            VisiblePips = used;
            if (used == 0) { FirstLabel = null; FirstRingFrozen = false; FirstGrabCue = false; FirstRingFill = 0f; }
        }

        void Place(Pip p, PestCoordinator.Raid r, bool first)
        {
            if (!p.rt.gameObject.activeSelf) { p.rt.gameObject.SetActive(true); p.age = 0f; }
            if (p.pest != r.pest) { p.pest = r.pest; p.head.sprite = VintageUiSpriteForge.Get(Icon(r.pest.kind)); p.age = 0f; p.frozenFill = 1f; }
            p.age += Time.unscaledDeltaTime;
            bool raiding = r.state == RaidState.Raid;
            bool paused = raiding && r.Paused;
            p.ring.color = paused ? PausedMint : raiding ? VintageUiStyleSheet.Vermilion : VintageUiStyleSheet.Mustard;

            // ---- raid clock ring
            float t = Time.unscaledTime;
            Color clockCol;
            float fill;
            if (!raiding)
            {
                fill = Mathf.Clamp01(r.warn / Mathf.Max(0.05f, r.warnMax));
                clockCol = VintageUiStyleSheet.Mustard;
                clockCol.a = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(t * 9f));
                p.frozenFill = 1f;
            }
            else if (paused)
            {
                fill = p.frozenFill;   // frozen where it stopped
                clockCol = PausedMint;
            }
            else
            {
                fill = Mathf.Clamp01(r.left / Mathf.Max(0.05f, r.duration));
                p.frozenFill = fill;
                clockCol = VintageUiStyleSheet.Vermilion;
            }
            p.clock.fillAmount = fill;
            p.clock.color = clockCol;

            // ---- room label (??? on a sneak attack)
            string label = RoomLabel(r);
            if (label != p.room) { p.room = label; p.label.text = label; p.labelRt.sizeDelta = new Vector2(Mathf.Max(56f, label.Length * 11f + 22f), 24f); p.label.rectTransform.sizeDelta = new Vector2(p.labelRt.sizeDelta.x - 2f, 22f); }
            p.labelPill.color = paused ? PausedMint : VintageUiStyleSheet.Cream;

            // ---- grab-ready cue
            bool vulnerable = r.pest.IsVulnerable;
            if (p.cue.gameObject.activeSelf != vulnerable) { p.cue.gameObject.SetActive(vulnerable); if (vulnerable) p.cueRt.localScale = Vector3.one * 1.5f; }
            if (vulnerable) p.cueRt.localScale = Vector3.Lerp(p.cueRt.localScale, Vector3.one * (1f + 0.1f * Mathf.Abs(Mathf.Sin(t * 8f))), 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));

            Vector2 size = rt.rect.size;
            Vector2 half = size * 0.5f;
            Vector3 sp = cam.WorldToViewportPoint(TargetOf(r));
            bool behind = sp.z < 0f;
            Vector2 local = new Vector2((sp.x - 0.5f) * size.x, (sp.y - 0.5f) * size.y);
            if (behind) local = -local;
            Vector2 lim = half - new Vector2(edgePad, edgePad + 14f);
            bool onScreen = !behind && Mathf.Abs(local.x) < lim.x && Mathf.Abs(local.y) < lim.y - 60f;
            Vector2 pos;
            float arrowAngle;
            if (onScreen)
            {
                pos = local + new Vector2(0f, 34f);
                arrowAngle = 180f;   // points down at the raider
            }
            else
            {
                Vector2 dir = local.sqrMagnitude < 1f ? Vector2.down : local.normalized;
                if (behind && Mathf.Abs(dir.y) < 0.3f) dir = new Vector2(Mathf.Sign(dir.x), -0.2f).normalized;
                float k = Mathf.Min(lim.x / Mathf.Max(1e-3f, Mathf.Abs(dir.x)), lim.y / Mathf.Max(1e-3f, Mathf.Abs(dir.y)));
                pos = dir * k;
                arrowAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            }
            p.rt.anchoredPosition = Vector2.Lerp(p.rt.anchoredPosition, pos, p.age < 0.05f ? 1f : 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            p.arrowRt.localRotation = Quaternion.Euler(0, 0, arrowAngle);
            // the label hides when the arrow points straight down through it
            bool labelUp = Mathf.Abs(Mathf.DeltaAngle(arrowAngle, 180f)) < 40f;
            p.labelRt.anchoredPosition = new Vector2(0f, labelUp ? 56f : -56f);
            float pulse = paused ? 1f : raiding ? 1f + 0.12f * Mathf.Abs(Mathf.Sin(t * 7f)) : 1f + 0.06f * Mathf.Sin(t * 4f);
            float pop = Ease.OutBack(Mathf.Clamp01(p.age / 0.22f), 2.2f);
            p.rt.localScale = Vector3.one * pulse * pop;
            LastPipPosition = p.rt.anchoredPosition;
            if (first)
            {
                FirstLabel = label;
                FirstRingFill = fill;
                FirstRingFrozen = paused;
                FirstRingColor = clockCol;
                FirstGrabCue = vulnerable;
            }
        }
    }
}
