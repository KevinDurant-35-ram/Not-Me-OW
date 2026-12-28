using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// D1 diagnostic - "can you pass a shift by ignoring the pests?". A bot plays real 60s Quick Rounds through the same
    /// command interface a human uses (ScriptedPainterInput: walk / sprint / look / hold LMB / hold E), never stuns, grabs or
    /// dunks anything: it only renovates (best remaining-area-per-second first, spot-fixes count automatically), tapes the
    /// chewed supply stack and waits out a stolen roller. It walks on a painter-sized NavMesh it bakes at start.
    /// Menus: Tools > 60s of Fun > Diagnostics > Ignore-Pests Bot (D1) - quick (10 per cell) / full (50 per cell)
    /// Output: Temp/60s_D1_Bot_Report.md (+ copy to Docs/Playtest/D1_IgnoreBot_Results.md).
    /// </summary>
    [InitializeOnLoad]
    public static class IgnorePestsBot
    {
        const string Flag = "60sOfFun.D1BotPending", CountKey = "60sOfFun.D1BotCount";
        public const string ReportPath = "Temp/60s_D1_Bot_Report.md";
        public const string DocPath = "../Docs/Playtest/D1_IgnoreBot_Results.md";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        class Result { public string map, diff; public float pct; public bool pass; public int raids, full, half, lost, thefts, teleports; public float paintShare; }
        static readonly List<Result> results = new List<Result>();
        static float startedAt;

        static IgnorePestsBot() { EditorApplication.playModeStateChanged += OnPlayMode; }

        [MenuItem("Tools/60s of Fun/Diagnostics/Ignore-Pests Bot (D1) - quick 10 per cell", priority = 43)]
        public static void Quick() => Launch(10);
        [MenuItem("Tools/60s of Fun/Diagnostics/Ignore-Pests Bot (D1) - full 50 per cell", priority = 44)]
        public static void Full() => Launch(50);
        [MenuItem("Tools/60s of Fun/Diagnostics/Ignore-Pests Bot (D1) - smoke 1 per cell", priority = 45)]
        public static void Smoke() => Launch(1);

        static void Launch(int perCell)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[60s] Stop Play Mode first."); return; }
            EditorSceneManager.OpenScene(SixtySecondsPrototypeBuilder.ScenePath);
            SessionState.SetInt(CountKey, perCell);
            SessionState.SetBool(Flag, true);
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayMode(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Flag, false)) return;
            SessionState.SetBool(Flag, false);
            int perCell = Mathf.Max(1, SessionState.GetInt(CountKey, 10));
            results.Clear();
            startedAt = Time.realtimeSinceStartup;
            PlayModeRunner.Run(RunAll(perCell), () =>
            {
                string text = Report(perCell);
                Directory.CreateDirectory("Temp");
                File.WriteAllText(ReportPath, text, Encoding.UTF8);
                try { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(DocPath))); File.WriteAllText(DocPath, text, Encoding.UTF8); } catch (Exception e) { Debug.LogWarning(e.Message); }
                Debug.Log("[60s] D1 bot done: " + results.Count + " shifts. " + Path.GetFullPath(ReportPath));
                Time.timeScale = 1f;
                EditorApplication.ExitPlaymode();
            }, 0.04f);
        }

        static PlayModeRunner.WaitSeconds Wait(float s) => new PlayModeRunner.WaitSeconds(s);

        static IEnumerator RunAll(int perCell)
        {
            yield return Wait(0.6f);
            foreach (var mapPath in new[] { SixtySecondsPrototypeBuilder.ScenePath, SixtySecondsPrototypeBuilder.ScenePathLoft })
            {
                if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != mapPath)
                {
                    EditorSceneManager.LoadSceneInPlayMode(mapPath, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
                    yield return Wait(1.2f);
                }
                var ms = MatchStateController.Instance;
                if (ms == null) continue;
                ms.autoAdvanceResults = false;
                FeelDirector.HitStopEnabled = false;
                int agent = BakePainterNavMesh();
                var pc = ms.painter;
                var inp = SfUtil.GetOrAdd<ScriptedPainterInput>(pc.gameObject);
                pc.commandSource = inp;
                string mapName = MapInfo.Instance != null ? MapInfo.Instance.id.ToString() : mapPath;
                foreach (var diff in new[] { DifficultyPreset.Chill, DifficultyPreset.Chaotic, DifficultyPreset.Nightmare })
                    for (int i = 0; i < perCell; i++)
                    {
                        ms.difficulty = diff;
                        ms.StartMatch(1, true);
                        yield return null;
                        var bot = new Bot(ms, inp, agent);
                        int guard = 0;
                        while (ms.Phase == MatchPhase.Playing && guard++ < 2400)
                        {
                            bot.Tick(PlayModeRunner.CurrentDelta);
                            yield return null;
                        }
                        bot.Dispose();
                        var co = PestCoordinator.Instance;
                        float pct = ms.roundPercents.Count > 0 ? ms.roundPercents[ms.roundPercents.Count - 1] : ms.GlobalProgress;
                        results.Add(new Result
                        {
                            map = mapName, diff = diff.ToString(), pct = pct, pass = pct >= MatchStateController.Balance.passThreshold - 0.0001f,
                            raids = co != null ? co.RaidsStarted : 0, full = co != null ? co.RaidsRepelled - co.RaidsHalfSaved : 0, half = co != null ? co.RaidsHalfSaved : 0,
                            lost = bot.Lost, thefts = bot.Thefts, teleports = bot.Teleports, paintShare = bot.PaintFrames / Mathf.Max(1f, bot.Frames),
                        });
                        Debug.Log("[60s] D1 " + mapName + " " + diff + " #" + (i + 1) + ": " + (pct * 100f).ToString("0.0", Inv) + "% " + (pct >= 0.75f ? "PASS" : "fail") + " (paint " + (100f * bot.PaintFrames / Mathf.Max(1f, bot.Frames)).ToString("0") + "%, tp " + bot.Teleports + ")");
                        inp.Next = default;
                        ms.GoToMainMenu();
                        yield return null;
                    }
            }
        }

        /// <summary>A painter-sized NavMesh (radius 0.32, height 1.7) so the bot never plans under tables like the pests do.</summary>
        static int BakePainterNavMesh()
        {
            var settings = NavMesh.CreateSettings();
            settings.agentRadius = 0.32f; settings.agentHeight = 1.7f; settings.agentClimb = 0.3f; settings.agentSlope = 40f;
            settings.overrideVoxelSize = true; settings.voxelSize = 0.08f;
            var sources = new List<NavMeshBuildSource>();
            var bounds = new Bounds(Vector3.zero, new Vector3(80f, 20f, 80f));
            int mask = ~((1 << SfLayers.Pest) | (1 << SfLayers.Viewmodel) | (1 << 2));
            NavMeshBuilder.CollectSources(bounds, mask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            NavMesh.AddNavMeshData(data);
            return settings.agentTypeID;
        }

        // ------------------------------------------------------------------ the bot
        class Bot
        {
            readonly MatchStateController ms;
            readonly ScriptedPainterInput inp;
            readonly PainterController pc;
            readonly PainterToolSystem tools;
            readonly NavMeshQueryFilter filter;
            readonly NavMeshPath path = new NavMeshPath();
            RenovationZone target;
            float retargetT, repathT, stuckT, sideT, side;
            Vector3 lastPos, standPoint, aimPoint;
            int corner;
            bool lostCounted;
            public int Frames, PaintFrames, Teleports, Lost;
            readonly int theftBase;
            public int Thefts => tools.TheftsSuffered - theftBase;
            public void Dispose() { GameEventBus.Unsubscribe<RaidResolvedEvent>(OnRaid); }

            public Bot(MatchStateController ms, ScriptedPainterInput inp, int agent)
            {
                this.ms = ms; this.inp = inp; pc = ms.painter; tools = pc.GetComponent<PainterToolSystem>();
                filter = new NavMeshQueryFilter { agentTypeID = agent, areaMask = NavMesh.AllAreas };
                lastPos = pc.transform.position;
                theftBase = tools.TheftsSuffered;
                GameEventBus.Subscribe<RaidResolvedEvent>(OnRaid);
            }

            void OnRaid(RaidResolvedEvent e) { if (e.outcome == RaidOutcome.Lost) Lost++; }

            Vector3 Eye => pc.Cam != null ? pc.Cam.transform.position : pc.transform.position + Vector3.up * pc.eyeHeight;

            void Look(Vector3 at)
            {
                Vector3 d = at - Eye;
                pc.SetLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
            }

            static float Seconds(RenovationZone z)
            {
                var b = MatchStateController.Balance;
                float full = z.IsFloor ? b.simpleFloorSeconds : b.simpleWallSeconds;
                float dmg = Mathf.Clamp01(z.Damage), fresh = Mathf.Max(0f, 1f - z.Clean - dmg);
                return full * (fresh + dmg / Mathf.Max(1f, b.spotFixMultiplier));
            }

            float Score(RenovationZone z)
            {
                if (z == null || z.IsFinished) return -1f;
                float area = (1f - z.Clean) * Mathf.Max(0.01f, z.weight);
                float dist = Vector3.Distance(pc.transform.position, StandFor(z, out _));
                return area / (dist / MatchStateController.Balance.painterSprintSpeed + Seconds(z) + 0.6f);
            }

            Vector3 StandFor(RenovationZone z, out Vector3 aim)
            {
                var bnd = z.WorldBounds;
                Vector3 p;
                if (z.IsFloor)
                {
                    aim = bnd.center;
                    Vector3 toMe = pc.transform.position - bnd.center; toMe.y = 0f;
                    float r = Mathf.Min(1.6f, Mathf.Max(bnd.extents.x, bnd.extents.z));
                    p = bnd.center + (toMe.sqrMagnitude > 0.01f ? toMe.normalized : Vector3.forward) * Mathf.Min(r, toMe.magnitude);
                }
                else
                {
                    Vector3 n = z.Normal; n.y = 0f; n.Normalize();
                    Vector3 c = bnd.center;
                    Vector3 right = Vector3.Cross(Vector3.up, n);
                    float half = Mathf.Max(0f, Vector3.Scale(bnd.extents, new Vector3(Mathf.Abs(right.x), 0f, Mathf.Abs(right.z))).magnitude - 0.4f);
                    float along = Mathf.Clamp(Vector3.Dot(pc.transform.position - c, right), -half, half);
                    aim = c + right * along; aim.y = 1.3f;
                    p = aim + n * 1.6f;
                }
                p.y = 0f;
                if (NavMesh.SamplePosition(p, out var hit, 1.5f, filter)) p = hit.position;
                return p;
            }

            public void Tick(float dt)
            {
                Frames++;
                var cmd = new PainterCommands();

                // 1) chewed supplies: tape them (the one pest consequence nobody can ignore)
                var supply = SupplyStack.Instance;
                if (supply != null && supply.Chewed)
                {
                    Vector3 sp = supply.transform.position; sp.y = 0f;
                    Vector3 stand = sp + (pc.transform.position - sp).normalized * 1.3f;
                    if (Drive(stand, ref cmd, dt, 0.7f)) { Look(supply.transform.position + Vector3.up * 0.45f); cmd.interactHeld = true; }
                    inp.Next = cmd;
                    return;
                }
                // 2) best zone by remaining area per second (re-evaluated twice a second, sticky)
                retargetT -= dt;
                if (target == null || target.IsFinished || retargetT <= 0f)
                {
                    retargetT = 0.5f;
                    RenovationZone best = null; float bs = -1f;
                    foreach (var z in ms.Zones) { float s = Score(z); if (s > bs) { bs = s; best = z; } }
                    if (target == null || target.IsFinished || (best != null && best != target && bs > Score(target) * 1.3f)) { target = best; repathT = 0f; }
                }
                if (target == null) { inp.Next = cmd; return; }
                standPoint = StandFor(target, out aimPoint);
                float reach = target.IsFloor ? 2.4f : 0.6f;
                if (Drive(standPoint, ref cmd, dt, reach))
                {
                    Look(aimPoint);
                    if (!tools.ToolStolen) { cmd.primaryHeld = true; if (tools.IsPainting) PaintFrames++; }
                    // the aim is blocked by a prop: shuffle sideways
                    if (tools.AimedZone != target) { cmd.move = new Vector2(Mathf.Sin(Frames * 0.05f), 0f); }
                }
                inp.Next = cmd;
            }

            /// <summary>Walk the painter NavMesh to the point; true when there.</summary>
            bool Drive(Vector3 goal, ref PainterCommands cmd, float dt, float tol)
            {
                Vector3 me = pc.transform.position;
                Vector3 flat = goal - me; flat.y = 0f;
                if (flat.magnitude <= tol) { stuckT = 0f; lastPos = me; return true; }
                repathT -= dt;
                if (repathT <= 0f || corner >= path.corners.Length)
                {
                    repathT = 0.6f;
                    Vector3 from = me;
                    if (NavMesh.SamplePosition(me, out var h, 1.2f, filter)) from = h.position;
                    NavMesh.CalculatePath(from, goal, filter, path);
                    corner = 1;
                }
                Vector3 next = goal;
                if (path.status != NavMeshPathStatus.PathInvalid && path.corners.Length > 1)
                {
                    while (corner < path.corners.Length - 1 && Vector3.Distance(new Vector3(me.x, 0f, me.z), new Vector3(path.corners[corner].x, 0f, path.corners[corner].z)) < 0.35f) corner++;
                    next = path.corners[Mathf.Min(corner, path.corners.Length - 1)];
                }
                Vector3 d = next - me; d.y = 0f;
                if (d.sqrMagnitude > 0.0001f) pc.SetLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 8f);
                cmd.move = new Vector2(0f, 1f);
                cmd.sprint = flat.magnitude > 2.5f;
                // stuck handling: hop + sidestep, then a short hop along the path (counted in the report)
                if ((me - lastPos).magnitude < 0.6f * dt) stuckT += dt; else stuckT = Mathf.Max(0f, stuckT - dt * 2f);
                lastPos = me;
                if (sideT > 0f) { sideT -= dt; cmd.move = new Vector2(side, 0.4f); }
                else if (stuckT > 0.6f) { sideT = 0.35f; side = UnityEngine.Random.value < 0.5f ? -1f : 1f; cmd.jumpPressed = true; }
                if (stuckT > 2.5f)
                {
                    Teleports++;
                    stuckT = 0f;
                    Vector3 to = Vector3.MoveTowards(me, next, 0.8f);
                    pc.Teleport(new Vector3(to.x, me.y, to.z), pc.Yaw);
                    repathT = 0f;
                }
                return false;
            }
        }

        // ------------------------------------------------------------------ report
        static string Report(int perCell)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# D1 · Ignore-pests bot");
            sb.AppendLine();
            sb.AppendLine("Generated " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", Inv) + " · " + results.Count + " Quick Rounds (60 s) · " + perCell + " per map × difficulty · real-time " + ((Time.realtimeSinceStartup - startedAt) / 60f).ToString("0.0", Inv) + " min");
            sb.AppendLine();
            sb.AppendLine("The bot never stuns, grabs or dunks: it renovates the zone with the most remaining area per second (spot-fixes are automatically 2.2× faster), tapes chewed supplies and waits out a stolen roller. It walks a painter-sized NavMesh through the same input interface a player uses.");
            sb.AppendLine();
            sb.AppendLine("| Map | Difficulty | Shifts | Pass ≥75% | Median % | Min–max % | Raids / shift | Lost raids / shift | Roller thefts | Painting share | Unstick hops |");
            sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
            foreach (var g in results.GroupBy(r => r.map + "|" + r.diff))
            {
                var l = g.ToList();
                var pcts = l.Select(r => r.pct * 100f).ToList();
                float pass = 100f * l.Count(r => r.pass) / l.Count;
                sb.AppendLine("| " + l[0].map + " | " + l[0].diff + " | " + l.Count + " | **" + pass.ToString("0", Inv) + "%** | " + PlaytestTelemetry.Median(new List<float>(pcts)).ToString("0.0", Inv)
                    + " | " + pcts.Min().ToString("0", Inv) + "–" + pcts.Max().ToString("0", Inv) + " | " + l.Average(r => r.raids).ToString("0.0", Inv) + " | " + l.Average(r => r.lost).ToString("0.0", Inv)
                    + " | " + l.Sum(r => r.thefts) + " | " + (100f * l.Average(r => r.paintShare)).ToString("0", Inv) + "% | " + l.Sum(r => r.teleports) + " |");
            }
            sb.AppendLine();
            var chaotic = results.Where(r => r.diff == "Chaotic").ToList();
            if (chaotic.Count > 0)
            {
                float rate = 100f * chaotic.Count(r => r.pass) / chaotic.Count;
                sb.AppendLine("**Chaotic pass rate (both maps): " + rate.ToString("0", Inv) + "%** — " + (rate > 50f ? "point 3 CONFIRMED: ignoring the pests wins (> 50%)." : rate < 30f ? "below the C1 target (< 30%): ignoring the pests does not win." : "between 30% and 50%: ignoring the pests is a viable but unreliable strategy."));
            }
            return sb.ToString();
        }
    }
}
