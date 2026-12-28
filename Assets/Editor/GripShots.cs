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
    /// Tools > 60s of Fun > Capture Grip Shots: every right-hand tool and left-hand item, seen from the player camera
    /// and from the side (viewmodel layer only), to check that handles sit in the fist. Grip tables can be tuned without
    /// recompiling through Recordings/grip_tuning.json (PainterViewmodelRig.LoadTuning). Output: Recordings/Grips/*.png.
    /// </summary>
    [InitializeOnLoad]
    public static class GripShots
    {
        const string Flag = "60sOfFun.GripShotsPending";
        static readonly string OutDir = Path.Combine("Recordings", "Grips");

        static GripShots() { EditorApplication.playModeStateChanged += OnPlayMode; }

        [MenuItem("Tools/60s of Fun/Capture Grip Shots", priority = 14)]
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
                File.WriteAllText(Path.Combine(OutDir, "done.txt"), System.DateTime.Now.ToString("HH:mm:ss"));
                EditorApplication.ExitPlaymode();
            }, 1f / 30f);
        }

        static IEnumerator Shoot()
        {
            if (Directory.Exists(OutDir)) Directory.Delete(OutDir, true);
            Directory.CreateDirectory(OutDir);
            yield return new PlayModeRunner.WaitSeconds(0.4f);
            var ms = MatchStateController.Instance;
            ms.StartMatch(4, true);
            yield return new PlayModeRunner.WaitSeconds(0.5f);
            var pc = ms.painter;
            foreach (var p in ms.Pests) if (p != null && p.isActiveAndEnabled) p.SendOffstage(9999f);
            var tools = pc.GetComponent<PainterToolSystem>(); if (tools) tools.enabled = false;
            var gad = pc.GetComponent<PainterGadgets>(); if (gad) gad.enabled = false;
            TrailerCaptureTools.SetHudHidden(true);
            var rig = pc.GetComponentInChildren<PainterViewmodelRig>();
            var cam = pc.Cam;
            var cd = cam.GetComponent<UniversalAdditionalCameraData>();
            if (cd != null && cd.cameraStack != null) foreach (var c in cd.cameraStack) if (c != null) c.enabled = false;
            cam.cullingMask |= 1 << SfLayers.Viewmodel;
            cam.nearClipPlane = 0.02f;
            pc.Teleport(new Vector3(0.2f, 0f, 0f), 90f);
            pc.SetLook(90f, 0f);

            var sideGo = new GameObject("__GripSideCam");
            var side = sideGo.AddComponent<Camera>();
            side.enabled = false;
            side.cullingMask = 1 << SfLayers.Viewmodel;
            side.clearFlags = CameraClearFlags.SolidColor;
            side.backgroundColor = new Color(0.32f, 0.34f, 0.38f);
            side.nearClipPlane = 0.01f; side.fieldOfView = 38f;
            var rt = new RenderTexture(960, 540, 24) { antiAliasing = 4 };
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);

            void Snap(Camera c, string name)
            {
                c.targetTexture = rt; c.Render(); c.targetTexture = null;
                var prev = RenderTexture.active; RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
            }

            Transform handR = FindDeep(rig.transform, "Hand_R_Pivot"), handL = FindDeep(rig.transform, "Hand_L_Pivot");
            foreach (PainterViewmodelRig.VmTool t in System.Enum.GetValues(typeof(PainterViewmodelRig.VmTool)))
            {
                rig.SetMainTool(t);
                yield return new PlayModeRunner.WaitSeconds(0.7f);
                Snap(cam, "R_" + (int)t + "_" + t + "_fpp");
                Vector3 c = handR.position;
                sideGo.transform.position = c + cam.transform.right * 0.55f + cam.transform.forward * 0.12f + cam.transform.up * 0.05f;
                sideGo.transform.LookAt(c + cam.transform.forward * 0.12f + cam.transform.up * 0.08f);
                Snap(side, "R_" + (int)t + "_" + t + "_side");
            }
            rig.SetMainTool(PainterViewmodelRig.VmTool.Hammer);
            foreach (LeftItem item in System.Enum.GetValues(typeof(LeftItem)))
            {
                rig.SetLeftItem(item);
                yield return new PlayModeRunner.WaitSeconds(0.7f);
                Snap(cam, "L_" + (int)item + "_" + item + "_fpp");
                Vector3 c = handL.position;
                sideGo.transform.position = c - cam.transform.right * 0.55f + cam.transform.forward * 0.12f + cam.transform.up * 0.05f;
                sideGo.transform.LookAt(c + cam.transform.forward * 0.12f + cam.transform.up * 0.08f);
                Snap(side, "L_" + (int)item + "_" + item + "_side");
            }
            File.WriteAllText(Path.Combine(OutDir, "grips.json"), PainterViewmodelRig.DumpTuning());
            Object.Destroy(sideGo);
            rt.Release();
        }

        static Transform FindDeep(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
    }
}
