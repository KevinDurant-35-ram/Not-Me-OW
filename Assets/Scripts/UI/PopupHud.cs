using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun
{
    /// <summary>
    /// Floating world callouts: "+1%" ticks while you work, "NAILED!", "BONK!", "WALL DONE!", "KO 12s"...
    /// Pooled outlined texts that stick to their world point, pop in with overshoot, drift up and fade.
    /// Overlapping popups at the same spot stack upward instead of piling on top of each other.
    /// </summary>
    public class PopupHud : MonoBehaviour
    {
        class Pop { public Text text; public RectTransform rt; public Vector3 world; public float age, life, size; public float lift; }

        public static PopupHud Instance { get; private set; }
        public int Spawned { get; private set; }
        public int Visible { get; private set; }
        public string LastText { get; private set; }

        Camera cam;
        RectTransform rt, banner;
        readonly List<Pop> pool = new List<Pop>();
        int cursor;

        public void Build(Camera worldCam, RectTransform bannerSlot)
        {
            Instance = this;
            cam = worldCam;
            banner = bannerSlot;
            rt = (RectTransform)transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            for (int i = 0; i < 18; i++)
            {
                var t = UiKit.Txt(transform, "", 34, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 60), true, "Popup" + i);
                t.gameObject.SetActive(false);
                pool.Add(new Pop { text = t, rt = t.rectTransform });
            }
            GameEventBus.Subscribe<PopupEvent>(OnPopup);
        }

        void OnDestroy()
        {
            GameEventBus.Unsubscribe<PopupEvent>(OnPopup);
            if (Instance == this) Instance = null;
        }

        void OnPopup(PopupEvent e)
        {
            if (TrailerCaptureTools.HudHidden) return;
            // stack above live popups that sit close to the same world point
            float lift = 0f;
            foreach (var q in pool)
                if (q.text.gameObject.activeSelf && q.age < 0.45f && (q.world - e.position).sqrMagnitude < 0.36f) lift = Mathf.Max(lift, q.lift + 44f);
            var p = pool[cursor];
            cursor = (cursor + 1) % pool.Count;
            p.world = e.position;
            p.age = 0f;
            p.size = Mathf.Clamp(e.size, 0.5f, 2f);
            p.life = 0.75f + p.size * 0.35f;
            p.lift = Mathf.Min(lift, 160f);
            p.text.text = e.text;
            p.text.color = e.color;
            p.text.fontSize = Mathf.RoundToInt(32 * p.size);
            p.text.gameObject.SetActive(true);
            p.text.transform.SetAsLastSibling();
            Spawned++;
            LastText = e.text;
        }

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            float dt = Time.unscaledDeltaTime;
            Vector2 half = rt.rect.size * 0.5f;
            int vis = 0;
            foreach (var p in pool)
            {
                if (!p.text.gameObject.activeSelf) continue;
                p.age += dt;
                if (p.age >= p.life || cam == null) { p.text.gameObject.SetActive(false); continue; }
                Vector3 vp = cam.WorldToViewportPoint(p.world);
                if (vp.z < 0.1f) { p.text.enabled = false; continue; }
                p.text.enabled = true;
                vis++;
                float k = p.age / p.life;
                float rise = p.lift + Mathf.Sqrt(k) * 70f * p.size;
                p.rt.anchoredPosition = new Vector2((vp.x - 0.5f) * half.x * 2f, (vp.y - 0.5f) * half.y * 2f + rise);
                float pop = p.age < 0.12f ? Mathf.Lerp(0.3f, 1.25f, p.age / 0.12f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((p.age - 0.12f) / 0.12f));
                float dist = Mathf.Clamp(6f / Mathf.Max(1f, vp.z), 0.6f, 1.15f);
                p.rt.localScale = Vector3.one * pop * dist;
                float clearance = 1f;
                if (banner != null && banner.gameObject.activeInHierarchy)
                {
                    float separation = Mathf.Abs(p.rt.anchoredPosition.y - banner.anchoredPosition.y);
                    clearance = Mathf.SmoothStep(0f, 1f, (separation - 42f) / 42f);
                }
                var c = p.text.color;
                c.a = Mathf.Clamp01((1f - k) / 0.3f) * clearance;
                p.text.color = c;
            }
            Visible = vis;
        }
    }
}
