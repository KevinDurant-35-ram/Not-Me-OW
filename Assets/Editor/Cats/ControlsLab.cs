using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using SixtyFun.Cats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Does a paw tear only what it reaches, does the cat stay out of walls and furniture, does the camera leave the player alone? One cat claws every wall of every room from places it can stand on.
    /// Output: Temp/Cats/controls.txt. Changes nothing in the project.
    /// </summary>
    [InitializeOnLoad]
    public static class ControlsLab
    {
        const string Job = "60sOfFun.ControlsLab", Out = "Temp/Cats/controls.txt"; static readonly StringBuilder log = new StringBuilder(); static int errors;
        static ControlsLab() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Lab - Controls", priority = 128)]
        public static void Go()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Controls] open the level in edit mode"); return; }
            Directory.CreateDirectory("Temp/Cats"); File.Delete(Out); SessionState.SetBool(Job, true); EditorApplication.EnterPlaymode();
        }

        static void OnPlay(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Job, false)) return;
            SessionState.SetBool(Job, false); log.Clear(); errors = 0; Application.logMessageReceived += OnLog; CatsRound.Instance.Headless = true; AudioListener.volume = 0f; Random.InitState(5);
            PlayModeRunner.Run(Run(), () => { Application.logMessageReceived -= OnLog; AudioListener.volume = 1f; File.WriteAllText(Out, "errors=" + errors + "\n" + log); EditorApplication.ExitPlaymode(); }, 1f / 40f);
        }
        static void OnLog(string m, string stack, LogType t) { if (t != LogType.Error && t != LogType.Exception || m.Contains("generators.ai")) return; errors++; if (errors < 8) log.AppendLine("!! " + m + "\n" + string.Join("\n", stack.Split('\n').Take(3))); }

        class Pad : ICatInput
        {
            public CatCommands Next; public string DeviceName => "Pad"; public bool Connected => true; public bool HasLook => true; public string Key(CatAction a) => "X";
            public CatCommands Read() { var n = Next; Next.jump = Next.pawPressed = Next.meow = false; return n; }
        }

        static int World => SfLayers.WorldMask & ~(1 << SfLayers.Pest);
        static readonly string[] Bones = { "Hips", "Spine2", "Chest", "Head" };

        static IEnumerator Run()
        {
            PlayModeRunner.WaitSeconds W(float s) => new PlayModeRunner.WaitSeconds(s); CatPaw.OneButton = false; var r = CatsRound.Instance; var ms = MatchStateController.Instance; yield return W(0.4f); var pad = new Pad(); r.Join(pad); r.Begin(); yield return null; yield return null;
            var cat = r.cats[0]; r.painter.Script(true); r.painter.body.Teleport(new Vector3(8.9f, 0f, -1.2f), Quaternion.identity); var bones = Bones.Select(b => SfUtil.FindDeep(cat.transform, b)).ToArray();
            var panels = ((List<Panel>)typeof(Wreckage).GetField("all", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(Wreckage.Instance)).Where(p => !p.floor).ToList();
            float farAll = 0f; int spots = 0, bad = 0; var worst = new List<(float, string)>(); var perRoom = new Dictionary<RoomId, (float far, float slid, float area, float dmg, int n)>(); float skinWorst = 0f;
            foreach (var p in panels)
            {
                float y = p.zone.WorldBounds.min.y > 2f ? 3.05f : 0f; if (p.size.x < 0.8f) continue;
                for (float x = 0.5f; x < p.size.x - 0.3f; x += 1.3f)
                {
                    Vector3 at = p.World(new Vector2(x, 0f)); at.y = y + 0.03f; at += p.n * 0.27f;
                    if (Physics.CheckCapsule(at + Vector3.up * 0.2f, at + Vector3.up * 0.3f, 0.16f, World, QueryTriggerInteraction.Ignore) || !Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, 0.6f, World, QueryTriggerInteraction.Ignore) || !p.Whole(new Vector2(x, 0.5f), 0.2f, 0.3f) && p.zone.Clean > 0.5f) continue;
                    foreach (string how in new[] { "stand", "jump" })
                    {
                        foreach (var z in RenovationZone.All) { z.startsClean = false; z.ResetForRound(true); z.DebugCompleteAll(); } Wreckage.Instance.ResetForRound(true); ms.DebugSetTimeRemaining(50f); pad.Next = default; cat.Teleport(at, Quaternion.LookRotation(-p.n)); cat.cam.Snap(); yield return null; yield return null;
                        if (Wreckage.Wall(cat.transform.position + Vector3.up * 0.28f, 0.62f) == null) break;
                        spots++; Vector3 from = cat.transform.position; float clean = p.zone.Clean, deep = 0f; string where = ""; pad.Next.pawHeld = true; pad.Next.pawPressed = true;
                        for (int i = 0; i < (how == "stand" ? 160 : 70); i++)
                        {
                            if (how == "jump") { pad.Next.move = new Vector2(0f, 1f); if (i % 34 == 6) pad.Next.jump = true; }
                            yield return null;
                            for (int b = 0; b < bones.Length; b++)
                            {   // how far a bone is inside something solid: a bone is not allowed behind the paper or in a cupboard
                                Vector3 q = bones[b].position; float d = 0f; var m = p.On(q); if (m.x > 0f && m.x < p.size.x && m.y > 0f && m.y < p.size.y && p.live[Mathf.Clamp((int)(m.y / p.size.y * p.h), 0, p.h - 1) * p.w + Mathf.Clamp((int)(m.x / p.size.x * p.w), 0, p.w - 1)] && -Vector3.Dot(q - p.origin, p.n) < 0.5f) d = -Vector3.Dot(q - p.origin, p.n);
                                foreach (var c in Physics.OverlapSphere(q, 0.02f, World, QueryTriggerInteraction.Ignore)) { d = Mathf.Max(d, 0.03f); if (d <= 0.031f && where == "") where = c.name; }
                                if (d > deep) { deep = d; where = Bones[b] + (where.Length > 0 && !where.Contains(" ") ? " " + where : where); }
                            }
                        }
                        float far = 0f, area = 0f; foreach (var o in panels) if (o.zone == p.zone) for (int i = 0; i < o.torn.Length; i++) if (o.torn[i]) { Vector3 c = o.World(o.Mid(i)) - from; c.y = 0f; far = Mathf.Max(far, c.magnitude); area += 0.04f; }
                        float slid = Vector3.Distance(from, cat.transform.position); string id = p.zone.room + " " + how + " at " + from.ToString("F1");
                        if (how == "stand") { perRoom.TryGetValue(p.zone.room, out var s); perRoom[p.zone.room] = (Mathf.Max(s.far, far), Mathf.Max(s.slid, slid), s.area + area, s.dmg + clean - p.zone.Clean, s.n + 1); farAll = Mathf.Max(farAll, far); }
                        if (deep > 0.029f) { bad++; worst.Add((deep, id + ": " + where)); } skinWorst = Mathf.Max(skinWorst, deep); pad.Next = default; yield return null;
                    }
                }
            }
            // the bathroom from one place after four seconds of clawing: as it was (no limit) and now
            {
                var p = panels.Where(q => q.zone.room == RoomId.Bathroom).OrderByDescending(q => q.size.x).First(); float keep = CatsConfig.I.clawReach; var room = ApartmentRoom.Get(RoomId.Bathroom).transform.position; Vector3 at = p.World(new Vector2(p.size.x * 0.5f, 0f)) + p.n * 0.27f; at.y = 3.08f;
                var eye = new GameObject("LabCam").AddComponent<Camera>(); eye.enabled = false; eye.nearClipPlane = 0.05f; eye.useOcclusionCulling = false; UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(eye).renderPostProcessing = true; eye.fieldOfView = 88f; eye.transform.position = room + p.n * 0.9f + Vector3.up * 2.55f; eye.transform.LookAt(at + Vector3.up * 1.0f); HouseLamps.Focus = room;
                foreach (var (reach, name) in new[] { (99f, "before"), (keep, "after") })
                {
                    CatsConfig.I.clawReach = reach; foreach (var z in RenovationZone.All) { z.startsClean = false; z.ResetForRound(true); z.DebugCompleteAll(); } Wreckage.Instance.ResetForRound(true); ms.DebugSetTimeRemaining(50f); cat.Teleport(at, Quaternion.LookRotation(-p.n)); pad.Next = default; yield return null; pad.Next.pawHeld = true; yield return W(4f);
                    var rt = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4); eye.targetTexture = rt; eye.Render(); eye.Render(); var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = null; eye.targetTexture = null; RenderTexture.ReleaseTemporary(rt); File.WriteAllBytes("Temp/Cats/bath_" + name + ".png", t.EncodeToPNG()); Object.DestroyImmediate(t); pad.Next = default; yield return W(0.3f);
                }
                CatsConfig.I.clawReach = keep; HouseLamps.Focus = null; Object.DestroyImmediate(eye.gameObject);
            }
            // the camera: the wall is behind the lens, the player touches the mouse. It must wait, then come round
            {
                var p = panels.First(q => q.zone.room == RoomId.Living && q.size.x > 3f); Vector3 at = p.World(new Vector2(p.size.x * 0.5f, 0f)) + p.n * 0.27f; at.y = 0.03f; foreach (var z in RenovationZone.All) { z.startsClean = false; z.ResetForRound(true); z.DebugCompleteAll(); } Wreckage.Instance.ResetForRound(true); ms.DebugSetTimeRemaining(50f);
                cat.Teleport(at, Quaternion.LookRotation(p.n)); cat.cam.Snap(); yield return null; pad.Next.look = new Vector2(0.5f, 0f); yield return null; pad.Next.look = Vector2.zero; float y0 = cat.cam.transform.eulerAngles.y; pad.Next.pawHeld = true; yield return W(1.3f); float early = Mathf.Abs(Mathf.DeltaAngle(y0, cat.cam.transform.eulerAngles.y)); yield return W(1.7f);
                log.AppendLine("camera with the wall behind it: turned " + early.ToString("F0") + " deg in the 1.3 s after the player's own look, " + Mathf.Abs(Mathf.DeltaAngle(y0, cat.cam.transform.eulerAngles.y)).ToString("F0") + " deg after 3 s"); pad.Next = default;
            }
            // a thing next to a wall is offered while the claws are busy
            {
                int near = 0, offered = 0; foreach (var t in CatToy.All.ToArray())
                {
                    if (t == null || !t.isActiveAndEnabled) continue; float fy = t.Point.y > 2.9f ? 3.05f : 0f; Vector3 at = t.Point; at.y = fy + 0.3f; var w = Wreckage.Wall(at, 0.9f); if (w == null) continue; Vector3 c = w.Closest(at) + w.n * 0.27f; c.y = fy + 0.03f;
                    if (Physics.CheckCapsule(c + Vector3.up * 0.2f, c + Vector3.up * 0.3f, 0.16f, World, QueryTriggerInteraction.Ignore)) continue;
                    foreach (var z in RenovationZone.All) { z.startsClean = false; z.ResetForRound(true); z.DebugCompleteAll(); } Wreckage.Instance.ResetForRound(true); ms.DebugSetTimeRemaining(50f); cat.Teleport(c, Quaternion.LookRotation(-w.n)); pad.Next = default; yield return null; if (!t.CanUse(cat)) continue; pad.Next.pawHeld = true; yield return W(0.5f); near++; if (cat.Paw.Scratching && cat.Paw.Current == CatPaw.Offer.Toy) offered++; pad.Next = default; yield return null;
                }
                log.AppendLine("things beside a wall offered while clawing: " + offered + " of " + near);
            }
            log.AppendLine("spots " + spots + "  farthest torn paper " + farAll.ToString("F1") + " m   body inside something at " + bad + " spots, deepest " + (skinWorst * 100f).ToString("F0") + " cm");
            foreach (var k in perRoom) log.AppendLine("  " + k.Key + ": four seconds on one spot: farthest " + k.Value.far.ToString("F1") + " m, cat moved itself " + k.Value.slid.ToString("F1") + " m, torn " + (k.Value.area / k.Value.n).ToString("F1") + " m2, room lost " + (k.Value.dmg / k.Value.n * 100f).ToString("F0") + "%");
            foreach (var w in worst.OrderByDescending(w => w.Item1).Take(25)) log.AppendLine("  in " + (w.Item1 * 100f).ToString("F0") + " cm " + w.Item2);
        }
    }
}
