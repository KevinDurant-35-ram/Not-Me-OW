using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SixtyFun.Cats;
using UnityEngine;
using Object = UnityEngine.Object;
using Tool = SixtyFun.Cats.Tool;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// The trailer, 16:9. Same set and same puppets as the shorts, own lenses. Order in Temp/Shorts/args.txt: "T01-abc 0.333 1" = quick look through three cameras at once,
    /// "T01-b 1 1" = the real thing, 1920x1080, 60 frames a second, shutter open. Letters are the cameras of the scene, v = the upright one.
    /// Every take has a second of air before and after (scene time runs from -1). Output: Recordings/Trailer/Raw. Log and decisions: Docs/Trailer/Log.md
    /// </summary>
    public static partial class ShortsStudio
    {
        const float Air = 1f; static bool wide; static string pick = "a";

        /// <summary>Orders from the command line: Tools/Trailer/film.sh writes Temp/Shorts/go.txt ("refresh" or a line of args) and this starts it.</summary>
        [UnityEditor.InitializeOnLoadMethod]
        static void Listen() { double next = 0; UnityEditor.EditorApplication.update += () => { if (UnityEditor.EditorApplication.timeSinceStartup < next) return; next = UnityEditor.EditorApplication.timeSinceStartup + 0.5; if (!File.Exists(Tmp + "go.txt") || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating) return; string go = File.ReadAllText(Tmp + "go.txt").Trim(); File.Delete(Tmp + "go.txt"); if (go == "refresh") { UnityEditor.AssetDatabase.Refresh(); File.WriteAllText(Tmp + "ready.txt", "ok"); } else { File.WriteAllText(Tmp + "args.txt", go); Film(); } }; }

        static void TrailerStart()
        {
            wide = job[0] == 'T'; Out = wide ? "Recordings/Trailer/Raw/" : "Recordings/Shorts/"; Fps = wide && scale > 0.9f ? 60f : 30f; if (!wide) return;
            Directory.CreateDirectory(Out); int d = job.IndexOf('-'); pick = d < 0 ? "a" : job.Substring(d + 1); if (d > 0) job = job.Substring(0, d); lenses.Clear();
        }

        class Lens { public char id; public int w, h; public System.Diagnostics.Process ff; public Stream pipe; public RenderTexture rt, acc, fin; public Texture2D read; public byte[] buf; }
        static readonly List<Lens> lenses = new List<Lens>();
        static Lens Open(char id)
        {
            var l = lenses.FirstOrDefault(x => x.id == id); if (l != null) return l; bool up = id == 'v' || id == 'w'; int a = Mathf.RoundToInt(1920 * scale / 2f) * 2, b = Mathf.RoundToInt(1080 * scale / 2f) * 2; l = new Lens { id = id, w = up ? b : a, h = up ? a : b };
            l.rt = new RenderTexture(l.w, l.h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { antiAliasing = scale > 0.9f ? Mathf.Max(4, CatsLab.Samples) : 2 }; l.read = new Texture2D(l.w, l.h, TextureFormat.RGB24, false);
            string file = Path.GetFullPath(Out + job + "_" + id + (scale > 0.9f ? "" : "_draft") + ".mp4"); var i = new System.Diagnostics.ProcessStartInfo(File.ReadAllText("Tools/Shorts/ffmpeg.txt").Trim(), "-y -v error -f rawvideo -pix_fmt rgb24 -s " + l.w + "x" + l.h + " -r " + Fps.ToString(Inv) + " -i - -vf vflip -c:v libx264 -preset " + (scale > 0.9f ? "medium -crf 12" : "veryfast -crf 19") + " -pix_fmt yuv420p -color_range tv \"" + file + "\"") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true };
            l.ff = System.Diagnostics.Process.Start(i); l.pipe = l.ff.StandardInput.BaseStream; lenses.Add(l); return l;
        }
        static void CloseLenses() { foreach (var l in lenses) { l.pipe.Flush(); l.pipe.Close(); l.ff.WaitForExit(60000); RenderTexture.active = null; foreach (var r in new[] { l.rt, l.acc, l.fin }) if (r != null) r.Release(); } lenses.Clear(); }

        /// <summary>One frame through one lens. Blur = 11 exposures over half the time between two frames.</summary>
        static void Expose(Lens l, bool blur)
        {
            cam.targetTexture = l.rt; cam.aspect = (float)l.w / l.h; var src = l.rt; float now = cam.fieldOfView;
            if (!blur) cam.Render();
            else
            {
                if (l.acc == null) { l.acc = new RenderTexture(l.w, l.h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); l.fin = new RenderTexture(l.w, l.h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); }
                const int shots = 9; var was = RenderTexture.active; RenderTexture.active = l.acc; GL.Clear(false, true, Color.clear); RenderTexture.active = was; Mean().SetFloat("_K", 1f / shots);
                for (int i = 1; i <= shots; i++) { float k = 0.35f + 0.65f * i / shots; Between(k); cam.fieldOfView = Mathf.Lerp(fov0, now, k); cam.Render(); Graphics.Blit(l.rt, l.acc, Mean()); }
                Between(1f); cam.fieldOfView = now; Graphics.Blit(l.acc, l.fin); src = l.fin;
            }
            fov0 = now; cam.targetTexture = null; var old = RenderTexture.active; RenderTexture.active = src; l.read.ReadPixels(new Rect(0, 0, l.w, l.h), 0, 0); RenderTexture.active = old;
            var raw = l.read.GetRawTextureData<byte>(); if (l.buf == null) l.buf = new byte[raw.Length]; raw.CopyTo(l.buf); l.pipe.Write(l.buf, 0, l.buf.Length);
        }

        /// <summary>One set-up. act = what everybody does (seconds since the action starts, from -1), eyes = the cameras a, b, c in order, up = the upright camera v. after = props that hang on the finished pose.</summary>
        static IEnumerator Take(string name, float seconds, Action<float> act, Action<float> after, Action<float> up, params Action<float>[] eyes)
        {
            Mark(name, "shot"); rolling = true; foreach (var k in marks2) if (k.t != null) Object.DestroyImmediate(k.t.gameObject); marks2.Clear(); int n = Mathf.RoundToInt((seconds + 2f * Air) * Fps); MatchStateController.Instance.DebugSetTimeRemaining(50f);
            var use = pick.Where(ch => ch == 'v' ? up != null : ch - 'a' < eyes.Length).ToArray();
            for (int i = 0; i < n; i++)
            {
                float t = i / Fps - Air; if (i % 60 == 0) MatchStateController.Instance.DebugSetTimeRemaining(50f); act?.Invoke(t); yield return null; Act(); after?.Invoke(t);
                foreach (char ch in use) { cam.nearClipPlane = 0.03f; (ch == 'v' ? up : eyes[ch - 'a'])(t); StepInk(); if (use.Length == 1) Track(i == 0); Expose(Open(ch), use.Length == 1 && shutter && scale > 0.9f); }
                HouseLamps.Focus ??= cam.transform.position; Rest(); frame++;
            }
            rolling = false;
        }

        static void Pic(Vector3 from, Vector3 at, float fov, string file) { Eye(from, at, fov); var l = new Lens { w = 960, h = 540 }; var r = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = r; cam.aspect = 16f / 9f; cam.Render(); cam.targetTexture = null; var o = RenderTexture.active; RenderTexture.active = r; var x = new Texture2D(960, 540, TextureFormat.RGB24, false); x.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); RenderTexture.active = o; Directory.CreateDirectory("Recordings/Trailer/Stills"); File.WriteAllBytes("Recordings/Trailer/Stills/" + file + ".jpg", x.EncodeToJPG(88)); r.Release(); }

        static IEnumerator TrailerScene(string name)
        {
            Cast2(); Tint(B, 1.55f); Fill(1.0f); Away(A); Away(B); ManAway();
            if (name.StartsWith("TG")) return Gag_(name[2] - '0'); switch (name) { case "T08": return T08(); case "TS": return Scout(); case "T01": return T01(); case "T02": return T02(); case "T03": return T03(); case "T04": return T04(); case "T05": return T05(); case "T06": return T06();
                case "T7k": return RoomRip(Kids, "Kids_Void", -1.93f, new[] { A }, new Color(0.16f, 0.20f, 0.36f), -1.9f, 1.6f, 0.66f);
                case "T7d": return RoomRip(Dining, "Dining_N", -2.67f, new[] { B }, new Color(0.42f, 0.24f, 0.30f), -1.9f, 1.6f, 0.66f);
                case "T7b": return RoomRip(BathW, "Bath_Center", -1.80f, new[] { A, B }, new Color(0.26f, 0.42f, 0.36f), -1.25f, 1.2f, 0.66f);
                case "T9a": return T9a(); case "T9b": return T9b(); case "T9c": return T9c(); case "TAa": return TAa(); case "TAb": return TAb(); case "TBa": return TBa(); case "TC": return TC(); case "TDa": return TDa(); case "TDb": return TDb(); case "TE": return TE(); case "TH": return TH(); case "TI": return TI(); case "TJ": return TJ(); case "TK": return TK(); case "TP": return TP(); default: log.AppendLine("no scene " + name); return Scout(); }
        }

        /// <summary>Location scouting: every room, wide, from cat height and from man height; plus where every toy and every wall is.</summary>
        static IEnumerator Scout()
        {
            foreach (var z in RenovationZone.All) log.AppendLine("zone " + z.name + " " + z.surface + " c=" + z.WorldBounds.center.ToString("F2") + " s=" + z.WorldBounds.size.ToString("F2") + " n=" + z.Normal.ToString("F1"));
            foreach (var x in CatToy.All) log.AppendLine("toy " + x.GetType().Name + " " + x.name + " " + x.transform.position.ToString("F2") + " f=" + x.transform.forward.ToString("F1"));
            foreach (var x in SandboxAppliance.All) log.AppendLine("jail " + x.GetType().Name + " " + x.transform.position.ToString("F2") + " f=" + x.transform.forward.ToString("F1") + " dunk=" + x.DunkPoint.ToString("F2"));
            foreach (Panel p in (IEnumerable)typeof(Wreckage).GetField("all", Any).GetValue(Wreckage.Instance)) if (!p.floor) log.AppendLine("panel " + p.zone.name + " o=" + p.origin.ToString("F2") + " u=" + p.u.ToString("F0") + " n=" + p.n.ToString("F0") + " s=" + p.size.ToString("F2") + " live=" + p.live.Count(x => x));
            var f = Object.FindFirstObjectByType<CatsFinale>(FindObjectsInactive.Include); log.AppendLine("finale cam " + f.cam.transform.position.ToString("F2") + " " + f.cam.transform.eulerAngles.ToString("F1") + " fov " + f.cam.fieldOfView + " painter " + f.painterAt.position.ToString("F2") + " from " + f.inspectorFrom.position.ToString("F2") + " at " + f.inspectorAt.position.ToString("F2") + " cats " + f.catsAt[0].position.ToString("F2") + f.catsAt[1].position.ToString("F2"));
            var spots = new (string n, Vector3 e, Vector3 a)[]
            {
                ("living_w", V(-4.2f, 0.7f, 2.4f), V(-9.7f, 1.2f, 2.4f)), ("living_n", V(-6.6f, 0.7f, 0.5f), V(-6.6f, 1.2f, 4.8f)), ("living_e", V(-9.3f, 0.7f, 2.0f), V(-3.5f, 1.1f, 2.6f)),
                ("dining_n", V(0f, 0.7f, 0.3f), V(0f, 1.3f, 4.8f)), ("dining_up", V(0.2f, 0.5f, 3.9f), V(0.2f, 2.4f, 0f)), ("dining_w", V(3.0f, 0.7f, 2.2f), V(-3.3f, 1.2f, 2.4f)),
                ("kitchen_n", V(6.4f, 0.7f, 0.4f), V(6.4f, 1.2f, 4.8f)), ("kitchen_e", V(3.6f, 0.7f, 2.2f), V(9.7f, 1.2f, 2.4f)), ("kitchen_w", V(9.3f, 0.7f, 2.2f), V(3.4f, 1.2f, 2.4f)),
                ("hall_w", V(8.8f, 0.7f, -1.2f), V(-9.5f, 1.0f, -1.2f)), ("hall_e", V(-9.0f, 0.7f, -1.2f), V(9.5f, 1.0f, -1.2f)), ("laundry", V(5.0f, 0.7f, -2.5f), V(5.0f, 1.1f, -5.3f)),
                ("stairs", V(-0.8f, 0.7f, -1.0f), V(0.1f, 1.6f, -6f)), ("stairhead", V(0.8f, 3.7f, -1.0f), V(0.1f, 3.4f, -6f)), ("gallery_w", V(8.6f, 3.75f, -0.7f), V(-9.5f, 4.0f, -0.7f)), ("gallery_e", V(-8.8f, 3.75f, -0.7f), V(9.5f, 4.0f, -0.7f)),
                ("kids_n", V(-3.1f, 3.75f, 1.0f), V(-3.1f, 4.3f, 4.8f)), ("kids_e", V(-4.9f, 3.75f, 2.8f), V(-1.2f, 4.2f, 2.8f)), ("kids_w", V(-1.6f, 3.75f, 2.8f), V(-5f, 4.2f, 2.8f)), ("bed_w", V(-5.6f, 3.75f, 2.8f), V(-9.7f, 4.2f, 2.8f)), ("bed_n", V(-7.5f, 3.75f, 1.1f), V(-7.5f, 4.2f, 4.8f)),
                ("study_e", V(5.9f, 3.75f, 2.8f), V(9.7f, 4.2f, 2.8f)), ("study_w", V(9.4f, 3.75f, 2.8f), V(5.6f, 4.2f, 2.8f)), ("attic_n", V(3.6f, 3.75f, 1.1f), V(3.6f, 4.2f, 4.8f)), ("bath", V(4.9f, 3.75f, -2.6f), V(4.9f, 4.2f, -5.4f)), ("bath_w", V(6.0f, 3.75f, -4.2f), V(3.3f, 4.2f, -4.0f)),
            };
            if (pick != "a") foreach (var s in spots) { HouseLamps.Focus = V(s.a.x * 0.5f + s.e.x * 0.5f, s.e.y - 0.3f, s.a.z * 0.5f + s.e.z * 0.5f); yield return Settle(14); Pic(s.e, s.a, 50f, "set_" + s.n); }
        }
    }
}
