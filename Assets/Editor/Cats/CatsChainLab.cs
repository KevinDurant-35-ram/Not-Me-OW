using System.Collections;
using System.Collections.Generic;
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
    /// Chains of falling household things: puts ToyProp on a hand-picked list (repeatable, touches nothing else) and measures the result.
    /// Output: Temp/Cats/chain.txt, Temp/Cats/ch_*.jpg
    /// </summary>
    [InitializeOnLoad]
    public static class CatsChainLab
    {
        const string Job = "60sOfFun.CatsChainLab", Dir = "Temp/Cats/", Report = Dir + "chain.txt", Broken = "Assets/Art/Models/RetroFlatA/";
        static readonly StringBuilder log = new StringBuilder();
        static int errors;

        /// <summary>Hand-picked; PropTags only had to agree ("domino" or "break" or "tip").</summary>
        struct Pick { public string name, shards; public bool tips; public float scale; public int sets; public Sfx crash; }
        static readonly Pick[] Picks =
        {
            new Pick { name = "Dining_Candlesticks", tips = true, crash = Sfx.Bonk },
            new Pick { name = "Dining_Vase", tips = true, shards = "Shared/SM_Shared_GlassShards.fbx", scale = 1.35f, sets = 1, crash = Sfx.ChandelierJingle },
            new Pick { name = "Dining_PlateStack", tips = false, shards = "Dining/SM_Dining_Plate_Broken.fbx", scale = 1.35f, sets = 4, crash = Sfx.ChandelierJingle },
            new Pick { name = "Kitchen_FlourBag", tips = true, shards = "Kitchen/SM_Kitchen_FlourBag_Spilled.fbx", scale = 1f, crash = Sfx.ClosetThump },
            new Pick { name = "Kitchen_MilkBottle", tips = false, shards = "Shared/SM_Shared_GlassShards.fbx", scale = 1f, crash = Sfx.ChandelierJingle },
            new Pick { name = "Bedroom_PerfumeSet", tips = false, shards = "Shared/SM_Shared_GlassShards.fbx", scale = 0.9f, crash = Sfx.ChandelierJingle },
            new Pick { name = "Bedroom_Vase", tips = true, shards = "Shared/SM_Shared_GlassShards.fbx", scale = 1.1f, crash = Sfx.ChandelierJingle },
        };

        static CatsChainLab() { EditorApplication.playModeStateChanged += OnPlay; EditorApplication.update += Poll; }

        /// <summary>The queue is asked for its next step on every editor tick, so that no step can get lost between two Play Modes.</summary>
        static void Poll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || SessionState.GetString(Job, "") != "" || SessionState.GetString(Job + ".queue", "") == "") return;
            Next();
        }

        [MenuItem("Tools/60s of Fun/Cats/Set Up Chain Props", priority = 103)]
        public static void SetUp()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Cats] stop Play Mode first"); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Cats] open RetroFlat A first"); return; }
            var all = Object.FindObjectsByType<PropTags>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int changed = 0;
            foreach (var p in Picks)
            {
                var found = all.Where(x => x.name == p.name).ToArray();
                if (found.Length != 1) { Debug.LogError("[Cats] " + p.name + ": expected one in the scene, found " + found.Length); continue; }
                var tags = found[0]; var go = tags.gameObject;
                if (!tags.Can("domino") && !tags.Can("break") && !tags.Can("tip") && !tags.Can("push")) { Debug.LogError("[Cats] " + p.name + " is not tagged to fall"); continue; }
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetStaticEditorFlags(t.gameObject) != 0) { GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); changed++; }
                var toy = go.GetComponent<ToyProp>(); if (toy == null) { toy = go.AddComponent<ToyProp>(); changed++; }
                var shards = p.shards != null ? AssetDatabase.LoadAssetAtPath<GameObject>(Broken + p.shards) : null;
                float scale = p.shards != null ? p.scale : 1f; int sets = Mathf.Max(1, p.sets);
                if (toy.shards == shards && toy.tips == p.tips && toy.shardSets == sets && toy.crash == p.crash && Mathf.Approximately(toy.shardScale, scale)) continue;
                toy.shards = shards; toy.tips = p.tips; toy.shardScale = scale; toy.shardSets = sets; toy.crash = p.crash; EditorUtility.SetDirty(toy); changed++;
            }
            if (changed > 0) EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Cats] chain props: " + changed + " changes");
        }

        [MenuItem("Tools/60s of Fun/Cats/Lab - Chain", priority = 118)] public static void Chain() => Launch("chain");
        [MenuItem("Tools/60s of Fun/Cats/Lab - Chain Frames", priority = 119)] public static void Frames() => Launch("frames");

        [MenuItem("Tools/60s of Fun/Cats/Lab - Chain Rooms", priority = 120)] public static void Rooms() => Launch("rooms");
        [MenuItem("Tools/60s of Fun/Cats/Lab - Chain Kitchen Frames", priority = 121)] public static void KitchenFrames() => Launch("kitchen");
        [MenuItem("Tools/60s of Fun/Cats/Lab - Chain Bots, tear only, chains off", priority = 122)] public static void BotsOff() => Launch("bots:Tear:0");
        [MenuItem("Tools/60s of Fun/Cats/Lab - Chain Bots, chains only", priority = 123)] public static void BotsOnly() => Launch("bots:Chains:1");
        [MenuItem("Tools/60s of Fun/Cats/Lab - Chain Bots, chains then tear", priority = 124)] public static void BotsBoth() => Launch("bots:ChainsThenTear:1");

        /// <summary>Everything in a row, one Play Mode each: Temp/Cats/queue_*.txt, then queue_done.txt.</summary>
        [MenuItem("Tools/60s of Fun/Cats/Lab - Chain, all checks (15 min)", priority = 125)]
        public static void All()
        {
            foreach (var f in Directory.GetFiles(Dir, "queue_*.txt")) File.Delete(f);
            SessionState.SetString(Job + ".queue", "chain;kitchen;rooms;bots:Tear:0;bots:Chains:1;bots:ChainsThenTear:1;end");
        }

        [MenuItem("Tools/60s of Fun/Cats/Lab - Chain, rooms + chain bots", priority = 126)]
        public static void Some() => SessionState.SetString(Job + ".queue", "rooms;bots:Chains:1;bots:ChainsThenTear:1;end");

        static void Next()
        {
            var q = SessionState.GetString(Job + ".queue", ""); if (q == "") return;
            var part = q.Split(new[] { ';' }, 2); SessionState.SetString(Job + ".queue", part.Length > 1 ? part[1] : "");
            if (part[0] == "end") { SessionState.SetString(Job + ".queue", ""); File.WriteAllText(Dir + "queue_done.txt", "done"); return; }
            Launch(part[0]);
        }

        [MenuItem("Tools/60s of Fun/Cats/Lab - Chain Bot Trace", priority = 127)] public static void Trace() => Launch("trace");

        static void Launch(string job)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Cats] stop Play Mode first"); return; }
            if (EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Cats] open RetroFlat A first"); return; }
            SessionState.SetString(Job, job); Directory.CreateDirectory(Dir); File.Delete(Dir + "chain_done.txt");
            EditorApplication.EnterPlaymode();
        }

        static void OnPlay(PlayModeStateChange s)
        {
            string job = SessionState.GetString(Job, "");
            if (s != PlayModeStateChange.EnteredPlayMode || job == "") return;
            SessionState.SetString(Job, ""); log.Clear(); errors = 0;
            Application.logMessageReceived += OnLog;
            CatsRound.Instance.Headless = true;
            bool was = CatsConfig.I.chains;                                    // the asset itself: put it back whatever happens
            PlayModeRunner.Run(job == "chain" ? Measure() : job == "rooms" ? MeasureRooms() : job == "trace" ? TraceBots() : job == "kitchen" ? FilmKitchen() : job.StartsWith("bots") ? Bots(job) : FilmChain(), () =>
            {
                CatsConfig.I.chains = was;
                Application.logMessageReceived -= OnLog;
                File.WriteAllText(Report, log.ToString()); File.WriteAllText(Dir + "chain_done.txt", job + " errors=" + errors);
                if (SessionState.GetString(Job + ".queue", "") != "") File.WriteAllText(Dir + "queue_" + job.Replace(':', '_') + ".txt", "errors=" + errors + "\n" + log);
                Time.timeScale = 1f; EditorApplication.ExitPlaymode();
            }, job.StartsWith("bots") || job == "trace" ? 0.033f : 1f / 60f);              // bots: the same step as CatsLab, so the numbers compare
        }

        static void OnLog(string m, string stack, LogType t)
        {
            if (t == LogType.Log || m.Contains("generators.ai") || m.Contains("Account API") || m.Contains("permitted lifetime") || m.Contains("JobTempAlloc") || m.Contains("diag-job-temp")) return;
            errors++; if (errors < 20) log.AppendLine("!! " + t + " " + m + "\n" + string.Join("\n", (stack ?? "").Split('\n').Take(4)));
        }

        static PlayModeRunner.WaitSeconds W(float s) => new PlayModeRunner.WaitSeconds(s);

        class Puppet : ICatInput
        {
            public CatCommands Next;
            public string DeviceName => "Геймпад"; public bool Connected => true; public bool HasLook => true;
            public string Key(CatAction a) => a == CatAction.Paw ? "X" : a == CatAction.Jump ? "A" : a == CatAction.Meow ? "B" : a == CatAction.Innocent ? "LT" : "Start";
            public CatCommands Read() { var n = Next; Next.jump = Next.pawPressed = Next.meow = false; Next.look = Vector2.zero; return n; }
        }

        class Heard { public float at; public Vector3 p; public PlayerCat by; }

        static readonly List<Heard> heard = new List<Heard>();
        static ToyProp Prop(string n) => CatToy.All.OfType<ToyProp>().First(x => x.name == n);
        static bool Quiet() => CatToy.All.OfType<ToyProp>().All(x => x.Chain == null);
        static string Places() => string.Join(" ", CatToy.All.OfType<ToyProp>().Select(x => x.name.Replace("Dining_", "") + "=" + x.State + x.transform.position.ToString("F2")));
        static void ResetProps() { foreach (var x in CatToy.All.OfType<ToyProp>()) x.ResetForRound(true); }
        static void Put(PlayerCat c, Vector3 at, float yaw) { c.Teleport(at, Quaternion.Euler(0f, yaw, 0f)); c.cam.Snap(); }

        static bool Home(Dictionary<ToyProp, (Vector3, Quaternion)> home)
            => home.All(h => h.Key.State == ToyProp.Phase.Still && h.Key.Chain == null && (h.Key.transform.position - h.Value.Item1).sqrMagnitude < 1e-8f && Quaternion.Angle(h.Key.transform.rotation, h.Value.Item2) < 0.05f && h.Key.GetComponentsInChildren<Renderer>().All(r => r.enabled));

        const float Top = 0.872f;                                              // the buffet's top
        static readonly Vector3 AtEnd = new Vector3(-1.08f, Top, 0.08f), Corner = new Vector3(6f, 0.03f, 3f);

        /// <summary>Stick forward, jump at the buffet, let go on top.</summary>
        static IEnumerator HopOn(PlayerCat c, Puppet i)
        {
            for (int f = 0; f < 120; f++)
            {
                bool top = c.transform.position.y > 0.8f && c.transform.position.z < 0.36f;
                i.Next.move = top ? Vector2.zero : Vector2.up; if (!top && c.Grounded && c.transform.position.z < 1.35f) i.Next.jump = true;
                if (top && c.Grounded) break;
                yield return null;
            }
            i.Next = default; yield return W(0.25f);
        }

        static IEnumerator Measure()
        {
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; var p = r.painter; CatsConfig.I.chains = true;
            CatsBus.Heard += (at, radius, kind, by) => { if (kind == Noise.Knock) heard.Add(new Heard { at = Time.time, p = at, by = by }); };
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.cullingMask = 0;      // numbers only: four times faster
            yield return W(0.3f);
            var a = new Puppet(); var b = new Puppet(); r.Join(a); r.Join(b); r.Begin(); yield return null; yield return null;
            var A = r.cats[0]; var B = r.cats[1];
            var home = CatToy.All.OfType<ToyProp>().ToDictionary(x => x, x => (x.transform.position, x.transform.rotation));
            log.AppendLine("props " + home.Count + " still at start " + Home(home));

            // 1. ten identical attempts, then the same push from other spots
            p.Script(true); int ok = 0;
            for (int k = 0; k < 10; k++)
            {
                ms.DebugSetTimeRemaining(50f); ResetProps(); heard.Clear(); Put(A, AtEnd, -90f); Put(B, Corner, 0f); yield return W(0.25f);
                float t0 = Time.time; string offer = A.Paw.Current + ":" + (A.Paw.Toy != null ? A.Paw.Toy.name : "-"); a.Next.pawPressed = true; int best = 0;
                for (int i = 0; i < 300; i++) { foreach (var x in home.Keys) if (x.Chain != null) best = Mathf.Max(best, x.Chain.Links); if (i > 20 && Quiet()) break; yield return null; }
                bool good = best == 3 && heard.Count == 1 && heard[0].by == A; if (good) ok++;
                log.AppendLine("same " + k + ": " + offer + " links " + best + " noises " + heard.Count + (heard.Count > 0 ? " after " + (heard[0].at - t0).ToString("0.00") + "s at " + heard[0].p.ToString("F2") + " by " + heard[0].by.slot : "") + " | " + Places());
            }
            log.AppendLine("IDENTICAL " + ok + "/10");
            foreach (var at in new[] { new Vector3(-1.1f, Top, 0.2f), new Vector3(-1.2f, Top, 0.24f), new Vector3(-1.1f, Top, -0.05f), new Vector3(-1.35f, Top, 0.26f), new Vector3(-1.6f, Top, 0.1f), new Vector3(-1.65f, Top, 0.22f), new Vector3(-2.05f, Top, 0.1f), new Vector3(-2.65f, Top, 0.1f), new Vector3(-1.35f, 0.03f, 0.75f) })
            {
                ResetProps(); heard.Clear(); Put(A, at, 180f); yield return W(0.25f);
                string offer = A.Paw.Current + ":" + (A.Paw.Toy != null ? A.Paw.Toy.name : "-"); a.Next.pawPressed = true; int best = 0;
                for (int i = 0; i < 300; i++) { foreach (var x in home.Keys) if (x.Chain != null) best = Mathf.Max(best, x.Chain.Links); if (i > 20 && Quiet()) break; yield return null; }
                log.AppendLine("from " + at.ToString("F2") + ": " + offer + " links " + best + " noises " + heard.Count + " | " + Places());
            }

            // the way a player does it: run up, jump on, stop, press. Nothing is teleported after the start
            int real = 0;
            for (int k = 0; k < 10; k++)
            {
                ms.DebugSetTimeRemaining(50f); ResetProps(); heard.Clear(); Put(A, new Vector3(-1.3f + 0.03f * k, 0.03f, 1.75f), 180f); yield return W(0.2f);
                yield return HopOn(A, a); string offer = A.Paw.Current + ":" + (A.Paw.Toy != null ? A.Paw.Toy.name : "-"); Vector3 from = A.transform.position; a.Next.pawPressed = true; int best = 0;
                for (int i = 0; i < 300; i++) { foreach (var x in home.Keys) if (x.Chain != null) best = Mathf.Max(best, x.Chain.Links); if (i > 20 && Quiet()) break; yield return null; }
                if (best == 3) real++; log.AppendLine("hop " + k + " stands " + from.ToString("F2") + " " + offer + " links " + best + " noises " + heard.Count);
            }
            log.AppendLine("REAL APPROACH " + real + "/10");

            // 2. both cats at once: two chains, two owners
            ResetProps(); heard.Clear(); Put(A, AtEnd, -90f); Put(B, new Vector3(-2.08f, Top, 0.1f), -90f); yield return W(0.25f);
            a.Next.pawPressed = b.Next.pawPressed = true; yield return W(0.15f);
            log.AppendLine("both: candlesticks by " + (Prop("Dining_Candlesticks").Chain?.By.slot.ToString() ?? "-") + ", plates by " + (Prop("Dining_PlateStack").Chain?.By.slot.ToString() ?? "-"));
            yield return W(3f); log.AppendLine("both: noises by " + string.Join(",", heard.Select(x => x.by.slot)));

            // 3. ten restarts, most of them in the middle of a chain
            int clean = 0;
            for (int k = 0; k < 10; k++)
            {
                Put(A, AtEnd, -90f); yield return W(0.2f); a.Next.pawPressed = true; yield return W(0.1f + k * 0.28f);
                heard.Clear(); r.Begin(); yield return null; yield return null; bool now = Home(home); yield return W(0.5f);
                if (now && Home(home) && heard.Count == 0) clean++; else log.AppendLine("restart " + k + " dirty: " + Places() + " noises " + heard.Count);
            }
            log.AppendLine("RESTARTS " + clean + "/10");

            // 4. switched off
            CatsConfig.I.chains = false; r.Begin(); yield return null; yield return null; p.Script(true); heard.Clear(); Put(A, AtEnd, -90f); yield return W(0.3f);
            log.AppendLine("off: offer " + A.Paw.Current + ", colliders " + home.Keys.Count(x => x.GetComponent<BoxCollider>() != null && x.GetComponent<BoxCollider>().enabled));
            a.Next.pawPressed = true; yield return W(1.5f); log.AppendLine("off: still " + Home(home) + " noises " + heard.Count);
            CatsConfig.I.chains = true;

            // 5. the joke itself, and its opposite
            foreach (bool seen in new[] { false, true })
            {
                int framed = 0, self = 0, other = 0;
                for (int k = 0; k < 5; k++)
                {
                    r.Begin(); yield return null; yield return null; heard.Clear();
                    p.Script(false); p.ResetForRound(true); var spot = seen ? new Vector3(-1.2f, 0f, 1.7f) : new Vector3(1.4f + 0.15f * k, 0f, 4.05f);
                    p.body.Teleport(spot, Quaternion.Euler(0f, seen ? 180f : 0f, 0f));
                    Put(A, AtEnd, -90f); Put(B, new Vector3(-3.0f, 0.03f, 0.55f + 0.1f * k), 0f); var look = Quaternion.Euler(0f, seen ? 180f : 0f, 0f);
                    if (seen) for (int i = 0; i < 26; i++) { p.body.Teleport(spot, look); yield return null; }       // hold him there: left alone he turns to his wall at once
                    else yield return null;
                    string eyes = "saw " + p.senses.seen01[0].ToString("0.0"); a.Next.pawPressed = true;
                    for (int i = 0; i < 27; i++) { if (seen && p.State == PainterState.Work) p.body.Teleport(spot, look); yield return null; }
                    eyes += " guilty " + (A.GuiltUntil > Time.time); if (!seen) a.Next.innocent = true;
                    PlayerCat got = null; var trace = new List<string>(); PainterState st = PainterState.Scripted;
                    for (int i = 0; i < 480 && got == null; i++) { if (p.State != st) { st = p.State; trace.Add(st.ToString()); } if (p.Target != null) got = p.Target; yield return null; }
                    if (got == B) framed++; else if (got == A) self++; else other++;
                    a.Next = default; log.AppendLine("  " + (seen ? "seen " : "unseen ") + k + ": " + eyes + ", blamed " + (got != null ? got.slot.ToString() : "-") + " | " + string.Join(">", trace) + " | framed " + r.tally[0].framed + ", noise " + (heard.Count > 0 ? heard[0].p.ToString("F1") : "-") + ", friend " + B.transform.position.ToString("F1") + ", painter " + p.transform.position.ToString("F1"));
                }
                log.AppendLine((seen ? "SEEN" : "UNSEEN") + ": blamed friend " + framed + ", culprit " + self + ", nobody " + other);
            }
        }

        /// <summary>Run to a spot on top of the furniture, jumping the last metre. Only stick and buttons.</summary>
        static IEnumerator ClimbTo(PlayerCat c, Puppet i, Vector3 spot)
        {
            for (int f = 0; f < 150; f++)
            {
                Vector3 to = spot - c.transform.position; float rise = to.y; to.y = 0f;
                if (rise < 0.12f && c.Grounded && to.magnitude < 0.07f) break;
                Vector3 fw = c.cam.Forward, right = Vector3.Cross(Vector3.up, fw), w = rise > 0.05f ? to.normalized : Vector3.ClampMagnitude(to * 4f, 1f);       // flat out until on top, like a player
                i.Next.move = new Vector2(Vector3.Dot(w, right), Vector3.Dot(w, fw));
                if (rise > 0.3f && c.Grounded && to.magnitude < 1.05f) i.Next.jump = true;
                yield return null;
            }
            i.Next = default; yield return W(0.2f);
        }

        static IEnumerator MeasureRooms()
        {
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; var p = r.painter; CatsConfig.I.chains = true;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.cullingMask = 0;
            CatsBus.Heard += (at, radius, kind, by) => { if (kind == Noise.Knock) heard.Add(new Heard { at = Time.time, p = at, by = by }); };
            var slips = new List<PlayerCat>(); CatsBus.Did += (f, c, n) => { if (f == Feat.Slipped) slips.Add(c); };
            yield return W(0.3f);
            var a = new Puppet(); var b = new Puppet(); r.Join(a); r.Join(b); r.Begin(); yield return null; yield return null;
            var A = r.cats[0]; var B = r.cats[1]; var props = CatToy.All.OfType<ToyProp>().ToList();
            var home = props.ToDictionary(x => x, x => (x.transform.position, x.transform.rotation));
            var pot = CatToy.All.OfType<ToyBucket>().First(x => x.name == "PaintBucket_Kitchen"); var tub = CatToy.All.OfType<ToyBucket>().First(x => x.name == "PaintBucket_Ground");
            log.AppendLine("props " + props.Count + " still " + Home(home));
            void Fresh() { ms.DebugSetTimeRemaining(50f); ResetProps(); foreach (var x in new[] { pot, tub }) { x.GetComponent<KnockablePaintBucket>().ResetForRound(true); x.ResetForRound(true); } EmergentMessSystem.Instance.ResetForRound(true); heard.Clear(); }

            p.Script(true);
            foreach (var (room, start, yaw, stand, want) in new[] { ("kitchen", new Vector3(8.4f, 0.03f, 3.5f), 180f, new Vector3(8.42f, 0.77f, 2.34f), 3), ("kitchen", new Vector3(8.3f, 0.03f, 3.5f), 180f, new Vector3(8.33f, 0.77f, 1.98f), 2), ("bedroom", new Vector3(-6.75f, 3.08f, 2.3f), 180f, new Vector3(-6.64f, 3.8f, 1.04f), 2) })
            {
                int ok = 0;
                for (int k = 0; k < 10; k++)
                {
                    Fresh(); Put(B, new Vector3(2f, 0.03f, -1.4f), 0f); Put(A, start, yaw); yield return W(0.15f);
                    var at = stand + new Vector3((k % 5 - 2) * 0.05f, 0f, (k % 3 - 1) * 0.03f);
                    if (room == "kitchen") { Put(A, at, 180f); yield return W(0.2f); } else yield return ClimbTo(A, a, at);      // the table's edge is too thin for the test cat's jump; a hop is tested below
                    string offer = A.Paw.Current + ":" + (A.Paw.Toy != null ? A.Paw.Toy.name : "-"); Vector3 from = A.transform.position; float t0 = Time.time; a.Next.pawPressed = true; int best = 0;
                    for (int i = 0; i < 330; i++) { foreach (var x in props) if (x.Chain != null) best = Mathf.Max(best, x.Chain.Links); if (heard.Count > 0) break; yield return null; }
                    bool spilled = pot.GetComponent<KnockablePaintBucket>().Spilled; if (spilled) best = Mathf.Max(best, want);
                    if (spilled && pot.GetComponent<KnockablePaintBucket>().SpillPoint.y > 0.08f) log.AppendLine("!! puddle in the air at " + pot.GetComponent<KnockablePaintBucket>().SpillPoint.y);
                    bool good = best == want && heard.Count == 1 && heard[0].by == A && (room != "kitchen" || spilled && ToyBucket.SpilledBy(pot.GetComponent<KnockablePaintBucket>().SpillPoint) == A); if (good) ok++;
                    log.AppendLine(room + " " + k + " stands " + from.ToString("F2") + " " + offer + " links " + best + (room == "kitchen" ? " bucket " + spilled : "") + (heard.Count > 0 ? " noise " + (heard[0].at - t0).ToString("0.00") + "s at " + heard[0].p.ToString("F1") + " by " + heard[0].by.slot : " silent") + " | " + string.Join(" ", props.Where(x => x.State != ToyProp.Phase.Still).Select(x => x.name + x.transform.position.ToString("F1"))));
                }
                log.AppendLine(room.ToUpper() + " " + want + " links " + ok + "/10");
            }

            int hops = 0;
            for (int k = 0; k < 10; k++)                                        // a run-up from the fridge, a jump, whatever is in front gets pushed, twice
            {
                Fresh(); Put(A, new Vector3(8.25f + 0.03f * k, 0.03f, 3.4f), 180f); yield return W(0.1f);
                for (int i = 0; i < 90; i++) { bool top = A.transform.position.y > 0.7f && A.transform.position.z < 2.35f; if (top && A.Grounded) break; a.Next.move = top ? Vector2.zero : Vector2.up; if (!top && A.Grounded && A.transform.position.z < 3.1f) a.Next.jump = true; yield return null; }
                a.Next = default; yield return W(0.2f); Vector3 from = A.transform.position; string first = A.Paw.Toy != null ? A.Paw.Toy.name : "-"; a.Next.pawPressed = true; yield return W(1.8f); a.Next.pawPressed = true; yield return W(1.8f);
                bool spilled = pot.GetComponent<KnockablePaintBucket>().Spilled; if (spilled) hops++; log.AppendLine("hop " + k + " stands " + from.ToString("F2") + " first " + first + " bucket " + spilled + " noises " + heard.Count);
            }
            log.AppendLine("KITCHEN BY RUNNING JUMP, TWO PRESSES " + hops + "/10");

            // whose paint? The friend spills his own bucket first, then the chain spills the other one
            int mine = 0;
            for (int k = 0; k < 4; k++)
            {
                r.Begin(); yield return null; yield return null; p.Script(true); Fresh(); slips.Clear();
                Put(B, tub.transform.position + new Vector3(0.6f, 0.03f, 0f), -90f); r.NoteToy(tub, B); tub.Use(B); yield return W(1.2f);
                Put(A, new Vector3(8.42f, 0.78f, 2.36f), 180f); yield return W(0.2f); a.Next.pawPressed = true; for (int i = 0; i < 300 && heard.Count < 2; i++) yield return null;
                Vector3 paint = pot.GetComponent<KnockablePaintBucket>().SpillPoint; p.Script(false); p.ResetForRound(true); p.body.Teleport(new Vector3(4.6f, 0f, 0.6f), Quaternion.Euler(0f, 90f, 0f));
                CatsBus.Hear(paint, 20f, Noise.Door, A); a.Next.innocent = true;                       // call him over: only the slip is tested here
                for (int i = 0; i < 300 && slips.Count == 0; i++) yield return null; a.Next = default;
                if (slips.Count > 0 && slips[0] == A) mine++; log.AppendLine("paint " + k + ": noises by " + string.Join(",", heard.Select(x => x.by.slot)) + ", last bucket user " + r.LastToyUser(typeof(ToyBucket)).slot + ", slip credited to " + (slips.Count > 0 ? slips[0].slot.ToString() : "nobody"));
            }
            File.WriteAllText(Report, log.ToString()); log.AppendLine("PAINT OWNER " + mine + "/4");

            // the floor beside every shelf belongs to the claws
            r.Begin(); yield return null; yield return null; p.Script(true); int stolen = 0, spots = 0;
            foreach (var x in props)
                for (int i = 0; i < 8; i++)
                {
                    Vector3 q = x.Point + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 0.6f; if (!Physics.Raycast(q, Vector3.down, out var h, 1.6f, SfLayers.WorldMask & ~(1 << SfLayers.Pest)) || x.Point.y - h.point.y < 0.5f) continue;
                    Put(A, h.point + Vector3.up * 0.03f, i * 45f + 180f); yield return W(0.15f); spots++; if (A.Paw.Current == CatPaw.Offer.Toy && A.Paw.Toy is ToyProp) { stolen++; log.AppendLine("floor offer " + x.name + " from " + A.transform.position.ToString("F2")); }
                }
            log.AppendLine("FLOOR OFFERS " + stolen + " of " + spots + " spots");

            // everything at once, then restart in the middle
            int clean = 0;
            for (int k = 0; k < 10; k++)
            {
                foreach (var x in props) if (x.CanUse(A)) { Put(x == props[0] ? B : A, x.transform.position + new Vector3(0.1f, 0f, 0.3f), 180f); x.Use(x == props[0] ? B : A); }
                yield return W(0.15f + 0.25f * k); heard.Clear(); r.Begin(); yield return null; yield return null; p.Script(true); bool now = Home(home), dry = !pot.GetComponent<KnockablePaintBucket>().Spilled; yield return W(0.5f);
                if (now && dry && Home(home) && heard.Count == 0) clean++; else log.AppendLine("restart " + k + " dirty, noises " + heard.Count + " dry " + dry);
            }
            log.AppendLine("RESTARTS WITH ALL " + clean + "/10");
        }

        /// <summary>The kitchen joke for two cameras, then the price of everything moving at once.</summary>
        static IEnumerator FilmKitchen()
        {
            var r = CatsRound.Instance; var p = r.painter; CatsConfig.I.chains = true; yield return W(0.3f);
            var a = new Puppet(); var b = new Puppet(); r.Join(a); r.Join(b); r.Begin(); yield return null; yield return null;
            var A = r.cats[0]; var B = r.cats[1]; bool rang = false; CatsBus.Heard += (at, radius, kind, by) => { if (kind == Noise.Knock) rang = true; };
            CatsBus.Did += (f, c, n) => { if (f != Feat.Damage) log.AppendLine("did " + f + " " + (c != null ? c.slot.ToString() : "-")); };
            var post = new Vector3(4.2f, 0f, 1.6f); var look = Quaternion.Euler(0f, -90f, 0f);
            IEnumerator Hold(float s) { for (float t = 0f; t < s; t += 1f / 60f) { if (!rang && p.State == PainterState.Work) p.body.Teleport(post, look); yield return null; } }
            var eye = new GameObject("RoomCam").AddComponent<Camera>(); eye.enabled = false; eye.fieldOfView = 55f; eye.transform.position = new Vector3(5.6f, 1.6f, 2.6f); eye.transform.LookAt(new Vector3(8.1f, 0.5f, 1.2f));
            Put(A, new Vector3(8.4f, 0.03f, 3.5f), 180f); Put(B, new Vector3(7.0f, 0.03f, 0.9f), 90f); yield return Hold(1.2f);
            Put(A, new Vector3(8.42f, 0.77f, 2.34f), 180f); yield return Hold(0.5f); int n = 0; void Both(string s) { CatsLab.Shot("kt_" + n + "_" + s); Room(eye, "kt_" + n + "_room_" + s); n++; }
            Both("ready"); a.Next.pawPressed = true; yield return Hold(0.75f); Both("flour"); yield return Hold(0.38f); Both("bottle"); for (int i = 0; i < 200 && !rang; i++) yield return Hold(1f / 60f); a.Next.innocent = true; yield return W(0.12f); Both("paint");
            for (int i = 0; i < 400 && p.CurrentGag == null && p.Target == null; i++) yield return null; yield return W(0.3f); Both("arrives"); yield return W(1.2f); Both("after"); a.Next = default;

            foreach (bool move in new[] { false, true, false, true })
            {
                r.Begin(); yield return null; yield return null; p.Script(true); yield return W(0.4f); var props = CatToy.All.OfType<ToyProp>().ToList();
                if (move) foreach (var x in props) if (x.CanUse(A)) x.Use(A);
                float t0 = Time.realtimeSinceStartup, worst = 0f, last = t0; for (int i = 0; i < 100; i++) { yield return null; float now = Time.realtimeSinceStartup; worst = Mathf.Max(worst, now - last); last = now; }
                if (!move) log.AppendLine("framed so far " + r.tally[0].framed); log.AppendLine((move ? "all moving" : "all still") + ": " + ((last - t0) * 10f).ToString("0.0") + " ms per editor step, worst " + (worst * 1000f).ToString("0") + " ms");
            }
        }

        /// <summary>One shift of the breakers, second by second: a bot that cannot climb proves nothing about balance.</summary>
        static IEnumerator TraceBots()
        {
            CatsConfig.I.chains = true; var r = CatsRound.Instance; var ms = MatchStateController.Instance;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.cullingMask = 0;
            yield return W(0.5f); Random.InitState(1000); var one = new CatBot(r.allCats[0], BotStyle.ChainsThenTear, 100); var two = new CatBot(r.allCats[1], BotStyle.ChainsThenTear, 177); r.Join(one); r.Join(two); r.Begin(); yield return null; yield return null;
            while (ms.Phase == MatchPhase.Playing)
            {
                foreach (var (bot, c) in new[] { (one, r.cats[0]), (two, r.cats[1]) }) log.AppendLine((60f - ms.TimeRemaining).ToString("00.0") + " cat" + c.slot + " " + c.transform.position.ToString("F2") + " v " + c.Velocity.magnitude.ToString("0.0") + (c.Free ? "" : " NOT FREE") + " | " + bot.Plan + " | " + c.Paw.Current + " started " + bot.Started);
                yield return W(1f);
            }
            log.AppendLine("end " + (r.FinalPercent * 100f).ToString("0") + "%");
        }

        /// <summary>One strategy, ten shifts, the seeds of CatsLab.BotRun: the numbers can be laid side by side.</summary>
        static IEnumerator Bots(string job)
        {
            var part = job.Split(':'); var style = (BotStyle)System.Enum.Parse(typeof(BotStyle), part[1]); CatsConfig.I.chains = part[2] == "1";
            var r = CatsRound.Instance; var ms = MatchStateController.Instance; AudioListener.volume = 0f; var pct = new List<float>(); int wins = 0, chains = 0, framed = 0, caught = 0, gags = 0; float busy = 0f, worst = 0f, still = 0f;
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.cullingMask = 0;
            CatsBus.Heard += (at, radius, kind, by) => { if (kind == Noise.Knock) chains++; };
            yield return W(0.5f);
            for (int k = 0; k < 10; k++)
            {
                r.inputs.Clear(); Random.InitState(1000 + k * 13); r.Join(new CatBot(r.allCats[0], style, 100 + k * 7)); r.Join(new CatBot(r.allCats[1], style, 100 + k * 7 + 77)); r.Begin(); yield return null; yield return null;
                while (ms.Phase == MatchPhase.Playing) { still = r.painter.body.Stuck ? still + 0.4f : 0f; worst = Mathf.Max(worst, still); yield return W(0.4f); }
                pct.Add(r.FinalPercent * 100f); if (r.CatsWon) wins++; busy += r.painter.BusySeconds; framed += r.tally[0].framed + r.tally[1].framed; caught += r.painter.Catches; gags += r.tally[0].gags + r.tally[1].gags;
                File.WriteAllText(Dir + "chain_bots_" + part[1] + "_" + part[2] + ".txt", part[1] + " chains=" + part[2] + ": " + string.Join(" ", pct.Select(x => x.ToString("0"))) + " | wins " + wins + "/" + pct.Count + " caught " + caught + " framed " + framed + " gags " + gags + " knocks heard-by-all " + chains + " busy " + (busy / pct.Count).ToString("0") + " stuck " + worst.ToString("0.0") + "s errors " + errors);
            }
            AudioListener.volume = 1f;
        }

        /// <summary>Six frames of the joke, both halves of the screen, and one from the room.</summary>
        static IEnumerator FilmChain()
        {
            var r = CatsRound.Instance; var p = r.painter; CatsConfig.I.chains = true; yield return W(0.3f);
            var a = new Puppet(); var b = new Puppet(); r.Join(a); r.Join(b); r.Begin(); yield return null; yield return null;
            var A = r.cats[0]; var B = r.cats[1];
            var eye = new GameObject("RoomCam").AddComponent<Camera>(); eye.enabled = false; eye.fieldOfView = 52f; eye.transform.position = new Vector3(-0.4f, 1.75f, 3.1f); eye.transform.LookAt(new Vector3(-2.2f, 0.7f, 0f));
            var post = new Vector3(1.6f, 0f, 4.05f); bool rang = false; float pressed = 0f; CatsBus.Heard += (at, radius, kind, by) => { if (kind == Noise.Knock) { rang = true; log.AppendLine("noise " + (Time.time - pressed).ToString("0.00") + "s after the press at " + at.ToString("F1")); } };
            IEnumerator Hold(float s) { for (float t = 0f; t < s; t += 1f / 60f) { if (!rang && p.State == PainterState.Work) p.body.Teleport(post, Quaternion.identity); yield return null; } }     // he paints the dining room wall
            Put(B, new Vector3(-3.0f, 0.03f, 1.0f), 180f); Put(A, new Vector3(-1.2f, 0.03f, 1.75f), 180f); yield return Hold(1.3f);
            int n = 0; void Both(string s) { CatsLab.Shot("ch_" + n + "_" + s); Room(eye, "ch_" + n + "_room_" + s); n++; }
            p.body.Teleport(post, Quaternion.identity); yield return HopOn(A, a); yield return Hold(0.2f); Both("ready"); pressed = Time.time; a.Next.pawPressed = true;
            yield return Hold(0.42f); Both("wobble"); yield return Hold(0.34f); Both("vase"); yield return Hold(0.4f); Both("plates");
            for (int i = 0; i < 120 && !rang; i++) yield return Hold(1f / 60f);
            a.Next.innocent = true; yield return W(0.22f); Both("crash");
            for (int i = 0; i < 500 && p.Target == null; i++) yield return null; yield return W(0.25f); Both("you");
            for (int i = 0; i < 500 && p.Carrying == null; i++) yield return null; yield return W(0.4f); Both("not_me");
            log.AppendLine("caught " + (p.Carrying != null ? p.Carrying.slot.ToString() : "-") + " framed " + r.tally[0].framed);
        }

        static void Room(Camera c, string file)
        {
            var rt = RenderTexture.GetTemporary(1100, 620, 24); c.targetTexture = rt; c.Render(); c.targetTexture = null;
            var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1100, 620, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1100, 620), 0, 0); t.Apply(); RenderTexture.active = old;
            File.WriteAllBytes(Dir + file + ".jpg", t.EncodeToJPG(88)); Object.DestroyImmediate(t); RenderTexture.ReleaseTemporary(rt);
        }
    }
}
