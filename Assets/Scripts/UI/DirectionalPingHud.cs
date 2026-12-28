using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun
{
    /// <summary>Color-coded off-screen sabotage pings: an arrow + pest icon clamped to the screen edge, pointing at any zone
    /// currently under attack that the Painter can't see (orange = Cat, blue = Bird, pink = Mouse).</summary>
    public class DirectionalPingHud : MonoBehaviour
    {
        Camera cam;
        readonly List<RectTransform> pings = new List<RectTransform>();
        readonly List<Image> arrows = new List<Image>(), icons = new List<Image>();
        readonly List<Text> labels = new List<Text>();
        RectTransform rt;
        public int VisiblePings { get; private set; }

        public void Build(Camera worldCam)
        {
            cam = worldCam;
            rt = (RectTransform)transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            for (int i = 0; i < 6; i++)
            {
                var p = UiKit.Rect("Ping" + i, transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 110));
                var a = UiKit.Img(p, "ping_arrow", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70, 70), "Arrow");
                var ic = UiKit.Img(p, "cat", Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(54, 54), "Icon");
                var l = UiKit.Txt(p, "", 18, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -52), new Vector2(200, 30), true, "Room");
                p.gameObject.SetActive(false);
                pings.Add(p); arrows.Add(a); icons.Add(ic); labels.Add(l);
            }
        }

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            var ms = MatchStateController.Instance;
            int used = 0;
            if (cam != null && ms != null && ms.IsLive)
            {
                Vector2 half = rt.rect.size * 0.5f;
                foreach (var z in RenovationZone.All)
                {
                    if (used >= pings.Count) break;
                    if (z == null || !z.UnderAttack) continue;
                    Vector3 wp = z.WorldBounds.center;
                    Vector3 vp = cam.WorldToViewportPoint(wp);
                    bool onScreen = vp.z > 0f && vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.05f && vp.y < 0.95f;
                    if (onScreen) continue;
                    Vector3 local = cam.transform.InverseTransformPoint(wp);
                    Vector2 dir = new Vector2(local.x, local.y);
                    if (local.z < 0f && dir.sqrMagnitude < 0.01f) dir = Vector2.down;
                    if (local.z < 0f) dir = new Vector2(dir.x, Mathf.Min(dir.y, -0.2f));
                    dir.Normalize();
                    float sx = (half.x - 90f) / Mathf.Max(0.001f, Mathf.Abs(dir.x));
                    float sy = (half.y - 110f) / Mathf.Max(0.001f, Mathf.Abs(dir.y));
                    Vector2 pos = dir * Mathf.Min(sx, sy);
                    var p = pings[used];
                    p.gameObject.SetActive(true);
                    p.anchoredPosition = pos;
                    Color col = SfUtil.PestColor(z.LastAttacker);
                    arrows[used].color = col;
                    arrows[used].rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
                    arrows[used].rectTransform.anchoredPosition = dir * 46f;
                    icons[used].sprite = UiKit.S(z.LastAttacker == PestKind.Cat ? "cat" : z.LastAttacker == PestKind.Bird ? "bird" : "mouse");
                    labels[used].text = SfUtil.RoomName(z.room);
                    labels[used].color = col;
                    float pulse = 1f + Mathf.Sin(Time.unscaledTime * 10f) * 0.08f;
                    p.localScale = Vector3.one * pulse;
                    used++;
                }
            }
            for (int i = used; i < pings.Count; i++) if (pings[i].gameObject.activeSelf) pings[i].gameObject.SetActive(false);
            VisiblePings = used;
        }
    }
}
