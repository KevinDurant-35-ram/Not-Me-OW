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
    /// Tools > 60s of Fun > Render Key Art: hand-staged marketing shots (no HUD, 2560x1440) for the cover, Steam capsules
    /// and deck thumbnails. Pests are POSED: their AI is paused and the procedural animator plays a chosen mode (dizzy,
    /// taunt, fly, run, spin...). They look at the Painter, so for photo-camera shots the Painter stands behind the lens.
    /// Output: Pitch/art/raw/*.png
    /// </summary>
    [InitializeOnLoad]
    public static class KeyArtShots
    {
        const string Flag = "60sOfFun.KeyArtPending";
        const int W = 2560, H = 1440;
        static readonly string OutDir = Path.Combine("Pitch", "art", "raw");

        static MatchStateController ms;
        static PainterController pc;
        static ScriptedPainterInput inp;
        static CatPestAI cat; static BirdPestAI bird; static MousePestAI mouse;
        static Camera photo;

        static KeyArtShots() { EditorApplication.playModeStateChanged += OnPlayMode; }

        [MenuItem("Tools/60s of Fun/Render Key Art", priority = 16)]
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
                StylizedUiController.TrailerMode = false;
                File.WriteAllText(Path.Combine("Recordings", "keyart_done.txt"), System.DateTime.Now.ToString("HH:mm:ss"));
                EditorApplication.ExitPlaymode();
            }, 1f / 30f);
        }

        // ------------------------------------------------------------------ helpers
        static void Save(Camera cam, string name, int w = W, int h = H)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex); rt.Release();
        }

        static Camera Photo(Vector3 pos, Vector3 look, float fov)
        {
            if (photo == null)
            {
                var go = new GameObject("__KeyArtCam");
                photo = go.AddComponent<Camera>();
                var d = go.AddComponent<UniversalAdditionalCameraData>();
                d.renderPostProcessing = true;
                d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                d.antialiasingQuality = AntialiasingQuality.High;
                photo.cullingMask = ~(1 << SfLayers.Viewmodel);
                photo.nearClipPlane = 0.03f;
                photo.enabled = false;
            }
            photo.fieldOfView = fov;
            photo.transform.position = pos;
            photo.transform.LookAt(look);
            return photo;
        }

        /// <summary>Freeze a pest's AI and hold a pose at a spot (it keeps animating and looking at the Painter).</summary>
        static void Pose(PestBaseAI p, Vector3 pos, float yaw, PestAnimMode mode, float speed = 1f)
        {
            if (p.CurrentAppliance != null) p.CurrentAppliance.Release();
            if (p.State != PestState.Active) p.ReturnNow(new Vector3(pos.x, 0f, pos.z));
            var ag = p.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag) ag.enabled = false;
            var rb = p.GetComponent<Rigidbody>(); if (rb) { rb.isKinematic = true; rb.linearVelocity = Vector3.zero; }
            p.enabled = false;
            p.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            p.Anim?.SetMode(mode, speed);
        }

        static void Unpose(PestBaseAI p) { p.enabled = true; p.SendOffstage(9999f); }
        static void Hide() { foreach (var p in ms.Pests) if (p != null) { p.enabled = true; if (p.isActiveAndEnabled) p.SendOffstage(9999f); } }

        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        static void Aim(Vector3 target)
        {
            Vector3 d = target - pc.Cam.transform.position;
            pc.SetLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        // ------------------------------------------------------------------ the shoot
        static IEnumerator Shoot()
        {
            Directory.CreateDirectory(OutDir);
            yield return new PlayModeRunner.WaitSeconds(0.5f);
            ms = MatchStateController.Instance;
            ms.autoAdvanceResults = false;
            FeelDirector.HitStopEnabled = false;
            ms.StartMatch(4, true);
            yield return new PlayModeRunner.WaitSeconds(3.5f);
            PestCoordinator.Instance.DebugCalm(999f);
            ms.DebugSetTimeRemaining(55f);
            pc = ms.painter;
            inp = pc.gameObject.AddComponent<ScriptedPainterInput>();
            pc.commandSource = inp;
            TrailerCaptureTools.SetHudHidden(true);
            StylizedUiController.TrailerMode = true;
            var ui = Object.FindAnyObjectByType<StylizedUiController>();
            if (ui != null && ui.Canvas != null) ui.Canvas.enabled = false;
            var cam = pc.Cam;
            var cd = cam.GetComponent<UniversalAdditionalCameraData>();
            if (cd != null && cd.cameraStack != null) foreach (var c in cd.cameraStack) if (c != null) c.enabled = false;
            cam.cullingMask |= 1 << SfLayers.Viewmodel;
            cam.nearClipPlane = 0.02f;
            cat = Object.FindAnyObjectByType<CatPestAI>();
            bird = Object.FindAnyObjectByType<BirdPestAI>();
            mouse = ms.Pests.OfType<MousePestAI>().First(m => !m.isDecoy);
            var gad = pc.GetComponent<PainterGadgets>();
            var grab = pc.GetComponent<PestGrabSystem>();
            var mess = EmergentMessSystem.Instance;
            Hide();
            foreach (var z in ms.Zones) if (z.room == RoomId.Living) z.DebugCompleteAll();
            Color mint = new Color(0.5f, 0.88f, 0.75f), coral = new Color(1f, 0.43f, 0.38f), yellow = new Color(1f, 0.83f, 0.36f);

            // 1 ---- COVER: first person, mallet coming down on a dizzy cat; pigeon flapping, mouse taunting on the table
            pc.Teleport(new Vector3(-3.75f, 0f, -0.35f), -100f);
            gad.Select(LeftItem.Mallet);
            Pose(cat, new Vector3(-4.85f, 0f, -0.45f), 80f, PestAnimMode.Taunt);
            Pose(bird, new Vector3(-6.6f, 1.55f, 0.65f), 120f, PestAnimMode.Fly);
            Pose(mouse, new Vector3(-5.85f, 0.47f, -0.25f), 100f, PestAnimMode.Taunt);
            mess?.Splat(new Vector3(-6.4f, 1.1f, -2.42f), Vector3.forward, mint, 0.9f);
            mess?.Splat(new Vector3(-7.4f, 0.01f, 0.4f), Vector3.up, coral, 0.7f);
            yield return Frames(12);
            Aim(cat.CenterPosition + Vector3.up * 0.25f);
            yield return Frames(20);
            pc.GetComponentInChildren<PainterViewmodelRig>().PlayLeftUse();
            yield return Frames(5);
            cat.Anim.SetMode(PestAnimMode.Dizzy, 1f);
            JuiceVfxPool.Play(Vfx.Stars, cat.CenterPosition + Vector3.up * 0.35f, Quaternion.identity, yellow, 1.3f);
            JuiceVfxPool.Play(Vfx.Pow, cat.CenterPosition + Vector3.up * 0.25f, Quaternion.identity, yellow, 1.1f);
            yield return Frames(2);
            Save(cam, "cover_fpp_bonk");
            yield return Frames(8);

            // 1b ---- COVER v2: first person over the coffee table - the trio caught red-handed, mallet raised high
            Hide();
            pc.Teleport(new Vector3(-5.8f, 0f, 0.75f), 180f);
            gad.Select(LeftItem.Mallet);
            Pose(cat, new Vector3(-6.22f, 0.47f, -0.5f), 15f, PestAnimMode.Taunt);
            Pose(bird, new Vector3(-5.45f, 0.47f, -0.45f), -20f, PestAnimMode.Idle);
            Pose(mouse, new Vector3(-5.86f, 0.47f, -0.18f), 0f, PestAnimMode.Taunt);
            yield return Frames(10);
            Aim(new Vector3(-5.85f, 0.62f, -0.4f));
            yield return Frames(25);
            var rig = pc.GetComponentInChildren<PainterViewmodelRig>();
            rig.PlayLeftUse();
            yield return Frames(3);
            Save(cam, "cover_fpp_trio");
            yield return Frames(15);

            // 2 ---- TRIO: the three culprits caught on the coffee table, looking right at you (photo cam, Painter behind it)
            Hide();
            Vector3 eye = new Vector3(-5.75f, 0.62f, 1.25f), look = new Vector3(-5.85f, 0.55f, -0.35f);
            pc.Teleport(eye + (eye - look).normalized * 0.6f - Vector3.up * 0.6f, 180f);
            Pose(cat, new Vector3(-6.25f, 0.47f, -0.42f), 20f, PestAnimMode.Taunt);
            Pose(bird, new Vector3(-5.5f, 0.47f, -0.3f), -25f, PestAnimMode.Idle);
            Pose(mouse, new Vector3(-5.85f, 0.47f, -0.08f), 5f, PestAnimMode.Taunt);
            yield return Frames(75);
            Save(Photo(eye, look, 42f), "trio_table");
            // cover framings: paint on the wall behind them, group pushed right for the logo, plus a portrait version
            mess?.Splat(new Vector3(-6.9f, 1.55f, -2.42f), Vector3.forward, coral, 1.1f);
            mess?.Splat(new Vector3(-4.75f, 1.75f, -2.42f), Vector3.forward, yellow, 0.9f);
            mess?.Splat(new Vector3(-5.2f, 0.01f, 0.35f), Vector3.up, mint, 0.6f);
            yield return Frames(75);   // let the arrival dust puffs fade completely
            Save(Photo(new Vector3(-5.55f, 0.78f, 1.5f), new Vector3(-5.2f, 0.72f, -0.35f), 50f), "cover_wide");
            Save(Photo(new Vector3(-5.85f, 0.88f, 1.3f), new Vector3(-5.85f, 0.78f, -0.35f), 52f), "cover_tall", 1440, 2160);

            // 3 ---- DELICATE CYCLE: cat spinning in the washer (photo cam)
            Hide();
            var washer = Object.FindAnyObjectByType<WashingMachine>();
            cat.enabled = true;
            cat.ReturnNow(washer.transform.position + washer.transform.forward * 1.0f);
            cat.Stun(5f, "x");
            washer.Accept(cat, true);
            Vector3 wf = washer.transform.forward, wr = washer.transform.right;
            pc.Teleport(washer.transform.position + wf * 2.2f + wr * 0.3f, 0f);
            yield return Frames(30);
            JuiceVfxPool.Play(Vfx.SoapBubbles, washer.DunkPoint + wf * 0.25f, Quaternion.identity, null, 1.4f);
            yield return Frames(6);
            Save(Photo(washer.DunkPoint + wf * 1.05f + wr * 0.35f + Vector3.up * 0.25f, washer.DunkPoint + Vector3.down * 0.05f, 50f), "washer_cycle");
            washer.Release();

            // 4 ---- SOUP OF THE DAY: cat in the pot on the stove (photo cam)
            Hide();
            var pot = Object.FindAnyObjectByType<LaundryBasket>();
            cat.enabled = true;
            cat.ReturnNow(pot.transform.position + pot.transform.forward * 1.0f);
            cat.Stun(5f, "x");
            pot.Accept(cat, true);
            Vector3 pf = pot.transform.forward;
            pc.Teleport(pot.transform.position + pf * 2f, 0f);
            yield return Frames(30);
            JuiceVfxPool.Play(Vfx.Steam, pot.DunkPoint + Vector3.up * 0.2f, Quaternion.identity, null, 1.3f);
            yield return Frames(8);
            Save(Photo(pot.DunkPoint + pf * 0.55f + Vector3.up * 0.95f + pot.transform.right * -0.2f, pot.DunkPoint, 46f), "soup_pot");
            pot.Release();

            // 5 ---- FINAL RUSH: all three tearing through the flat, paint everywhere (wide photo cam from the hallway)
            Hide();
            foreach (var z in ms.Zones) z.DebugCompleteAll();
            mess?.Splat(new Vector3(-1.2f, 1.3f, 1.33f), Vector3.back, mint, 1f);
            mess?.Splat(new Vector3(1.5f, 0.9f, -1.33f), Vector3.forward, coral, 0.9f);
            mess?.Splat(new Vector3(0.4f, 0.01f, 0.2f), Vector3.up, yellow, 0.8f);
            mess?.Splat(new Vector3(-2.3f, 0.01f, -0.6f), Vector3.up, mint, 0.7f);
            Vector3 reye = new Vector3(1.95f, 0.95f, -0.75f), rlook = new Vector3(-0.6f, 0.55f, 0.15f);
            pc.Teleport(new Vector3(3.6f, 0f, -0.5f), -100f);
            Pose(cat, new Vector3(0.2f, 0f, 0.35f), 105f, PestAnimMode.Run, 1.2f);
            Pose(mouse, new Vector3(1.2f, 0f, -0.55f), 75f, PestAnimMode.Run, 1.3f);
            Pose(bird, new Vector3(-0.35f, 1.45f, -0.35f), 95f, PestAnimMode.Fly, 1.2f);
            yield return Frames(20);
            JuiceVfxPool.Play(Vfx.Feathers, bird.CenterPosition, Quaternion.identity, null, 1f);
            JuiceVfxPool.Play(Vfx.DustPuff, cat.transform.position + Vector3.up * 0.05f, Quaternion.identity, null, 1f);
            yield return Frames(4);
            Save(Photo(reye, rlook, 58f), "final_rush");

            // 6 ---- WORK: first person, wallpaper slapping up in the study, confetti for the finished wall
            Hide();
            gad.Select(LeftItem.Spray);
            var study = ms.Zones.First(z => z.room == RoomId.Study && z.surface == ZoneSurface.Wallpaper);
            study.ResetForRound(true);
            pc.Teleport(new Vector3(5.75f, 0f, -3.15f), 180f);
            pc.SetLook(180f, 3f);
            for (int i = 0; i < 70; i++) { inp.Next.primaryHeld = true; pc.SetLook(180f + Mathf.Sin(i * 0.1f) * 12f, 3f); yield return null; }
            Save(cam, "work_wallpaper");
            inp.Next = default;

            // 7 ---- YEET: carrying the pigeon to the open window (first person)
            Hide();
            var win = WindowLatch.All.First(w => w.room == RoomId.Living);
            if (!win.IsOpen) win.SetOpen(true);
            bird.enabled = true;
            bird.ReturnNow(new Vector3(-7.4f, 0f, 0.2f));
            bird.Stun(6f, "x");
            pc.Teleport(new Vector3(-7.15f, 0f, 0.15f), -90f);
            yield return Frames(2);
            grab.TryGrab(bird, true);
            yield return Frames(8);
            Aim(win.transform.position + Vector3.up * 1.0f);
            yield return Frames(14);
            Save(cam, "yeet_window");
            inp.Next.primaryPressed = true;
            yield return Frames(10);

            // 8 ---- HOME RUN: the cat flies out of the front door (photo cam from the hallway)
            Hide();
            var door = SwingingFrontDoor.Instance;
            cat.enabled = true;
            cat.ReturnNow(new Vector3(1.8f, 0f, 0.9f));
            cat.Stun(6f, "x");
            pc.Teleport(new Vector3(1.8f, 0f, 1.0f), 180f);
            yield return Frames(2);
            grab.TryGrab(cat, true);
            Aim(door.transform.position + Vector3.up * 1.05f);
            yield return Frames(10);
            inp.Next.primaryPressed = true;
            yield return Frames(7);
            Save(Photo(new Vector3(0.2f, 1.25f, 0.95f), door.transform.position + Vector3.up * 0.9f + Vector3.forward * -0.2f, 55f), "home_run");
            Save(cam, "home_run_fpp");
            yield return Frames(4);
            Hide();
        }
    }
}
