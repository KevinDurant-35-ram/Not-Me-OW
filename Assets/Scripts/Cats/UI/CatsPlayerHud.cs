using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun.Cats
{
    /// <summary>One player's half: own cat chip, at most two hints, painter marker, friend marker, callouts in the world.</summary>
    public class CatsPlayerHud
    {
        public readonly RectTransform root;
        readonly PlayerCat cat;
        readonly HintChip state, action, extra;
        readonly RectTransform painterMark, friendMark;
        readonly Image painterIcon, painterPanel, friendIcon, friendArrow, painterArrow, vignette, colorBar;
        readonly Text friendText;
        class Call { public Text t; public Vector3 at; public float born = -9f; }
        readonly Call[] calls = new Call[8];
        int nextCall;
        /// <summary>The coach is already talking about this: do not say it twice.</summary>
        public bool MuteFriend, MuteInnocent;
        /// <summary>This half shows a scene: no chips and markers over it.</summary>
        public bool Cinema;
        float alertPop; int lastAlert;

        public CatsPlayerHud(Transform parent, PlayerCat c)
        {
            cat = c;
            root = CatsUi.Fill(parent, "Half_" + c.slot, new Vector2(c.slot * 0.5f, 0f), new Vector2(c.slot * 0.5f + 0.5f, 1f));
            root.gameObject.AddComponent<RectMask2D>();
            vignette = CatsUi.Img(CatsUi.Fill(root, "Danger", Vector2.zero, Vector2.one), null, Color.clear);
            vignette.sprite = DangerSprite(); vignette.type = Image.Type.Sliced;
            colorBar = CatsUi.Img(CatsUi.Fill(root, "Color", Vector2.zero, new Vector2(1f, 0f)), null, c.color);
            colorBar.rectTransform.sizeDelta = new Vector2(0f, 5f); colorBar.rectTransform.pivot = new Vector2(0.5f, 0f);
            for (int i = 0; i < calls.Length; i++)
            {
                calls[i] = new Call { t = CatsUi.Label(root, "", CatsUi.Title, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, new Vector2(300f, 40f), true) };
                CatsUi.Rim(calls[i].t); calls[i].t.gameObject.SetActive(false);
            }
            painterMark = Marker("Painter", out painterPanel, out painterIcon, out painterArrow);
            friendMark = Marker("Friend", out _, out friendIcon, out friendArrow);
            friendText = CatsUi.Label(friendMark, "", CatsUi.Small, CatsUi.Cream, TextAnchor.UpperCenter, new Vector2(0.5f, 0f), new Vector2(0f, -4f), new Vector2(100f, 20f)); CatsUi.Rim(friendText, 1.5f);
            state = new HintChip(root, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 20f), c.color);
            action = new HintChip(root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 84f), c.color);
            extra = new HintChip(root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 20f), c.color);
        }

        RectTransform Marker(string n, out Image panel, out Image icon, out Image arrow)
        {
            var rt = CatsUi.Rect(root, n, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(62f, 60f));
            panel = CatsUi.Scrap(rt);
            icon = CatsUi.Img(CatsUi.Rect(rt, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 36f)), null, CatsUi.Cream);
            arrow = CatsUi.Img(CatsUi.Rect(rt, "Arrow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f)), "i_arrow", CatsUi.Cream);
            rt.gameObject.SetActive(false);
            return rt;
        }

        static Sprite danger;
        static Sprite DangerSprite()
        {
            if (danger != null) return danger;
            const int S = 64; var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float e = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y)) / 22f; t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - e), 2f))); }
            t.Apply();
            return danger = Sprite.Create(t, new Rect(0, 0, S, S), Vector2.one * 0.5f, 40f, 0, SpriteMeshType.FullRect, Vector4.one * 24f);
        }

        public void Call3D(Vector3 at, string s, Color c)
        {
            var k = calls[nextCall]; nextCall = (nextCall + 1) % calls.Length;
            k.at = at; k.born = Time.time; k.t.text = s; k.t.color = c; k.t.gameObject.SetActive(true);
        }

        /// <summary>World point to this half's canvas. False when behind the camera.</summary>
        public bool Project(Vector3 w, out Vector2 p)
        {
            var cam = cat.cam.cam; Vector3 v = cam.WorldToViewportPoint(w);
            Vector2 size = root.rect.size;
            p = new Vector2(v.x * size.x, v.y * size.y);
            if (v.z < 0f) p = size - p;
            return v.z > 0.1f;
        }

        void Place(RectTransform m, Image arrow, Vector3 world, float alpha)
        {
            bool front = Project(world, out var p);
            Vector2 size = root.rect.size, c = size * 0.5f;
            float mx = 46f, top = 150f, bottom = 150f;
            bool inside = front && p.x > mx && p.x < size.x - mx && p.y > bottom * 0.5f && p.y < size.y - top * 0.8f;
            if (!inside)
            {
                Vector2 d = p - c; if (!front && Mathf.Abs(d.x) < 1f) d.x = 1f;
                float k = Mathf.Min((c.x - mx) / Mathf.Max(1f, Mathf.Abs(d.x)), (c.y - (d.y > 0f ? top : bottom)) / Mathf.Max(1f, Mathf.Abs(d.y)));
                p = c + d * (front ? Mathf.Min(1f, k) : k);
                float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang);
                arrow.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * 37f;
            }
            CatsUi.Show(arrow, !inside);
            m.anchoredPosition = p;
        }

        public void Tick(bool playing)
        {
            CatsUi.Show(root, cat.gameObject.activeSelf);
            if (!cat.gameObject.activeSelf) return;
            bool solo = CatsRound.Instance.cats.Length == 1;
            root.anchorMax = new Vector2(solo ? 1f : cat.slot * 0.5f + 0.5f, 1f);
            foreach (var k in calls)
            {
                if (!k.t.gameObject.activeSelf) continue;
                float a = (Time.time - k.born) / (1.15f + Mathf.Clamp((k.t.text.Length - 14) * 0.06f, 0f, 1.6f));          // a sentence stays longer than a shout
                bool on = playing && a < 1f && Project(k.at + Vector3.up * 0.35f * a, out var p);
                if (!on) { if (a >= 1f || !playing) k.t.gameObject.SetActive(false); else k.t.enabled = false; continue; }
                Project(k.at + Vector3.up * 0.35f * a, out p);
                k.t.enabled = true; k.t.rectTransform.anchoredPosition = p;
                k.t.rectTransform.localScale = Vector3.one * (a < 0.12f ? Mathf.Lerp(0.5f, 1.25f, a / 0.12f) : Mathf.Lerp(1.25f, 1f, (a - 0.12f) * 6f));
                var c = k.t.color; c.a = a > 0.7f ? (1f - a) / 0.3f : 1f; k.t.color = c;
            }
            if (!playing) { state.Hide(); action.Hide(); extra.Hide(); CatsUi.Show(painterMark, false); CatsUi.Show(friendMark, false); vignette.color = Color.clear; return; }
            Painter();
            Friend();
            State();
            Actions();
        }

        void Painter()
        {
            var b = CatsRound.Instance.painter; int alert = b.Alert;
            bool mine = b.Target == cat;
            if (alert != lastAlert) { alertPop = alert > lastAlert ? 1f : 0f; lastAlert = alert; }
            alertPop = Mathf.MoveTowards(alertPop, 0f, Time.deltaTime * 4f);
            bool show = alert > 0 && !cat.Held;
            CatsUi.Show(painterMark, show);
            float near = mine ? Mathf.Clamp01(1.3f - Vector3.Distance(b.transform.position, cat.transform.position) / 7f) : 0f;
            vignette.color = new Color(CatsUi.Brick.r, CatsUi.Brick.g, CatsUi.Brick.b, mine ? 0.12f + 0.4f * near + 0.07f * Mathf.Sin(Time.time * 9f) : 0f);
            if (!show) return;
            Place(painterMark, painterArrow, b.HeadPoint + Vector3.up * 0.62f, 1f);
            painterIcon.sprite = CatsUi.Icon(alert == 2 ? "alert" : "question");
            Color c = alert == 2 ? mine ? CatsUi.Brick : CatsUi.Cream : CatsUi.Amber;
            painterIcon.color = CatsUi.Ink(c); painterArrow.color = c;
            painterMark.localScale = Vector3.one * (1f + 0.6f * alertPop * alertPop + (mine && alert == 2 ? 0.07f * Mathf.Sin(Time.time * 14f) : 0f));
        }

        void Friend()
        {
            var f = CatsRound.Instance.FriendOf(cat);
            bool trouble = f != null && (f.Jailed || f.Held), loot = f != null && (f.Paw.Loot != null || cat.Paw.Loot != null);
            bool show = (trouble || loot) && !MuteFriend;
            CatsUi.Show(friendMark, show);
            if (!show) return;
            Vector3 at = f.Jailed && f.CurrentAppliance != null ? f.CurrentAppliance.DunkPoint + Vector3.up * 0.55f : f.Mid + Vector3.up * 0.5f;
            Place(friendMark, friendArrow, at, 1f);
            friendIcon.sprite = CatsUi.Icon(trouble ? "caught" : f.Paw.Loot != null ? f.Paw.Loot.Icon : "cat");
            friendIcon.color = CatsUi.Ink(f.color); friendArrow.color = f.color;
            friendText.text = f.Jailed ? Loc.F("{0} с", Mathf.CeilToInt(Mathf.Max(0f, f.KoRemaining))) : "";
        }

        void State()
        {
            string why = CatsHud.Mood != null ? Loc.T(CatsHud.Mood.Why(cat)) : null;
            if (cat.Held) state.Set("caught", why != null ? Loc.F("Попался: он {0}", why) : "Попался!", null, CatsUi.Brick);
            else if (cat.Jailed) { int left = Mathf.CeilToInt(Mathf.Max(0f, cat.KoRemaining)); state.Set("caught", why != null ? Loc.F("Он {0}. Ещё {1} с", why, left) : Loc.F("Взаперти: {0} с", left), null, CatsUi.Brick); }
            else if (Revenge.Socked(cat)) state.Set("run", "Ты в носках! Бегай, слетят", null, CatsUi.Amber);
            else if (cat.Paw.Loot != null) state.Set(cat.Paw.Loot.Icon, cat.Paw.Loot.HaveIt, null, CatsUi.Amber);
            else if (cat.Innocent) { bool known = Time.time < cat.GuiltUntil; state.Set("innocent", known ? "Он всё видел!" : "Я тут просто сижу", null, known ? CatsUi.Brick : CatsUi.Sage); }
            else if (cat.Dirty) state.Set("paw", "Лапы в краске", null, CatsUi.Amber);
            else if (cat.Zooming) state.Set("run", "Тыгыдык!", null, cat.color);
            else state.Hide();
        }

        /// <summary>Hints appear only while the action is possible; the second one only when it would help right now.</summary>
        void Actions()
        {
            var i = cat.Input; var paw = cat.Paw;
            if (i == null || cat.Held || cat.Jailed || cat.InVent) { action.Hide(); extra.Hide(); return; }
            if (CatsRound.Instance.Training) { action.Hide(); extra.Hide(); return; }          // the lesson card already says what to press
            string k = i.Key(CatAction.Use);
            if (paw.Current != CatPaw.Offer.None) action.At(Beside(paw));
            switch (paw.Current)
            {
                case CatPaw.Offer.Throw: var f = CatsRound.Instance.FriendOf(cat); action.Set("throw", f != null ? "Кинуть другу" : "Бросить", k, CatsUi.Amber); break;
                case CatPaw.Offer.Rescue: action.Set("rescue", "Держи: вытащить друга", k, CatsUi.Sage, paw.RescueProgress); break;
                case CatPaw.Offer.Steal: action.Set("roller", "Стащить валик", k, CatsUi.Amber); break;
                case CatPaw.Offer.Toy: if (paw.Toy is ToyLadder tl) { action.Set("run", tl.Verb, k, CatsUi.Amber, tl.Share); break; } if (paw.Toy is StareDrop sd) { action.Set("eye", sd.Verb, k, CatsUi.Amber, sd.Share); break; } action.Set(IconOf(paw.Toy), paw.Toy != null ? paw.Toy.Verb : "", k); break;
                case CatPaw.Offer.Scratch: if (Revenge.Reach(cat)) { action.Set("claw", "Держи: рви плёнку!", i.Key(CatAction.Paw), CatsUi.Amber, Revenge.Instance.Torn); break; } if (Coach.CatsGuide.Busy) { action.Hide(); break; } if (paw.DryFor > 0.5f) action.Set("run", "Здесь голо, иди дальше", null); else if (paw.Scratching) action.Hide(); else action.Set("claw", "Держи: драть", i.Key(CatAction.Paw)); break;
                default: action.Hide(); break;
            }
            var b = CatsRound.Instance.painter;
            float d = Vector3.Distance(b.transform.position, cat.transform.position);
            string micro = null, icon2 = "meow"; CatAction key2 = CatAction.Meow; if (MicroPranks.On) micro = MicroPranks.Instance.Hint(cat, out key2, out icon2); if (micro != null) { extra.Set(icon2, micro, i.Key(key2), CatsUi.Amber); }
            else if (MuteInnocent || cat.Innocent || !cat.Grounded || paw.Loot != null) extra.Hide();
            else if (b.Alert == 1 && d < 7f && Time.time > cat.GuiltUntil) extra.Set("innocent", "Невинный вид", i.Key(CatAction.Innocent), CatsUi.Amber);
            else extra.Hide();
        }

        /// <summary>The prompt stands over the thing it is about; the player looks there anyway.</summary>
        Vector2 Beside(CatPaw paw)
        {
            Vector3 w = cat.Mid + Vector3.up * 0.62f;
            if (paw.Current == CatPaw.Offer.Toy && paw.Toy != null) w = paw.Toy.Point + Vector3.up * 0.42f;
            else if (paw.Current == CatPaw.Offer.Rescue && paw.Jail != null) w = paw.Jail.DunkPoint + Vector3.up * 0.8f;
            Vector2 size = root.rect.size; if (!Project(w, out var p)) p = new Vector2(size.x * 0.5f, 84f);
            float half = action.Width * 0.5f + 12f;
            return new Vector2(Mathf.Clamp(p.x, half, Mathf.Max(half, size.x - half)), Mathf.Clamp(p.y, 84f, size.y - 230f));
        }

        static string IconOf(CatToy t) => t is LootToy l ? l.loot.Icon : t is ElasticHook ? "roller" : t is ToyFuse ? "bolt" : t is ToyProp ? "claw" : t is ToyBucket ? "bucket" : t is ToyGlue ? "glue" : t is ToyVent ? "vent" : "door";
    }
}
