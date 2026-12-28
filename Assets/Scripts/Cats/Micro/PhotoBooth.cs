using System.Collections.Generic;
using SixtyFun.Cats.Sound;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun.Cats
{
    /// <summary>His instant camera. The picture is real: rendered from his hands, shown as a card on the screen and kept for the results.</summary>
    public class PhotoBooth : MonoBehaviour, IRoundResettable
    {
        const int Size = 384; Transform prop; Camera cam; readonly List<Texture2D> album = new List<Texture2D>(); RectTransform card; RawImage picture; Text words; Image flash; float shownAt = -9f, flashAt = -9f; readonly List<RectTransform> wall = new List<RectTransform>(); CatsPhase seen;
        public IReadOnlyList<Texture2D> Album => album;
        public void Make(MicroKit kit)
        {
            prop = Mischief.Spawn(kit.camera, transform, "InstantCamera").transform; prop.localScale *= 1.45f; prop.gameObject.SetActive(false); var g = new GameObject("PhotoLens"); g.transform.SetParent(transform, false); cam = g.AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 68f; cam.nearClipPlane = 0.12f; cam.farClipPlane = 30f; cam.aspect = 1f;
        }
        void Start() => MatchStateController.Instance?.RegisterResettable(this);
        void OnDestroy() { foreach (var t in album) if (t != null) Destroy(t); if (card != null) Destroy(card.gameObject); foreach (var w in wall) if (w != null) Destroy(w.gameObject); if (flash != null) Destroy(flash.gameObject); }
        public void Hand(bool on) { if (prop != null) prop.gameObject.SetActive(on); }
        public void Hold(Vector3 at, Quaternion man) { if (prop != null) prop.SetPositionAndRotation(at, man); }

        /// <summary>Click. Whoever is at the edge of it gets the middle of the picture. Returns the cat that has made it into the picture, or null.</summary>
        public PlayerCat Shoot(PainterBody body, Transform man, Vector3 wall)
        {
            Vector3 eye = body.Head.position + man.forward * 0.42f + Vector3.up * 0.05f, at = new Vector3(wall.x, man.position.y + 0.62f, wall.z); cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); PlayerCat who = null; float best = 99f;
            foreach (var c in CatsRound.Instance.cats)
            {
                if (!c.gameObject.activeInHierarchy || c.Boxed || c.Jailed || c.InVent) continue; Vector3 v = cam.WorldToViewportPoint(c.Mid + Vector3.up * 0.08f); if (v.z < 0.2f || v.z > 5f || v.x < -0.08f || v.x > 1.08f || v.y < -0.4f || v.y > 1f) continue;
                if (Physics.Linecast(eye, c.Mid + Vector3.up * 0.1f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore)) continue; if (v.z < best) { best = v.z; who = c; }
            }
            if (who != null) { eye.y -= 0.45f; Vector3 to = who.Mid + Vector3.up * 0.10f - eye; if (Physics.Raycast(eye, to.normalized, to.magnitude - 0.3f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore)) { eye.y += 0.45f; to.y -= 0.45f; } cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(to)); cam.fieldOfView = Mathf.Clamp(2f * Mathf.Atan(0.44f / to.magnitude) * Mathf.Rad2Deg, 20f, 60f);           // the cat fills half of the picture, whatever he was aiming at
                }
            foreach (var r in prop.GetComponentsInChildren<Renderer>()) r.enabled = false; var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; cam.fieldOfView = 68f; foreach (var r in prop.GetComponentsInChildren<Renderer>()) r.enabled = true;
            var was = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(Size, Size, TextureFormat.RGB24, false) { name = "Photo", wrapMode = TextureWrapMode.Clamp }; t.ReadPixels(new Rect(0, 0, Size, Size), 0, 0); t.Apply(false, true); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt);
            DemoSound.Play("Camera_Flash", eye); DemoSound.Play("Photo_Out", eye); MischiefFx.PlayAt("photo_flash", eye + man.forward * 0.1f); flashAt = Time.time; if (who != null) { album.Add(t); if (album.Count > 4) { Destroy(album[0]); album.RemoveAt(0); } Show(t, who); } else { Show(t, null); Destroy(t, 4f); } return who;
        }

        static RectTransform Card(Transform parent, string name, out RawImage pic, out Text label, float w)
        {
            var c = CatsUi.Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, w * 1.2f)); var back = c.gameObject.AddComponent<Image>(); back.color = new Color(0.97f, 0.95f, 0.90f); back.raycastTarget = false; var sh = c.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.45f); sh.effectDistance = new Vector2(5f, -7f);
            var p = CatsUi.Rect(c, "Picture", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -w * 0.055f), Vector2.one * w * 0.89f); pic = p.gameObject.AddComponent<RawImage>(); pic.raycastTarget = false; label = CatsUi.Label(c, "", Mathf.RoundToInt(w * 0.085f), CatsUi.Charcoal, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, w * 0.13f), new Vector2(w * 0.95f, w * 0.22f), true); return c;
        }
        bool Ready() { if (card != null) return true; var hud = FindAnyObjectByType<CatsHud>(); if (hud == null || hud.TopPanel == null || CatsUi.Bold == null) return false; var canvas = hud.TopPanel.GetComponentInParent<Canvas>().transform; card = Card(canvas, "PhotoCard", out picture, out words, 300f); card.gameObject.SetActive(false); var f = CatsUi.Fill(canvas, "PhotoFlash", Vector2.zero, Vector2.one); flash = f.gameObject.AddComponent<Image>(); flash.color = Color.clear; flash.raycastTarget = false; return true; }
        void Show(Texture2D t, PlayerCat who) { if (!Ready()) return; picture.texture = t; words.text = Loc.T(who == null ? "Отчёт. Стена." : who.Innocent ? "Работник месяца" : who.Clips.Current == "Dance" ? "Звезда ремонта" : "Кто пустил кота?!"); shownAt = Time.time; card.gameObject.SetActive(true); card.SetAsLastSibling(); }

        void LateUpdate()
        {
            var r = CatsRound.Instance; if (r == null || !Ready()) return; float a = Time.time - shownAt, k = 1f - Mathf.Clamp01((Time.time - flashAt) / 0.35f); flash.color = new Color(1f, 1f, 1f, 0.42f * k * k);
            if (card.gameObject.activeSelf)
            {   // slides out of nowhere, develops, sails off
                bool end = a > 3.3f || r.Phase != CatsPhase.Playing; float come = 1f - Mathf.Pow(1f - Mathf.Clamp01(a / 0.4f), 3f), go = Mathf.Clamp01((a - 2.9f) / 0.4f); card.anchorMin = card.anchorMax = new Vector2(r.Solo ? 0.86f : 0.5f, 0.5f); card.anchoredPosition = new Vector2(0f, Mathf.Lerp(-760f, 10f, come) + 900f * go * go); card.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-26f, 5f, come) + 14f * go); float dev = Mathf.Clamp01((a - 0.25f) / 0.6f); picture.color = Color.Lerp(new Color(0.22f, 0.20f, 0.19f), Color.white, dev * dev); if (end) card.gameObject.SetActive(false);
            }
            if (r.Phase == seen) return; seen = r.Phase; foreach (var w in wall) if (w != null) Destroy(w.gameObject); wall.Clear(); if (seen != CatsPhase.Results || album.Count == 0) return;
            for (int i = 0; i < Mathf.Min(3, album.Count); i++) { var c = Card(card.parent, "Album" + i, out var p, out var l, 190f); p.texture = album[album.Count - 1 - i]; l.text = Loc.T(i == 0 ? "На память" : i == 1 ? "Ещё одно" : "И ещё"); c.anchorMin = c.anchorMax = new Vector2(0f, 0f); c.anchoredPosition = new Vector2(130f + i * 150f, 150f + (i % 2) * 26f); c.localRotation = Quaternion.Euler(0f, 0f, -8f + i * 9f); wall.Add(c); }
        }
        public void ResetForRound(bool full) { Hand(false); foreach (var t in album) if (t != null) Destroy(t); album.Clear(); if (card != null) card.gameObject.SetActive(false); }
    }
}
