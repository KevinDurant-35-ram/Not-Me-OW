using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun.Cats
{
    /// <summary>A rope under tension, drawn as strands. A snapped one curls away to both sides.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class RopeGraphic : MaskableGraphic
    {
        public int full = 5, left = 5; public float shake, heat; public readonly float[] cut = new float[12]; const int Seg = 22;
        public Color whole = new Color(0.93f, 0.85f, 0.68f), hot = new Color(0.94f, 0.42f, 0.30f), ink = new Color(0.14f, 0.13f, 0.12f, 0.9f);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Rect r = rectTransform.rect; float t = Time.time; for (int pass = 0; pass < 2; pass++) for (int s = 0; s < full; s++)
            {
                bool gone = s >= left; float age = t - cut[Mathf.Min(s, cut.Length - 1)]; if (gone && age > 0.7f) { Stub(vh, r, s, pass, 1f); continue; } if (gone) { Stub(vh, r, s, pass, age / 0.7f); continue; }
                Vector2 last = default; for (int i = 0; i <= Seg; i++) { float k = i / (float)Seg; Vector2 p = At(r, s, k, t); if (i > 0) Quad(vh, last, p, pass == 0 ? 8.5f : 5.2f, pass == 0 ? ink : Tone(s, k)); last = p; }
            }
        }
        Color Tone(int s, float k) => Color.Lerp(whole, hot, heat) * new Color(1f, 1f, 1f, 1f) * (0.86f + 0.14f * Mathf.Sin(k * 40f + s * 2f)) + new Color(0f, 0f, 0f, 1f);
        /// <summary>The strands are twisted round each other; the fewer there are, the straighter and the more nervous they are.</summary>
        Vector2 At(Rect r, int s, float k, float t)
        {
            float amp = r.height * 0.30f * Mathf.Sin(k * Mathf.PI) * Mathf.Clamp01(left / 5f + 0.15f), a = k * 9f + s * Mathf.PI * 2f / Mathf.Max(1, full); float y = Mathf.Sin(a) * Mathf.Max(4f, amp) + shake * 7f * Mathf.Sin(t * 70f + k * 11f + s) * Mathf.Sin(k * Mathf.PI) + heat * 1.6f * Mathf.Sin(t * 47f + s * 3f) * Mathf.Sin(k * Mathf.PI); return new Vector2(Mathf.Lerp(r.xMin, r.xMax, k), r.center.y + y);
        }
        void Stub(VertexHelper vh, Rect r, int s, int pass, float a)
        {   // both ends whip back and hang from the knots
            float len = Mathf.Lerp(0.5f, 0.10f, 1f - Mathf.Pow(1f - a, 3f)); foreach (int side in new[] { 0, 1 })
            {
                Vector2 last = default; for (int i = 0; i <= 8; i++) { float k = i / 8f; Vector2 p = At(r, s, k * len, 0f); p.x = side == 0 ? r.xMin + (p.x - r.xMin) : r.xMax - (p.x - r.xMin); p.y += -k * k * (10f + 16f * a) + Mathf.Sin(k * 7f + s) * 6f * a; if (i > 0) Quad(vh, last, p, pass == 0 ? 7f : 4f, pass == 0 ? ink : Tone(s, k)); last = p; }
            }
        }
        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, float w, Color32 c) { Vector2 d = (b - a).normalized, n = new Vector2(-d.y, d.x) * w * 0.5f; a -= d * 0.6f; b += d * 0.6f; int i = vh.currentVertCount; vh.AddVert(a - n, c, Vector2.zero); vh.AddVert(a + n, c, Vector2.zero); vh.AddVert(b + n, c, Vector2.zero); vh.AddVert(b - n, c, Vector2.zero); vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3); }
    }

    /// <summary>The rope of his nerves over the bar, what snapped it, and the series.</summary>
    public class NervesHud : MonoBehaviour
    {
        RectTransform box; RopeGraphic rope; Text word, series; float hitAt = -9f, burstAt = -9f; int chain; static bool told;
        void OnEnable() { MicroPranks.Snapped += Snap; MicroPranks.Burst += Burst; }
        void OnDisable() { MicroPranks.Snapped -= Snap; MicroPranks.Burst -= Burst; }
        bool Ready()
        {
            if (rope != null) return true; var hud = FindAnyObjectByType<CatsHud>(); if (hud == null || hud.TopPanel == null || CatsUi.Bold == null) return false; var c = new Vector2(0.5f, 1f); box = CatsUi.Rect(hud.TopPanel, "Nerves", c, new Vector2(0.5f, 0.5f), CatsConfig.I.ropeAt, new Vector2(160f, 34f));
            foreach (float x in new[] { -1f, 1f }) { var k = CatsUi.Rect(box, "Knot", new Vector2(0.5f + 0.5f * x, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 30f)); var i = k.gameObject.AddComponent<Image>(); i.color = new Color(0.55f, 0.33f, 0.18f); i.raycastTarget = false; k.localRotation = Quaternion.Euler(0f, 0f, 6f * x); }
            var g = CatsUi.Fill(box, "Rope", Vector2.zero, Vector2.one); g.gameObject.AddComponent<CanvasRenderer>(); rope = g.gameObject.AddComponent<RopeGraphic>(); rope.raycastTarget = false;
            word = CatsUi.Label(box, "", CatsUi.Body, CatsUi.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, -13f), new Vector2(460f, 30f), true); CatsUi.Rim(word, 2.5f); series = CatsUi.Label(box, "", CatsUi.Title, CatsUi.Amber, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, -46f), new Vector2(110f, 50f), true); CatsUi.Rim(series, 3f); return true;
        }
        public static string Name(Micro m) => m switch { Micro.LastWord => "Последнее слово!", Micro.Underfoot => "Под ногами!", Micro.Scratch => "Одна царапина!", Micro.Laces => "Шнурки!", Micro.Slipper => "Возврат тапка!", Micro.Gloat => "Злорадный танец!", Micro.Tea => "Чай с лапой!", Micro.Sneeze => "Апчхи!", Micro.Radio => "Кошачий ремикс!", Micro.Carton => "Просто коробка!", Micro.Wrap => "Ещё один пузырь!", Micro.Rider => "Рататуй!", _ => "Испорченный отчёт!" };
        void Snap(int n, int c, Micro m)
        {
            if (!Ready()) return; var p = MicroPranks.Instance; rope.full = p.Full; rope.left = p.Left; for (int i = p.Left; i < Mathf.Min(rope.cut.Length, p.Left + n); i++) rope.cut[i] = Time.time; hitAt = Time.time; chain = c; word.text = Loc.T(Name(m)); series.text = c > 1 ? "×" + Mathf.Min(3, c) : "";
            if (told) return; told = true; FindAnyObjectByType<CatsHud>()?.Say("alert", "Это его нервы. Дразни по-разному и порви все!", CatsUi.Amber, 4f);
        }
        void Burst() { burstAt = Time.time; }
        void LateUpdate()
        {
            if (!Ready()) return; bool on = MicroPranks.On && CatsRound.Instance.Phase == CatsPhase.Playing && !CatsRound.Instance.Training; CatsUi.Show(box, on); if (!on) return; var p = MicroPranks.Instance; float a = Time.time - hitAt, b = Time.time - burstAt;
            if (b < 0.6f) { rope.left = 0; } else { rope.full = p.Full; rope.left = p.Left; } if (b >= 0f && b < 0.05f) for (int i = 0; i < rope.cut.Length; i++) rope.cut[i] = Time.time; rope.heat = Mathf.Clamp01(1.15f - p.Left / (float)Mathf.Max(1, p.Full)); rope.shake = Mathf.Exp(-a * 5f); rope.SetVerticesDirty();
            box.anchoredPosition = CatsConfig.I.ropeAt; box.localScale = Vector3.one * (1f + 0.16f * Mathf.Exp(-a * 8f)); var c = word.color; c.a = Mathf.Clamp01((1.9f - a) / 0.4f); word.color = c; word.rectTransform.localScale = Vector3.one * (1f + 0.4f * Mathf.Exp(-a * 10f)); c = series.color; c.a = p.Chain > 1 ? 1f : 0f; series.color = c; series.rectTransform.localScale = Vector3.one * (1f + 0.9f * Mathf.Exp(-a * 9f));
        }
    }
}
