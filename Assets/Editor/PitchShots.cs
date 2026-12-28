using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Tools > 60s of Fun > Capture Pitch Shots: fresh gameplay screenshots of the v6 build for the pitch deck
    /// (new kids room + study, a FINAL RUSH with overlapping raids). Output: Pitch/img/v6_*.png (1600x900, with HUD).
    /// </summary>
    [InitializeOnLoad]
    public static class PitchShots
    {
        const string Flag = "60sOfFun.PitchShotsPending";
        const int W = 1600, H = 900;
        static readonly string OutDir = Path.Combine("Pitch", "img");

        static PitchShots() { EditorApplication.playModeStateChanged += OnPlayMode; }

        [MenuItem("Tools/60s of Fun/Capture Pitch Shots", priority = 15)]
        public static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[60s] Stop Play Mode first."); return; }
            EditorSceneManager.OpenScene(SixtySecondsPrototypeBuilder.ScenePath);
            SessionState.SetBool(Flag, true);
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayMode(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Flag, false)) return;
            SessionState.SetBool(Flag, false);
            PlayModeRunner.Run(Shoot(), () =>
            {
                File.WriteAllText(Path.Combine("Recordings", "pitch_shots_done.txt"), System.DateTime.Now.ToString("HH:mm:ss"));
                EditorApplication.ExitPlaymode();
            }, 1f / 30f);
        }

        static void Capture(Camera cam, string file)
        {
            var ui = Object.FindAnyObjectByType<StylizedUiController>();
            var canvas = ui != null ? ui.Canvas : null;
            if (canvas != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 0.03f;
                Canvas.ForceUpdateCanvases();
            }
            var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(OutDir, file), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            if (canvas != null) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
        }

        static IEnumerator Shoot()
        {
            Directory.CreateDirectory(OutDir);
            yield return new PlayModeRunner.WaitSeconds(0.5f);
            var ms = MatchStateController.Instance;
            ms.autoAdvanceResults = false;
            FeelDirector.HitStopEnabled = false;
            ms.StartMatch(4, true);
            yield return new PlayModeRunner.WaitSeconds(3.2f);   // let the shift banner clear
            var pc = ms.painter;
            var inp = pc.gameObject.AddComponent<ScriptedPainterInput>();
            pc.commandSource = inp;
            var cam = pc.Cam;
            var cd = cam.GetComponent<UniversalAdditionalCameraData>();
            if (cd != null && cd.cameraStack != null) foreach (var c in cd.cameraStack) if (c != null) c.enabled = false;
            cam.cullingMask |= 1 << SfLayers.Viewmodel;
            cam.nearClipPlane = 0.02f;
            var co = PestCoordinator.Instance;
            co.DebugCalm(60f);
            foreach (var p in ms.Pests) if (p != null && p.isActiveAndEnabled) p.SendOffstage(9999f);

            // ---- 1. kids room: rolling paint on the pink wall
            pc.Teleport(new Vector3(-5.4f, 0f, -3.2f), 200f);
            pc.SetLook(200f, 4f);
            for (int i = 0; i < 40; i++) { inp.Next.primaryHeld = true; pc.SetLook(200f + Mathf.Sin(i * 0.15f) * 8f, 4f); yield return null; }
            Capture(cam, "v6_kids.png");
            inp.Next = default;

            // ---- 2. study: wallpaper going up
            pc.Teleport(new Vector3(5.9f, 0f, -3.0f), 175f);
            pc.SetLook(175f, 2f);
            for (int i = 0; i < 45; i++) { inp.Next.primaryHeld = true; pc.SetLook(175f + Mathf.Sin(i * 0.12f) * 10f, 2f); yield return null; }
            Capture(cam, "v6_study.png");
            inp.Next = default;

            // ---- 3. FINAL RUSH: everyone raids at once
            foreach (var p in ms.Pests) if (p != null && !p.isDecoy) p.ReturnNow();
            foreach (var z in ms.Zones) if (z.room == RoomId.Living || z.room == RoomId.Kids) z.DebugCompleteAll();
            ms.RecomputeProgress();
            pc.Teleport(new Vector3(-3.4f, 0f, 0.1f), -100f);
            pc.SetLook(-100f, 6f);
            co.DebugCalm(0.5f);
            ms.DebugSetTimeRemaining(MatchStateController.Balance.finalRushAtRemaining - 0.5f);
            yield return new PlayModeRunner.WaitSeconds(3.4f);
            var target = co.ActiveRaids.Select(r => r.pest).Where(p => p != null).OrderBy(p => (p.transform.position - pc.transform.position).sqrMagnitude).FirstOrDefault();
            if (target != null)
            {
                Vector3 d = target.CenterPosition - cam.transform.position;
                pc.SetLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
            }
            yield return null; yield return null;
            Capture(cam, "v6_rush.png");
            File.WriteAllText(Path.Combine("Recordings", "pitch_rush.txt"), "raids=" + co.ActiveRaids.Count + " rush=" + co.FinalRush);
        }
    }
}
