using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Tools > 60s of Fun > Render Gameplay Trailer: a 30s showcase cut rendered from REAL gameplay. A scripted input
    /// source plays the Painter, every frame is stepped deterministically at 30 fps and captured (HUD + popups + banners),
    /// freeze-frames punch the hits, every in-game sound is logged at its exact frame, and a procedural slapstick score
    /// (TrailerMusic) is mixed under it. Output: Pitch/60sOfFun_Trailer.mp4 (1920x1080, H.264 + AAC).
    /// </summary>
    [InitializeOnLoad]
    public static class TrailerMaker
    {
        const string Flag = "60sOfFun.TrailerPending";
        const string EncodeFlag = "60sOfFun.TrailerEncodePending";
        const int W = 1920, H = 1080, FPS = 30, TOTAL = 900, SR = 48000;
        static readonly string FrameDir = Path.Combine("Recordings", "TrailerFrames");
        public static string OutPath => Path.Combine("Pitch", "60sOfFun_Trailer.mp4");

        static MatchStateController ms;
        static PainterController pc;
        static PainterToolSystem tools;
        static PainterGadgets gad;
        static PestGrabSystem grab;
        static ScriptedPainterInput inp;
        static CatPestAI cat; static BirdPestAI bird; static MousePestAI mouse;
        static Camera gameCam, freeCam, activeCam;
        static Canvas uiCanvas, overlay;
        static RenderTexture rt;
        static Texture2D readTex;
        static int frame;
        static byte[] lastJpg;
        static readonly List<(float t, Sfx s, float v, float p)> sfx = new List<(float, Sfx, float, float)>();
        static string log;

        class Cap { public Text t; public int born = -1, die = int.MaxValue; public float baseScale = 1f; }
        static Cap capTop, capBottom, logo, tagline, cta;
        static Image endPanel; static int panelBorn = -1;

        static TrailerMaker() { EditorApplication.playModeStateChanged += OnPlayMode; }

        [MenuItem("Tools/60s of Fun/Render Gameplay Trailer", priority = 12)]
        public static void RenderMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[60s] Stop Play Mode first."); return; }
            EditorSceneManager.OpenScene(SixtySecondsPrototypeBuilder.ScenePath);
            SessionState.SetBool(Flag, true);
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayMode(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(EncodeFlag, false)) { SessionState.SetBool(EncodeFlag, false); EditorApplication.delayCall += StartEncode; return; }
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Flag, false)) return;
            SessionState.SetBool(Flag, false);
            log = "";
            PlayModeRunner.Run(Shoot(), () =>
            {
                AudioManager.OnPlayed -= Record;
                Debug.Log("[60s] Trailer finished. " + log); File.WriteAllText(Path.Combine("Recordings", "trailer_log.txt"), log);
                EditorApplication.ExitPlaymode();
            }, 1f / FPS);
        }

        // ================================================================== helpers
        static ref PainterCommands Cmd => ref inp.Next;
        static RenovationZone Z(string id) => ms.Zones.First(z => z.zoneId == id);

        static void Record(Sfx s, Vector3? pos, float vol, float pitch)
        {
            float g = 0.85f;
            if (pos.HasValue && activeCam != null) g *= Mathf.Clamp(1.25f - Vector3.Distance(activeCam.transform.position, pos.Value) / 12f, 0.25f, 1f);
            sfx.Add((frame / (float)FPS, s, vol * g, pitch));
        }

        static void AimAt(Vector3 target, float k = 1f)
        {
            Vector3 eye = pc.Cam.transform.position;
            Vector3 d = target - eye;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            pc.SetLook(Mathf.LerpAngle(pc.Yaw, yaw, k), Mathf.LerpAngle(pc.Pitch, pitch, k));
        }

        static void ClearInput() { inp.Next = default; }

        static void HidePests() { foreach (var p in ms.Pests) if (p != null && p.isActiveAndEnabled) p.SendOffstage(9999f); }

        static IEnumerator Warm(int n, Action<int> each = null)
        {
            for (int i = 0; i < n; i++) { each?.Invoke(i); yield return null; }
        }

        static IEnumerator Frames(int n, Action<int> each)
        {
            for (int i = 0; i < n; i++)
            {
                if (frame >= TOTAL) yield break;
                each?.Invoke(i);
                yield return null;
                Capture();
            }
        }

        static void Hold(int n)
        {
            for (int i = 0; i < n && frame < TOTAL; i++) { File.WriteAllBytes(FramePath(frame), lastJpg); frame++; }
        }

        static string FramePath(int i) => Path.Combine(FrameDir, "f_" + i.ToString("00000") + ".jpg");
        static string EncPath(int i) { var p = Path.Combine("Recordings", "TrailerFramesFinal", "f_" + i.ToString("00000") + ".jpg"); return File.Exists(p) ? p : FramePath(i); }

        static readonly List<string> capLog = new List<string>();
        static string CapName(Cap c) => c == capTop ? "top" : c == capBottom ? "bottom" : c == logo ? "logo" : c == tagline ? "tagline" : "cta";
        static void Show(Cap c, string text, Color col) { capLog.Add("show;" + frame + ";" + CapName(c) + ";" + ColorUtility.ToHtmlStringRGB(col) + ";" + text); c.t.text = text; c.t.color = col; c.born = frame; c.die = int.MaxValue; }
        static void Hide(Cap c) { capLog.Add("hide;" + frame + ";" + CapName(c)); if (c.born >= 0 && c.die == int.MaxValue) c.die = frame; }

        static void AnimateOverlay()
        {
            foreach (var c in new[] { capTop, capBottom, logo, tagline, cta })
            {
                bool on = c.born >= 0 && frame >= c.born && frame < c.die + 5;
                if (c.t.gameObject.activeSelf != on) c.t.gameObject.SetActive(on);
                if (!on) continue;
                int age = frame - c.born;
                float pop = age < 5 ? Mathf.Lerp(1.55f, 0.94f, age / 5f) : age < 8 ? Mathf.Lerp(0.94f, 1f, (age - 5) / 3f) : 1f;
                c.t.rectTransform.localScale = Vector3.one * pop * c.baseScale;
                var col = c.t.color; col.a = frame >= c.die ? Mathf.Clamp01(1f - (frame - c.die) / 5f) : Mathf.Clamp01(age / 2f + 0.3f); c.t.color = col;
            }
            if (panelBorn >= 0)
            {
                float a = Mathf.Clamp01((frame - panelBorn) / 8f) * 0.78f;
                endPanel.color = new Color(0.07f, 0.06f, 0.06f, a);
            }
        }

        static void Capture()
        {
            AnimateOverlay();
            var cam = activeCam;
            uiCanvas.worldCamera = cam; overlay.worldCamera = cam;
            Canvas.ForceUpdateCanvases();
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            readTex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            readTex.Apply();
            RenderTexture.active = prev;
            lastJpg = readTex.EncodeToJPG(93);
            File.WriteAllBytes(FramePath(frame), lastJpg);
            frame++;
        }

        static Cap MakeCap(Transform parent, int size, Vector2 pos, Vector2 box, Color col)
        {
            var t = UiKit.Txt(parent, "", size, col, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), pos, box, true, "Cap");
            t.gameObject.SetActive(false);
            return new Cap { t = t };
        }

        static void BuildOverlay()
        {
            var go = new GameObject("TrailerOverlay", typeof(RectTransform));
            overlay = go.AddComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceCamera;
            overlay.planeDistance = 0.025f;
            overlay.sortingOrder = 200;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            endPanel = UiKit.Img(go.transform, null, new Color(0, 0, 0, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000), "EndPanel");
            Color mustard = new Color(1f, 0.83f, 0.36f), cream = new Color(0.99f, 0.95f, 0.88f);
            capTop = MakeCap(go.transform, 118, new Vector2(0, 250), new Vector2(1800, 150), mustard);
            capBottom = MakeCap(go.transform, 76, new Vector2(0, 130), new Vector2(1800, 110), cream);
            logo = MakeCap(go.transform, 190, new Vector2(0, 90), new Vector2(1800, 230), mustard);
            tagline = MakeCap(go.transform, 46, new Vector2(0, -60), new Vector2(1800, 70), cream);
            cta = MakeCap(go.transform, 40, new Vector2(0, -190), new Vector2(1800, 64), new Color(0.6f, 1f, 0.84f));
        }

        static void UseFreeCam(Vector3 pos, Vector3 look, float fov)
        {
            if (freeCam == null)
            {
                var go = new GameObject("__TrailerFreeCam");
                freeCam = go.AddComponent<Camera>();
                var d = go.AddComponent<UniversalAdditionalCameraData>();
                d.renderPostProcessing = true;
                d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                freeCam.cullingMask = ~(1 << SfLayers.Viewmodel);
                freeCam.nearClipPlane = 0.03f;
                freeCam.enabled = false;
            }
            freeCam.fieldOfView = fov;
            freeCam.transform.position = pos;
            freeCam.transform.LookAt(look);
            activeCam = freeCam;
        }

        static void UseGameCam() { activeCam = gameCam; TrailerCaptureTools.SetHudHidden(false); }

        // ================================================================== the cut
        static IEnumerator Shoot()
        {
            yield return new PlayModeRunner.WaitSeconds(0.5f);
            ms = MatchStateController.Instance;
            if (ms == null) { log = "no MatchStateController"; yield break; }
            var B = MatchStateController.Balance;
            float keepFirst = B.firstRaidDelay, keepInterval = B.raidIntervalSeconds, keepWarn = B.raidWarningSeconds;
            B.firstRaidDelay = 999f; B.raidIntervalSeconds = 999f; B.raidWarningSeconds = 0.8f;
            try
            {
                if (Directory.Exists(FrameDir)) Directory.Delete(FrameDir, true);
                Directory.CreateDirectory(FrameDir); var fin = Path.Combine("Recordings", "TrailerFramesFinal"); if (Directory.Exists(fin)) Directory.Delete(fin, true);
                frame = 0; sfx.Clear(); capLog.Clear(); panelBorn = -1;
                FeelDirector.HitStopEnabled = false;
                StylizedUiController.TrailerMode = true;
                ms.autoAdvanceResults = false;
                pc = ms.painter;
                tools = pc.GetComponent<PainterToolSystem>();
                gad = pc.GetComponent<PainterGadgets>();
                grab = pc.GetComponent<PestGrabSystem>();
                inp = pc.gameObject.AddComponent<ScriptedPainterInput>();
                pc.commandSource = inp;
                cat = UnityEngine.Object.FindAnyObjectByType<CatPestAI>();
                bird = UnityEngine.Object.FindAnyObjectByType<BirdPestAI>();
                mouse = ms.Pests.OfType<MousePestAI>().First(m => !m.isDecoy);
                gameCam = pc.Cam;
                var camData = gameCam.GetComponent<UniversalAdditionalCameraData>();
                if (camData != null && camData.cameraStack != null) foreach (var c in camData.cameraStack) if (c != null) c.enabled = false;
                gameCam.cullingMask |= 1 << SfLayers.Viewmodel;
                gameCam.nearClipPlane = 0.02f;
                activeCam = gameCam;
                var ui = UnityEngine.Object.FindAnyObjectByType<StylizedUiController>();
                uiCanvas = ui.Canvas;
                uiCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                uiCanvas.planeDistance = 0.03f;
                BuildOverlay(); overlay.enabled = false;
                rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                readTex = new Texture2D(W, H, TextureFormat.RGB24, false);
                AudioManager.OnPlayed += Record;

                ms.StartMatch(4, true);
                yield return new PlayModeRunner.WaitSeconds(0.3f);
                Color mustard = new Color(1f, 0.83f, 0.36f), cream = new Color(0.99f, 0.95f, 0.88f), coral = new Color(1f, 0.5f, 0.45f);

                // ---------------------------------------------------------- 1. wallpaper going up (75)
                HidePests();
                var livN = Z("Living_WallN");
                livN.ResetForRound(true); livN.DebugCompleteStage();
                pc.Teleport(new Vector3(-6.55f, 0f, 0.55f), -28f);
                pc.SetLook(-28f, 4f);
                yield return Warm(100, i => { Cmd.primaryHeld = false; });
                yield return Frames(75, i =>
                {
                    Cmd.primaryHeld = true; Cmd.move = new Vector2(0.16f, 0f);
                    pc.SetLook(Mathf.Lerp(-28f, 26f, i / 74f), 4f + Mathf.Sin(i * 0.2f) * 1.5f);
                    if (i == 4) Show(capTop, "60 SECONDS", mustard);
                    if (i == 32) Show(capBottom, "TO FIX UP A WHOLE FLAT", cream);
                    if (i == 70) { Hide(capTop); Hide(capBottom); }
                });
                ClearInput();

                // ---------------------------------------------------------- 2. hammer the nails (45)
                var floorN = Z("Bedroom_FloorN");
                floorN.ResetForRound(true);
                WorkSpot NailNear(Vector3 p) => floorN.spots.OrderBy(s => (s.transform.position - p).sqrMagnitude).First();
                var nails = new[] { NailNear(new Vector3(0.3f, 0, 4.2f)), NailNear(new Vector3(-1.2f, 0, 4.1f)), NailNear(new Vector3(-0.4f, 0, 5.0f)) };
                pc.Teleport(new Vector3(-0.45f, 0f, 3.15f), 0f);
                yield return Warm(12, i => AimAt(nails[0].WorkPoint, 0.5f));
                yield return Frames(45, i =>
                {
                    int k = Mathf.Min(2, i / 15), j = i % 15;
                    AimAt(nails[k].WorkPoint + Vector3.up * 0.02f, j < 3 ? 0.55f : 0.85f);
                    if (j == 4 || j == 11) Cmd.primaryPressed = true;
                });
                ClearInput();

                // ---------------------------------------------------------- 3. RAID! (60)
                livN.DebugCompleteAll();
                var livS = Z("Living_WallS"); livS.ResetForRound(true); livS.DebugCompleteAll();
                cat.ResetForRound(false);
                cat.ReturnNow(new Vector3(-6.9f, 0f, -0.4f));
                pc.Teleport(new Vector3(-2.05f, 0f, 0.25f), -90f);
                var coord = PestCoordinator.Instance;
                yield return Warm(3, i => AimAt(cat.CenterPosition + Vector3.up * 0.4f, 1f));
                coord.DebugStartRaid(cat);
                yield return Frames(60, i =>
                {
                    Cmd.move = new Vector2(0f, i < 40 ? 0.42f : 0f);
                    AimAt(cat.CenterPosition + Vector3.up * 0.35f, 0.22f);
                    if (i == 14) Show(capTop, "BUT 3 PESTS", coral);
                    if (i == 32) Show(capBottom, "HAVE OTHER PLANS", cream);
                    if (i == 57) { Hide(capTop); Hide(capBottom); }
                });
                ClearInput();

                // ---------------------------------------------------------- 4. BONK (45 = 40 + hold 5)
                Vector3 roomC = ApartmentRoom.Get(RoomId.Living).transform.position;
                Vector3 toRoom = roomC - cat.transform.position; toRoom.y = 0f; toRoom.Normalize();
                pc.Teleport(cat.transform.position + toRoom * 1.55f, 0f);
                gad.Select(LeftItem.Mallet);
                yield return Warm(10, i => AimAt(cat.CenterPosition + Vector3.up * 0.1f, 1f));
                bool held = false;
                yield return Frames(40, i =>
                {
                    AimAt(cat.CenterPosition + Vector3.up * 0.1f, 0.6f);
                    if (i == 9) Cmd.secondaryPressed = true;
                    if (i == 16) Show(capTop, "PUNISH THEM", mustard);
                });
                // freeze the impact (a few frames after the swing landed)
                if (!held) { held = true; }
                ClearInput();
                Hold(5);

                // ---------------------------------------------------------- 5. grab + dunk in the washer (75)
                var washer = UnityEngine.Object.FindAnyObjectByType<WashingMachine>();
                yield return Frames(75, i =>
                {
                    if (i == 0) { AimAt(cat.CenterPosition, 1f); Cmd.interactPressed = true; }
                    if (i == 3 && !grab.Holding) grab.TryGrab(cat, true);
                    if (i == 14)
                    {
                        Hide(capTop);
                        pc.Teleport(new Vector3(-1.75f, 0f, -1.95f), -152f);
                    }
                    if (i >= 14) AimAt(washer.DunkPoint + Vector3.down * 0.1f, i == 14 ? 1f : 0.5f);
                    if (i == 20) Cmd.interactPressed = true;
                    if (i == 30 && washer.Occupant != cat && grab.Holding) grab.StuffInto(washer);
                });
                ClearInput();

                log += " washer=" + (washer.Occupant == cat); // ---------------------------------------------------------- 6. DELICATE CYCLE (free cam, 30)
                TrailerCaptureTools.SetHudHidden(true);
                Vector3 wf = washer.transform.forward;
                UseFreeCam(washer.DunkPoint + wf * 0.85f + Vector3.up * 0.18f + washer.transform.right * 0.12f, washer.DunkPoint, 52f);
                yield return Frames(30, i =>
                {
                    freeCam.transform.position = washer.DunkPoint + wf * (0.85f - i * 0.008f) + Vector3.up * 0.18f + washer.transform.right * 0.12f;
                    freeCam.transform.LookAt(washer.DunkPoint);
                    if (i == 3) Show(capBottom, "DELICATE CYCLE", cream);
                    if (i == 27) Hide(capBottom);
                });
                UseGameCam();

                // ---------------------------------------------------------- 7. AIR HORN (60 = 57 + hold 3)
                washer.Release();
                HidePests();
                cat.ResetForRound(false); cat.ReturnNow(new Vector3(5.3f, 0f, 0.95f));
                mouse.ResetForRound(false); mouse.ReturnNow(new Vector3(6.3f, 0f, -1.25f));
                pc.Teleport(new Vector3(3.65f, 0f, -0.35f), 80f);
                gad.Select(LeftItem.AirHorn);
                Vector3 hornLook = new Vector3(5.7f, 0.35f, 0.0f);
                yield return Warm(10, i => AimAt(hornLook, 1f));
                yield return Frames(12, i => { AimAt(hornLook, 0.5f); if (i == 10) Cmd.secondaryPressed = true; });
                Hold(3);
                yield return Frames(45, i => AimAt(cat.CenterPosition + Vector3.up * 0.2f, 0.12f));
                ClearInput();

                // ---------------------------------------------------------- 8. NET GUN (60 = 56 + hold 4)
                HidePests();
                cat.ResetForRound(false); cat.ReturnNow(new Vector3(-6.0f, 0f, 0.2f));
                pc.Teleport(new Vector3(-3.65f, 0f, -0.05f), -90f);
                gad.Select(LeftItem.NetLauncher);
                yield return Warm(10, i => AimAt(cat.CenterPosition, 1f));
                bool netHeld = false;
                for (int i = 0; i < 56; i++)
                {
                    AimAt(cat.CenterPosition + Vector3.up * 0.05f, 0.5f);
                    if (i == 8) { cat.Stun(0.6f, "x"); Cmd.secondaryPressed = true; }
                    yield return null;
                    Capture();
                    if (!netHeld && cat.Netted) { netHeld = true; Hold(4); i += 4; }
                }
                if (!netHeld) Hold(4); log += " net=" + netHeld;
                ClearInput();

                // ---------------------------------------------------------- 9. LASER LURE into the soup (75)
                HidePests();
                var pot = UnityEngine.Object.FindAnyObjectByType<LaundryBasket>();
                cat.ResetForRound(false); cat.ReturnNow(new Vector3(4.5f, 0f, -1.3f));
                pc.Teleport(new Vector3(3.6f, 0f, -1.65f), 48f);
                gad.Select(LeftItem.Laser);
                Vector3 l0 = new Vector3(4.9f, 0f, -0.9f), l1 = new Vector3(7.15f, 0f, 1.2f);
                yield return Warm(10, i => AimAt(l0, 1f));
                yield return Frames(75, i =>
                {
                    bool dunked = pot.Occupant == cat;
                    Cmd.secondaryHeld = i >= 3 && !dunked;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((i - 6) / 30f));
                    AimAt(dunked ? pot.DunkPoint + Vector3.up * 0.2f : Vector3.Lerp(l0, l1, k), dunked ? 0.2f : 0.6f);
                    if (i == 58 && !dunked) { pot.Accept(cat, true); }
                });
                ClearInput();

                // ---------------------------------------------------------- 10. HOME RUN (75 = 69 + hold 6)
                log += " pot=" + (pot.Occupant == cat); pot.Release();
                HidePests();
                cat.ResetForRound(false); cat.Stun(6f, "x");
                pc.Teleport(new Vector3(1.8f, 0f, 0.95f), 180f);
                yield return Warm(2);
                grab.TryGrab(cat, true);
                var door = SwingingFrontDoor.Instance;
                yield return Warm(12, i => AimAt(door.transform.position + Vector3.up * 1.05f, 1f));
                yield return Frames(12, i => { AimAt(door.transform.position + Vector3.up * 1.05f, 0.6f); if (i == 9) Cmd.primaryPressed = true; });
                Hold(6);
                yield return Frames(57, i => AimAt(door.transform.position + Vector3.up * (1.05f + i * 0.02f) - door.transform.forward * (i * 0.05f), 0.25f));
                ClearInput();

                // ---------------------------------------------------------- 11. YEET the pigeon (45 = 41 + hold 4)
                HidePests();
                bird.ResetForRound(false); bird.Stun(6f, "x");
                pc.Teleport(new Vector3(-7.05f, 0f, 0.15f), -90f);
                yield return Warm(2);
                grab.TryGrab(bird, true);
                var win = WindowLatch.All.First(w => w.room == RoomId.Living);
                if (!win.IsOpen) win.SetOpen(true);
                yield return Warm(12, i => AimAt(win.transform.position + Vector3.up * 0.95f, 1f));
                yield return Frames(10, i => { AimAt(win.transform.position + Vector3.up * 0.95f, 0.6f); if (i == 7) Cmd.primaryPressed = true; });
                Hold(4);
                yield return Frames(31, i => AimAt(win.transform.position + Vector3.up * (0.95f + i * 0.02f) - win.transform.forward * (i * 0.08f), 0.25f));
                ClearInput();

                // ---------------------------------------------------------- 12. PAINT BAZOOKA (45)
                HidePests();
                var baz = ms.cardPool.First(c => c.id == ModifierId.PaintBazooka);
                ms.Modifiers.Add(baz);
                livS.ResetForRound(true);
                pc.Teleport(new Vector3(-5.85f, 0f, 1.45f), 160f);
                yield return Warm(12, i => pc.SetLook(160f, 6f));
                yield return Frames(45, i => { Cmd.primaryHeld = true; pc.SetLook(Mathf.Lerp(160f, 205f, i / 44f), 6f); });
                ClearInput();
                ms.Modifiers.active.Remove(baz);

                // ---------------------------------------------------------- 13. last seconds -> INSPECTION PASSED (90)
                HidePests();
                foreach (var z in ms.Zones) z.DebugCompleteAll();
                foreach (var id in new[] { "Kitchen_FloorB", "Bedroom_WallE", "Bedroom_FloorN" }) Z(id).ResetForRound(true);
                ms.RecomputeProgress();
                ms.DebugSetTimeRemaining(1.35f);
                pc.Teleport(new Vector3(4.55f, 0f, -0.25f), 90f);
                pc.SetLook(90f, 34f);
                yield return Warm(4, i => { Cmd.primaryHeld = true; });
                yield return Frames(90, i =>
                {
                    Cmd.primaryHeld = ms.IsLive;
                    Cmd.move = ms.IsLive ? new Vector2(Mathf.Sin(i * 0.25f) * 0.35f, 0f) : Vector2.zero;
                    if (ms.IsLive) pc.SetLook(90f + Mathf.Sin(i * 0.18f) * 12f, 34f);
                });
                ClearInput();

                log += " live=" + ms.IsLive + " prog=" + ms.GlobalProgress; // ---------------------------------------------------------- 14. END CARD (120)
                uiCanvas.enabled = false;
                cat.ResetForRound(false); cat.ReturnNow(new Vector3(-5.35f, 0f, 0.15f)); cat.Stun(30f, "x");
                bird.ResetForRound(false); bird.transform.position = new Vector3(-4.75f, 0f, 0.55f); bird.Stun(30f, "x");
                mouse.ResetForRound(false); mouse.ReturnNow(new Vector3(-4.25f, 0f, 0.35f)); mouse.Stun(30f, "x");
                Vector3 e0 = new Vector3(-3.55f, 1.05f, -1.75f), look = new Vector3(-4.9f, 0.35f, 0.4f);
                UseFreeCam(e0, look, 55f);
                panelBorn = frame; capLog.Add("panel;" + frame);
                yield return Frames(120, i =>
                {
                    freeCam.transform.position = Vector3.Lerp(e0, e0 + new Vector3(-0.35f, -0.1f, 0.5f), i / 119f);
                    freeCam.transform.LookAt(look);
                    if (i == 2) { logo.baseScale = 1f; Show(logo, "60s OF FUN", mustard); }
                    if (i == 18) Show(tagline, "1 PAINTER  ·  3 PESTS  ·  60 SECONDS OF CHAOS", cream);
                    if (i == 36) Show(cta, "PLAYABLE DEMO  ·  COMING TO STEAM NEXT FEST", new Color(0.6f, 1f, 0.84f));
                });
                while (frame < TOTAL) Hold(1);
                log = "frames=" + frame + " sfx=" + sfx.Count;
            }
            finally
            {
                B.firstRaidDelay = keepFirst; B.raidIntervalSeconds = keepInterval; B.raidWarningSeconds = keepWarn;
                StylizedUiController.TrailerMode = false;
                AudioManager.OnPlayed -= Record;
            }
            SaveSfx(); File.WriteAllLines(Path.Combine("Recordings", "trailer_captions.txt"), capLog);
        }

        // ================================================================== audio mix + MP4 (incremental, edit mode)
        static string SfxPath => Path.Combine("Recordings", "trailer_sfx.txt");

        static void SaveSfx()
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            File.WriteAllLines(SfxPath, sfx.Select(e => string.Format(ci, "{0:R};{1};{2:R};{3:R}", e.t, (int)e.s, e.v, e.p)));
        }

        static void LoadSfx()
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            sfx.Clear();
            if (!File.Exists(SfxPath)) return;
            foreach (var line in File.ReadAllLines(SfxPath))
            {
                var p = line.Split(';'); if (p.Length < 4) continue;
                sfx.Add((float.Parse(p[0], ci), (Sfx)int.Parse(p[1]), float.Parse(p[2], ci), float.Parse(p[3], ci)));
            }
        }

        static float[] Mono(AudioClip clip)
        {
            var d = new float[clip.samples * clip.channels];
            clip.GetData(d, 0);
            return d;
        }

        static void MixAudio(out float[] L, out float[] R)
        {
            int samples = TOTAL * SR / FPS;
            var Lm = new float[samples]; var Rm = new float[samples];
            TrailerMusic.Render(Lm, Rm, SR);
            var Ls = new float[samples]; var Rs = new float[samples];
            var cache = new Dictionary<AudioClip, (float[] d, int rate)>();
            var rng = new System.Random(7);
            foreach (var e in sfx)
            {
                if (e.s == Sfx.VacuumHum || e.s == Sfx.LaserHum) continue;
                var pick = ProceduralSfxBank.Pick(e.s); if (pick == null) continue;
                float trim = ProceduralSfxBank.RecordedGain(e.s);
                if (!cache.TryGetValue(pick, out var c)) { c = (Mono(pick), pick.frequency); cache[pick] = c; }
                float pitch = e.p * (0.95f + (float)rng.NextDouble() * 0.1f);
                double step = c.rate * pitch / SR;
                int start = (int)(e.t * SR);
                float pan = ((float)rng.NextDouble() - 0.5f) * 0.3f;
                for (int i = 0; ; i++)
                {
                    double src = i * step;
                    int i0 = (int)src;
                    if (i0 + 1 >= c.d.Length) break;
                    int k = start + i;
                    if (k >= samples) break;
                    float x = Mathf.Lerp(c.d[i0], c.d[i0 + 1], (float)(src - i0)) * e.v * trim;
                    Ls[k] += x * (1f - pan); Rs[k] += x * (1f + pan);
                }
            }
            float env = 0f;
            L = new float[samples]; R = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float lvl = Mathf.Max(Mathf.Abs(Ls[i]), Mathf.Abs(Rs[i]));
                env = lvl > env ? Mathf.Lerp(env, lvl, 0.02f) : env * 0.99985f;
                float duck = 1f - Mathf.Clamp01(env * 0.9f) * 0.45f;
                float t = i / (float)SR;
                float fadeIn = Mathf.Clamp01(t / 0.08f), fadeOut = Mathf.Clamp01((30f - t) / 0.6f);
                L[i] = (float)Math.Tanh((Lm[i] * 0.7f * duck + Ls[i] * 0.85f) * 1.0f) * fadeIn * fadeOut * 0.92f;
                R[i] = (float)Math.Tanh((Rm[i] * 0.7f * duck + Rs[i] * 0.85f) * 1.0f) * fadeIn * fadeOut * 0.92f;
            }
        }

        // encoder state, advanced a few frames per editor tick so the editor never freezes
        static MediaEncoder enc;
        static NativeArray<float> abuf;
        static float[] encL, encR, tmpA;
        static Texture2D encTex, encLoad;
        static int encFrame;

        [MenuItem("Tools/60s of Fun/Encode Trailer From Recorded Frames", priority = 13)]
        public static void StartEncode()
        {
            if (enc != null) { Debug.LogWarning("[60s] Encode already running."); return; }
            if (!File.Exists(FramePath(TOTAL - 1))) { Debug.LogWarning("[60s] No recorded frames in " + FrameDir); return; }
            try
            {
                if (sfx.Count == 0) LoadSfx();
                MixAudio(out encL, out encR);
                WriteWav(Path.Combine("Pitch", "60sOfFun_Trailer_audio.wav"), encL, encR);
                Directory.CreateDirectory("Pitch");
                if (File.Exists(OutPath)) File.Delete(OutPath);
                var vAttr = new VideoTrackAttributes { frameRate = new MediaRational(FPS), width = W, height = H, includeAlpha = false, bitRateMode = VideoBitrateMode.High };
                var aAttr = new AudioTrackAttributes { sampleRate = new MediaRational(SR), channelCount = 2, language = "en" };
                int per = SR / FPS;
                encTex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                encLoad = new Texture2D(2, 2);
                abuf = new NativeArray<float>(per * 2, Allocator.Persistent);
                tmpA = new float[per * 2];
                enc = new MediaEncoder(OutPath, vAttr, aAttr);
                encFrame = 0;
                EditorApplication.update += EncodeTick;
            }
            catch (Exception e) { Debug.LogException(e); FinishEncode("ENCODE START FAILED: " + e.Message); }
        }

        static void EncodeTick()
        {
            try
            {
                int per = SR / FPS;
                for (int n = 0; n < 4 && encFrame < TOTAL; n++, encFrame++)
                {
                    encLoad.LoadImage(File.ReadAllBytes(EncPath(encFrame)));
                    encTex.SetPixels32(encLoad.GetPixels32());
                    encTex.Apply();
                    enc.AddFrame(encTex);
                    for (int s = 0; s < per; s++) { tmpA[s * 2] = encL[encFrame * per + s]; tmpA[s * 2 + 1] = encR[encFrame * per + s]; }
                    abuf.CopyFrom(tmpA);
                    enc.AddSamples(abuf);
                }
                EditorUtility.DisplayProgressBar("60s of Fun trailer", "Encoding MP4 frame " + encFrame + "/" + TOTAL, encFrame / (float)TOTAL);
                if (encFrame >= TOTAL) FinishEncode("OK -> " + Path.GetFullPath(OutPath));
            }
            catch (Exception e) { Debug.LogException(e); FinishEncode("ENCODE FAILED: " + e.Message); }
        }

        static void FinishEncode(string result)
        {
            EditorApplication.update -= EncodeTick;
            try { enc?.Dispose(); } catch (Exception e) { Debug.LogException(e); }
            enc = null;
            if (abuf.IsCreated) abuf.Dispose();
            if (encTex != null) UnityEngine.Object.DestroyImmediate(encTex);
            if (encLoad != null) UnityEngine.Object.DestroyImmediate(encLoad);
            encL = encR = null;
            EditorUtility.ClearProgressBar();
            Directory.CreateDirectory("Recordings");
            File.WriteAllText(Path.Combine("Recordings", "encode_log.txt"), result);
            Debug.Log("[60s] Trailer encode: " + result);
        }

        static void WriteWav(string path, float[] L, float[] R)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var bw = new BinaryWriter(File.Create(path)))
            {
                int n = L.Length, bytes = n * 4;
                bw.Write(new[] { 'R', 'I', 'F', 'F' }); bw.Write(36 + bytes); bw.Write(new[] { 'W', 'A', 'V', 'E' });
                bw.Write(new[] { 'f', 'm', 't', ' ' }); bw.Write(16); bw.Write((short)1); bw.Write((short)2); bw.Write(SR); bw.Write(SR * 4); bw.Write((short)4); bw.Write((short)16);
                bw.Write(new[] { 'd', 'a', 't', 'a' }); bw.Write(bytes);
                for (int i = 0; i < n; i++) { bw.Write((short)(Mathf.Clamp(L[i], -1f, 1f) * 32767)); bw.Write((short)(Mathf.Clamp(R[i], -1f, 1f) * 32767)); }
            }
        }
    }
}
