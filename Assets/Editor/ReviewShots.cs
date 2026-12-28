using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Tools > 60s of Fun > Capture Review Shots: plays the slice and renders 8 pitch/review PNGs into Temp/ through the real
    /// URP camera stack (post-processing + viewmodel overlay + UI).
    /// </summary>
    [InitializeOnLoad]
    public static class ReviewShots
    {
        const string Flag = "60sOfFun.ReviewShotsPending";
        const int W = 1600, Hh = 900;
        static int saved;

        static ReviewShots() { EditorApplication.playModeStateChanged += OnPlayMode; }

        [MenuItem("Tools/60s of Fun/Capture Review Shots", priority = 11)]
        public static void CaptureMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[60s] Stop Play Mode first."); return; }
            if (!File.Exists(SixtySecondsPrototypeBuilder.ScenePath)) SixtySecondsPrototypeBuilder.Build();
            EditorSceneManager.OpenScene(SixtySecondsPrototypeBuilder.ScenePath);
            SessionState.SetBool(Flag, true);
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayMode(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Flag, false)) return;
            SessionState.SetBool(Flag, false);
            saved = 0;
            PlayModeRunner.Run(Shoot(), () =>
            {
                TrailerCaptureTools.SetHudHidden(false);
                Debug.Log("[60s] Review shots saved: " + saved + "/24 in " + Path.GetFullPath("Temp"));
                EditorApplication.ExitPlaymode();
            });
        }

        static PlayModeRunner.WaitSeconds Wait(float s) => new PlayModeRunner.WaitSeconds(s);

        internal static void Capture(Camera cam, string file, bool withUi)
        {
            var ui = Object.FindAnyObjectByType<StylizedUiController>();
            Canvas canvas = ui != null ? ui.Canvas : null;
            RenderMode prevMode = RenderMode.ScreenSpaceOverlay;
            int prevMask = 0; Camera maskCam = null; float prevNear = 0f;
            var disabledStack = new System.Collections.Generic.List<Camera>();
            if (withUi && canvas != null)
            {
                prevMode = canvas.renderMode;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                // the overlay viewmodel camera would draw the hands OVER a camera-space canvas: for the capture, render the
                // viewmodel layer with the base camera instead so the HUD sits on top exactly like the real overlay canvas
                var camData = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (camData != null && camData.cameraStack != null)
                    foreach (var sc in camData.cameraStack) if (sc != null && sc.enabled) { sc.enabled = false; disabledStack.Add(sc); }
                prevMask = cam.cullingMask; maskCam = cam;
                cam.cullingMask |= 1 << SfLayers.Viewmodel;
                prevNear = cam.nearClipPlane; cam.nearClipPlane = 0.02f;
                canvas.worldCamera = cam;
                canvas.planeDistance = 0.03f;
                Canvas.ForceUpdateCanvases();
            }
            var rt = RenderTexture.GetTemporary(W, Hh, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prevTarget;
            var prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, Hh, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, Hh), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
            Directory.CreateDirectory("Temp");
            File.WriteAllBytes(Path.Combine("Temp", file), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            if (withUi && canvas != null) { canvas.renderMode = prevMode; canvas.worldCamera = null; }
            if (maskCam != null) { maskCam.cullingMask = prevMask; maskCam.nearClipPlane = prevNear; }
            foreach (var sc in disabledStack) sc.enabled = true;
            saved++;
        }

        /// <summary>Free "photo mode" camera (post-processed, no viewmodel) for low / cinematic angles.</summary>
        internal static void CaptureFree(Vector3 pos, Vector3 look, float fov, string file)
        {
            var go = new GameObject("__ReviewCam");
            var c = go.AddComponent<Camera>();
            var d = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            d.renderPostProcessing = true;
            d.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            c.cullingMask = ~(1 << SfLayers.Viewmodel);
            c.fieldOfView = fov; c.nearClipPlane = 0.02f;
            go.transform.position = pos;
            go.transform.LookAt(look);
            Capture(c, file, false);
            Object.DestroyImmediate(go);
        }

        internal static void Aim(PainterController p, Vector3 eye, Vector3 target)
        {
            p.Teleport(new Vector3(eye.x, 0f, eye.z), 0f);
            eye.y = p.eyeHeight;
            Vector3 d = target - eye;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            p.SetLook(yaw, pitch);
        }

        static IEnumerator Shoot()
        {
            yield return Wait(0.6f);
            var ms = MatchStateController.Instance;
            if (ms == null) yield break;
            ms.autoAdvanceResults = false;
            var painter = ms.painter;
            var cam = painter.Cam;
            ms.StartMatch(4, true);
            yield return Wait(0.3f);
            painter.ControlsEnabled = false;
            TrailerCaptureTools.SetHudHidden(true);
            var cat = Object.FindAnyObjectByType<CatPestAI>();
            var bird = Object.FindAnyObjectByType<BirdPestAI>();
            var mouse = ms.Pests.OfType<MousePestAI>().First(m => !m.isDecoy);

            // 1. Hallway & Fuse Box
            SupplyStack.Instance.Chew(2.1f);
            Aim(painter, new Vector3(-1.9f, 1.55f, -0.9f), new Vector3(1.6f, 1.0f, 1.2f));
            yield return Wait(0.6f);
            Capture(cam, "Review_01_Hallway_FuseBox.png", false);
            SupplyStack.Instance.Interact(null);

            // 2. Kitchen Stove (cat stew!) & Fridge
            cat.Stun(4f, "x");
            Object.FindAnyObjectByType<LaundryBasket>().Accept(cat, false);
            Aim(painter, new Vector3(5.6f, 1.7f, -1.7f), new Vector3(5.6f, 0.9f, 1.8f));
            yield return Wait(1.2f);
            Capture(cam, "Review_02_Kitchen_Stove_Fridge.png", false);

            // 3. Bathroom washer (mouse spin cycle) & toilet
            mouse.Stun(4f, "x");
            Object.FindAnyObjectByType<WashingMachine>().Accept(mouse, false);
            Aim(painter, new Vector3(-1.6f, 1.55f, -1.15f), new Vector3(-1.65f, 0.45f, -3.4f));
            yield return Wait(1.2f);
            Capture(cam, "Review_03_Bathroom_Washer_Toilet.png", false);

            // 4. Pest trio lineup
            ms.Rematch();
            yield return Wait(0.2f);
            painter.ControlsEnabled = false;
            cat.transform.SetPositionAndRotation(new Vector3(-1.0f, 0f, 0.1f), Quaternion.Euler(0, 160, 0)); cat.Stun(30f, "x");
            bird.transform.SetPositionAndRotation(new Vector3(-0.35f, 0f, 0.15f), Quaternion.Euler(0, 200, 0)); bird.Stun(30f, "x");
            mouse.transform.SetPositionAndRotation(new Vector3(0.15f, 0f, 0.15f), Quaternion.Euler(0, 210, 0)); mouse.Stun(30f, "x");
            yield return Wait(0.8f);
            CaptureFree(new Vector3(-0.42f, 0.55f, -0.95f), new Vector3(-0.42f, 0.2f, 0.15f), 50f, "Review_04_Pest_Trio_Lineup.png");

            // 5. FPP holding a struggling cat
            ms.Rematch();
            yield return Wait(0.2f);
            painter.ControlsEnabled = false;
            cat.Stun(4f, "x");
            painter.GetComponent<PestGrabSystem>().TryGrab(cat, true);
            Aim(painter, new Vector3(-4.2f, 1.65f, 0.2f), new Vector3(-7.5f, 1.2f, 0.0f));
            yield return Wait(0.6f);
            Capture(cam, "Review_05_FPP_Holding_Cat.png", false);

            // 6. Card draft overlay
            TrailerCaptureTools.SetHudHidden(false);
            ms.EndRoundNow();
            ms.ContinueFromResults();
            yield return Wait(2.2f);
            Capture(cam, "Review_06_Card_Draft.png", true);
            ms.FinishDraftNow();
            yield return Wait(0.3f);

            // 7. Blackout with glowing pest eyes
            painter.ControlsEnabled = false;
            ApartmentLightingController.Instance.StartBlackout(15f);
            cat.ResetForRound(false); bird.ResetForRound(false); mouse.ResetForRound(false);
            cat.transform.position = new Vector3(-1.2f, 0f, 0.2f); cat.Stun(30f, "x");
            mouse.transform.position = new Vector3(0.6f, 0f, -0.5f); mouse.Stun(30f, "x");
            bird.transform.position = new Vector3(-2.0f, 0f, -0.6f); bird.Stun(30f, "x");
            ApartmentLightingController.Instance.StartBlackout(15f);
            foreach (var p in ms.Pests) p.Anim?.SetEyeGlow(true);
            TrailerCaptureTools.SetHudHidden(true);
            Aim(painter, new Vector3(2.4f, 1.5f, 0.3f), new Vector3(-1.2f, 0.3f, 0f));
            yield return Wait(0.8f);
            Capture(cam, "Review_07_Blackout_Glowing_Eyes.png", false);
            ApartmentLightingController.Instance.EndBlackout(true);

            // 8. Full in-game HUD mid-chaos
            ms.Rematch();
            TrailerCaptureTools.SetHudHidden(false);
            yield return Wait(0.2f);
            painter.ControlsEnabled = true;
            ms.DebugSetTimeRemaining(12.4f);
            SupplyStack.Instance.Chew(2.1f);
            foreach (var z in ms.Zones.Take(9)) { z.DebugCompleteStage(); z.ApplyWork(1.6f, 1f); }
            var target = ms.Zones.First(z => z.room == RoomId.Kitchen && !z.IsFloor);
            Aim(painter, new Vector3(-5.2f, 1.65f, 0.8f), new Vector3(-7.3f, 1.3f, 2.4f));
            for (int i = 0; i < 20; i++) { target.ApplySabotage(0.005f, PestKind.Bird); yield return null; }
            GameEventBus.Banner("DOUBLE WHAMMY!  IN THE ZONE +25%", new Color(1f, 0.42f, 0.38f), 1.3f);
            yield return Wait(0.25f);
            Capture(cam, "Review_08_Full_HUD.png", true);

            // 9. Interactive tutorial (spray step: objective card + world arrow on the cat)
            ms.StartTutorial();
            yield return Wait(0.3f);
            var tut = TutorialController.Instance;
            var tzone = RenovationZone.All.Where(z => z.room == RoomId.Living && z.surface == ZoneSurface.Wallpaper && !z.startsClean).OrderBy(z => z.zoneId, System.StringComparer.Ordinal).First();
            painter.Teleport(new Vector3(-4.6f, 0f, -0.6f), 0f);
            yield return Wait(1.4f);
            tzone.DebugCompleteAll();
            yield return Wait(3.4f);
            Aim(painter, new Vector3(-4.3f, 1.65f, -0.9f), tzone.transform.position + Vector3.down * 0.9f);
            yield return Wait(0.6f);
            Capture(cam, "Review_09_Tutorial.png", true);
            if (tut != null) tut.DebugGoTo(0);
            ms.GoToMainMenu();
            yield return Wait(0.2f);

            // 10. VFX showcase (free camera, no HUD)
            ms.StartMatch(1, true);
            yield return Wait(0.2f);
            painter.ControlsEnabled = false;
            TrailerCaptureTools.SetHudHidden(true);
            Vector3 c0 = new Vector3(-0.2f, 0f, 0f);
            JuiceVfxPool.Play(Vfx.BigSplat, c0 + new Vector3(-1.6f, 1.0f, 0.3f));
            JuiceVfxPool.Play(Vfx.Confetti, c0 + new Vector3(-0.6f, 0.9f, 0.4f));
            JuiceVfxPool.Play(Vfx.Feathers, c0 + new Vector3(0.4f, 1.3f, 0.4f));
            JuiceVfxPool.Play(Vfx.SoapBubbles, c0 + new Vector3(1.3f, 0.9f, 0.3f), Quaternion.identity, null, 1f, 2f);
            JuiceVfxPool.Play(Vfx.Pow, c0 + new Vector3(-0.2f, 1.7f, 0.6f));
            JuiceVfxPool.Play(Vfx.Steam, c0 + new Vector3(2.1f, 0.6f, 0.2f), Quaternion.LookRotation(Vector3.up), null, 1f, 2f);
            JuiceVfxPool.Play(Vfx.Stars, c0 + new Vector3(0.9f, 0.5f, 0.6f));
            JuiceVfxPool.Play(Vfx.WaterGeyser, c0 + new Vector3(-2.3f, 0.1f, 0.2f), Quaternion.LookRotation(Vector3.up));
            yield return Wait(0.22f);
            CaptureFree(new Vector3(-0.2f, 1.2f, -1.25f), new Vector3(-0.2f, 1.0f, 0.4f), 70f, "Review_10_VFX.png");
            TrailerCaptureTools.SetHudHidden(false);

            // 11. Wallpaper going up strip by strip over the fresh base coat (paste brush in hand)
            ms.StartMatch(1, true);
            yield return Wait(0.2f);
            foreach (var p in ms.Pests) if (p != null && p.isActiveAndEnabled) p.SendOffstage(9999f);
            painter.ControlsEnabled = true;
            TrailerCaptureTools.SetHudHidden(false);
            var wall = ms.Zones.First(z => z.surface == ZoneSurface.Wallpaper && !z.startsClean);
            if (!RenovationZone.Simple) wall.DebugCompleteStage();
            wall.ApplyWork(wall.StageSeconds(1) * 0.55f, 1f);
            Vector3 wc = wall.WorldBounds.center;
            Aim(painter, wc + wall.Normal * 2.3f + wall.transform.right * 0.9f, wc + Vector3.down * 0.2f);
            yield return Wait(0.6f);
            Capture(cam, "Review_11_Wallpaper_Strips.png", true);

            // 12. Loose nails in the bedroom floor (hammer in hand, aim-assisted prompt)
            var wf = ms.Zones.First(z => z.surface == ZoneSurface.WoodFloor && !z.startsClean && z.spots.Count >= 2);
            var nail = wf.spots[0];
            Vector3 toC = wf.WorldBounds.center - nail.transform.position; toC.y = 0f; toC = toC.sqrMagnitude > 0.01f ? toC.normalized : Vector3.forward;
            wf.spots[1].Strike(Vector3.zero);
            Aim(painter, nail.transform.position + toC * 1.3f, nail.WorkPoint);
            yield return Wait(0.5f);
            painter.GetComponent<PainterToolSystem>().StrikeNail(nail);
            yield return Wait(0.08f);
            Capture(cam, "Review_12_Hammer_Nails.png", true);

            // 13. Cracked kitchen plaster (putty knife)
            var pw = ms.Zones.First(z => z.surface == ZoneSurface.Paint && z.room == RoomId.Kitchen && z.spots.Count >= 2);
            var crack = pw.spots[0];
            pw.spots[1].Smear(MatchStateController.Balance.puttySeconds + 0.01f);
            Vector3 cn = crack.surfaceNormal; cn.y = 0f; cn.Normalize();
            Aim(painter, crack.transform.position + cn * 1.5f + Vector3.Cross(Vector3.up, cn) * 0.4f, crack.WorkPoint);
            yield return Wait(0.6f);
            Capture(cam, "Review_13_Putty_Cracks.png", true);

            // 14-16. Punishment gadgets: mallet bonk, net, laser
            var gadgets = painter.GetComponent<PainterGadgets>();
            var home = ApartmentRoom.Get(RoomId.Living).transform.position;
            gadgets.Select(LeftItem.Mallet);
            cat.ReturnNow(home + Vector3.forward * 1.5f);
            Aim(painter, home, cat.CenterPosition + Vector3.up * 0.15f);
            yield return Wait(0.4f);
            Aim(painter, home, cat.CenterPosition + Vector3.up * 0.15f);
            gadgets.Use(LeftItem.Mallet);
            yield return Wait(0.14f);
            Capture(cam, "Review_14_Mallet_Bonk.png", true);

            gadgets.Select(LeftItem.NetLauncher);
            cat.ResetForRound(false);
            cat.ReturnNow(home + Vector3.forward * 1.7f + Vector3.right * 0.9f);
            cat.Stun(3f, "x");
            yield return Wait(0.3f);
            Aim(painter, home, cat.CenterPosition);
            gadgets.Use(LeftItem.NetLauncher);
            yield return Wait(0.55f);
            Aim(painter, home, cat.CenterPosition + Vector3.up * 0.2f);
            yield return Wait(0.1f);
            Capture(cam, "Review_15_Net_Gun.png", true);

            gadgets.Select(LeftItem.Laser);
            cat.ResetForRound(false);
            cat.ReturnNow(home + Vector3.forward * 1.3f + Vector3.left * 1.1f);
            yield return Wait(0.4f);
            Vector3 dotAt = home + Vector3.forward * 2.2f + Vector3.right * 0.6f;
            Aim(painter, home + Vector3.back * 0.4f, dotAt);
            gadgets.HoldLaserFor(2f);
            yield return Wait(0.45f);
            Capture(cam, "Review_16_Laser_Lure.png", true);

            // 17. Retro Flat re-dressed living room (free camera)
            ms.GoToMainMenu();
            yield return Wait(0.3f);
            TrailerCaptureTools.SetHudHidden(true);
            CaptureFree(new Vector3(-3.55f, 1.75f, -2.2f), new Vector3(-7.9f, 0.85f, 1.5f), 72f, "Review_17_Retro_Living.png");
            TrailerCaptureTools.SetHudHidden(false);

            // 18. Main menu with the map picker
            yield return Wait(0.5f);
            Capture(cam, "Review_18_MainMenu_MapPicker.png", true);

            // 19-22. SUNNY LOFT: load the second map
            EditorSceneManager.LoadSceneInPlayMode(SixtySecondsPrototypeBuilder.ScenePathLoft, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return Wait(1.2f);
            ms = MatchStateController.Instance;
            if (ms == null) yield break;
            ms.autoAdvanceResults = false;
            painter = ms.painter;
            cam = painter.Cam;
            yield return Wait(0.4f);
            Capture(cam, "Review_19_Loft_Menu.png", true);
            ms.StartMatch(4, true);
            yield return Wait(0.4f);
            foreach (var p in ms.Pests) if (p != null && p.isActiveAndEnabled) p.SendOffstage(9999f);
            painter.ControlsEnabled = true;
            var lw = ms.Zones.First(z => z.surface == ZoneSurface.Wallpaper && z.room == RoomId.Living);
            lw.DebugCompleteStage();
            lw.ApplyWork(MatchStateController.Balance.wallpaperHangSeconds * 0.4f, 1f);
            Aim(painter, new Vector3(-1.6f, 1.65f, 1.3f), new Vector3(-5.5f, 1.0f, -2.2f));
            yield return Wait(0.7f);
            Capture(cam, "Review_20_Loft_Living_HUD.png", true);
            TrailerCaptureTools.SetHudHidden(true);
            CaptureFree(new Vector3(3.6f, 1.95f, 1.3f), new Vector3(-5.5f, 0.7f, -1.8f), 74f, "Review_21_Loft_OpenPlan.png");
            CaptureFree(new Vector3(-1.2f, 1.8f, 4.5f), new Vector3(-5.6f, 0.8f, 7.6f), 72f, "Review_22_Loft_Bedroom.png");
            CaptureFree(new Vector3(1.6f, 1.8f, 4.3f), new Vector3(2.8f, 0.6f, 7.2f), 76f, "Review_23_Loft_Bathroom.png");
            TrailerCaptureTools.SetHudHidden(false);
            ms.GoToMainMenu();
            yield return Wait(0.2f);
            EditorSceneManager.LoadSceneInPlayMode(SixtySecondsPrototypeBuilder.ScenePath, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return Wait(0.6f);

            // 24. Raid warning: banner + HUD chip + RAIDER marker (pitch deck shot)
            ms = MatchStateController.Instance;
            if (ms != null)
            {
                ms.autoAdvanceResults = false;
                painter = ms.painter; cam = painter.Cam;
                ms.StartMatch(4, true);
                yield return Wait(0.3f);
                painter.ControlsEnabled = true;
                var rcat = Object.FindAnyObjectByType<CatPestAI>();
                var lroom = ApartmentRoom.Get(RoomId.Living).transform.position;
                rcat.ReturnNow(lroom + new Vector3(-1.4f, 0f, 0.6f));
                yield return Wait(0.1f);
                PestCoordinator.Instance.DebugStartRaid(rcat);
                yield return Wait(0.5f);
                Aim(painter, lroom + new Vector3(1.8f, 0f, -1.2f), rcat.CenterPosition + Vector3.up * 0.3f);
                yield return Wait(0.45f);
                Capture(cam, "Review_24_Raid_Warning.png", true);
                ms.GoToMainMenu();
                yield return Wait(0.2f);
            }
        }
    }
}
