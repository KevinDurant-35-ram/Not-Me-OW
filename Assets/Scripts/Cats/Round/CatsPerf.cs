using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SixtyFun.Cats
{
    /// <summary>
    /// The measuring part of -smoke. Only looks: nothing here runs without -smoke on the command line.
    /// -smoke "folder" [-players 1|2] [-lang ru|en] [-perf]     the same route through every room, a blackout, a gag and the finale
    ///                  [-ablate]                               fixed views with effects switched off one by one
    ///                  [-roomshots]                            one picture per room from fixed points
    ///                  [-proflog]                              development build only: raw Profiler logs next to the report
    /// </summary>
    public static class CatsPerf
    {
        static string[] Args => Environment.GetCommandLineArgs();
        public static bool Has(string a) => Array.IndexOf(Args, a) >= 0;
        public static string Value(string a, string other) { int i = Array.IndexOf(Args, a); return i >= 0 && i + 1 < Args.Length ? Args[i + 1] : other; }
        public static int Players => Value("-players", "2") == "1" ? 1 : 2;
        static string N(double v, string f = "0.00") => v.ToString(f, CultureInfo.InvariantCulture);

        /// <summary>-profload "file.raw", development build: a Profiler log of the moment the flat wakes up.</summary>
        static bool sliced;
        public static void Slice(bool on)
        {
            string file = Debug.isDebugBuild ? Value("-profload", null) : null; if (file == null) return;
            if (on && sliced) return; sliced |= on;
            if (on) { Profiler.logFile = file; Profiler.enableBinaryLog = true; Profiler.enabled = true; } else { Profiler.enabled = false; Profiler.logFile = ""; }
        }

        /// <summary>The language of this launch only: the player's own choice in the settings stays as it was.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Language()
        {
            string want = Has("-smoke") ? Value("-lang", null) : null; if (want == null) return;
            const string Pref = "60sOfFun.lang"; bool had = PlayerPrefs.HasKey(Pref); int was = PlayerPrefs.GetInt(Pref, 0);
            Loc.Use(want == "en"); if (had) PlayerPrefs.SetInt(Pref, was); else PlayerPrefs.DeleteKey(Pref); PlayerPrefs.Save();
        }

        // ------------------------------------------------------------------ waiting for the screen
        /// <summary>
        /// Unity counts the wait for the swap chain (DXGI.WaitOnSwapChain) as main thread time, so a slow video card looks like a slow processor.
        /// Two marks around that step of the player loop tell how long it was, and the rest is real work.
        /// </summary>
        static class SwapWait
        {
            static long from; public static float Ms; static bool ready;
            public static void Install()
            {
                if (ready) return; var loop = PlayerLoop.GetCurrentPlayerLoop();
                for (int i = 0; i < loop.subSystemList.Length; i++)
                {
                    if (loop.subSystemList[i].type != typeof(TimeUpdate)) continue;
                    var list = loop.subSystemList[i].subSystemList.ToList(); int at = list.FindIndex(x => x.type == typeof(TimeUpdate.WaitForLastPresentationAndUpdateTime)); if (at < 0) return;
                    list.Insert(at + 1, new PlayerLoopSystem { type = typeof(CatsPerf), updateDelegate = () => Ms = (float)((System.Diagnostics.Stopwatch.GetTimestamp() - from) * 1000.0 / System.Diagnostics.Stopwatch.Frequency) });
                    list.Insert(at, new PlayerLoopSystem { type = typeof(CatsPerf), updateDelegate = () => from = System.Diagnostics.Stopwatch.GetTimestamp() });
                    loop.subSystemList[i].subSystemList = list.ToArray(); PlayerLoop.SetPlayerLoop(loop); ready = true; return;
                }
            }
        }

        // ------------------------------------------------------------------ frame meter
        /// <summary>Length of every frame, and processor and video card apart (FrameTimingManager; needs Frame Timing Stats in the build).</summary>
        public class Meter
        {
            struct Frame { public float t, ms, swap; public string tag; public int gc; public bool skip; }
            struct Timing { public int at; public double cpu, main, wait, render, gpu; public ulong id; }
            readonly List<Frame> frames = new List<Frame>(32768); readonly List<Timing> timings = new List<Timing>(32768); readonly FrameTiming[] one = new FrameTiming[1];
            public string Tag = "start"; string lastTag = "start"; public bool On; bool wasOn; float t0; int gc; ulong lastId; int skip;
            public string LogDir; int logs; int logFrames;

            /// <summary>A picture is being saved: these frames are ours, not the game's.</summary>
            public void Skip(int n) => skip = Mathf.Max(skip, n);

            public IEnumerator Run()
            {
                t0 = Time.realtimeSinceStartup; SwapWait.Install(); yield return null;
                while (true)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    int now = GC.CollectionCount(0);
                    // the length known now belongs to the frame before
                    if (wasOn) frames.Add(new Frame { t = Time.realtimeSinceStartup - t0, ms = Time.unscaledDeltaTime * 1000f, swap = SwapWait.Ms, tag = lastTag, gc = now - gc, skip = skip > 0 });
                    if (skip > 0) skip--;
                    if (On && FrameTimingManager.GetLatestTimings(1, one) > 0 && one[0].frameStartTimestamp != lastId)
                    {
                        lastId = one[0].frameStartTimestamp;
                        timings.Add(new Timing { at = frames.Count, cpu = one[0].cpuFrameTime, main = one[0].cpuMainThreadFrameTime, wait = one[0].cpuMainThreadPresentWaitTime, render = one[0].cpuRenderThreadFrameTime, gpu = one[0].gpuFrameTime, id = lastId });
                    }
                    gc = now; wasOn = On; lastTag = Tag; Log();
                    yield return null;
                }
            }

            void Log()
            {
                if (LogDir == null || !On) return;
                if (logFrames++ % 1200 != 0) return;
                Profiler.enabled = false; Profiler.logFile = Path.Combine(LogDir, "prof_" + logs++); Profiler.enableBinaryLog = true; Profiler.enabled = true; Skip(4);
            }
            public void StopLog() { if (LogDir != null) { Profiler.enabled = false; Profiler.logFile = ""; } }

            static double Mean(IEnumerable<double> v) { double s = 0; int n = 0; foreach (var x in v) { s += x; n++; } return n > 0 ? s / n : 0; }

            /// <summary>only = the part of the session the averages are taken from; the longest frames are looked for everywhere.</summary>
            public string Report(Func<string, bool> only)
            {
                var sb = new StringBuilder(); var good = frames.Where(f => !f.skip).ToList(); var part = good.Where(f => only(f.tag)).Select(f => (double)f.ms).OrderByDescending(x => x).ToList(); if (part.Count == 0) return "no frames\n";
                int worst = Mathf.Max(1, part.Count / 100); double mean = part.Average(), low = part.Take(worst).Average();
                sb.AppendLine("frames=" + part.Count + " seconds=" + N(part.Sum() / 1000.0, "0.0"));
                sb.AppendLine("avgFps=" + N(1000.0 / mean, "0.0") + " avgMs=" + N(mean));
                sb.AppendLine("low1Fps=" + N(1000.0 / low, "0.0") + " low1Ms=" + N(low) + " p99Ms=" + N(part[Mathf.Min(part.Count - 1, worst)]) + " medianMs=" + N(part[part.Count / 2]));
                sb.AppendLine("over33ms=" + part.Count(x => x > 33.4) + " over16ms=" + part.Count(x => x > 16.8));
                var tm = timings.Where(x => x.at < frames.Count && x.at > 4 && only(frames[Mathf.Max(0, x.at - 4)].tag)).ToList(); var g = tm.Where(x => x.gpu > 0).Select(x => x.gpu).OrderBy(x => x).ToList();
                double swap = good.Where(f => only(f.tag)).Average(f => (double)f.swap), held = Mean(tm.Select(x => x.wait));
                sb.AppendLine("cpuWorkMs=" + N(mean - swap - held) + " cpuMainMs=" + N(Mean(tm.Select(x => x.main))) + " swapWaitMs=" + N(swap) + " cpuRenderThreadMs=" + N(Mean(tm.Select(x => x.render))) + " presentWaitMs=" + N(held) + " gpuMs=" + N(Mean(g)) + " gpuP99Ms=" + N(g.Count > 0 ? g[(int)(g.Count * 0.99)] : 0) + " timed=" + tm.Count + " gpuTimed=" + g.Count);
                sb.AppendLine("gcRuns=" + good.Sum(f => f.gc));
                var top = good.OrderByDescending(f => f.ms).Take(8).ToList(); int k = 0;
                foreach (var f in top)
                {
                    int i = frames.IndexOf(f); Timing hit = default; double gap = 1e9;
                    foreach (var x in timings) if (x.at >= i && x.at <= i + 9 && Math.Abs(x.cpu - f.ms) < gap) { gap = Math.Abs(x.cpu - f.ms); hit = x; }
                    sb.AppendLine("long" + ++k + "Ms=" + N(f.ms, "0.0") + " at=" + N(f.t, "0.0") + "s moment=" + f.tag + " gc=" + f.gc + " swapWait=" + N(f.swap, "0.0") + (gap < 1e8 ? " main=" + N(hit.main, "0.0") + " render=" + N(hit.render, "0.0") + " wait=" + N(hit.wait, "0.0") + " gpu=" + N(hit.gpu, "0.0") : ""));
                }
                foreach (var tag in good.Select(f => f.tag).Distinct().ToList()) { var v = good.Where(f => f.tag == tag).Select(f => (double)f.ms).ToList(); sb.AppendLine("part " + tag + ": n=" + v.Count + " avgMs=" + N(v.Average()) + " maxMs=" + N(v.Max(), "0.0")); }
                return sb.ToString();
            }

            public void Csv(string path)
            {
                var sb = new StringBuilder("t,ms,swapWait,moment,gc,ours\n"); foreach (var f in frames) sb.Append(N(f.t, "0.000")).Append(',').Append(N(f.ms)).Append(',').Append(N(f.swap)).Append(',').Append(f.tag).Append(',').Append(f.gc).Append(',').Append(f.skip ? 1 : 0).Append('\n');
                File.WriteAllText(path, sb.ToString());
            }

            /// <summary>For fixed views: means since the last call.</summary>
            public (double ms, double gpu, double main, double render) Take()
            {
                var r = (Mean(frames.Select(f => (double)f.ms)), Mean(timings.Where(x => x.gpu > 0).Select(x => x.gpu)), Mean(frames.Select(f => (double)(f.ms - f.swap))) - Mean(timings.Select(x => x.wait)), Mean(timings.Select(x => x.render)));
                frames.Clear(); timings.Clear(); return r;
            }
        }

        public static string Head() => "gpu=" + SystemInfo.graphicsDeviceName + " | api=" + SystemInfo.graphicsDeviceType + " | driver=" + SystemInfo.graphicsDeviceVersion + " | screen=" + Screen.width + "x" + Screen.height + " " + Screen.fullScreenMode
            + " | vsync=" + QualitySettings.vSyncCount + " | queued=" + QualitySettings.maxQueuedFrames + " | quality=" + QualitySettings.names[QualitySettings.GetQualityLevel()] + " | capInGame=" + SettingsManager.FrameCap + " | players=" + CatsRound.Instance.inputs.Count + " | lang=" + (Loc.En ? "en" : "ru") + " | dev=" + Debug.isDebugBuild + " | timing=" + FrameTimingManager.IsFeatureEnabled() + " | charge=" + SystemInfo.batteryStatus + "\n";

        // ------------------------------------------------------------------ the route
        class Dummy : ICatInput
        {
            public CatCommands Next; int frame = -1; CatCommands now;
            public string DeviceName => "Тест"; public bool Connected => true; public bool HasLook => false; public string Key(CatAction a) => "A";
            public CatCommands Read() { if (frame != Time.frameCount) { frame = Time.frameCount; now = Next; Next.pawPressed = Next.meow = false; } return now; }
        }

        static float FloorOf(RoomId id) => ApartmentRoom.Get(id).transform.position.y;

        static List<RenovationZone> Route() => RenovationZone.All.Where(z => !z.IsFloor && ApartmentRoom.Get(z.room) != null).GroupBy(z => z.room).OrderBy(g => (int)g.Key).Select(g => g.OrderByDescending(z => z.weight).ThenBy(z => z.zoneId, StringComparer.Ordinal).First()).ToList();

        static void Bring(PlayerCat c, RenovationZone z)
        {
            float y = FloorOf(z.room); Vector3 m = z.WorldBounds.center; m.y = y + 0.6f; Vector3 p = z.GetComponent<Collider>().ClosestPoint(m) + z.Normal * 0.35f; p.y = y + 0.05f;
            c.Teleport(p, Quaternion.LookRotation(-z.Normal));
        }

        public static IEnumerator Play(MonoBehaviour host, string dir, Func<int> errors)
        {
            UnityEngine.Random.InitState(7); var r = CatsRound.Instance; var d = new[] { new Dummy(), new Dummy() };
            yield return new WaitForSecondsRealtime(2f); r.Join(d[0]); if (Players == 2) r.Join(d[1]); yield return new WaitForSecondsRealtime(0.5f);
            if (Has("-nomischief")) r.config.mischief = false; var stress = Has("-fxstress") ? new GameObject("FxStress").AddComponent<FxStress>() : null;
            var meter = new Meter { On = true, LogDir = Has("-proflog") ? dir : null }; host.StartCoroutine(meter.Run()); yield return null; yield return null;
            meter.Tag = "begin"; r.Begin(); yield return new WaitForSecondsRealtime(0.7f);
            var route = Route(); foreach (var z in route) if (z.Clean < 0.99f) z.DebugCompleteAll(); yield return new WaitForSecondsRealtime(0.3f);
            const float Visit = 2.6f;
            for (int n = 0; n < route.Count; n++)
            {
                float t = Time.realtimeSinceStartup; meter.Tag = "play " + route[n].room + " arrive"; int f0 = Time.frameCount;
                foreach (var c in r.cats) if (c.Free) Bring(c, route[(n + c.slot * (route.Count / 2)) % route.Count]);
                float age; while ((age = Time.realtimeSinceStartup - t) < Visit)
                {
                    if (Time.frameCount - f0 > 6) meter.Tag = "play " + route[n].room + (age < 1.7f ? " scratch" : " run");
                    foreach (var c in r.cats) { var i = d[c.slot]; i.Next.pawHeld = age > 0.2f && age < 1.7f; i.Next.move = age < 1.7f ? new Vector2(0f, age < 0.3f ? 0.4f : 0f) : new Vector2(c.slot == 0 ? 0.6f : -0.6f, -0.8f); }
                    yield return null;
                }
            }
            foreach (var i in d) { i.Next.pawHeld = false; i.Next.move = new Vector2(0.5f, 0.5f); }
            meter.Tag = "play blackout"; r.fuse.Use(r.cats[0]); yield return new WaitForSecondsRealtime(2.5f);
            meter.Tag = "play gag"; r.painter.BecomeVictim(Gag.Slip, r.cats[0]); yield return new WaitForSecondsRealtime(2f);
            if (Mischief.On && stress == null)
            {   // the window and the breakdown of the painter, both cats tearing
                meter.Tag = "play breakdown"; foreach (var t in new[] { Trick.Bell, Trick.Loaf, Trick.Pink }) Mischief.Instance.Landed(t, r.cats[0]); yield return new WaitForSecondsRealtime(0.2f); foreach (var c in r.cats) if (c.Free) Bring(c, route[(2 + c.slot * 3) % route.Count]); foreach (var i in d) { i.Next.move = Vector2.zero; i.Next.pawHeld = true; }
                yield return new WaitForSecondsRealtime(9f); foreach (var i in d) i.Next.pawHeld = false;
            }
            meter.Tag = "finale"; MatchStateController.Instance.DebugSetTimeRemaining(0.2f);
            float guard = 0f; while (r.Phase != CatsPhase.Results && guard < 20f) { guard += Time.unscaledDeltaTime; yield return null; }
            meter.Tag = "results"; yield return new WaitForSecondsRealtime(1f);
            meter.On = false; meter.StopLog(); yield return null; yield return null;
            meter.Csv(Path.Combine(dir, "frames.csv"));
            File.WriteAllText(Path.Combine(dir, "report.txt"), Head() + "phase=" + r.Phase + " errors=" + errors() + " mischief=" + r.config.mischief + " fxPeak=" + (stress != null ? stress.Peak : 0) + "\n" + meter.Report(x => x.StartsWith("play")));
        }

        // ------------------------------------------------------------------ fixed views
        /// <summary>The nine views of CatsStyleLab, so old pictures stay comparable; other rooms are seen along their longer side.</summary>
        static readonly (RoomId id, Vector3 from, Vector3 at)[] Known =
        {
            (RoomId.Living, new Vector3(-4.3f, 1.75f, 0.35f), new Vector3(-9.6f, 0.75f, 2.6f)), (RoomId.Dining, new Vector3(-2.9f, 1.9f, 0.4f), new Vector3(0.9f, 0.9f, 4.6f)),
            (RoomId.Kitchen, new Vector3(4.0f, 1.9f, 3.4f), new Vector3(7.9f, 0.7f, -0.2f)), (RoomId.Bedroom, new Vector3(-9.3f, 4.95f, 1.5f), new Vector3(-5.6f, 3.8f, 3.0f)),
            (RoomId.Kids, new Vector3(-5.0f, 4.95f, 1.3f), new Vector3(-1.5f, 3.8f, 2.9f)), (RoomId.Study, new Vector3(9.1f, 4.95f, 1.2f), new Vector3(5.5f, 3.8f, 2.8f)),
            (RoomId.Hallway, new Vector3(0.4f, 1.7f, -1.3f), new Vector3(-6f, 0.4f, -1.4f)), (RoomId.Laundry, new Vector3(4.6f, 1.9f, -2.2f), new Vector3(4.8f, 0.3f, -4.6f)), (RoomId.Bathroom, new Vector3(4.4f, 4.95f, -2.5f), new Vector3(4.4f, 3.2f, -4.4f))
        };

        public static List<(RoomId id, Vector3 from, Vector3 at)> Views()
        {
            var v = Known.Where(k => ApartmentRoom.Get(k.id) != null).ToList();
            foreach (var room in ApartmentRoom.All.OrderBy(x => (int)x.id))
            {
                if (room.id == RoomId.Outside || v.Any(k => k.id == room.id)) continue;
                Vector3 c = room.transform.position, along = room.size.x >= room.size.z ? Vector3.right : Vector3.forward; float half = Mathf.Max(room.size.x, room.size.z) * 0.42f;
                v.Add((room.id, c + Vector3.up * 1.6f - along * half, c + Vector3.up * 0.8f + along * half));
            }
            return v;
        }

        public static Vector3 LampSpot((RoomId id, Vector3 from, Vector3 at) v) => new Vector3(v.id == RoomId.Hallway ? -3.4f : v.at.x, FloorOf(v.id), v.at.z);

        static IEnumerator Still(int players, Dummy[] d)
        {
            var r = CatsRound.Instance; UnityEngine.Random.InitState(7);
            yield return new WaitForSecondsRealtime(2f); r.Join(d[0]); if (players == 2) r.Join(d[1]); r.Begin(); yield return new WaitForSecondsRealtime(1f);
            foreach (var z in RenovationZone.All) { z.startsClean = false; z.ResetForRound(true); z.DebugCompleteAll(); } Wreckage.Instance.ResetForRound(true);
            MatchStateController.Instance.DebugSetTimeRemaining(55f); foreach (var c in r.cameras) c.enabled = false;
            yield return new WaitForSecondsRealtime(1.5f);
        }

        public static void Aim(Camera cam, (RoomId id, Vector3 from, Vector3 at) v) { cam.transform.position = v.from; cam.transform.LookAt(v.at); cam.fieldOfView = 68f; }

        /// <summary>0 = High, 1 = Medium, 2 = Low, as in the renderer.</summary>
        static void Blur(UniversalRenderPipelineAsset urp, int quality) => Ao(urp, "BlurQuality", quality);
        /// <summary>Samples: 0 = 12, 1 = 8, 2 = 4.</summary>
        static void Ao(UniversalRenderPipelineAsset urp, string field, int quality)
        {
            const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; var f = Occlusion(urp); if (f == null) return;
            var set = f.GetType().GetField("m_Settings", Any).GetValue(f); var q = set.GetType().GetField(field, Any); q.SetValue(set, Enum.ToObject(q.FieldType, quality));
        }

        static ScriptableRendererFeature Occlusion(UniversalRenderPipelineAsset urp)
        {
            foreach (var rd in urp.rendererDataList) if (rd != null) foreach (var f in rd.rendererFeatures) if (f != null && f.name.Contains("AmbientOcclusion")) return f;
            return null;
        }

        public static IEnumerator Ablate(MonoBehaviour host, string dir, Func<int> errors)
        {
            int players = Players; yield return Still(players, new[] { new Dummy(), new Dummy() }); var r = CatsRound.Instance;
            var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; var ssao = Occlusion(urp);
            var cams = r.cameras.Where(c => c.gameObject.activeInHierarchy).Select(c => c.GetComponent<Camera>()).ToArray(); var datas = cams.Select(c => c.GetUniversalAdditionalCameraData()).ToArray(); var aa = datas[0].antialiasing;
            var bloom = new List<Bloom>(); foreach (var v in UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.profile != null && v.profile.TryGet<Bloom>(out var b) && b.active) bloom.Add(b);
            var bloomWas = bloom.Select(x => x.intensity.value).ToArray();      // strength 0, not "inactive": an inactive one hands over to the default profile, which has a bloom of its own
            var sun = ApartmentLightingController.Instance.sun; var lamps = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l != sun).ToArray(); var lampWas = lamps.Select(l => l.shadows).ToArray(); var sunWas = sun.shadows; int msaa = urp.msaaSampleCount; float scale = urp.renderScale;
            bool noLamps = false, noSun = false;
            // HouseLamps gives its lamps their shadows back every frame, so they are taken away right before the picture is drawn
            RenderPipelineManager.beginContextRendering += (c, l) => { if (noLamps) foreach (var x in lamps) if (x != null && x.shadows != LightShadows.None) x.shadows = LightShadows.None; if (noSun) sun.shadows = LightShadows.None; };
            var mats = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).SelectMany(x => x.sharedMaterials).Where(m => m != null).Distinct().ToArray(); var small = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(x => x.shadowCastingMode == ShadowCastingMode.On && x.bounds.size.magnitude < 0.35f).ToArray(); int level = QualitySettings.GetQualityLevel();
            void Ink(bool on) { foreach (var m in mats) if (m != null) m.SetShaderPassEnabled("SRPDefaultUnlit", on); }
            void Small(bool on) { foreach (var x in small) if (x != null) x.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off; }
            void Level(string n) { int i = Array.IndexOf(QualitySettings.names, n); if (i >= 0) QualitySettings.SetQualityLevel(i, true); }
            void Back() { if (QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true); Ink(true); Small(true); Shader.SetGlobalFloat("_SF_Full", 0f); ssao?.SetActive(true); Blur(urp, 0); Ao(urp, "Samples", 1); urp.msaaSampleCount = msaa; foreach (var x in datas) x.antialiasing = aa; for (int i = 0; i < bloom.Count; i++) bloom[i].intensity.Override(bloomWas[i]); if (noLamps) for (int i = 0; i < lamps.Length; i++) lamps[i].shadows = lampWas[i]; noLamps = noSun = false; sun.shadows = sunWas; urp.renderScale = scale; }
            // what the project had before 25 December 2026, in the same launch, so that other programs disturb both alike
            var softField = typeof(UniversalRenderPipelineAsset).GetField("m_SoftShadowQuality", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); object soft = softField.GetValue(urp); bool opaque = urp.supportsCameraOpaqueTexture, depth = urp.supportsCameraDepthTexture; float far = urp.shadowDistance; int cascades = urp.shadowCascadeCount;
            void Old(bool on) { urp.supportsCameraOpaqueTexture = on || opaque; urp.supportsCameraDepthTexture = on || depth; urp.shadowDistance = on ? 50f : far; urp.shadowCascadeCount = on ? 4 : cascades; if (on) urp.msaaSampleCount = 4; softField.SetValue(urp, on ? SoftShadowQuality.High : soft); }
            var tests = new (string n, Action a)[]
            {
                ("all", () => { }), ("noSSAO", () => ssao?.SetActive(false)), ("noMSAA", () => urp.msaaSampleCount = 1), ("noFXAA", () => { foreach (var x in datas) x.antialiasing = AntialiasingMode.None; }), ("noBloom", () => { foreach (var x in bloom) x.intensity.Override(0f); }),
                ("all2", () => { }), ("noLampShadows", () => noLamps = true), ("noSunShadow", () => noSun = true), ("scale075", () => urp.renderScale = 0.75f), ("oldSettings", () => Old(true)), ("oldOpaqueCopy", () => urp.supportsCameraOpaqueTexture = true), ("msaa4", () => urp.msaaSampleCount = 4), ("ssaoBlurMedium", () => Blur(urp, 1)), ("ssao4", () => Ao(urp, "Samples", 2)), ("noOutline", () => Ink(false)), ("noSmallShadows", () => Small(false)), ("fullWalls", () => Shader.SetGlobalFloat("_SF_Full", 1f)), ("medium", () => Level("PC Medium")), ("low", () => Level("PC Low")), ("all3", () => { })
            };
            if (Has("-tests")) { var want = Value("-tests", "").Split(','); tests = tests.Where(x => x.n.StartsWith("all") || want.Contains(x.n)).ToArray(); }
            var meter = new Meter { On = true }; host.StartCoroutine(meter.Run()); var csv = new StringBuilder("room,test,frameMs,gpuMs,cpuWorkMs,cpuRenderMs\n"); var sum = tests.ToDictionary(t => t.n, t => new double[4]); var views = Views();
            for (int n = 0; n < views.Count; n++)
            {
                Time.timeScale = 1f; MatchStateController.Instance.DebugSetTimeRemaining(55f);
                for (int i = 0; i < cams.Length; i++) { var v = views[(n + i * (views.Count / 2)) % views.Count]; Aim(cams[i], v); r.cats[i].Teleport(LampSpot(v) + Vector3.up * 0.05f, Quaternion.identity); }
                yield return new WaitForSecondsRealtime(0.35f); Time.timeScale = 0f;
                foreach (var (name, act) in tests)
                {
                    Old(false); Back(); act(); yield return new WaitForSecondsRealtime(0.2f); for (int i = 0; i < 6; i++) yield return null;
                    meter.Take(); yield return new WaitForSecondsRealtime(0.45f); var m = meter.Take(); var s = sum[name]; s[0] += m.ms; s[1] += m.gpu; s[2] += m.main; s[3] += m.render;
                    csv.AppendLine(views[n].id + "," + name + "," + N(m.ms, "0.000") + "," + N(m.gpu, "0.000") + "," + N(m.main, "0.000") + "," + N(m.render, "0.000"));
                }
                Old(false); Back();
            }
            Time.timeScale = 1f; File.WriteAllText(Path.Combine(dir, "ablate.csv"), csv.ToString());
            var sb = new StringBuilder(Head() + "errors=" + errors() + " rooms=" + views.Count + " found: ssao=" + (ssao != null) + " bloom=" + bloom.Count + " aa=" + aa + " msaa=" + msaa + " lampsWithShadow=" + lampWas.Count(x => x != LightShadows.None) + " sun=" + sunWas + " smallCasters=" + small.Length + "\n");
            double[] all = new double[4]; for (int i = 0; i < 4; i++) all[i] = (sum["all"][i] + sum["all2"][i] + sum["all3"][i]) / 3.0;
            foreach (var (name, _) in tests) { var s = sum[name]; sb.AppendLine(name + " frameMs=" + N(s[0] / views.Count) + " gpuMs=" + N(s[1] / views.Count) + " cpuWorkMs=" + N(s[2] / views.Count) + " renderMs=" + N(s[3] / views.Count) + " | saved frame=" + N((all[0] - s[0]) / views.Count) + " gpu=" + N((all[1] - s[1]) / views.Count)); }
            File.WriteAllText(Path.Combine(dir, "report.txt"), sb.ToString());
        }

        public static IEnumerator Rooms(string dir, Func<int> errors)
        {
            yield return Still(1, new[] { new Dummy(), new Dummy() }); var r = CatsRound.Instance; var cam = r.cameras[0].GetComponent<Camera>(); var log = new StringBuilder(Head());
            var rp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; if (Has("-msaa4")) rp.msaaSampleCount = 4; if (Has("-blurmedium")) Blur(rp, 1); if (Has("-ssao4")) Ao(rp, "Samples", 2);
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.enabled = false;
            r.cats[0].Teleport(new Vector3(-9.4f, 0.02f, -1f), Quaternion.identity);
            foreach (var who in new[] { r.cats[0].gameObject, r.painter.gameObject }) foreach (var x in who.GetComponentsInChildren<Renderer>(true)) x.enabled = false;
            foreach (var state in new[] { "light", "dark" })
            {
                var light = ApartmentLightingController.Instance; if (state == "dark") { light.StartBlackout(60f); yield return new WaitForSecondsRealtime(1.5f); }
                foreach (var v in Views())
                {
                    Time.timeScale = 1f; MatchStateController.Instance.DebugSetTimeRemaining(55f); HouseLamps.Focus = LampSpot(v); Aim(cam, v); yield return new WaitForSecondsRealtime(0.4f); Time.timeScale = 0f; Aim(cam, v); yield return null; yield return null;
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, "room_" + v.id + "_" + state + ".png")); yield return null; yield return null; yield return new WaitForSecondsRealtime(0.15f);
                    if (state == "light") log.AppendLine(v.id + " from=" + v.from.ToString("0.00", CultureInfo.InvariantCulture) + " at=" + v.at.ToString("0.00", CultureInfo.InvariantCulture) + " fov=68 lamps=" + LampSpot(v).ToString("0.00", CultureInfo.InvariantCulture));
                }
            }
            HouseLamps.Focus = null; Time.timeScale = 1f; log.AppendLine("errors=" + errors()); File.WriteAllText(Path.Combine(dir, "points.txt"), log.ToString());
        }
    }
}
