using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Everything that used to be prepared in the middle of a shift, one piece at a time and each with a hitch, is prepared here while the loading screen covers the game:
    /// the shaders and textures of the whole house, the sheets under the wallpaper, the recordings and the code of the mode. Player only, the editor does without.
    /// </summary>
    public static class CatsWarmup
    {
        static bool codeReady; static int drawnAt = -1;
        /// <summary>Everything has been drawn once at the present graphics level.</summary>
        public static bool Ready => Application.isEditor || drawnAt == QualitySettings.GetQualityLevel();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { codeReady = false; drawnAt = -1; }

        /// <summary>What does not need the flat: the recordings and the code of the mode. In slices, so that the menu's tune and the strip go on.</summary>
        public static IEnumerator Before(Action<float, float> at)
        {
            if (Application.isEditor || CatsPerf.Has("-nowarm")) yield break;
            var t = Stopwatch.StartNew(); Sound.CatsClips.Preload(); long sounds = t.ElapsedMilliseconds; at?.Invoke(0.3f, 0.4f); yield return null;
            int n = 0; var slice = Stopwatch.StartNew(); t.Restart();
            foreach (var _ in Code()) { n++; if (slice.ElapsedMilliseconds < 14) continue; at?.Invoke(0.3f + 0.7f * Mathf.Min(1f, n / 1500f), 1f); yield return null; slice.Restart(); }
            long code = t.ElapsedMilliseconds; t.Restart(); foreach (var _ in Letters()) yield return null;
            at?.Invoke(1f, 1f); Debug.Log("[Cats] before the flat ms: letters " + t.ElapsedMilliseconds + " sounds " + sounds + " code(" + n + ") " + code);
        }

        /// <summary>Every letter of every size is drawn into the font's sheet at its first use; a whole HUD of them took 300 ms. One size a frame, in the same way the HUD will ask.</summary>
        static IEnumerable<int> Letters()
        {
            if (CatsUi.Semi == null || CatsUi.Bold == null) yield break;
            const string Digits = "0123456789:%+×/.,!?-–—«»()… ", Big = "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯABCDEFGHIJKLMNOPQRSTUVWXYZ", Small = "абвгдеёжзийклмнопрстуфхцчшщъыьэюяabcdefghijklmnopqrstuvwxyz";
            float scale = Mathf.Sqrt(Screen.width / 1600f * (Screen.height / 900f)); var pen = new TextGenerator();
            foreach (var (size, bold, all) in new[] { (17, true, true), (17, false, true), (22, true, true), (22, false, true), (24, true, true), (30, true, true), (34, true, true), (46, true, true), (96, true, false) })
            {
                pen.Populate(Digits + (all ? Big + Small : ""), new TextGenerationSettings { font = bold ? CatsUi.Bold : CatsUi.Semi, fontSize = size, scaleFactor = scale, color = Color.white, lineSpacing = 1f, generationExtents = new Vector2(4000f, 400f), horizontalOverflow = HorizontalWrapMode.Overflow, verticalOverflow = VerticalWrapMode.Overflow, richText = false });
                yield return 0;
            }
        }

        /// <summary>
        /// Piece by piece, a frame after each, so that the strip on the loading screen moves. at(done, end of the next piece). The rooms are drawn by the players' own cameras, full screen, with their
        /// lamps and effects: the driver prepares exactly what the shift will ask for. Whoever calls this covers the screen.
        /// </summary>
        public static IEnumerator After(Action<float, float> at, Action<string> say = null, bool messy = false)
        {
            var r = CatsRound.Instance; if (Application.isEditor || r == null || CatsPerf.Has("-nowarm")) yield break;
            var t = Stopwatch.StartNew(); string log = ""; void Lap(string what) { log += " " + what + " " + t.ElapsedMilliseconds; t.Restart(); } int cap = Application.targetFrameRate; Application.targetFrameRate = -1;
            if (HouseLook.Instance != null) LocArt.Preload(HouseLook.Instance.data); Lap("sheets"); at?.Invoke(0.03f, 0.1f); yield return null;

            var eyes = new Camera[r.cameras.Length]; for (int i = 0; i < eyes.Length; i++) { eyes[i] = r.cameras[i].GetComponent<Camera>(); r.cameras[i].enabled = false; }
            eyes[0].rect = new Rect(0f, 0f, 1f, 1f); if (eyes.Length > 1) eyes[1].enabled = false; var views = CatsPerf.Views();
            IEnumerator Rooms(float from, float to)
            {
                for (int i = 0; i < views.Count; i++)
                {
                    say?.Invoke(Loc.F("Готовим шейдеры: комната {0} из {1}", i + 1, views.Count)); HouseLamps.Focus = CatsPerf.LampSpot(views[i]); CatsPerf.Aim(eyes[0], views[i]); yield return null; yield return null;
                    at?.Invoke(Mathf.Lerp(from, to, (i + 1f) / views.Count), Mathf.Lerp(from, to, (i + 2f) / views.Count));
                }
            }
            yield return Rooms(0.03f, 0.5f); Lap("rooms");
            if (messy) { say?.Invoke(Loc.T("Готовим шейдеры: клочья и эффекты")); yield return Mess(eyes[0], views); Lap("effects"); at?.Invoke(0.65f, 0.7f); }
            // the finale has a camera with effects of its own
            var end = r.finale != null ? r.finale.cam : null; if (end != null) { eyes[0].enabled = false; end.enabled = true; yield return null; yield return null; end.enabled = false; }
            foreach (var e in eyes) e.enabled = true; r.Layout(); at?.Invoke(0.85f, 0.97f); Lap("finale");

            var s = SettingsManager.Instance;
            if (s != null && s.GraphicsUnknown && eyes.Length > 1)
            {   // the very first start: how fast is this card with two players and the full picture?
                var dining = views.Find(v => v.id == RoomId.Dining); var living = views.Find(v => v.id == RoomId.Living); HouseLamps.Focus = CatsPerf.LampSpot(dining); CatsPerf.Aim(eyes[0], dining); CatsPerf.Aim(eyes[1], living);
                for (int i = 0; i < 6; i++) yield return null; var ms = new List<float>(); for (int i = 0; i < 15; i++) { yield return null; ms.Add(Time.unscaledDeltaTime * 1000f); } ms.Sort(); int was = QualitySettings.GetQualityLevel(); s.SuggestGraphics(ms[7]); Lap("card(" + ms[7].ToString("0.0") + "ms->" + s.graphics + ")");
                if (QualitySettings.GetQualityLevel() != was) { eyes[0].rect = new Rect(0f, 0f, 1f, 1f); eyes[1].enabled = false; yield return Rooms(0.86f, 0.97f); if (messy) yield return Mess(eyes[0], views); eyes[1].enabled = true; r.Layout(); Lap("again"); }
            }
            HouseLamps.Focus = null; foreach (var c in r.cameras) c.enabled = true; yield return null; yield return null;
            drawnAt = QualitySettings.GetQualityLevel(); Application.targetFrameRate = cap; Lap("last"); at?.Invoke(1f, 1f); Debug.Log("[Cats] warm-up ms:" + log);
        }

        /// <summary>
        /// The things that only appear in the middle of a shift: torn walls and floors, scraps, every puff and spark, claw streaks, the frame of a catch, a blackout. The flat is thrown away afterwards, so it may be ruined.
        /// </summary>
        static IEnumerator Mess(Camera eye, List<(RoomId id, Vector3 from, Vector3 at)> views)
        {
            var v = views.Find(x => x.id == RoomId.Living); CatsPerf.Aim(eye, v); HouseLamps.Focus = CatsPerf.LampSpot(v); Vector3 front = eye.transform.position + eye.transform.forward * 1.6f;
            foreach (var z in RenovationZone.All) { z.DebugCompleteAll(); for (int i = 0; i < 5; i++) z.ApplySabotage(0.05f, PestKind.Cat); }
            yield return null;
            foreach (var z in RenovationZone.All)
            {
                var p = Wreckage.Focus(z); if (p == null) continue; Vector3 mid = p.floor ? p.Centre : p.World(new Vector2(p.size.x * 0.5f, 0.6f)); Wreckage.Rip(p, mid, null, null);
                if (z.room == RoomId.Living) { Wreckage.Toss(p, front, Vector3.up); PaperBits.Burst(p, front, Vector3.up, 12); }
            }
            MischiefFx.Warm(); foreach (var fx in MischiefFx.All) MischiefFx.PlayAt(fx.id, front); if (Mischief.Instance != null) { var sw = Mischief.Instance.swaths[0]; if (sw != null) { sw.Lay(front - Vector3.up * 0.5f, -eye.transform.forward); sw.Reveal(1f); } }
            foreach (Vfx x in Enum.GetValues(typeof(Vfx))) { JuiceVfxPool.Play(x, front, Quaternion.identity); }
            var quads = new List<GameObject>(); var mats = new List<Material>(); foreach (var n in new[] { "Cats/Nightmare", "Cats/ScareVeil", "Cats/GuideArrow", "Cats/GuideGlow" }) { var sh = Resources.Load<Shader>(n); if (sh != null) mats.Add(new Material(sh)); }
            mats.Add(EmergentMessSystem.MakeTransparentUnlit("Warm")); foreach (var m in mats) { var q = GameObject.CreatePrimitive(PrimitiveType.Quad); UnityEngine.Object.Destroy(q.GetComponent<Collider>()); q.transform.SetPositionAndRotation(front + eye.transform.right * (quads.Count * 0.2f - 0.4f), eye.transform.rotation); q.transform.localScale = Vector3.one * 0.15f; q.GetComponent<Renderer>().sharedMaterial = m; quads.Add(q); }
            for (int i = 0; i < 8; i++) yield return null;
            foreach (var w in views) if (w.id == RoomId.Living || w.id == RoomId.Dining || w.id == RoomId.Bathroom) { CatsPerf.Aim(eye, w); HouseLamps.Focus = CatsPerf.LampSpot(w); yield return null; yield return null; }
            var light = ApartmentLightingController.Instance; if (light != null) { light.StartBlackout(5f); for (int i = 0; i < 4; i++) yield return null; light.EndBlackout(false); yield return null; }
            MischiefFx.StopAll(); if (Mischief.Instance != null) foreach (var sw in Mischief.Instance.swaths) if (sw != null) sw.Clear();
            foreach (var q in quads) UnityEngine.Object.Destroy(q); foreach (var m in mats) UnityEngine.Object.Destroy(m);
        }

        /// <summary>Mono translates a method at its first call. Asking for its address does the same without calling it.</summary>
        static IEnumerable<int> Code()
        {
#if ENABLE_MONO && !UNITY_EDITOR
            if (codeReady) yield break; codeReady = true;
            foreach (var type in typeof(CatsWarmup).Assembly.GetTypes())
            {
                if (type.Namespace == null || !type.Namespace.StartsWith("SixtyFun.Cats") || type.ContainsGenericParameters || type.IsInterface) continue;
                if (type.Name.Contains("Smoke") || type.FullName.Contains("CatsPerf")) continue;
                foreach (var m in type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (m.IsAbstract || m.ContainsGenericParameters || m.GetMethodBody() == null) continue;
                    try { m.MethodHandle.GetFunctionPointer(); } catch (Exception) { }
                    yield return 0;
                }
            }
#endif
            yield break;
        }
    }
}
