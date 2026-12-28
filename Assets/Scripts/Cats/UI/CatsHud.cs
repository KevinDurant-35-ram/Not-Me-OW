using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun.Cats
{
    /// <summary>The whole interface of the Cats scene: shared clock and renovation bar, two player halves, join, countdown, pause, results.</summary>
    public class CatsHud : MonoBehaviour
    {
        public Font semi, bold;
        public Sprite[] sprites;

        CatsRound R => CatsRound.Instance;
        MatchStateController MS => MatchStateController.Instance;
        RectTransform canvas, top, shiftPanel, message, join, results, finale, divider, prankPanel;
        CatsPlayerHud[] halves;
        public CatsPlayerHud[] Halves => halves;
        public RectTransform TopPanel => top;
        Text time, timeCap, percent, shiftText, messageText, count, finPercent, soloText;
        Image barFill, barEdge, messageIcon, flash, stamp, finFill, fade;
        RawImage photo;
        readonly List<(Image box, Text text, Image icon)> pranks = new List<(Image, Text, Image)>();
        readonly Text[] joinName = new Text[2], joinHow = new Text[2], joinKeys = new Text[2];
        readonly Text[] resName = new Text[2], resLine = new Text[2];
        Text resTitle, resSub, resAsk, resPhotoCap; readonly List<(Image box, Text text)> resPranks = new List<(Image, Text)>();
        float messageUntil, prankUntil, lastPercent, barPulse; int lastCount = -1; bool rushed, crossed;

        void Start()
        {
            CatsUi.Init(semi, bold, sprites);
            var go = new GameObject("CatsCanvas", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 10;
            var s = go.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1600f, 900f); s.matchWidthOrHeight = 0.5f;
            canvas = (RectTransform)go.transform;
            halves = new[] { new CatsPlayerHud(canvas, R.allCats[0]), new CatsPlayerHud(canvas, R.allCats[1]) };
            divider = CatsUi.Rect(canvas, "Divider", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(4f, 0f));
            divider.anchorMax = new Vector2(0.5f, 1f); CatsUi.Img(divider, null, CatsUi.Charcoal);
            BuildTop(); BuildPranks(); BuildMessage(); BuildJoin(); BuildFinale(); BuildResults(); gameObject.AddComponent<Menu.CatsPause>();
            count = CatsUi.Label(canvas, "", 190, CatsUi.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(600f, 240f), true); CatsUi.Rim(count, 4f);
            flash = CatsUi.Img(CatsUi.Fill(canvas, "Flash", Vector2.zero, Vector2.one), null, Color.clear);
            Mood = new PainterMood(); Wreckage.Ripped += OnRip; CatsBus.Callout += OnCallout; CatsBus.Did += OnDid; R.PhaseChanged += OnPhase; R.Pranks.Completed += OnPrank;
            GameEventBus.Subscribe<BlackoutEvent>(OnBlackout); Loc.Changed += Relang;
            OnPhase(R.Phase);
        }

        /// <summary>Lines with numbers in them that are not written every frame.</summary>
        void Relang() { shiftText.text = ShiftLine; lastMood = null; }
        string ShiftLine => Loc.F("СМЕНА {0}", "<color=#F1C478>" + (CatsHouse.On && CatsHouse.Day < CatsHouse.Days ? CatsHouse.Day + 1 + "/" + CatsHouse.Days : R.Shift.ToString()) + "</color>");

        void OnDestroy()
        {
            Loc.Changed -= Relang; Mood?.Dispose(); Mood = null; Wreckage.Ripped -= OnRip; CatsBus.Callout -= OnCallout; CatsBus.Did -= OnDid; GameEventBus.Unsubscribe<BlackoutEvent>(OnBlackout);
            if (R != null) { R.PhaseChanged -= OnPhase; if (R.Pranks != null) R.Pranks.Completed -= OnPrank; }
        }

        // ------------------------------------------------------------------ construction
        static readonly Vector2 TC = new Vector2(0.5f, 1f), TL = new Vector2(0f, 1f), MC = new Vector2(0.5f, 0.5f), BC = new Vector2(0.5f, 0f), BL = Vector2.zero, TR = Vector2.one;

        /// <summary>Clock, and under it his job: a strip of wallpaper that a roller lays from left to right. Cats tear pieces off its end.</summary>
        void BuildTop()
        {
            top = CatsUi.Rect(canvas, "Top", TC, TC, new Vector2(0f, -8f), new Vector2(BarWide, 120f));
            time = CatsUi.Label(top, "01:00", CatsUi.Big + 4, CatsUi.Cream, TextAnchor.UpperCenter, TC, new Vector2(0f, 6f), new Vector2(200f, 60f), true); CatsUi.Rim(time, 3f);
            timeCap = CatsUi.Label(top, "", CatsUi.Small, CatsUi.Cream, TextAnchor.MiddleLeft, TC, new Vector2(74f, -28f), new Vector2(150f, 24f), true); CatsUi.Rim(timeCap, 1.5f);
            var frame = CatsUi.Rect(top, "Frame", TC, TC, new Vector2(0f, -53f), new Vector2(BarWide + 8f, 42f)); CatsUi.Img(frame, "p_solid", CatsUi.Charcoal, true);
            var bar = CatsUi.Rect(frame, "Bar", MC, MC, Vector2.zero, new Vector2(BarWide, 34f)); var raw = CatsUi.Img(bar, "ui_raw", Color.white); raw.type = Image.Type.Tiled; raw.pixelsPerUnitMultiplier = 2f; this.bar = bar;
            barFill = CatsUi.Img(CatsUi.Fill(bar, "Fill", Vector2.zero, new Vector2(0f, 1f)), "ui_paper", Color.white); barFill.type = Image.Type.Tiled; barFill.pixelsPerUnitMultiplier = 2f;
            barTear = CatsUi.Img(CatsUi.Rect(bar, "Tear", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(12f, 34f)), "ui_tear", Color.white);
            percent = CatsUi.Label(bar, "0%", CatsUi.Title - 4, CatsUi.Charcoal, TextAnchor.MiddleRight, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(80f, 34f), true);
            var pass = CatsUi.Rect(bar, "Pass", new Vector2(0.75f, 0.5f), MC, new Vector2(0f, -3f), new Vector2(5f, 48f)); CatsUi.Img(pass, null, CatsUi.Charcoal); CatsUi.Img(CatsUi.Rect(pass, "In", MC, MC, Vector2.zero, new Vector2(2.4f, 44f)), null, CatsUi.Amber);
            passCap = CatsUi.Label(bar, "сдача 75%", CatsUi.Small, CatsUi.Amber, TextAnchor.UpperCenter, new Vector2(0.75f, 0f), new Vector2(0f, -10f), new Vector2(120f, 22f), true); CatsUi.Rim(passCap, 1.5f);
            barEdge = CatsUi.Img(CatsUi.Rect(bar, "Roller", new Vector2(0f, 0.5f), new Vector2(0.28f, 0.5f), Vector2.zero, new Vector2(44f, 56f)), "ui_roller", Color.white);
            for (int i = 0; i < bits.Length; i++)
            {
                var b = bits[i] = new Bit { img = CatsUi.Img(CatsUi.Rect(top, "Bit" + i, TC, MC, Vector2.zero, new Vector2(30f, 30f)), "ui_bit", Color.white) };
                b.text = CatsUi.Label(b.img.transform, "", CatsUi.Body, Color.white, TextAnchor.MiddleLeft, new Vector2(1f, 0.5f), new Vector2(2f, 0f), new Vector2(70f, 26f), true); CatsUi.Rim(b.text, 1.8f); CatsUi.Show(b.img, false);
            }
            mood = CatsUi.Rect(top, "Mood", TC, new Vector2(0f, 1f), new Vector2(-BarWide * 0.5f - 6f, -94f), new Vector2(200f, 44f)); CatsUi.Scrap(mood);
            moodIcon = CatsUi.Img(CatsUi.Rect(mood, "Icon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(13f, 1f), new Vector2(24f, 24f)), null, CatsUi.Charcoal);
            moodText = CatsUi.Label(mood, "", CatsUi.Body - 2, CatsUi.Charcoal, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(42f, 1f), new Vector2(200f, 30f), true);
            shiftPanel = CatsUi.Rect(canvas, "Shift", TL, TL, new Vector2(18f, -14f), new Vector2(136f, 34f));
            shiftText = CatsUi.Label(shiftPanel, "СМЕНА 1", CatsUi.Body - 2, CatsUi.Cream, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(130f, 36f), true);
            shiftText.supportRichText = true; CatsUi.Rim(shiftText, 1.8f);
        }

        const float BarWide = 440f;
        class Bit { public Image img; public Text text; public Vector2 at, v; public float born = -9f, spin; }
        readonly Bit[] bits = new Bit[8]; int nextBit; readonly float[] owed = new float[2];
        RectTransform bar, mood, act; Image barTear, moodIcon; Text moodText, passCap; float moodPop; string lastMood;
        /// <summary>What the painter is up to and why he came; the player halves read it too.</summary>
        public static PainterMood Mood { get; private set; }

        /// <summary>The same moment the paper comes off the wall a piece comes off the bar, in the colour of the cat that did it.</summary>
        void OnRip(PlayerCat c, Vector3 at, float share, RipSize size)
        {
            if (R.Phase != CatsPhase.Playing || c == null) return;
            owed[c.slot] += share * 100f; int whole = Mathf.FloorToInt(owed[c.slot]);
            var b = bits[nextBit]; nextBit = (nextBit + 1) % bits.Length;
            float s = size == RipSize.Small ? 24f : size == RipSize.Strip ? 38f : 54f;
            b.img.rectTransform.sizeDelta = new Vector2(s, s); b.born = Time.time; b.spin = Random.Range(-260f, 260f);
            b.at = new Vector2((MS.GlobalProgress - 0.5f) * BarWide, -74f); b.v = new Vector2(Random.Range(20f, 90f) * (c.slot == 0 ? -1f : 1f), Random.Range(60f, 120f));
            b.text.text = whole >= 1 ? "−" + whole + "%" : ""; b.text.color = c.color; if (whole >= 1) owed[c.slot] -= whole;
            b.img.color = Color.white; CatsUi.Show(b.img, true); barPulse = 1f;
        }

        void TickBits()
        {
            foreach (var b in bits)
            {
                if (!b.img.gameObject.activeSelf) continue;
                float a = (Time.time - b.born) / 1.1f; if (a >= 1f || R.Phase != CatsPhase.Playing) { CatsUi.Show(b.img, false); continue; }
                b.v.y -= 420f * Time.deltaTime; b.at += b.v * Time.deltaTime; b.img.rectTransform.anchoredPosition = b.at;
                b.img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, b.spin * a); b.text.rectTransform.rotation = Quaternion.identity;
                float k = a > 0.7f ? (1f - a) / 0.3f : 1f; b.img.color = new Color(1f, 1f, 1f, k); var t = b.text.color; t.a = k; b.text.color = t;
            }
        }

        void TickMood()
        {
            Mood.Tick(R.painter); bool go = Mood.Working, stop = !go && !Mood.Between;
            string what = Loc.T(Mood.Text), s = stop && what.Length > 1 ? Loc.F("Стоп! {0}", what) : what;
            if (s != lastMood) { lastMood = s; moodText.text = s; moodIcon.sprite = CatsUi.Icon(Mood.Icon); mood.sizeDelta = new Vector2(58f + CatsUi.Width(moodText), 44f); if (stop) moodPop = 1f; }
            Color ink = CatsUi.Ink(go ? CatsUi.Brick : stop ? CatsUi.Sage : CatsUi.Cream); moodText.color = moodIcon.color = ink;
            moodPop = Mathf.MoveTowards(moodPop, 0f, Time.deltaTime * 4f); mood.localScale = Vector3.one * (1f + 0.18f * moodPop);
            // the roller rolls on the strip while he works and hangs off it when he does not
            float lift = go ? 0f : 1f, k = 1f - Mathf.Exp(-12f * Time.deltaTime); var rt = barEdge.rectTransform;
            rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, go ? new Vector2(0f, Mathf.Sin(Time.time * 9f) * 7f) : new Vector2(16f, 13f), k);
            rt.localRotation = Quaternion.Slerp(rt.localRotation, Quaternion.Euler(0f, 0f, lift * -38f), k);
            barEdge.color = Color.Lerp(barEdge.color, new Color(1f, 1f, 1f, go ? 1f : 0.55f), k); CatsUi.Show(barTear, !go);
        }

        void BuildPranks()
        {
            prankPanel = CatsUi.Rect(canvas, "Pranks", TL, TL, new Vector2(18f, -52f), new Vector2(396f, 150f)); CatsUi.Scrap(prankPanel); prankPanel.localRotation = Quaternion.Euler(0f, 0f, 1.2f);
            CatsUi.Label(prankPanel, "Три пакости", CatsUi.Body, CatsUi.Charcoal, TextAnchor.UpperLeft, TL, new Vector2(20f, -13f), new Vector2(200f, 26f), true);
            for (int i = 0; i < 3; i++)
            {
                var ic = CatsUi.Img(CatsUi.Rect(prankPanel, "I" + i, TL, TL, new Vector2(18f, -42f - i * 31f), new Vector2(26f, 26f)), null, CatsUi.Charcoal);
                var t = CatsUi.Label(prankPanel, "", CatsUi.Body - 2, CatsUi.Charcoal, TextAnchor.MiddleLeft, TL, new Vector2(52f, -55f - i * 31f), new Vector2(280f, 26f));
                var b = CatsUi.Img(CatsUi.Rect(prankPanel, "B" + i, TL, new Vector2(0f, 0.5f), new Vector2(46f, -55f - i * 31f), new Vector2(200f, 26f)), "ui_claws", CatsUi.Ink(CatsUi.Brick));
                pranks.Add((b, t, ic));
            }
        }

        void BuildMessage()
        {
            message = CatsUi.Rect(canvas, "Message", TC, TC, new Vector2(0f, -146f), new Vector2(260f, 54f)); CatsUi.Scrap(message);
            messageIcon = CatsUi.Img(CatsUi.Rect(message, "Icon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(17f, 0f), new Vector2(29f, 29f)), null, CatsUi.Brick);
            messageText = CatsUi.Label(message, "", CatsUi.Body, CatsUi.Charcoal, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(54f, 0f), new Vector2(300f, 40f), true);
            message.gameObject.SetActive(false);
        }

        public void Say(string icon, string text, Color c, float seconds = 2.2f)
        {
            messageIcon.sprite = CatsUi.Icon(icon); messageIcon.color = CatsUi.Ink(c); messageText.text = Loc.T(text);
            message.sizeDelta = new Vector2(76f + CatsUi.Width(messageText), 54f);
            messageUntil = Time.unscaledTime + seconds; message.gameObject.SetActive(true); message.localScale = Vector3.one * 1.2f;
        }

        void BuildJoin()
        {
            join = CatsUi.Fill(canvas, "Join", Vector2.zero, Vector2.one);
            var t = CatsUi.Rect(join, "Title", TC, TC, new Vector2(0f, -34f), new Vector2(760f, 140f)); CatsUi.Scrap(t);
            CatsUi.Label(t, "NOT ME-OW", 54, CatsUi.Charcoal, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(700f, 60f), true);
            CatsUi.Label(t, "Дерите обои, пока маляр не доклеил. К звонку должно быть меньше 75%.", CatsUi.Body, CatsUi.Charcoal, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(700f, 30f));
            for (int i = 0; i < 2; i++)
            {
                var p = CatsUi.Rect(join, "Slot" + i, new Vector2(0.25f + 0.5f * i, 0f), BC, new Vector2(0f, 44f), new Vector2(560f, 216f)); CatsUi.Scrap(p);
                joinName[i] = CatsUi.Label(p, R.allCats[i].displayName, CatsUi.Title + 6, CatsUi.Ink(R.allCats[i].color), TextAnchor.UpperCenter, TC, new Vector2(0f, -16f), new Vector2(500f, 44f), true);
                joinHow[i] = CatsUi.Label(p, "", CatsUi.Body, CatsUi.Charcoal, TextAnchor.UpperCenter, TC, new Vector2(0f, -62f), new Vector2(520f, 60f));
                joinKeys[i] = CatsUi.Label(p, "", CatsUi.Body - 2, CatsUi.Charcoal, TextAnchor.UpperCenter, TC, new Vector2(0f, -100f), new Vector2(530f, 100f)); joinKeys[i].supportRichText = true;
            }
            var esc = CatsUi.Label(join, "Esc / B: назад", CatsUi.Small, CatsUi.Cream, TextAnchor.UpperLeft, TL, new Vector2(24f, -20f), new Vector2(200f, 24f)); CatsUi.Rim(esc, 1.5f);
            soloText = CatsUi.Label(join, "", CatsUi.Title, CatsUi.Cream, TextAnchor.MiddleCenter, BC, new Vector2(0f, 282f), new Vector2(800f, 40f), true); CatsUi.Rim(soloText);
        }

        void BuildFinale()
        {
            finale = CatsUi.Fill(canvas, "Finale", Vector2.zero, Vector2.one);
            foreach (float y in new[] { 0f, 1f }) { var b = CatsUi.Rect(finale, "Bar", new Vector2(0f, y), new Vector2(0.5f, y), Vector2.zero, new Vector2(0f, 64f)); b.anchorMax = new Vector2(1f, y); CatsUi.Img(b, null, CatsUi.Charcoal); }
            var p = CatsUi.Rect(finale, "Panel", TL, TL, new Vector2(48f, -96f), new Vector2(460f, 122f)); CatsUi.Scrap(p);
            CatsUi.Label(p, "Ремонт готов на", CatsUi.Body, CatsUi.Charcoal, TextAnchor.MiddleLeft, new Vector2(0f, 0.68f), new Vector2(22f, 0f), new Vector2(240f, 30f));
            finPercent = CatsUi.Label(p, "0%", 56, CatsUi.Charcoal, TextAnchor.MiddleRight, new Vector2(1f, 0.64f), new Vector2(-22f, 0f), new Vector2(200f, 60f), true);
            var bar = CatsUi.Rect(p, "Bar", new Vector2(0.5f, 0f), BC, new Vector2(0f, 22f), new Vector2(404f, 24f)); var raw = CatsUi.Img(bar, "ui_raw", Color.white); raw.type = Image.Type.Tiled; raw.pixelsPerUnitMultiplier = 2f;
            finFill = CatsUi.Img(CatsUi.Fill(bar, "Fill", Vector2.zero, new Vector2(0f, 1f)), "ui_paper", Color.white); finFill.type = Image.Type.Tiled; finFill.pixelsPerUnitMultiplier = 2f;
            CatsUi.Img(CatsUi.Rect(bar, "Pass", new Vector2(0.75f, 0.5f), MC, Vector2.zero, new Vector2(4f, 34f)), null, CatsUi.Charcoal);
            act = CatsUi.Rect(finale, "Act", new Vector2(0.17f, 0.56f), MC, Vector2.zero, new Vector2(500f, 250f)); CatsUi.Scrap(act); act.localRotation = Quaternion.Euler(0f, 0f, -3f);      // the inspector's paper: red ink must read on red walls too
            stamp = CatsUi.Img(CatsUi.Rect(finale, "Stamp", new Vector2(0.17f, 0.56f), MC, Vector2.zero, new Vector2(430f, 190f)), "ui_stamp_bad", Color.white); stamp.preserveAspect = true;
            stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 7f);
        }

        void BuildResults()
        {
            results = CatsUi.Fill(canvas, "Results", Vector2.zero, Vector2.one);
            fade = CatsUi.Img(CatsUi.Fill(results, "Back", Vector2.zero, Vector2.one), null, new Color(0.14f, 0.157f, 0.133f, 0.86f));
            var frame = CatsUi.Rect(results, "Photo", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(84f, 24f), new Vector2(690f, 520f)); CatsUi.Img(frame, "p_solid", CatsUi.Cream, true);
            frame.localRotation = Quaternion.Euler(0f, 0f, 3f);
            photo = CatsUi.Fill(frame, "Img", Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>(); photo.raycastTarget = false;
            photo.rectTransform.offsetMin = new Vector2(18f, 82f); photo.rectTransform.offsetMax = new Vector2(-18f, -18f);
            resPhotoCap = CatsUi.Label(frame, "", CatsUi.Title, CatsUi.Charcoal, TextAnchor.MiddleCenter, BC, new Vector2(0f, 42f), new Vector2(640f, 50f), true);
            float x = 850f;
            resTitle = CatsUi.Label(results, "", 66, CatsUi.Cream, TextAnchor.UpperLeft, TL, new Vector2(x, -120f), new Vector2(680f, 80f), true);
            resSub = CatsUi.Label(results, "", CatsUi.Body + 2, CatsUi.Muted, TextAnchor.UpperLeft, TL, new Vector2(x + 2f, -200f), new Vector2(660f, 34f));
            for (int i = 0; i < 2; i++)
            {
                var p = CatsUi.Rect(results, "Cat" + i, TL, TL, new Vector2(x, -256f - i * 108f), new Vector2(660f, 102f)); CatsUi.Scrap(p);
                resName[i] = CatsUi.Label(p, "", CatsUi.Title, CatsUi.Ink(R.allCats[i].color), TextAnchor.UpperLeft, TL, new Vector2(24f, -11f), new Vector2(600f, 36f), true);
                resLine[i] = CatsUi.Label(p, "", CatsUi.Body, CatsUi.Charcoal, TextAnchor.UpperLeft, TL, new Vector2(24f, -51f), new Vector2(620f, 30f));
            }
            var list = CatsUi.Rect(results, "PrankScrap", TL, TL, new Vector2(x, -478f), new Vector2(430f, 142f)); CatsUi.Scrap(list); list.localRotation = Quaternion.Euler(0f, 0f, -0.8f);
            for (int i = 0; i < 3; i++)
            {
                var t = CatsUi.Label(list, "", CatsUi.Body + 1, CatsUi.Charcoal, TextAnchor.MiddleLeft, TL, new Vector2(26f, -34f - i * 37f), new Vector2(380f, 30f));
                var b = CatsUi.Img(CatsUi.Rect(list, "PB" + i, TL, new Vector2(0f, 0.5f), new Vector2(20f, -34f - i * 37f), new Vector2(200f, 28f)), "ui_claws", CatsUi.Ink(CatsUi.Brick));
                resPranks.Add((b, t));
            }
            resAsk = CatsUi.Label(results, "", CatsUi.Title + 4, CatsUi.Amber, TextAnchor.UpperLeft, TL, new Vector2(x, -640f), new Vector2(660f, 120f), true);
            resAsk.supportRichText = true; resAsk.lineSpacing = 1.15f;
        }

        // ------------------------------------------------------------------ events
        void OnCallout(Vector3 p, string s, Color c) { foreach (var h in halves) h.Call3D(p, s, c); }

        void OnDid(Feat f, PlayerCat c, float n)
        {
            if (R.Phase != CatsPhase.Playing || c == null) return;
            if (f == Feat.Stole) Say(CatsHouse.On && CatsHouse.Instance.HasThing ? CatsHouse.Icons[(int)CatsHouse.Instance.Kind] : "roller", CatsHouse.On && CatsHouse.Instance.HasThing && !CatsHouse.Instance.Home && c.Paw.Loot == CatsHouse.Instance.Loot ? "Неси на чердак!" : "Без валика он не работает!", CatsUi.Sage);
            else if (f == Feat.Caught && R.cats.Length > 1) Say("caught", Mood.Why(c) != null ? Loc.F("{0} попался: он {1}", Loc.T(c.displayName), Loc.T(Mood.Why(c))) : Loc.F("{0} попался. Вытащи!", Loc.T(c.displayName)), CatsUi.Brick, 2.6f);
            else if (f == Feat.Framed) Say("caught", "Подстава!", CatsUi.Amber);
        }

        void OnBlackout(BlackoutEvent e) { if (R.Phase == CatsPhase.Playing) Say("bolt", e.active ? "Темно. Он почти слепой!" : "Свет починили", e.active ? CatsUi.Sage : CatsUi.Brick); }
        void OnPrank(PrankList.Prank p) { Say("check", Loc.F("Пакость: {0}", Loc.T(p.text)), CatsUi.Sage, 2.6f); prankUntil = Time.unscaledTime + 2.6f; AudioManager.Play(Sfx.StageDone); }

        void OnPhase(CatsPhase p)
        {
            bool play = p == CatsPhase.Playing || p == CatsPhase.Countdown;
            CatsUi.Show(join, p == CatsPhase.Join); CatsUi.Show(finale, false); CatsUi.Show(results, p == CatsPhase.Results);
            CatsUi.Show(top, play); CatsUi.Show(shiftPanel, play); CatsUi.Show(prankPanel, play && !R.Training); message.gameObject.SetActive(false);
            lastCount = -1; rushed = crossed = false;
            if (p == CatsPhase.Countdown) { prankUntil = Time.unscaledTime + CatsRound.CountdownSeconds + 5f; FillPranks(); shiftText.text = ShiftLine; lastPercent = 0f; }
            if (p == CatsPhase.Evening) { CatsUi.Show(top, false); flash.color = Color.clear; }
            shiftPanel.sizeDelta = new Vector2(R.Training ? 212f : 136f, 34f);
            if (p == CatsPhase.Results) FillResults();
        }

        void FillPranks()
        {
            for (int i = 0; i < pranks.Count; i++)
            {
                bool has = i < R.Pranks.items.Count; var (b, t, ic) = pranks[i];
                CatsUi.Show(t, has); CatsUi.Show(ic, has);
                if (!has) { CatsUi.Show(b, false); continue; }
                var p = R.Pranks.items[i];
                string line = Loc.T(p.text); t.text = p.need > 1.5f && !p.Done ? line + "  " + Mathf.FloorToInt(Mathf.Min(p.have, p.need)) + "/" + (int)p.need : line;
                t.color = p.Done ? new Color(0.14f, 0.157f, 0.133f, 0.5f) : CatsUi.Charcoal; ic.sprite = CatsUi.Icon(p.icon); ic.color = t.color; CatsUi.Show(b, p.Done); if (p.Done) b.rectTransform.sizeDelta = new Vector2(CatsUi.Width(t) + 14f, 26f);
            }
        }

        void FillResults()
        {
            resTitle.text = Loc.T(R.CatsWon ? "РЕМОНТ СОРВАН!" : "МАЛЯР УСПЕЛ"); resTitle.color = R.CatsWon ? CatsUi.Sage : CatsUi.Brick;
            resSub.text = Loc.F("Готово {0}. {1}", Pct(R.FinalPercent), Loc.T(R.CatsWon ? "Инспектор в ярости, коты ни при чём." : "Инспектор доволен. Коты наказаны ужином без добавки."));
            var house = CatsHouse.Instance; bool story = CatsHouse.On && (house.Lost || house.Brought.HasValue);
            if (story) resSub.text = Loc.F("Готово {0}. {1}", Pct(R.FinalPercent), house.Lost ? Loc.F("{0}: пока у маляра.", Loc.T(CatsHouse.Name(house.Kind))) : Loc.F("В доме котов новая вещь ({0} из {1}).", CatsHouse.Day, CatsHouse.Days));
            photo.texture = R.finale.Photo; photo.color = R.finale.Photo != null ? Color.white : Color.gray;
            resPhotoCap.text = Loc.T(R.CatsWon ? "«Они просто сидели»" : "«Образцовый ремонт»");
            for (int i = 0; i < 2; i++)
            {
                bool on = i < R.inputs.Count || R.Headless; resName[i].transform.parent.gameObject.SetActive(on);
                var t = R.tally[i];
                resName[i].text = Loc.T(R.allCats[i].displayName) + "  ·  " + Loc.T(R.Title(i));
                resLine[i].text = Loc.F("Испорчено {0} м²     Попался {1}     Спас {2}     Подстроил {3}", Mathf.RoundToInt(t.damage), t.caught, t.rescued, t.gags);
            }
            for (int i = 0; i < resPranks.Count; i++)
            {
                bool has = i < R.Pranks.items.Count; var (b, t) = resPranks[i]; CatsUi.Show(t, has); CatsUi.Show(b, has && R.Pranks.items[i].Done);
                if (!has) continue;
                var p = R.Pranks.items[i]; t.text = Loc.T(p.text); t.color = p.Done ? new Color(0.14f, 0.157f, 0.133f, 0.55f) : CatsUi.Charcoal; b.rectTransform.sizeDelta = new Vector2(CatsUi.Width(t) + 14f, 28f);
            }
            var k = R.inputs.Count > 0 ? R.inputs[0] : null;
            string ask = story && house.Finished ? "Дом готов! Поиграем ещё?\n" : story && !house.Lost ? "Дальше: следующая смена\n" : story ? "Попробуем ещё раз?\n" : null;
            if (ask != null) resAsk.text = Loc.F(ask + "<size=24><color=#F4EDDB>{0} — поехали!     {1} — сменить игроков</color></size>", k != null ? k.Key(CatAction.Confirm) : "", k != null ? k.Key(CatAction.Meow) : "");
            else resAsk.text = Loc.F("Ещё смену?\n<size=24><color=#F4EDDB>{0} — ещё!     {1} — сменить игроков</color></size>", k != null ? k.Key(CatAction.Confirm) : "", k != null ? k.Key(CatAction.Meow) : "");
        }

        static string Pct(float v) => Mathf.FloorToInt(v * 100f + 0.0001f) + "%";

        // ------------------------------------------------------------------ tick
        void LateUpdate()
        {
            if (halves == null) return;
            float ud = Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            var phase = R.Phase; bool playing = phase == CatsPhase.Playing && !R.Paused;
            foreach (var h in halves) h.Tick(playing && !h.Cinema);
            prankPanel.localScale = halves[0].Cinema ? Vector3.zero : Vector3.one;
            CatsUi.Show(divider, (phase == CatsPhase.Join) || (R.cats.Length > 1 && (phase == CatsPhase.Playing || phase == CatsPhase.Countdown)) || (phase == CatsPhase.Finale && !R.finale.cam.enabled && R.cats.Length > 1));
            if (message.gameObject.activeSelf) { message.localScale = Vector3.Lerp(message.localScale, Vector3.one, 1f - Mathf.Exp(-14f * ud)); if (Time.unscaledTime > messageUntil) message.gameObject.SetActive(false); }
            flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - (Time.unscaledTime - R.finale.FlashAt) / 0.45f) * (phase == CatsPhase.Finale || phase == CatsPhase.Results ? 1f : 0f));
            count.text = "";
            switch (phase)
            {
                case CatsPhase.Join: TickJoin(); break;
                case CatsPhase.Countdown: TickTop(CatsHouse.Length); TickCountdown(); break;
                case CatsPhase.Playing: TickTop(MS.TimeRemaining); if (R.PhaseTime < 0.7f && !R.Paused && !R.Training) { count.text = Loc.T("ДЕРИ!"); count.color = CatsUi.Brick; count.rectTransform.localScale = Vector3.one * (1f + 0.25f * R.PhaseTime); } break;
                case CatsPhase.Finale: TickFinale(); break;
                case CatsPhase.Results: results.localScale = Vector3.one; break;
            }
        }

        void TickTop(float left)
        {
            float sec = Mathf.Ceil(Mathf.Max(0f, left));
            bool rush = left <= 15f;
            time.text = ((int)sec / 60).ToString("00") + ":" + ((int)sec % 60).ToString("00");
            time.color = rush ? CatsUi.Brick : CatsUi.Cream; timeCap.text = rush ? Loc.T("финал!") : ""; timeCap.color = CatsUi.Brick;
            time.rectTransform.localScale = Vector3.one * (rush ? 1f + 0.08f * Mathf.Max(0f, 1f - Mathf.Repeat(-left, 1f) * 4f) : 1f);
            if (R.Training)
            {
                time.text = "--"; time.color = CatsUi.Cream; timeCap.text = Loc.T("не спеши"); time.rectTransform.localScale = Vector3.one;
                shiftText.text = Loc.F("ОБУЧЕНИЕ {0}", "<color=#F1C478>" + Coach.CatsLesson.Progress + "</color>");
            }
            else if (CatsHouse.Held || R.Phase == CatsPhase.Countdown && CatsHouse.On && CatsHouse.Day == 0) { time.text = "--"; time.color = CatsUi.Cream; timeCap.text = Loc.T("не спеши"); timeCap.color = CatsUi.Cream; time.rectTransform.localScale = Vector3.one; }
            float p = MS.GlobalProgress; bool bad = p >= 0.75f;
            barPulse = Mathf.MoveTowards(barPulse, 0f, Time.deltaTime * 3f);
            lastPercent = p;
            barFill.rectTransform.anchorMax = new Vector2(p, 1f); barFill.color = Color.Lerp(Color.white, bad ? new Color(1f, 0.62f, 0.52f) : Color.white, 1f);
            barEdge.rectTransform.anchorMin = barEdge.rectTransform.anchorMax = new Vector2(p, 0.5f); barTear.rectTransform.anchorMin = barTear.rectTransform.anchorMax = new Vector2(p, 0.5f);
            bar.localScale = new Vector3(1f, 1f + barPulse * 0.12f, 1f);
            percent.text = Pct(p); bool room = p > 0.24f; percent.rectTransform.anchorMin = percent.rectTransform.anchorMax = new Vector2(p, 0.5f);
            percent.rectTransform.pivot = new Vector2(room ? 1f : 0f, 0.5f); percent.alignment = room ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft; percent.rectTransform.anchoredPosition = new Vector2(room ? -20f : 40f, 0f);
            passCap.color = bad ? CatsUi.Brick : CatsUi.Amber; passCap.text = Loc.T(bad ? "он сдаёт работу!" : "сдача 75%");
            TickMood(); TickBits();
            if (R.Phase != CatsPhase.Playing || R.Training) return;
            if (!rushed && left <= 15f) { rushed = true; Say("clock", bad ? "15 секунд! Ломайте всё!" : "15 секунд! Не дайте починить!", CatsUi.Brick); }
            else if (!crossed && bad) { crossed = true; Say("roller", "Он перешёл 75%!", CatsUi.Brick); }
            else if (crossed && p < 0.72f) crossed = false;
            if (Coach.CatsGuide.Busy) prankUntil = Time.unscaledTime + 5f;                  // the three extra tasks come after the guide
            bool show = Time.unscaledTime < prankUntil && !Coach.CatsGuide.Busy;
            float x = Mathf.Lerp(prankPanel.anchoredPosition.x, show ? 18f : -440f, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            prankPanel.anchoredPosition = new Vector2(x, -52f);
            FillPranks();
        }

        void TickCountdown()
        {
            float t = R.PhaseTime; int n = t < 0.2f ? 4 : 3 - Mathf.FloorToInt((t - 0.2f) / 1f);
            prankPanel.anchoredPosition = new Vector2(Coach.CatsGuide.Due ? -440f : 18f, -52f);
            if (n < 1 || n > 3) return;
            if (n != lastCount) { lastCount = n; AudioManager.Play(Sfx.Tick, null, 1f, 0.8f); }
            float k = Mathf.Repeat(t - 0.2f, 1f);
            count.text = n.ToString(); count.color = CatsUi.Cream; count.rectTransform.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(1.7f, 1f, k / 0.15f) : 1f);
        }

        void TickJoin()
        {
            for (int i = 0; i < 2; i++)
            {
                bool on = i < R.inputs.Count;
                if (on)
                {
                    var k = R.inputs[i];
                    joinHow[i].text = Loc.F("{0}: готов!", k.DeviceName); joinHow[i].color = CatsUi.Ink(CatsUi.Sage);
                    joinKeys[i].text = Loc.F("{0} драть     {4} брать, толкать, спасать\n{1} прыжок     {2} мяу     {3} невинный вид", B(k.Key(CatAction.Paw)), B(k.Key(CatAction.Jump)), B(k.Key(CatAction.Meow)), B(k.Key(CatAction.Innocent)), B(k.Key(CatAction.Use)));
                }
                else
                {
                    bool next = i == R.inputs.Count;
                    joinHow[i].text = Loc.T(next ? "Нажми, чтобы войти" : "Ждёт второго кота"); joinHow[i].color = next ? CatsUi.Ink(CatsUi.Brick) : CatsUi.Charcoal;
                    joinKeys[i].text = next ? Loc.F("Клавиатура и мышь: {0}     Геймпад: {1}\nСтрелки: {2}", B(Loc.T("Пробел")), B("A"), B("Enter")) : "";
                }
            }
            float a = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 4f);
            soloText.text = R.inputs.Count == 0 ? "" : R.inputs.Count == 1 ? Loc.F("Второй кот, входи! Или {0}: начать одному", R.inputs[0].Key(CatAction.Confirm)) + Learn() : Loc.F("{0} / {1}: поехали!", R.inputs[0].Key(CatAction.Confirm), R.inputs[1].Key(CatAction.Confirm)) + Learn();
            soloText.supportRichText = true;
            soloText.color = new Color(CatsUi.Cream.r, CatsUi.Cream.g, CatsUi.Cream.b, a);
        }

        /// <summary>The first start is the practice shift by itself; later it is one key away.</summary>
        string Learn() => Coach.CatsGuide.Use ? Coach.CatsGuide.Taught ? Loc.F("     {0}: с подсказками", R.inputs[0].Key(CatAction.Innocent)) : "" : Coach.CatsLesson.Seen ? Loc.F("     {0}: обучение", R.inputs[0].Key(CatAction.Innocent)) : Loc.T("<size=22>     Сначала минутка обучения</size>");

        static string B(string s) => "<b><color=#9C3A22>" + s + "</color></b>";

        void TickFinale()
        {
            CatsUi.Show(finale, R.finale.cam.enabled);
            if (!R.finale.cam.enabled) { count.text = R.PhaseTime < 1.2f ? Loc.T("ЗВОНОК!") : ""; count.color = CatsUi.Cream; count.rectTransform.localScale = Vector3.one * 0.8f; return; }
            float p = R.FinalPercent * R.finale.Count;
            finPercent.text = Pct(p); finFill.rectTransform.anchorMax = new Vector2(p, 1f); finFill.color = p >= 0.75f ? new Color(1f, 0.62f, 0.52f) : Color.white; finPercent.color = CatsUi.Ink(p >= 0.75f ? CatsUi.Brick : CatsUi.Sage);
            bool v = R.finale.Verdict;
            CatsUi.Show(stamp, v); CatsUi.Show(act, v);
            if (!v) { stamp.rectTransform.localScale = Vector3.one * 2.2f; return; }
            stamp.sprite = CatsUi.Sprite((R.CatsWon ? "ui_stamp_bad" : "ui_stamp_ok") + (Loc.En ? "_en" : "")); stamp.color = R.CatsWon ? new Color(0.80f, 0.20f, 0.14f, 0.94f) : new Color(0.20f, 0.42f, 0.30f, 0.94f);
            stamp.rectTransform.localScale = Vector3.Lerp(stamp.rectTransform.localScale, Vector3.one, 1f - Mathf.Exp(-24f * Time.unscaledDeltaTime));
        }
    }
}
