using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Переход между сценами: лист обоев с рваным краем закрывает экран и срывается вниз. Непрозрачный, поэтому дешёвый; работает и при Time.timeScale = 0.
    /// yield return TearCurtain.Cover(0.35f); сменить сцену; yield return TearCurtain.Open(0.45f);
    /// </summary>
    public class TearCurtain : MonoBehaviour
    {
        static TearCurtain me; RectTransform sheet; RawImage paper; readonly RawImage[] edges = new RawImage[4]; const float EdgeHeight = 0.16f;                       // доля высоты экрана
        public static IEnumerator Cover(float seconds, Texture wallpaper = null, Color? color = null) { Ready(); me.paper.texture = wallpaper; var c = color ?? new Color(0.17f, 0.30f, 0.27f); me.paper.color = wallpaper != null ? Color.white : c; me.edges[0].color = me.edges[2].color = c; me.gameObject.SetActive(true); return me.Move(1f + EdgeHeight, 0f, seconds, false); }
        public static IEnumerator Open(float seconds) { Ready(); return me.Move(0f, -1.15f - EdgeHeight, seconds, true); }
        static void Ready()
        {
            if (me != null) return; var go = new GameObject("TearCurtain"); DontDestroyOnLoad(go); var cv = go.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 900; me = go.AddComponent<TearCurtain>();
            me.sheet = Box("Sheet", go.transform, 0f, 1f); me.paper = me.sheet.gameObject.AddComponent<RawImage>(); me.paper.raycastTarget = false;
            var tex = Resources.Load<Texture2D>("Fx/T_Fx_TearEdge");
            for (int i = 0; i < 4; i++)                                                                                                              // 0-1 низ листа, 2-3 верх; чётный слой красится, нечётный (кремовый срыв) нет
            {
                var e = i < 2 ? Box("Bottom" + i, me.sheet, -EdgeHeight, 0.002f) : Box("Top" + i, me.sheet, 0.998f, 1f + EdgeHeight);
                me.edges[i] = e.gameObject.AddComponent<RawImage>(); me.edges[i].texture = tex; me.edges[i].raycastTarget = false;
            }
            go.SetActive(false);
        }
        static RectTransform Box(string n, Transform p, float y0, float y1) { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false); var r = g.GetComponent<RectTransform>(); r.anchorMin = new Vector2(0f, y0); r.anchorMax = new Vector2(1f, y1); r.offsetMin = r.offsetMax = new Vector2(0f, 0f); return r; }
        IEnumerator Move(float from, float to, float seconds, bool hide)
        {
            float w = Screen.width / (Screen.height * EdgeHeight * 4f); const float g = 0.004f;                                       // рисунок края 4:1, повторяется по ширине
            for (int i = 0; i < 4; i++) { float v0 = i % 2 == 0 ? 0.5f + g : g, v1 = v0 + 0.5f - 2f * g; edges[i].uvRect = i < 2 ? new Rect(0f, v0, w, v1 - v0) : new Rect(0.37f, v1, w, v0 - v1); }   // верх листа: тот же рисунок вверх ногами
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) { float k = t / seconds; k = hide ? k * k * (2.2f * k - 1.2f) : 1f - (1f - k) * (1f - k) * (1f - k); Set(from + (to - from) * k); yield return null; }       // перед срывом лист чуть подтягивается вверх
            Set(to); if (hide) gameObject.SetActive(false);
        }
        void Set(float y) { sheet.anchorMin = new Vector2(0f, y); sheet.anchorMax = new Vector2(1f, y + 1f); }
    }
}
