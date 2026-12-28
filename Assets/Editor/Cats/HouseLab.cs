using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using SixtyFun.Cats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// The cats' house in numbers and pictures. Temp/Cats/house_args.txt: parts (look haul lose first evening). Output: Temp/Cats/house_log.txt, h_*.jpg. The player's own story is not touched.
    /// The cat takes and carries with its own buttons; only the way in between is shortened.
    /// </summary>
    [InitializeOnLoad]
    public static class HouseLab
    {
        const string Job = "60sOfFun.HouseLab", Dir = "Temp/Cats/"; static readonly StringBuilder log = new StringBuilder(); static int errors;
        static HouseLab() { EditorApplication.playModeStateChanged += OnPlay; }

        [MenuItem("Tools/60s of Fun/Cats/Lab - House", priority = 130)]
        public static void Go()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[House] open the level in edit mode"); return; }
            Directory.CreateDirectory(Dir); File.Delete(Dir + "house_done.txt"); SessionState.SetBool(Job, true); EditorApplication.EnterPlaymode();
        }
        static void OnPlay(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Job, false)) return;
            SessionState.SetBool(Job, false); log.Clear(); errors = 0; ShaderUtil.allowAsyncCompilation = false; Application.logMessageReceived += OnLog; CatsRound.Instance.Headless = true; AudioListener.volume = 0f; UnityEngine.Random.InitState(7);
            PlayModeRunner.Run(Run(), () => { CatsHouse.TestDay = -1; ShaderUtil.allowAsyncCompilation = true; Application.logMessageReceived -= OnLog; AudioListener.volume = 1f; File.WriteAllText(Dir + "house_log.txt", "errors=" + errors + "\n" + log); File.WriteAllText(Dir + "house_done.txt", "errors=" + errors); EditorApplication.ExitPlaymode(); }, 1f / 30f);
        }
        static void Say(string s) { log.AppendLine(s); File.WriteAllText(Dir + "house_log.txt", log.ToString()); }
        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log || m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 12) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", stack.Split('\n').Take(5)));
        }

        static CatsRound R => CatsRound.Instance; static PainterBrain P => R.painter; static MatchStateController MS => MatchStateController.Instance; static CatsHouse H => CatsHouse.Instance; static MischiefLab.Pad a, b; static PlayerCat A;
        static IEnumerator Begin(int day, bool two) { CatsHouse.TestDay = day; R.inputs.Clear(); a = new MischiefLab.Pad(); b = new MischiefLab.Pad(); R.Join(a); if (two) R.Join(b); R.Begin(); yield return null; yield return null; yield return null; A = R.cats[0]; }
        static IEnumerator Until(Func<bool> f, float max) { for (int i = 0; i < max * 30f && !f(); i++) yield return null; }
        static PlayModeRunner.WaitSeconds W(float s) => new PlayModeRunner.WaitSeconds(s);
        static void Put(PlayerCat c, Vector3 at, Vector3 look) { look.y = 0f; c.Teleport(at + Vector3.up * 0.03f, Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward)); c.cam.Snap(); }
        static void Eye(string name, Vector3 eye, Vector3 at, float fov = 42f)
        {
            var c = R.finale.cam; bool was = c.enabled; Vector3 p = c.transform.position; Quaternion q = c.transform.rotation; float f = c.fieldOfView; c.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); c.fieldOfView = fov; var rt = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            c.targetTexture = rt; c.Render(); c.targetTexture = null; var o = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = o; File.WriteAllBytes(Dir + name + ".jpg", t.EncodeToJPG(88)); UnityEngine.Object.DestroyImmediate(t); RenderTexture.ReleaseTemporary(rt);
            c.transform.SetPositionAndRotation(p, q); c.fieldOfView = f; c.enabled = was;
        }

        static Vector3 C(float z) => CatsConfig.I.filmAt + Vector3.forward * z;
        static IEnumerator Run()
        {
            string only = File.Exists(Dir + "house_args.txt") ? File.ReadAllText(Dir + "house_args.txt") : ""; bool Do(string x) => only.Contains(x); yield return W(0.4f); CatPaw.OneButton = false;
            if (Do("look"))
            {
                yield return Begin(4, true); foreach (Thing t in Enum.GetValues(typeof(Thing))) H.House.Show(t, true); HouseLamps.Focus = H.House.transform.position + Vector3.up; Put(R.cats[0], H.House.Seat(0), Vector3.back); Put(R.cats[1], H.House.Seat(1), Vector3.back); yield return W(0.5f);
                var m = H.House.transform; Eye("h_look_evening", H.House.Eye, H.House.Look); Eye("h_look_side", m.position + new Vector3(1.5f, 1.2f, -1.0f), m.position + Vector3.up * 0.4f, 55f); Eye("h_look_top", m.position + new Vector3(-0.9f, 1.9f, -1.5f), m.position + Vector3.up * 0.3f, 55f); HouseLamps.Focus = null;
            }
            if (Do("haul")) for (int day = 0; day < 5; day++)
            {
                yield return Begin(day, day % 2 == 1); var k = H.Kind; var c = H.Loot; Say("day " + (day + 1) + " " + k + ": length " + MS.Duration + " held " + CatsHouse.Held + " pranks " + string.Join(" | ", R.Pranks.items.Select(x => x.text)));
                if (k == Thing.Hat || k == Thing.Roller) { foreach (var t in new[] { Trick.Glue, Trick.Bell, Trick.Loaf }) Mischief.Instance.Landed(t, A); }
                yield return Until(() => c.State == CatLoot.Where.Floor, 14f); Say("  lies " + c.State + " at " + c.transform.position.ToString("F2") + ", he is " + P.State + " calls " + CatsHouse.Calls); if (c.State != CatLoot.Where.Floor) continue;
                yield return W(0.8f); Vector3 off = Vector3.zero; foreach (var d in new[] { Vector3.back, Vector3.forward, Vector3.right, Vector3.left }) if (off == Vector3.zero && P.body.Sample(c.transform.position + d * 0.6f, 0.15f, out _)) off = d * 0.6f; Put(A, c.transform.position + off, -off); yield return W(0.4f); CatsLab.Shot("h_day" + (day + 1) + "_offer");
                Say("  offer " + A.Paw.Current + " " + (A.Paw.Toy != null ? A.Paw.Toy.Verb : "-")); a.Next.usePressed = true; yield return W(0.6f); a.Next.move = new Vector2(0.3f, 1f); yield return W(0.5f); CatsLab.Shot("h_day" + (day + 1) + "_carry"); Eye("h_day" + (day + 1) + "_near", A.transform.position + A.transform.right * 1.1f + A.transform.forward * 0.9f + Vector3.up * 0.6f, A.Mid);
                Say("  has it " + (A.Paw.Loot == c) + " speed " + A.Velocity.magnitude.ToString("0.0")); a.Next = default; Put(A, H.HomeAt + Vector3.back * 0.75f, Vector3.forward); yield return null; float t0 = Time.time; for (int i = 0; i < 90 && !H.Home; i++) { a.Next.move = Vector2.up; yield return null; } a.Next = default; Say("  home " + H.Home + " after " + (Time.time - t0).ToString("0.0") + " s, he " + P.State + ", clock " + MS.TimeRemaining.ToString("0") + " held " + CatsHouse.Held + ", work x" + CatsHouse.WorkRate + ", sight " + CatsHouse.Sight(9f)); yield return W(0.35f); CatsLab.Shot("h_day" + (day + 1) + "_home");
                yield return W(5f); Say("  later: he " + P.State + ", hat on " + SfUtil.FindDeep(P.transform, "Painter_Hat").gameObject.activeSelf + ", roller " + P.HasRoller); yield return W(9f); Say("  even later: he " + P.State);
                foreach (var z in RenovationZone.All) z.ResetForRound(true); MS.DebugSetTimeRemaining(0.05f); yield return W(0.5f); Say("  bell: won " + R.CatsWon + " brought " + H.Brought + " stole " + H.Stole + " next day " + CatsHouse.Day);
            }
            if (Do("lose"))
            {
                yield return Begin(3, false); foreach (var z in RenovationZone.All) z.DebugCompleteAll(); yield return null; MS.DebugSetTimeRemaining(0.05f); yield return W(0.5f); Say("lose: won " + R.CatsWon + " lost " + H.Lost + " day stays " + (CatsHouse.Day == 3) + " owned " + H.Owned(Thing.Bucket));
                yield return Begin(3, false); foreach (var z in RenovationZone.All) z.ResetForRound(true); MS.DebugSetTimeRemaining(0.05f); yield return W(0.5f); Say("no theft: won " + R.CatsWon + " owned " + H.Owned(Thing.Bucket) + " star " + H.Star(Thing.Bucket) + " day " + CatsHouse.Day);
            }
            foreach (var (part, how, two) in new[] { ("film1", Vow.Film, false), ("film2", Vow.Film, true), ("film3", Vow.Film, false), ("socks", Vow.Socks, true) }) if (Do(part))
            {   // he catches it himself; film1 the cat tears, film2 a friend tears, film3 nobody does
                yield return Begin(2, two); var V = Revenge.Instance; Vector3 at = how == Vow.Film ? new Vector3(1.6f, 3.06f, -1.2f) : new Vector3(-1f, 0.02f, -1.4f); P.body.Teleport(at, Quaternion.LookRotation(Vector3.right)); Put(A, at + Vector3.right * 1.3f, Vector3.right); if (two) Put(R.cats[1], how == Vow.Film ? new Vector3(-3f, 3.06f, -1f) : new Vector3(-5f, 0.02f, -1.4f), Vector3.right); V.Force = how; A.GuiltUntil = Time.time + 9f;
                float caught = -1f, freeAt = -1f; int shot = 0; var seen = new System.Collections.Generic.List<string>(); PainterState was = P.State; float limit = Time.time + 60f; if (how == Vow.Film) foreach (var z in RenovationZone.All) if (z.WorldBounds.max.y < 3.1f) z.DebugCompleteAll(); bool pressed = false;
                while (Time.time < limit && freeAt < 0f)
                {
                    if (P.State != was) { was = P.State; seen.Add(was + "@" + (Time.time - (caught > 0f ? caught : Time.time)).ToString("0.0")); } if (caught < 0f && A.Held) caught = Time.time; if (caught < 0f && P.State == PainterState.Work) A.GuiltUntil = Time.time + 2f;
                    if (how == Vow.Film && V.Up)
                    {
                        if (shot == 0 && P.State == PainterState.Taping && P.StateTime > 0.95f) { shot++; Eye("v_" + part + "_tape", new Vector3(3.0f, 4.6f, 0.3f), new Vector3(4.4f, 4.0f, -2f), 55f); } if (shot == 1 && P.State == PainterState.Taping && P.StateTime > 1.8f) { shot++; Eye("v_" + part + "_sign", new Vector3(3.0f, 4.6f, 0.3f), new Vector3(4.4f, 4.0f, -2f), 55f); }
                        var who = part == "film1" ? A : part == "film2" ? R.cats[1] : null; if (V.Closed && who != null) { if (!pressed) { pressed = true; Put(who, C(who == A ? -0.55f : 0.55f), who == A ? Vector3.forward : Vector3.back); } (who == A ? a : b).Next.pawHeld = true; } if (shot == 2 && V.Torn > 0.7f) { shot++; CatsLab.Shot("v_" + part + "_tear"); Eye("v_" + part + "_hole", new Vector3(4.9f, 3.9f, -4.4f), new Vector3(4.4f, 3.7f, -2.4f), 60f); }
                    }
                    if (how == Vow.Film && caught > 0f && V.Up && !V.Closed && V.Torn >= 0f && shot >= 2 && V.Prisoner == null) freeAt = Time.time;
                    if (how == Vow.Socks && caught > 0f && Revenge.Socked(A) && A.Free) { if (shot == 0) { shot++; yield return W(0.5f); Eye("v_socks_on", A.transform.position + A.transform.right * 0.9f + A.transform.forward * 0.6f + Vector3.up * 0.35f, A.Mid, 40f); } if (shot == 1) { shot++; Put(A, new Vector3(-9.7f, 0.02f, 2.2f), Vector3.left); float d0 = R.tally[0].damage; a.Next.pawHeld = true; yield return W(1.2f); a.Next.pawHeld = false; CatsLab.Shot("v_socks_wall"); Say("  claws in socks ruined " + (R.tally[0].damage - d0).ToString("0.00")); Put(R.cats[1], A.transform.position + Vector3.right * 0.7f, Vector3.left); yield return W(0.4f); Say("  friend is offered " + R.cats[1].Paw.Current + " " + (R.cats[1].Paw.Toy != null ? R.cats[1].Paw.Toy.Verb : "-")); b.Next.usePressed = true; } }
                    if (how == Vow.Socks && shot >= 2 && !Revenge.Socked(A)) freeAt = Time.time; yield return null;
                }
                a.Next = b.Next = default; Say(part + ": caught " + (caught > 0f) + ", free after " + (freeAt - caught).ToString("0.0") + " s, grace " + Mischief.Instance.Grace + ", states " + string.Join(" ", seen)); yield return W(2f); Say("  after: he " + P.State + ", film up " + V.Up + ", cat free " + A.Free);
            }
            if (Do("phone"))
            {
                yield return Begin(3, false); var ph = BigPranks.Instance.Phone; P.body.Teleport(new Vector3(-6.2f, 0f, 1.4f), Quaternion.identity); Put(A, new Vector3(ph.Point.x + 0.1f, 0f, ph.Point.z - 0.62f), Vector3.forward); yield return W(0.4f); Say("phone: offer " + A.Paw.Current + " " + (A.Paw.Toy != null ? A.Paw.Toy.Verb : "-")); a.Next.usePressed = true; float t0 = Time.time; yield return Until(() => P.State == PainterState.Phone, 6f); float t1 = Time.time; yield return Until(() => ph.Lifted, 9f); Say("  he " + P.State + ", way " + (Time.time - t1).ToString("0.0") + " s, window " + Mischief.Raging); Put(A, new Vector3(-3.2f, 0.02f, -1.5f), Vector3.right); yield return W(1.6f); Eye("x_phone", new Vector3(-0.1f, 1.75f, -1.75f), P.body.Head.position - Vector3.up * 0.15f, 48f); Vector3 see = A.transform.position - P.body.Head.position; see.y = 0f; Eye("x_phone_front", P.body.Head.position + see.normalized * 1.45f - Vector3.up * 0.05f, P.body.Head.position, 48f);
                yield return Until(() => P.State != PainterState.Phone, 20f); Say("  phone kept him " + (Time.time - t1).ToString("0.0") + " s, then " + P.State + ", receiver down " + !ph.Lifted);
            }
            if (Do("fan"))
            {
                yield return Begin(3, false); var f = BigPranks.Instance.Fan; P.body.Teleport(new Vector3(-0.6f, 0f, 1.9f), Quaternion.identity); Put(A, f.transform.position + new Vector3(-0.35f, 0f, 0.55f), new Vector3(0.35f, 0f, -0.55f)); yield return W(0.4f); Say("fan: offer " + A.Paw.Current + " " + (A.Paw.Toy != null ? A.Paw.Toy.Verb : "-")); Eye("x_fan_before", f.transform.position + new Vector3(-2.2f, 1.5f, 2.4f), f.transform.position + new Vector3(-0.6f, 0.3f, 0.4f), 55f); a.Next.usePressed = true; yield return Until(() => A.Paw.Toy is ToyFan q && q.CanUse(A) && q.Verb.StartsWith("Включить"), 3f); Say("  now " + (A.Paw.Toy != null ? A.Paw.Toy.Verb : "-")); a.Next.usePressed = true; yield return Until(() => P.State == PainterState.Papers, 6f); float t1 = Time.time; yield return W(0.7f); Eye("x_fan_fly", new Vector3(-8.6f, 2.1f, 0.6f), new Vector3(-5.6f, 0.8f, 1.5f), 62f); float cap = Time.time + 18f; bool shot = false;
                while (P.State == PainterState.Papers && Time.time < cap) { if (!shot && P.body.Clips.Current == "Fumble") { shot = true; yield return W(0.4f); Eye("x_fan_face", P.transform.position + P.transform.forward * 2.1f + P.transform.right * 0.8f + Vector3.up * 1.6f, P.body.Head.position, 45f); } yield return null; } Say("  sheets kept him " + (Time.time - t1).ToString("0.0") + " s, slapped " + shot + ", then " + P.State + ", running " + f.Running);
            }
            foreach (bool duo in new[] { false, true }) if (Do(duo ? "ladder2" : "ladder1"))
            {
                yield return Begin(3, duo); var l = BigPranks.Instance.Ladder; P.body.Teleport(new Vector3(5.4f, 0f, 1.4f), Quaternion.identity); MS.DebugSetTimeRemaining(MS.Duration - 13f); yield return Until(() => P.UpThere, 16f); yield return W(0.8f); Say("ladder: up " + P.UpThere + " head " + P.HeadPoint.y.ToString("0.00")); for (int i = 0; i < R.cats.Length; i++) Put(R.cats[i], l.Point + new Vector3(0.45f, -0.22f, i * 0.3f - 0.1f), Vector3.left); yield return W(0.4f); Say("  offer " + A.Paw.Current + " " + (A.Paw.Toy != null ? A.Paw.Toy.Verb : "-")); if (!duo) Eye("x_ladder_up", l.transform.position + new Vector3(-3.2f, 0.4f + 0.9f, 0.75f), l.transform.position + Vector3.up * 1.2f, 60f); a.Next.useHeld = b.Next.useHeld = true; float t1 = Time.time; yield return W(2.2f); if (!duo) { Eye("x_ladder_ride", l.transform.position + new Vector3(-3.0f, 1.2f, 0.7f), l.transform.position + Vector3.up * 1.1f, 60f); CatsLab.Shot("x_ladder_cat"); }
                yield return Until(() => l.Done, 16f); Say("  rolled " + l.Share.ToString("0.00") + " in " + (Time.time - t1).ToString("0.0") + " s"); a.Next = b.Next = default; yield return Until(() => P.State != PainterState.Riding, 8f); Say("  kept him " + (Time.time - t1).ToString("0.0") + " s, then " + P.State + " at height " + P.transform.position.y.ToString("0.00") + ", cat free " + A.Free);
            }
            if (Do("stare")) foreach (bool all in new[] { true })
            {
                yield return Begin(3, false); var s = CatToy.All.OfType<StareDrop>().First(x => x.name.Contains("Dining_Vase")); int can = CatToy.All.OfType<StareDrop>().Count(x => x.CanUse(A)); P.body.Teleport(new Vector3(-0.6f, 0f, 1.9f), Quaternion.identity); Put(A, s.transform.position + new Vector3(0.05f, 0.05f, 0.35f), Vector3.back); yield return W(0.35f); A.cam.Snap(); Say("stare: can " + can + " of " + CatToy.All.OfType<StareDrop>().Count() + ", offer " + A.Paw.Current + " " + (A.Paw.Toy != null ? A.Paw.Toy.Verb : "-") + ", cat at " + A.transform.position.ToString("F2") + " prop " + s.transform.position.ToString("F2"));
                a.Next.useHeld = a.Next.usePressed = true; yield return W(all ? 2f : 1.2f); a.Next.useHeld = true; Say("  he " + P.State + " share " + s.Share.ToString("0.00")); if (all) { CatsLab.Shot("w_stare"); Eye("w_stare_eye", new Vector3(-3.2f, 1.7f, 2.6f), new Vector3(-1.2f, 1.0f, 0.9f), 55f); } else a.Next.useHeld = false; if (all) { yield return Until(() => s.Share >= 1f, 5f); yield return W(0.8f); } else yield return W(0.5f); Say("  then he " + P.State + ", share " + s.Share.ToString("0.00") + ", raging " + Mischief.Raging); if (all) Eye("w_stare_crash", new Vector3(-3.2f, 1.7f, 2.6f), s.transform.position, 55f); a.Next = default; yield return W(1f); Say("  later " + P.State);
            }
            if (Do("elastic")) for (int spot = 0; spot < CatsConfig.I.elasticAt.Length; spot++)
            {
                yield return Begin(3, false); var L = RollerLoot.Instance; Vector4 hk = CatsConfig.I.elasticAt[spot]; var hook = CatToy.All.OfType<ElasticHook>().First(x => (x.transform.position - (Vector3)hk).magnitude < 0.05f); Vector3 floor = hook.Lies; P.body.Teleport(floor + hook.transform.forward * 3f * (spot == 0 ? 0.3f : 0.3f) + Vector3.right * 2.5f, Quaternion.identity); L.DropAt(floor); Put(A, floor + hook.transform.forward * 0.15f, -hook.transform.forward); L.Pick(A); P.RollerStolen(A); yield return W(0.4f);
                Say("elastic " + spot + ": has roller " + (A.Paw.Loot == L) + " offer " + A.Paw.Current + " " + (A.Paw.Toy != null ? A.Paw.Toy.Verb : "-") + " floor " + floor.ToString("F2")); a.Next.usePressed = true; yield return W(0.5f); Say("  tied " + L.Tied); Put(A, spot == 0 ? new Vector3(-8.5f, 0.03f, 2.2f) : new Vector3(-8.5f, 3.08f, 2.2f), Vector3.right); A.GuiltUntil = 0f; float t0 = Time.time; bool shot = false; Vector3 cam = hook.transform.position + hook.transform.forward * 1.6f + Vector3.right * 2.1f + Vector3.up * 0.9f; Eye("w_elastic" + spot + "_tied", cam, hook.transform.position, 60f);
                for (int i = 0; i < 450 && L.Tied; i++) { if (P.State == PainterState.Tug && P.StateTime > 0.95f && !shot) { shot = true; Eye("w_elastic" + spot + "_tug", cam, P.transform.position + Vector3.up * 0.8f, 60f); } if (P.State == PainterState.Chase) A.GuiltUntil = 0f; yield return null; } Say("  states so far " + P.State + "; pulled " + shot + ", snapped after " + (Time.time - t0).ToString("0.0") + " s, window " + Mischief.Raging + ", he " + P.State + " roller " + L.State); yield return W(0.25f); Eye("w_elastic" + spot + "_fly", cam, L.transform.position, 60f); Vector3 far = L.transform.position; yield return Until(() => P.HasRoller, 12f); Say("  has it back " + P.HasRoller + " after " + (Time.time - t0).ToString("0.0") + " s, state " + P.State);
            }
            if (Do("bucket")) foreach (bool gallery in new[] { true, false })
            {   // does it sit on his head, standing and walking? Millimetres from the middle of the head, sideways
                yield return Begin(3, false); var B = CatToy.All.OfType<ToyBucket>().FirstOrDefault(q => q.galleryDrop == gallery && q.High); if (B == null) { Say("no bucket, gallery " + gallery); continue; } var body = B.GetComponent<Rigidbody>(); Say("bucket " + B.name + " gallery " + gallery + " interpolation " + body.interpolation + " scale " + B.transform.lossyScale.ToString("F2"));
                Vector3 floor = gallery ? B.dropTarget : B.transform.position + Vector3.forward * 1.2f; if (!P.body.Sample(new Vector3(floor.x, B.transform.position.y > 3f && !gallery ? 3.05f : 0f, floor.z), 1.5f, out var on)) { Say("  no floor"); continue; } P.body.Teleport(on, Quaternion.identity); Put(A, B.transform.position + Vector3.back * 0.4f, Vector3.forward); yield return null; B.Use(A);
                for (int i = 0; i < 90 && P.CurrentGag != Gag.Bucket; i++) { if (i % 3 == 0) P.body.Teleport(on, Quaternion.identity); yield return null; } Say("  landed " + (P.CurrentGag == Gag.Bucket)); if (P.CurrentGag != Gag.Bucket) continue; float worst = 0f, sum = 0f; int n = 0;
                for (int i = 0; i < 100 && P.CurrentGag == Gag.Bucket; i++) { yield return null; if (P.CurrentGag != Gag.Bucket) break; Vector3 d = SfUtil.RendererBounds(B.gameObject).center - P.body.Head.position; float side = new Vector2(d.x, d.z).magnitude; worst = Mathf.Max(worst, side); sum += side; n++; if (i == 10 || i == 50 || i == 80) { Say("  frame " + i + ": side " + (side * 1000f).ToString("0") + " up " + (d.y * 1000f).ToString("0") + " speed " + P.Speed.ToString("0.0") + " clip " + P.body.Clips.Current); Eye("b_" + (gallery ? "g" : "s") + i, P.transform.position + P.transform.forward * 2f + P.transform.right * 0.9f + Vector3.up * 1.6f, P.body.Head.position, 45f); } } Say("  side mean " + (sum / Mathf.Max(1, n) * 1000f).ToString("0") + " worst " + (worst * 1000f).ToString("0"));
            }
            if (Do("trail"))
            {
                yield return Begin(2, false); P.body.Teleport(new Vector3(6.1f, 0f, 2.2f), Quaternion.identity); Put(A, new Vector3(-8.5f, 0.02f, -1.4f), Vector3.right); yield return null; A.cam.Snap(); for (int i = 0; i < 420 && !Revenge.Instance.TrailReady && P.State != PainterState.Trail; i++) { if (i % 20 == 0) A.SetDirty(new Color(0.95f, 0.5f, 0.65f)); a.Next.move = Vector2.up; yield return null; }
                a.Next = default; Say("trail ready " + Revenge.Instance.TrailReady + " prints " + Revenge.Instance.Trail.Count); Put(A, new Vector3(-7.5f, 3.06f, 2f), Vector3.forward); yield return Until(() => P.State == PainterState.Trail, 25f); float t0 = Time.time; Say("  he follows: " + P.State + " window " + Mischief.Raging); yield return Until(() => P.State == PainterState.Trail && P.body.InHand == SixtyFun.Cats.Tool.Mop && P.body.Clips.Current == "Mop", 6f); yield return W(0.3f); Eye("v_trail", P.transform.position + new Vector3(1.9f, 1.7f, 0.9f), P.transform.position + Vector3.up * 0.5f, 60f); yield return Until(() => P.State != PainterState.Trail, 25f); Say("  trail held him " + (Time.time - t0).ToString("0.0") + " s, now " + P.State);
            }
            if (Do("real"))
            {   // as a player has it: the saved story, the hints, no test switches. The saved keys are put back afterwards
                var keys = new[] { "60sOfFun.house.day", "60sOfFun.house.own", "60sOfFun.house.stars", "60sOfFun.coach.Haul", "60sOfFun.coach.Steal" }; var had = keys.Select(k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k) : -1).ToArray(); foreach (var k in keys) PlayerPrefs.DeleteKey(k);
                CatsHouse.TestDay = -1; Playtest.Automation = false; R.Headless = false; yield return Begin(-1, false); Say("real: on " + CatsHouse.On + " day " + CatsHouse.Day + " phase " + R.Phase); yield return W(1f); CatsLab.Shot("h_real_count"); yield return Until(() => R.Phase == CatsPhase.Playing, 9f); yield return W(1.2f); Say("real: held " + CatsHouse.Held + " calls " + CatsHouse.Calls + " rate " + CatsHouse.WorkRate); CatsLab.Shot("h_real_start");
                yield return Until(() => CatsHouse.Calls, 12f); yield return W(4f); CatsLab.Shot("h_real_grab"); Put(A, H.Loot.transform.position + Vector3.back * 0.6f, Vector3.forward); yield return W(0.4f); a.Next.usePressed = true; yield return W(0.8f); CatsLab.Shot("h_real_haul"); Put(A, new Vector3(2.9f, 3.06f, -0.4f), Vector3.forward); yield return W(0.7f); CatsLab.Shot("h_real_door"); for (int i = 0; i < 120 && !H.Home; i++) { a.Next.move = Vector2.up; yield return null; } a.Next = default; yield return W(0.5f); CatsLab.Shot("h_real_home"); Say("real: home " + H.Home + " clock " + MS.TimeRemaining.ToString("0"));
                foreach (var z in RenovationZone.All) z.ResetForRound(true); MS.DebugSetTimeRemaining(0.05f); yield return Until(() => R.Phase == CatsPhase.Results, 40f); yield return W(0.5f); CatsLab.Shot("h_real_results"); Say("real: saved day " + PlayerPrefs.GetInt(keys[0], -1) + " own " + PlayerPrefs.GetInt(keys[1], -1) + " stars " + PlayerPrefs.GetInt(keys[2], -1)); CatsHouse.StartOver(); Say("start over: day " + CatsHouse.Day + ", roll in the attic " + H.House.Shown(Thing.Roll));
                for (int i = 0; i < keys.Length; i++) if (had[i] < 0) PlayerPrefs.DeleteKey(keys[i]); else PlayerPrefs.SetInt(keys[i], had[i]); PlayerPrefs.Save(); Playtest.Automation = true; R.Headless = true;
            }
            if (Do("evening"))
            {
                yield return Begin(1, true); foreach (var z in RenovationZone.All) z.ResetForRound(true); H.House.Show(Thing.Roll, true); R.Headless = false; MS.DebugSetTimeRemaining(0.05f); yield return Until(() => R.Phase == CatsPhase.Evening, 25f); Say("evening came " + (R.Phase == CatsPhase.Evening)); float t0 = Time.time; H.House.Show(Thing.Roll, true);
                foreach (float at in new[] { 0.6f, 1.15f, 1.7f, 3.4f, 4.7f }) { yield return Until(() => Time.time - t0 > at, 9f); CatsLab.Shot("h_evening_" + at.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)); }
                yield return Until(() => R.Phase == CatsPhase.Results, 12f); Say("evening lasted " + (Time.time - t0).ToString("0.0") + " s, then " + R.Phase); yield return W(0.5f); CatsLab.Shot("h_results"); R.Headless = true; yield return Begin(2, true); yield return W(0.5f); CatsLab.Shot("h_next"); Say("next: " + R.Phase + " cats free " + R.cats.All(c => c.Free));
            }
        }
    }
}
