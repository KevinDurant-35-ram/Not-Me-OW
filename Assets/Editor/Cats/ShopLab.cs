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
using UnityEngine.Rendering.Universal;
using Tool = SixtyFun.Cats.Tool;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Ten pictures for the shop page, taken in the running game: real claws, real tears, real hands. Only the camera is free and the helpers (arrows, outlines) are off.
    /// Temp/Cats/shop_args.txt may name the shots (numbers); empty = all. Output: Docs/Shop/NN_name.jpg, 1920 x 1080.
    /// </summary>
    [InitializeOnLoad]
    public static class ShopLab
    {
        const string Job = "60sOfFun.ShopLab", Dir = "Docs/Shop/", Tmp = "Temp/Cats/"; static readonly StringBuilder log = new StringBuilder(); static int errors;
        static ShopLab() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Shop - Ten Pictures", priority = 191)]
        public static void Go()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Shop] open the level in edit mode"); return; }
            Directory.CreateDirectory(Dir); File.Delete(Tmp + "shop_done.txt"); SessionState.SetBool(Job, true); EditorApplication.EnterPlaymode();
        }

        /// <summary>For Steam: a real shift through the players' own cameras with the interface on, played by two bots. One picture every 1.5 s into Temp/Cats/game_NN.jpg, the good ones are picked by eye into Docs/Shop/Gameplay. shop_args.txt may say "solo" and a seed.</summary>
        [MenuItem("Tools/60s of Fun/Cats/Shop - Real Gameplay", priority = 192)]
        public static void Real() { SessionState.SetBool(Job + ".real", true); Go(); }

        /// <summary>A bot that shows the captions of a gamepad.</summary>
        class Actor : ICatInput
        {
            readonly CatBot bot; static readonly Pad face = new Pad(); public Actor(PlayerCat c, BotStyle s, int seed) { bot = new CatBot(c, s, seed); }
            public CatCommands Read() => bot.Read(); public string Key(CatAction a) => face.Key(a); public string DeviceName => "Pad"; public bool Connected => true; public bool HasLook => false;
        }

        static IEnumerator Shift()
        {
            string args = File.Exists(Tmp + "shop_args.txt") ? File.ReadAllText(Tmp + "shop_args.txt") : ""; bool solo = args.Contains("solo"); int seed = int.TryParse(new string(args.Where(char.IsDigit).ToArray()), out var v) ? v : 11; foreach (var f in Directory.GetFiles(Tmp, "game_*.jpg")) File.Delete(f);
            var r = CatsRound.Instance; r.Headless = false; yield return new PlayModeRunner.WaitSeconds(0.4f); r.Join(new Actor(r.allCats[0], BotStyle.TearAndRun, seed)); if (!solo) r.Join(new Actor(r.allCats[1], BotStyle.Tear, seed + 77)); r.Begin();
            for (int i = 0; i < 400 && r.Phase != CatsPhase.Playing; i++) yield return null;
            for (int n = 0; n < 40 && r.Phase == CatsPhase.Playing; n++) { yield return new PlayModeRunner.WaitSeconds(1.5f); CatsLab.Shot("game_" + n.ToString("00"), 1920, 1080); }
            log.AppendLine("real shift, solo " + solo + ", seed " + seed + ", phase " + r.Phase + ", caught " + r.painter.Catches);
        }

        static void OnPlay(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Job, false)) return;
            SessionState.SetBool(Job, false); log.Clear(); errors = 0; ShaderUtil.allowAsyncCompilation = false; Application.logMessageReceived += OnLog; CatsRound.Instance.Headless = true; AudioListener.volume = 0f; Random.InitState(5);
            bool real = SessionState.GetBool(Job + ".real", false); SessionState.SetBool(Job + ".real", false); PlayModeRunner.Run(real ? Shift() : Run(), () => { HouseLamps.Focus = null; ShaderUtil.allowAsyncCompilation = true; Application.logMessageReceived -= OnLog; AudioListener.volume = 1f; File.WriteAllText(Tmp + "shop_done.txt", "errors=" + errors + "\n" + log); EditorApplication.ExitPlaymode(); }, 1f / 30f);
        }

        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log || m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 10) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", stack.Split('\n').Take(3)));
        }

        class Pad : ICatInput
        {
            public CatCommands Next; public string DeviceName => "Pad"; public bool Connected => true; public bool HasLook => true;
            public string Key(CatAction a) => a == CatAction.Paw ? "X" : a == CatAction.Jump ? "A" : a == CatAction.Meow ? "B" : a == CatAction.Innocent ? "LT" : "Start";
            public CatCommands Read() { var n = Next; Next.jump = Next.pawPressed = Next.meow = false; return n; }
        }

        static IEnumerator Run()
        {
            string only = File.Exists(Tmp + "shop_args.txt") ? " " + File.ReadAllText(Tmp + "shop_args.txt").Trim() + " " : "  "; bool Do(int n) => only.Trim() == "" || only.Contains(" " + n + " "); PlayModeRunner.WaitSeconds W(float s) => new PlayModeRunner.WaitSeconds(s);
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; var p = r.painter; yield return W(0.4f); var a = new Pad(); var b = new Pad(); r.Join(a); r.Join(b); r.Begin(); yield return null; yield return null; var A = r.cats[0]; var B = r.cats[1];
            foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) { string n = m.GetType().Name; if (n == "GuideBeacon" || n == "FocusMarker" || n == "ToyOutline" || n == "CatsCoach") m.enabled = false; }
            var cam = new GameObject("ShopCam").AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.04f; cam.farClipPlane = 60f; cam.allowHDR = true; cam.useOcclusionCulling = false;
            var game = r.cameras[0].GetComponent<Camera>().GetUniversalAdditionalCameraData(); var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.High; d.volumeLayerMask = game.volumeLayerMask;
            void Shot(string file, Vector3 from, Vector3 at, float fov, float roll = 0f)
            {
                const int w = 1920, h = 1080; cam.transform.position = from; cam.transform.rotation = Quaternion.LookRotation(at - from) * Quaternion.Euler(0f, 0f, roll); cam.fieldOfView = fov; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4); cam.targetTexture = rt; cam.Render(); cam.Render(); cam.targetTexture = null;
                var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); File.WriteAllBytes(Dir + file + ".jpg", t.EncodeToJPG(94)); Object.DestroyImmediate(t);
            }
            // pictures for the loading screen: larger, and the heroes stay in the middle because wide and tall screens cut the edges
            void Big(string file, Vector3 from, Vector3 at, float fov, float roll = 0f)
            {
                const int w = 2560, h = 1440; cam.transform.position = from; cam.transform.rotation = Quaternion.LookRotation(at - from) * Quaternion.Euler(0f, 0f, roll); cam.fieldOfView = fov; var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 8); cam.targetTexture = rt; cam.Render(); cam.Render(); cam.targetTexture = null;
                var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); Directory.CreateDirectory("Docs/LoadingArt"); File.WriteAllBytes("Docs/LoadingArt/" + file + ".png", t.EncodeToPNG()); Object.DestroyImmediate(t);
            }
            void House(string state) { foreach (var z in RenovationZone.All) { z.startsClean = false; z.ResetForRound(true); if (state != "raw") z.DebugCompleteAll(); } Wreckage.Instance.ResetForRound(true); if (state == "wrecked") foreach (var z in RenovationZone.All) for (int i = 0; i < 9; i++) z.ApplySabotage(0.05f, PestKind.Cat); }
            void Fresh() { foreach (var s in SandboxAppliance.All) s.ResetForRound(true); A.ResetForRound(true); B.ResetForRound(true); A.Scripted = B.Scripted = false; p.ResetForRound(true); a.Next = b.Next = default; ms.DebugSetTimeRemaining(48f); }
            void Put(PlayerCat c, float x, float y, float z, float yaw) { c.Teleport(new Vector3(x, y + 0.03f, z), Quaternion.Euler(0f, yaw, 0f)); c.cam.Snap(); }
            void Man(float x, float y, float z, float yaw, string clip, Mood mood, Tool tool, Vector3? look, float at = 0.6f) { p.Script(true); p.body.Teleport(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f)); p.body.Life.Settle(); p.body.Hold(tool); p.body.Clips.Play(clip, 0f, 1f, true); p.body.Face.mood = mood; p.body.Face.lookAt = look; }
            void Pose(PlayerCat c, string clip, Mood mood, Vector3? look) { c.Scripted = true; c.Clips.Play(clip, 0f, 1f, true); c.Face.mood = mood; c.Face.lookAt = look; }

            if (Do(1))
            {   // the living room: claws in the daisies, he has just turned round
                House("fresh"); Fresh(); yield return W(2.2f); Put(A, -9.58f, 0f, 2.05f, -90f); Put(B, -8.75f, 0f, 0.95f, 40f); HouseLamps.Focus = new Vector3(-8f, 0.4f, 2f); a.Next.pawHeld = true; yield return W(1.7f); Man(-7.95f, 0f, 3.55f, -125f, "NoRoller", Mood.Alarmed, Tool.None, A.Mid); Pose(B, "Innocent", Mood.Innocent, new Vector3(-7.6f, 0.5f, 0.2f)); yield return W(0.52f);
                Shot("01_living_claws", new Vector3(-7.45f, 0.55f, 0.55f), new Vector3(-9.0f, 0.86f, 2.45f), 64f);
            }
            if (Do(2))
            {   // the hall: a cat under the arm like a roll of wallpaper
                House("fresh"); Fresh(); yield return W(2.2f); typeof(PainterBrain).GetProperty("Catches").SetValue(p, 1); if (SettingsManager.Instance != null) SettingsManager.Instance.catchScene = false; p.body.Teleport(new Vector3(-1.4f, 0f, -1.45f), Quaternion.Euler(0f, -90f, 0f)); p.body.Life.Settle(); Put(A, -2.2f, 0f, -1.45f, 90f); Put(B, -6.6f, 0f, -1.15f, 90f); yield return null;
                typeof(PainterBrain).GetMethod("Catch", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(p, new object[] { A }); Pose(B, "Innocent", Mood.Innocent, null); HouseLamps.Focus = new Vector3(-3.5f, 0.4f, -1.4f); for (int i = 0; i < 90 && p.State != PainterState.Carry; i++) yield return null; for (int i = 0; i < 15; i++) yield return null;
                Vector3 m = p.transform.position, f = p.transform.forward; Shot("02_hall_under_arm", m + f * 2.05f + Vector3.up * 0.62f + p.transform.right * -0.62f, m + Vector3.up * 1.0f, 52f, -2f); log.AppendLine("02 state " + p.State + " clip " + p.body.Clips.Current);
            }
            if (Do(3))
            {   // the nursery: the family portrait
                House("wrecked"); Fresh(); p.Script(true); p.body.Teleport(new Vector3(8.9f, 0f, -1.2f), Quaternion.identity); yield return W(3f); HouseLamps.Focus = new Vector3(-3f, 3.4f, 2.4f); Put(A, -1.95f, 3.05f, 2.35f, 245f); Put(B, -2.15f, 3.05f, 1.72f, 285f); Pose(A, "Victory", Mood.Happy, null); Pose(B, "Innocent", Mood.Smug, null); yield return W(0.6f);
                Shot("03_nursery_family", new Vector3(-4.05f, 3.62f, 1.75f), new Vector3(-1.5f, 4.18f, 2.45f), 66f);
            }
            if (Do(4))
            {   // the study: the small print
                House("wrecked"); Fresh(); yield return W(3f); HouseLamps.Focus = new Vector3(7f, 3.4f, 2.4f); Man(6.55f, 3.05f, 2.75f, 245f, "Doubt", Mood.Confused, Tool.None, new Vector3(5.45f, 4.35f, 2.2f)); Put(A, 7.15f, 3.05f, 1.75f, 60f); Pose(A, "InnocentLick", Mood.Innocent, null); Put(B, 6.35f, 3.05f, 1.45f, 45f); Pose(B, "Innocent", Mood.Innocent, null); yield return W(0.95f);
                Shot("04_study_contract", new Vector3(8.35f, 3.66f, 1.15f), new Vector3(5.9f, 4.12f, 2.35f), 60f);
            }
            if (Do(5))
            {   // the kitchen: whose bucket was it
                House("fresh"); Fresh(); yield return W(2.2f); HouseLamps.Focus = new Vector3(6.5f, 0.4f, 1.6f); Man(6.55f, 0f, 1.75f, 200f, "Slip", Mood.Dizzy, Tool.None, null); EmergentMessSystem.Instance.SpawnPaintPuddle(new Vector3(6.4f, 0.02f, 1.5f), new Color(0.36f, 0.72f, 0.62f), 0.55f); Put(A, 5.75f, 0f, 0.62f, 50f); Put(B, 5.45f, 0f, 2.35f, 110f); Pose(A, "Victory", Mood.Happy, null); Pose(B, "Innocent", Mood.Smug, null); yield return W(0.27f);
                Shot("05_kitchen_slip", new Vector3(4.35f, 0.66f, 0.95f), new Vector3(6.6f, 0.82f, 1.75f), 60f, 3f);
            }
            if (Do(6))
            {   // lights out
                House("fresh"); Fresh(); yield return W(2.2f); ApartmentLightingController.Instance.StartBlackout(60f); Man(-6.35f, 0f, 1.15f, 262f, "Fumble", Mood.Alarmed, Tool.None, null); Put(A, -8.35f, 0f, 1.75f, 100f); Put(B, -8.05f, 0f, 0.55f, 75f); Pose(A, "Idle", Mood.Smug, p.HeadPoint); Pose(B, "Idle", Mood.Smug, p.HeadPoint); HouseLamps.Focus = new Vector3(-8f, 0.4f, 1.6f); yield return W(1.1f);
                Shot("06_blackout", new Vector3(-9.45f, 0.55f, 0.35f), new Vector3(-6.9f, 0.85f, 1.35f), 58f); ApartmentLightingController.Instance.EndBlackout(false);
            }
            if (Do(7))
            {   // the laundry: the socks are found
                House("wrecked"); Fresh(); p.Script(true); p.body.Teleport(new Vector3(8.9f, 0f, -1.2f), Quaternion.identity); yield return W(3f); HouseLamps.Focus = new Vector3(4.8f, 0.4f, -3.6f); Put(A, 5.15f, 0f, -3.75f, 20f); Put(B, 4.35f, 0f, -3.55f, -10f); Pose(A, "InnocentLick", Mood.Innocent, null); Pose(B, "Innocent", Mood.Smug, null); yield return W(1.1f);
                Shot("07_laundry_socks", new Vector3(4.55f, 1.12f, -2.35f), new Vector3(4.85f, 0.42f, -4.3f), 68f);
            }
            if (Do(8))
            {   // the dining room: he mops, they are at the table
                House("raw"); Fresh(); yield return W(1.2f); HouseLamps.Focus = new Vector3(0f, 0.4f, 2.5f); Man(-1.45f, 0f, 2.05f, 120f, "Mop", Mood.Calm, Tool.Mop, null); Put(A, -0.45f, 0.80f, 3.10f, 190f); Put(B, 0.45f, 0.80f, 3.05f, 175f); Pose(A, "InnocentLick", Mood.Happy, null); Pose(B, "Innocent", Mood.Smug, null); yield return W(0.8f);
                Shot("08_dining_party", new Vector3(0.95f, 1.12f, 0.35f), new Vector3(-0.30f, 1.08f, 3.0f), 72f); log.AppendLine("08 mop: palm off by, far from the shoulder, arm length " + p.body.Life.MopGrip.ToString("F3"));
            }
            if (Do(9))
            {   // the bathroom: that is what was under the tiles
                House("wrecked"); Fresh(); yield return W(3f); HouseLamps.Focus = new Vector3(4.4f, 3.4f, -3.6f); Put(A, 3.55f, 3.05f, -3.55f, -90f); Put(B, 4.75f, 3.05f, -3.75f, 150f); a.Next.pawHeld = true; Pose(B, "Innocent", Mood.Smug, null); Man(4.25f, 3.05f, -2.72f, 215f, "Tantrum", Mood.Angry, Tool.None, A.Mid); yield return W(0.9f);
                Shot("09_bathroom_fish", new Vector3(5.62f, 3.72f, -4.42f), new Vector3(3.75f, 3.95f, -3.3f), 74f);
            }
            if (only.Contains(" 11 "))
            {   // two honest faces, one ruined wall, one painter who has just come back
                House("fresh"); Fresh(); yield return W(2.2f); Put(A, -9.58f, 0f, 2.95f, -90f); Put(B, -9.58f, 0f, 1.05f, -90f); HouseLamps.Focus = new Vector3(-8f, 0.4f, 2f); a.Next.pawHeld = b.Next.pawHeld = true; yield return W(3.4f); a.Next.pawHeld = b.Next.pawHeld = false; yield return W(0.5f);
                Man(-8.85f, 0f, 2.0f, 100f, "Tantrum", Mood.Angry, Tool.None, null); Put(A, -8.1f, 0f, 2.42f, 112f); Put(B, -8.0f, 0f, 1.36f, 100f); Pose(A, "Innocent", Mood.Innocent, null); Pose(B, "Innocent", Mood.Innocent, null); yield return W(0.52f);
                Big("Load_1", new Vector3(-5.95f, 0.66f, 1.2f), new Vector3(-8.7f, 0.72f, 1.95f), 52f);
            }
            if (only.Contains(" 12 "))
            {   // whose bucket was it, wide
                House("fresh"); Fresh(); yield return W(2.2f); HouseLamps.Focus = new Vector3(6.5f, 0.4f, 1.6f); Man(6.55f, 0f, 1.75f, 200f, "Slip", Mood.Dizzy, Tool.None, null); EmergentMessSystem.Instance.SpawnPaintPuddle(new Vector3(6.4f, 0.02f, 1.5f), new Color(0.36f, 0.72f, 0.62f), 0.55f); Put(A, 5.75f, 0f, 0.62f, 50f); Put(B, 5.45f, 0f, 2.35f, 110f); Pose(A, "Victory", Mood.Happy, null); Pose(B, "Innocent", Mood.Smug, null); yield return W(0.27f);
                Big("Load_2", new Vector3(3.95f, 0.72f, 0.95f), new Vector3(6.6f, 0.72f, 1.62f), 58f, 2f);
            }
            if (only.Contains(" 13 "))
            {   // lights out, and somebody is standing behind him
                House("fresh"); Fresh(); yield return W(2.2f); ApartmentLightingController.Instance.StartBlackout(60f); Man(-6.35f, 0f, 1.15f, 262f, "Fumble", Mood.Alarmed, Tool.None, null); Put(A, -8.15f, 0f, 1.72f, 100f); Put(B, -7.95f, 0f, 0.62f, 75f); Pose(A, "Idle", Mood.Smug, p.HeadPoint); Pose(B, "Idle", Mood.Smug, p.HeadPoint); HouseLamps.Focus = new Vector3(-8f, 0.4f, 1.6f); yield return W(1.1f);
                Big("Load_3", new Vector3(-9.45f, 0.62f, 0.95f), new Vector3(-6.9f, 0.82f, 1.15f), 56f); ApartmentLightingController.Instance.EndBlackout(false);
            }
            if (Do(10))
            {   // the real screen: both halves, the clock, the bar
                House("fresh"); Fresh(); yield return W(2f); Man(0.45f, 0f, 1.75f, 35f, "NoRoller", Mood.Alarmed, Tool.None, null); HouseLamps.Focus = null; Put(A, -1.9f, 0f, 4.22f, 0f); Put(B, 1.75f, 0f, 4.22f, 0f); a.Next.pawHeld = b.Next.pawHeld = true; ms.DebugSetTimeRemaining(27f); yield return W(1.5f); CatsLab.Shot("shop10", 1920, 1080); File.Copy(Tmp + "shop10.jpg", Dir + "10_split_screen.jpg", true);
            }
        }
    }
}
