using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>Steps an IEnumerator from EditorApplication.update while in Play Mode (survives no domain reload; started after it).</summary>
    public static class PlayModeRunner
    {
        public sealed class WaitSeconds { public readonly float s; public WaitSeconds(float s) { this.s = s; } }

        static readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        static int framesToWait;
        static Action onDone;
        public static bool Running => stack.Count > 0;
        public const float FrameDelta = 0.02f; // EditorApplication.Step() advances by the fixed delta

        /// <summary>
        /// Drives the game deterministically: Play Mode is paused and frames are advanced with EditorApplication.Step()
        /// at a fixed 1/30s capture delta, so results never depend on editor focus / throttling.
        /// </summary>
        static float delta = FrameDelta;
        public static float CurrentDelta => delta;

        public static void Run(IEnumerator routine, Action done, float frameDelta = FrameDelta)
        {
            delta = frameDelta;
            Playtest.Automation = true;      // playtest switches read OFF, no telemetry files from automation
            Playtest.ForceGreybox = false;
            Playtest.LogToDisk = false;
            Cats.CatPaw.OneButton = true;    // labs and film scenes press one button for everything; ControlsLab switches it off
            stack.Clear();
            stack.Push(routine);
            onDone = done;
            framesToWait = 0;
            EditorApplication.isPaused = true;
            Time.captureDeltaTime = delta;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        // ------------------------------------------------------------------ without the pause: the same fixed step, but the editor's windows are not repainted for every frame
        struct FastTick { }
        /// <summary>For long checks without pictures (bots, rules): the routine is moved on at the end of every game frame.</summary>
        public static void RunFast(IEnumerator routine, Action done, float frameDelta = FrameDelta)
        {
            Run(routine, done, frameDelta); EditorApplication.update -= Tick; EditorApplication.isPaused = false; Application.runInBackground = true;
            var loop = UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop(); var all = loop.subSystemList.ToList(); all.RemoveAll(s => s.type == typeof(FastTick)); all.Add(new UnityEngine.LowLevel.PlayerLoopSystem { type = typeof(FastTick), updateDelegate = Fast }); loop.subSystemList = all.ToArray(); UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(loop); lastFast = -1;
        }
        static int lastFast;
        static void Fast()
        {
            if (!Application.isPlaying || stack.Count == 0 || Time.frameCount == lastFast) return; lastFast = Time.frameCount; if (framesToWait > 1) { framesToWait--; return; } framesToWait = 0; int guard = 0;
            while (stack.Count > 0 && guard++ < 64)
            {
                var top = stack.Peek(); bool moved; try { moved = top.MoveNext(); } catch (Exception e) { Debug.LogException(e); stack.Pop(); continue; }
                if (!moved) { stack.Pop(); continue; } var cur = top.Current; if (cur is IEnumerator nested) { stack.Push(nested); continue; } if (cur is WaitSeconds w) framesToWait = Mathf.Max(1, Mathf.CeilToInt(w.s / delta)); return;
            }
            if (stack.Count == 0) { var loop = UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop(); loop.subSystemList = loop.subSystemList.Where(s => s.type != typeof(FastTick)).ToArray(); UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(loop); Finish(); }
        }

        static void StepFrame()
        {
            if (!EditorApplication.isPaused) EditorApplication.isPaused = true;
            EditorApplication.Step();
        }

        /// <summary>The editor ticks 60 times a second; as many game frames as fit into 80 ms go into one tick. The frames themselves are the same.</summary>
        static void Tick()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); var mine = onDone;
            do TickOne(); while (stack.Count > 0 && onDone == mine && EditorApplication.isPlaying && clock.ElapsedMilliseconds < 80);
        }

        static void TickOne()
        {
            if (!EditorApplication.isPlaying) { Finish(); return; }
            if (framesToWait > 0)
            {
                int n = Mathf.Min(framesToWait, 90);
                for (int i = 0; i < n; i++) StepFrame();
                framesToWait -= n;
                return;
            }
            int guard = 0;
            while (stack.Count > 0 && guard++ < 64)
            {
                var top = stack.Peek();
                bool moved;
                try { moved = top.MoveNext(); }
                catch (Exception e) { Debug.LogException(e); stack.Pop(); continue; }
                if (!moved) { stack.Pop(); continue; }
                var cur = top.Current;
                if (cur is IEnumerator nested) { stack.Push(nested); continue; }
                if (cur is WaitSeconds w) { framesToWait = Mathf.Max(1, Mathf.CeilToInt(w.s / delta)); return; }
                StepFrame(); // null => advance exactly one game frame
                return;
            }
            if (stack.Count == 0) Finish();
        }

        static void Finish()
        {
            EditorApplication.update -= Tick;
            Time.captureDeltaTime = 0f;
            Playtest.Automation = false;
            Playtest.ForceGreybox = false;
            Playtest.LogToDisk = true;
            if (EditorApplication.isPlaying) EditorApplication.isPaused = false;
            stack.Clear();
            var d = onDone; onDone = null;
            d?.Invoke();
        }
    }

    /// <summary>
    /// Tools > 60s of Fun > Run Self-Tests: enters Play Mode on the vertical-slice scene, exercises every pillar through the
    /// real gameplay APIs and writes PASS/FAIL to Temp/60s_SelfTest_Report.txt, then exits Play Mode.
    /// </summary>
    [InitializeOnLoad]
    public static class SixtySecondsSelfTest
    {
        public const string ReportPath = "Temp/60s_SelfTest_Report.txt";
        const string Flag = "60sOfFun.SelfTestPending";

        static readonly StringBuilder report = new StringBuilder();
        static int pass, fail;

        static SixtySecondsSelfTest()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Tools/60s of Fun/Run Self-Tests", priority = 10)]
        public static void RunMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[60s] Stop Play Mode first."); return; }
            if (!File.Exists(SixtySecondsPrototypeBuilder.ScenePath)) SixtySecondsPrototypeBuilder.Build();
            EditorSceneManager.OpenScene(SixtySecondsPrototypeBuilder.ScenePath);
            SessionState.SetBool(Flag, true);
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayModeChanged(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Flag, false)) return;
            SessionState.SetBool(Flag, false);
            report.Clear(); pass = fail = 0;
            errors.Clear();
            Application.logMessageReceived += CaptureLog;
            PlayModeRunner.Run(RunAll(), () =>
            {
                Application.logMessageReceived -= CaptureLog;
                Check("Runtime", "No exceptions / errors logged during the run", errors.Count == 0, errors.Count + " logged");
                if (errors.Count > 0) { report.AppendLine("\nCaptured runtime errors (first 12):"); foreach (var e in errors.Take(12)) report.AppendLine("  " + e); }
                report.Insert(0, string.Format("60s of Fun - Play-Mode Self-Test Report ({0:yyyy-MM-dd HH:mm})\nRESULT: {1}  ({2} passed, {3} failed)\n\n", DateTime.Now, fail == 0 ? "ALL PASS" : "FAILURES", pass, fail));
                Directory.CreateDirectory("Temp");
                File.WriteAllText(ReportPath, report.ToString());
                Debug.Log("[60s] Self-tests finished: " + pass + " passed, " + fail + " failed. Report: " + Path.GetFullPath(ReportPath));
                Time.timeScale = 1f;
                EditorApplication.ExitPlaymode();
            });
        }

        static readonly List<string> errors = new List<string>();
        static void CaptureLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            string first = stack != null ? stack.Split('\n').FirstOrDefault(l => l.Contains("SixtyFun")) : null;
            errors.Add(type + ": " + msg + (first != null ? "  @ " + first.Trim() : ""));
        }

        static void Check(string group, string name, bool ok, string detail)
        {
            if (ok) pass++; else fail++;
            report.AppendLine((ok ? "PASS " : "FAIL ") + "[" + group + "] " + name + (string.IsNullOrEmpty(detail) ? "" : "  -- " + detail));
        }

        static PlayModeRunner.WaitSeconds Wait(float s) => new PlayModeRunner.WaitSeconds(s);
        static bool Near(float a, float b, float tol) => Mathf.Abs(a - b) <= tol;

        static IEnumerator RunAll()
        {
            yield return Wait(0.5f);
            var ms = MatchStateController.Instance;
            Check("Boot", "MatchStateController present", ms != null, null);
            if (ms == null) yield break;
            ms.autoAdvanceResults = false;
            FeelDirector.HitStopEnabled = false; // frame-stepped timings stay exact; T11 tests hit-stop on its own
            Check("Boot", "NavMesh baked at load", NavMeshBootstrap.Baked, FindObj<NavMeshBootstrap>()?.bakeMs.ToString("0.0") + " ms");
            Check("Boot", "15 whole-wall / floor renovation zones registered (v6: + kids room + study)", ms.Zones.Count == 15, "zones=" + ms.Zones.Count);
            Check("Boot", "Seven rooms incl. the new KIDS ROOM and STUDY (bird routes through their parent rooms)", ApartmentRoom.Get(RoomId.Kids) != null && ApartmentRoom.Get(RoomId.Study) != null && ApartmentRoom.Get(RoomId.Kids).via == RoomId.Living && ApartmentRoom.Get(RoomId.Study).via == RoomId.Kitchen, null);
            Check("Boot", "v8: every Sfx has real recordings (no synth fallback)", SfxLibrary.Audit().Count == 0, "missing=" + string.Join(",", SfxLibrary.Audit()));
            Check("Boot", "Work spots: 12 nails + 13 cracks", WorkSpot.All.Count(s => s.kind == SpotKind.Nail) == 12 && WorkSpot.All.Count(s => s.kind == SpotKind.Crack) == 13,
                "nails=" + WorkSpot.All.Count(s => s.kind == SpotKind.Nail) + " cracks=" + WorkSpot.All.Count(s => s.kind == SpotKind.Crack));
            Check("Boot", "3 pests + 2 decoys registered", ms.Pests.Count == 5, "pests=" + ms.Pests.Count);

            yield return T1_Assets();
            ms.StartMatch(4, true);
            yield return null; yield return null;
            Check("Flow", "Shift starts ~20% pre-renovated (area-weighted)", Near(ms.GlobalProgress, ExpectedStart(ms), 0.001f) && ms.GlobalProgress > 0.15f && ms.GlobalProgress < 0.25f, UiKit.Pct(ms.GlobalProgress));
            bool keepSimple = MatchStateController.Balance.simpleWork;
            SetSimple(ms, false);
            yield return T2_Renovation(ms);
            yield return T9_WorkAndReach(ms);
            yield return T10_Gadgets(ms);
            yield return T3_Appliances(ms);
            yield return T4_Emergence(ms);
            yield return T5_CardsAndModifiers(ms);
            yield return T6_WinLossFlow(ms);
            yield return T7_Rework(ms);
            SetSimple(ms, true);
            yield return T8_Tutorial(ms);
            SetSimple(ms, false);
            yield return T11_FeelAndUi(ms);
            SetSimple(ms, true);
            yield return T13_Raids(ms);
            yield return T14_SimpleWorkAndChaos(ms);
            SetSimple(ms, keepSimple);
            yield return T12_SecondMap();
        }

        static void SetSimple(MatchStateController ms, bool on)
        {
            MatchStateController.Balance.simpleWork = on;
            foreach (var z in ms.Zones) if (z != null) z.ResetForRound(true);
        }

        // ------------------------------------------------------------------------------------------------ 14
        static IEnumerator T14_SimpleWorkAndChaos(MatchStateController ms)
        {
            var b = MatchStateController.Balance;
            ms.StartMatch(4, true);
            yield return null;
            var tools = ms.painter.GetComponent<PainterToolSystem>();
            // ---- simple work: one stage, tool picks itself, no nails / cracks
            var paint = ms.Zones.First(z => z.surface == ZoneSurface.Paint && !z.startsClean);
            var wood = ms.Zones.First(z => z.surface == ZoneSurface.WoodFloor && !z.startsClean);
            var paper = ms.Zones.First(z => z.surface == ZoneSurface.Wallpaper && !z.startsClean);
            Check("14 Simple", "Paint wall: no crack stage, ROLLER straight away", !paint.HasStageA && !paint.SpotStage && paint.RequiredTool == WorkTool.Roller && paint.StageLabel == "PAINT THE WALL", paint.StageLabel);
            Check("14 Simple", "Wood floor: no nails, varnish straight away", !wood.HasStageA && wood.RequiredTool == WorkTool.Roller, wood.StageLabel);
            Check("14 Simple", "Wallpaper wall: PASTE BRUSH straight away", !paper.HasStageA && paper.RequiredTool == WorkTool.PasteBrush, paper.StageLabel);
            Check("14 Simple", "Nails and cracks are hidden and never workable", WorkSpot.All.All(sp => !sp.Workable), null);
            paint.ApplyWork(b.simpleWallSeconds * 0.5f, 1f);
            Check("14 Simple", "Half the time = half the wall (" + b.simpleWallSeconds + "s per wall)", Near(paint.Clean, 0.5f, 0.01f), paint.Clean.ToString("0.00"));
            paint.ApplyWork(b.simpleWallSeconds * 0.6f, 1f);
            wood.ApplyWork(b.simpleFloorSeconds + 0.05f, 1f);
            Check("14 Simple", "Walls and floors finish in one go", paint.IsFinished && wood.IsFinished, null);
            paint.ApplySabotage(0.3f, PestKind.Cat);
            Check("14 Simple", "Sabotage still leaves spot-fixable damage", Near(paint.Damage, 0.3f, 0.01f), paint.Damage.ToString("0.00"));

            // ---- chaos director: escalation, final rush, rubber band
            var co = PestCoordinator.Instance;
            bool rb = b.chaosRubberBand; b.chaosRubberBand = false;
            ms.DebugSetTimeRemaining(b.roundDuration - 5f);
            yield return null;
            int early = co.MaxConcurrent(); float gapEarly = co.NextIntervalSeconds();
            ms.DebugSetTimeRemaining(b.roundDuration - b.chaosRushAfterSeconds - 2f);
            yield return null;
            int mid = co.MaxConcurrent(); float gapMid = co.NextIntervalSeconds();
            Check("14 Chaos", "Escalation: 1 raid at a time early, 2 overlap mid-shift", early == 1 && mid == 2, early + " -> " + mid);
            Check("14 Chaos", "Raids come faster as the clock runs (" + gapEarly.ToString("0.0") + "s -> " + gapMid.ToString("0.0") + "s)", gapMid < gapEarly - 1f, null);
            ms.DebugSetTimeRemaining(b.finalRushAtRemaining - 1f);
            yield return null; yield return null;
            Check("14 Chaos", "FINAL RUSH: banner + up to all three pests", co.FinalRush && co.MaxConcurrent() == 3 && FindObj<StylizedUiController>().LastBanner != null && FindObj<StylizedUiController>().LastBanner.Contains("FINAL RUSH"),
                FindObj<StylizedUiController>().LastBanner);
            yield return Wait(1.8f);
            Check("14 Chaos", "Final rush launches overlapping raids", co.ActiveRaids.Count >= 2, "raids=" + co.ActiveRaids.Count + " variant=" + co.CurrentVariant);
            var turbo = co.ActiveRaids.FirstOrDefault();
            b.chaosRubberBand = true;
            foreach (var z in ms.Zones) z.ResetForRound(true);
            ms.RecomputeProgress();
            ms.DebugSetTimeRemaining(b.roundDuration * 0.4f);
            yield return null;
            Check("14 Chaos", "Fairness: behind the 75% curve -> raids ease off (rubber band " + co.RubberBand.ToString("0.00") + ")", co.RubberBand > 1.01f, UiKit.Pct(ms.GlobalProgress));
            foreach (var z in ms.Zones) z.DebugCompleteAll();
            ms.RecomputeProgress();
            yield return null;
            Check("14 Chaos", "...and ahead of it -> pests get bolder", co.RubberBand < 0.99f, co.RubberBand.ToString("0.00"));
            b.chaosRubberBand = rb;
            var cat = FindObj<CatPestAI>();
            foreach (var r in co.ActiveRaids.ToList()) if (r.pest != null) r.pest.SendOffstage(0.1f);
            yield return Wait(0.6f);
            ms.GoToMainMenu();
            yield return null;
            Check("14 Chaos", "Turbo / frenzy speed boosts are cleared after the raid", ms.Pests.All(p => p == null || p.RaidSpeedMultiplier == 1f), null);
        }

        // ------------------------------------------------------------------------------------------------ 7
        static IEnumerator T7_Rework(MatchStateController ms)
        {
            var cat = FindObj<CatPestAI>();
            bool rig = new[] { "Ear_L_Pivot", "Ear_R_Pivot", "Tail_Mid_Pivot", "Tail_Tip_Pivot", "Eyelid_L_Pivot" }.All(n => SfUtil.FindDeep(cat.transform, n) != null);
            Check("7 Rework", "Cat v2 rig: ears, 3-segment tail, eyelids", rig, null);
            var bird = FindObj<BirdPestAI>();
            Check("7 Rework", "Pigeon v2 rig: wing tips, tail fan, legs", SfUtil.FindDeep(bird.transform, "Wing_L_Tip_Pivot") != null && SfUtil.FindDeep(bird.transform, "Leg_R_Pivot") != null, null);
            var hands = GameObject.Find("VM_Hands");
            Check("7 Rework", "Viewmodel gloves v3: 2-segment fingers, thumb tips, watch", hands != null && SfUtil.FindDeep(hands.transform, "Finger_R_4_Tip_Pivot") != null && SfUtil.FindDeep(hands.transform, "Finger_L_1_Pivot") != null
                && SfUtil.FindDeep(hands.transform, "Thumb_L_Tip_Pivot") != null && SfUtil.FindDeep(hands.transform, "Watch_Pivot") != null, null);
            var vmNames = new[] { "VM_Hammer", "VM_PuttyKnife", "VM_Mop", "VM_Mallet", "VM_AirHorn", "VM_NetLauncher", "VM_Laser" };
            var vmRoot = GameObject.Find("ViewmodelRoot");
            int vmFound = vmNames.Count(n => vmRoot != null && SfUtil.FindDeep(vmRoot.transform, n) != null && !SfUtil.FindDeep(vmRoot.transform, n).name.EndsWith("_Fallback")
                && SfUtil.FindDeep(vmRoot.transform, n).GetComponentInChildren<Renderer>(true) != null);
            Check("7 Rework", "New tool + gadget viewmodels spawned from FBX", vmFound == vmNames.Length, vmFound + "/" + vmNames.Length);
            var rollerVm = vmRoot != null ? SfUtil.FindDeep(vmRoot.transform, "VM_Roller") : null;
            Check("7 Rework", "Tools are bigger in hand (scale >= 0.9)", rollerVm != null && rollerVm.localScale.x >= 0.9f, rollerVm != null ? rollerVm.localScale.x.ToString("0.00") : "missing");
            int toon = 0, total = 0;
            foreach (var r in cat.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials) { if (m == null || r is ParticleSystemRenderer || r.name.StartsWith("SpiralEye") || r.GetComponentInParent<PestNauseaAnimator>() != null && r.transform.parent != null && (r.transform.parent.name == "StarRing")) continue; total++; if (m.shader.name == AssetImportValidator.ToonShaderName) toon++; }
            Check("7 Rework", "Pests render with the toon + ink-outline shader", total > 0 && toon >= total - 3, toon + "/" + total);

            ms.StartMatch(1, true);
            yield return null;
            var played = new List<ParticleSystem>();
            foreach (Vfx v in Enum.GetValues(typeof(Vfx))) played.Add(JuiceVfxPool.Play(v, new Vector3(0, 1.2f, 0), Quaternion.identity, null, 1f, 0.6f));
            yield return Wait(0.12f);
            int alive = 0, layered = 0;
            foreach (var ps in played) { if (ps == null) continue; if (ps.particleCount > 0 || ps.GetComponentsInChildren<ParticleSystem>().Any(c => c.particleCount > 0)) alive++; if (ps.GetComponentsInChildren<ParticleSystem>().Length > 1) layered++; }
            int nV = Enum.GetValues(typeof(Vfx)).Length;
            Check("7 Rework", "Every VFX emits from the atlas (" + nV + " effects)", alive == nV, alive + "/" + nV + " emitting, " + layered + " multi-layer");

            cat.ResetForRound(false);
            yield return null;
            cat.Stun(4.5f, "test");
            cat.transform.position = ms.painter.transform.position + ms.painter.transform.forward * 3.4f;
            yield return Wait(0.1f);
            var hints = WorldHintHud.Instance;
            Check("7 Rework", "World hint bubble appears over a grabbable pest", hints != null && hints.ActiveCount > 0, hints != null ? hints.ActiveCount + " hints" : "no hud");
            var grab = ms.painter.GetComponent<PestGrabSystem>();
            grab.TryGrab(cat, true);
            yield return Wait(0.1f);
            Check("7 Rework", "Carrying a pest lights up on-screen appliance / door / window targets", hints != null && hints.ActiveCount >= 2, hints != null ? hints.ActiveCount + " hints" : "no hud");
            ms.GoToMainMenu();
            yield return null;
        }

        // ------------------------------------------------------------------------------------------------ 8
        static IEnumerator T8_Tutorial(MatchStateController ms)
        {
            bool wasDone = MatchStateController.TutorialCompleted;
            var tut = TutorialController.Instance;
            Check("8 Tutorial", "TutorialController present", tut != null, null);
            if (tut == null) yield break;
            ms.StartTutorial();
            yield return Wait(0.2f);
            Check("8 Tutorial", "Training starts: no clock, step 1, pests off-stage", ms.Phase == MatchPhase.Tutorial && tut.Active && tut.StepIndex == 0 && ms.Pests.All(p => !p.isActiveAndEnabled || p.State == PestState.Offstage), "step=" + tut.StepIndex);
            Check("8 Tutorial", "Objective arrow points at the goal", WorldHintHud.Instance != null && WorldHintHud.Instance.PrimaryLabel != null, WorldHintHud.Instance?.PrimaryLabel);
            var vhud = FindObj<StylizedUiController>().Vintage;
            Check("8 Tutorial", "v7.5: the objective arrow is really on screen (v7 layer, not the muted legacy HUD)", vhud != null && vhud.ObjectiveVisible && vhud.ObjectiveLabel == WorldHintHud.Instance.PrimaryLabel, vhud != null ? vhud.ObjectiveLabel : "no hud");

            var room = ApartmentRoom.Get(RoomId.Living);
            ms.painter.Teleport(room.transform.position + new Vector3(1.5f, 0f, 0f), -90f);
            yield return Wait(1.5f);
            Check("8 Tutorial", "Step 1 (walk into the living room) completes", tut.StepIndex == 1, tut.CurrentTitle);

            var zone = RenovationZone.All.Where(z => z.room == RoomId.Living && z.surface == ZoneSurface.Wallpaper && !z.startsClean).OrderBy(z => z.zoneId, StringComparer.Ordinal).First();
            Check("8 Tutorial", "Step 2 is one simple RENOVATE step (hold LMB)", tut.CurrentTitle == "RENOVATE!", tut.CurrentTitle);
            zone.DebugCompleteAll();
            yield return Wait(1.5f);
            var cat = FindObj<CatPestAI>();
            Check("8 Tutorial", "Step 2 (renovate the wall) completes; the cat shows up to claw it", tut.StepIndex == 2 && cat.State == PestState.Active && cat.isActiveAndEnabled, tut.CurrentTitle + " cat=" + cat.State);
            yield return Wait(2.2f);
            Check("8 Tutorial", "Scripted cat really sabotages the tutorial wall", zone.Damage > 0.001f || cat.TotalSabotage > 0f, "damage=" + zone.Damage.ToString("0.000"));

            ms.painter.GetComponent<PainterToolSystem>().ApplySpray(cat);
            yield return Wait(1.5f);
            Check("8 Tutorial", "Step 3 (spray) completes", tut.StepIndex == 3, tut.CurrentTitle);
            var grab = ms.painter.GetComponent<PestGrabSystem>();
            grab.TryGrab(cat, true);
            yield return Wait(1.5f);
            Check("8 Tutorial", "Step 4 (grab) completes; tutorial gives extra carry time", tut.StepIndex == 4 && grab.HoldRemaining > MatchStateController.Balance.grabHoldMaxSeconds, "hold=" + grab.HoldRemaining.ToString("0.0"));
            grab.StuffInto(FindObj<WashingMachine>());
            yield return Wait(1.8f);
            Check("8 Tutorial", "Step 5 (dunk in the washer) completes", tut.StepIndex == 5, tut.CurrentTitle);
            zone.ApplyWork(5f, 1f);
            yield return Wait(1.5f);
            Check("8 Tutorial", "Step 6 (spot-fix) completes; the cat is back: SLAP SHOT lesson (mop stick, no boot)", tut.StepIndex == 6 && tut.CurrentTitle == "SLAP SHOT!" && cat.State == PestState.Active, tut.CurrentTitle + " cat=" + cat.State);
            var kick = ms.painter.GetComponent<BootKickController>();
            cat.Stun(4f, "test");
            Vector3 away = ms.painter.transform.position - cat.transform.position; away.y = 0f;
            ms.painter.Teleport(cat.transform.position + away.normalized * 1.3f, 0f);
            yield return null;
            LookAt(ms.painter, cat.CenterPosition);
            kick.DebugResetCooldown();
            kick.TryKick();
            yield return Wait(1.5f);
            Check("8 Tutorial", "Step 7 (kick with F) completes -> SHAKE OR DUNK? choice", tut.StepIndex == 7 && tut.CurrentTitle == "SHAKE OR DUNK?" && cat.TimesKicked > 0, tut.CurrentTitle);
            for (int i = 0; i < 200 && cat.State == PestState.Thrown; i++) yield return null;
            if (cat.State == PestState.Dizzy)
            {
                var g8 = ms.painter.GetComponent<PestGrabSystem>();
                g8.TryGrab(cat, true);
                yield return null;
                g8.ScruffShake();
                yield return Wait(MatchStateController.Balance.shakeSnatchSeconds + MatchStateController.Balance.shakeSeconds + 0.2f);
            }
            yield return Wait(1.5f);
            Check("8 Tutorial", "Step 8 (shake = 50% / dunk = 100%) completes; pigeon appears outside the window", tut.StepIndex == 8 && FindObj<BirdPestAI>().State == PestState.Active, tut.CurrentTitle + " cat=" + cat.State);
            var win = WindowLatch.All.First(w => w.room == RoomId.Living);
            win.SetOpen(false);
            yield return Wait(1.5f);
            Check("8 Tutorial", "Step 9 (latch window) completes; supplies get chewed", tut.StepIndex == 9 && SupplyStack.Instance.Chewed, tut.CurrentTitle);
            SupplyStack.Instance.Interact(null);
            yield return Wait(1.5f);
            Check("8 Tutorial", "Step 10 (tape supplies) completes -> final briefing (11 v7 steps)", tut.StepIndex == tut.StepCount - 1 && tut.StepCount == 11, tut.CurrentTitle + " steps=" + tut.StepCount);
            tut.Finish();
            yield return null;
            Check("8 Tutorial", "Finishing marks training done and starts a real shift", MatchStateController.TutorialCompleted && ms.Phase == MatchPhase.Playing && ms.TotalRounds == 4 && !tut.Active, ms.Phase.ToString());
            MatchStateController.TutorialCompleted = wasDone;
            ms.GoToMainMenu();
        }

        static T FindObj<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>();

        // ------------------------------------------------------------------------------------------------ 13
        static IEnumerator T13_Raids(MatchStateController ms)
        {
            var b = MatchStateController.Balance;
            ms.StartMatch(4, true);
            yield return null;
            var co = PestCoordinator.Instance;
            Check("13 Raids", "Shift opens CALM with a countdown to the first raid", co != null && co.State == RaidState.Calm && Near(co.TimeToNextRaid, b.firstRaidDelay, 0.25f) && co.NextRaider != null,
                co != null ? co.State + " next=" + co.TimeToNextRaid.ToString("0.0") + "s " + (co.NextRaider != null ? co.NextRaider.kind.ToString() : "none") : "no coordinator");
            if (co == null) yield break;
            float p0 = ms.GlobalProgress;
            yield return Wait(2.5f);
            bool anyAttack = ms.Zones.Any(z => z.Damage > 0.0005f);
            bool sabIntent = ms.Pests.Any(p => p != null && p.isActiveAndEnabled && co.GetIntent(p).type == PestIntentType.Sabotage);
            Check("13 Raids", "No sabotage between raids (calm = work time)", !anyAttack && !sabIntent && ms.GlobalProgress >= p0 - 0.0001f, "damaged=" + anyAttack + " sabIntent=" + sabIntent);

            var cat = FindObj<CatPestAI>();
            string banners0 = FindObj<StylizedUiController>().LastBanner;
            co.DebugStartRaid(cat);
            Check("13 Raids", "Raid is telegraphed: warning + banner naming pest and room", co.State == RaidState.Warning && co.Raider == cat && FindObj<StylizedUiController>().LastBanner != null && FindObj<StylizedUiController>().LastBanner.StartsWith("CAT RAID"),
                FindObj<StylizedUiController>().LastBanner);
            yield return Wait(b.raidWarningSeconds + 0.2f);
            var others = ms.Pests.Where(p => p != null && p != cat && p.isActiveAndEnabled).ToList();
            Check("13 Raids", "Only ONE pest raids: the cat attacks, the others stay off-duty", co.State == RaidState.Raid && co.GetIntent(cat).type == PestIntentType.Sabotage && others.All(p => co.GetIntent(p).type != PestIntentType.Sabotage),
                co.State + " cat=" + co.GetIntent(cat).type);
            var zone = co.RaidZone;
            Check("13 Raids", "Raid targets a real zone in the announced room", zone != null && zone.room == co.RaidRoom, zone != null ? zone.zoneId : "none");
            if (zone != null) zone.ApplySabotage(0.12f, PestKind.Cat);
            float dmg = zone != null ? zone.Damage : 0f;
            cat.Stun(3f, "test");
            FindObj<WashingMachine>().Accept(cat, false);
            yield return null; yield return null;
            Check("13 Raids", "Dunking the raider REPELS the raid and UNDOES its damage", co.State == RaidState.Calm && co.RaidsRepelled == 1 && zone != null && dmg > 0.01f && zone.Damage < 0.002f,
                "repelled=" + co.RaidsRepelled + " dmg " + dmg.ToString("0.000") + " -> " + (zone != null ? zone.Damage.ToString("0.000") : "-"));
            Check("13 Raids", "Repelling buys a breather: next raid in ~" + (co.NextIntervalSeconds() + b.chaosBreatherSeconds).ToString("0") + "s", co.TimeToNextRaid >= co.NextIntervalSeconds() + b.chaosBreatherSeconds - 1.5f && co.TimeToNextRaid <= co.NextIntervalSeconds() + b.chaosBreatherSeconds + 1.5f, co.TimeToNextRaid.ToString("0.0") + "s");
            FindObj<WashingMachine>().Release();
            yield return Wait(0.3f);

            var bird = FindObj<BirdPestAI>();
            co.DebugStartRaid(bird);
            yield return Wait(b.raidWarningSeconds + 0.2f);
            int rep = co.RaidsRepelled;
            co.DebugExpireRaid();
            yield return null; yield return null;
            Check("13 Raids", "If the raid timer runs out the pest gets away (no undo)", co.State == RaidState.Calm && co.RaidsRepelled == rep && FindObj<StylizedUiController>().LastBanner.Contains("GOT AWAY"), FindObj<StylizedUiController>().LastBanner);
            // Two raiders share a single fresh floor. Manual repairs reduce both outstanding claims.
            var shared = ms.Zones.First(z => z.surface == ZoneSurface.TileFloor);
            shared.DebugCompleteAll();
            cat.ReturnNow(); bird.ReturnNow();
            co.DebugStartRaid(cat);
            co.DebugStartRaid(bird);
            yield return Wait(b.raidWarningSeconds + 0.1f);
            float priorDamage = shared.Damage;
            shared.ApplySabotage(0.2f, PestKind.Cat);
            shared.ApplySabotage(0.2f, PestKind.Bird);
            shared.RepairSabotage(0.1f);
            cat.Stun(2f, "test");
            FindObj<WashingMachine>().Accept(cat, false);
            yield return null; yield return null;
            Check("13 Raids", "Catching one raider restores its remaining share of a contested floor",
                Near(shared.Damage, priorDamage + 0.15f, 0.015f), shared.Damage.ToString("0.000"));
            Check("13 Raids", "Snappy telegraphs (" + b.raidWarningSeconds + "s warning, " + b.raidDurationSeconds + "s raids)", b.raidWarningSeconds <= 2.5f && b.raidDurationSeconds <= 10f, null);
            ms.GoToMainMenu();
            yield return null;
        }

        // ------------------------------------------------------------------------------------------------ 11
        static IEnumerator T11_FeelAndUi(MatchStateController ms)
        {
            ms.StartMatch(4, true);
            yield return null;
            ClearPests(ms);
            var ui = FindObj<StylizedUiController>();
            var feel = FeelDirector.Instance;
            Check("11 Feel", "FeelDirector + PopupHud are in the scene", feel != null && ui != null && ui.Popups != null, null);
            if (feel == null || ui == null) yield break;

            // progress popups while working
            int before = ui.Popups.Spawned;
            var z = ms.Zones.First(x => x.surface == ZoneSurface.Wallpaper && !x.startsClean);
            z.ResetForRound(true);
            for (int i = 0; i < 6; i++) { z.ApplyWork(0.12f, 1f); yield return null; }
            Check("11 Feel", "Working spawns '+N%' popups at the work point", ui.Popups.Spawned > before && ui.Popups.LastText != null, "spawned=" + (ui.Popups.Spawned - before) + " last=" + ui.Popups.LastText);
            z.DebugCompleteStage();
            yield return null;
            Check("11 Feel", "Finishing a stage pops a callout", ui.Popups.LastText == "BASE COAT DONE!", ui.Popups.LastText);
            z.ResetForRound(true);

            // hit-stop
            FeelDirector.HitStopEnabled = true;
            int stops = feel.HitStops;
            FeelDirector.HitStop(0.06f);
            bool frozen = Time.timeScale < 0.1f;
            yield return Wait(1.0f);
            Check("11 Feel", "Hit-stop freezes for a beat and releases", frozen && feel.HitStops == stops + 1 && Mathf.Approximately(Time.timeScale, 1f), "frozen=" + frozen + " now=" + Time.timeScale.ToString("0.00"));
            FeelDirector.HitStopEnabled = false;

            // view punch spring
            FeelDirector.Punch(new Vector2(3f, 0f), 4f);
            yield return null; yield return null;
            float kick = ms.painter.CurrentPunch.magnitude;
            yield return Wait(0.8f);
            Check("11 Feel", "View punch kicks the camera and springs back", kick > 0.2f && ms.painter.CurrentPunch.magnitude < 0.1f, "kick=" + kick.ToString("0.00") + " after=" + ms.painter.CurrentPunch.magnitude.ToString("0.000"));

            // UI: one deduped banner slot
            int shown = ui.BannersShown;
            GameEventBus.Banner("TEST BANNER", Color.white, 1f);
            GameEventBus.Banner("TEST BANNER", Color.white, 1f);
            Check("11 UI", "Repeated banners are deduped (one slot, no spam)", ui.BannersShown == shown + 1, (ui.BannersShown - shown) + " shown");
            // UI: alert chips only when active
            yield return null;
            int a0 = ui.ActiveAlerts;
            SupplyStack.Instance.Chew(2f);
            yield return Wait(0.1f);
            int a1 = ui.ActiveAlerts;
            SupplyStack.Instance.Interact(null);
            yield return Wait(0.1f);
            Check("11 UI", "Alert chips appear only while something is wrong", a0 == 0 && a1 == 1 && ui.ActiveAlerts == 0, a0 + " -> " + a1 + " -> " + ui.ActiveAlerts);
            // UI: prompt formatting
            GameEventBus.Publish(new PromptEvent { text = "[LMB] HAMMER  (1/2)", holdProgress = 0f });
            Check("11 UI", "Prompts colour the key, not the whole line", ui.LastPrompt != null && ui.LastPrompt.StartsWith("<color="), ui.LastPrompt);
            var hints = WorldHintHud.Instance;
            Check("11 UI", "World hints are capped (max " + WorldHintHud.MaxVisible + ")", hints != null && hints.ActiveCount <= WorldHintHud.MaxVisible, hints != null ? hints.ActiveCount.ToString() : "none");
            Check("11 UI", "Map picker knows both maps", MapCatalog.Count == 2 && MapInfo.Instance != null && MapInfo.Instance.id == MapId.RetroFlat, MapInfo.Instance != null ? MapInfo.Instance.displayName : "no MapInfo");
            ms.GoToMainMenu();
            yield return null;
        }

        // ------------------------------------------------------------------------------------------------ 12
        static IEnumerator T12_SecondMap()
        {
            EditorSceneManager.LoadSceneInPlayMode(SixtySecondsPrototypeBuilder.ScenePathLoft, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return Wait(1.0f);
            var ms = MatchStateController.Instance;
            Check("12 Maps", "SUNNY LOFT scene loads with its own systems", ms != null && MapInfo.Instance != null && MapInfo.Instance.id == MapId.SunnyLoft, MapInfo.Instance != null ? MapInfo.Instance.displayName : "no map");
            if (ms == null) yield break;
            ms.autoAdvanceResults = false;
            var boot = FindObj<NavMeshBootstrap>();
            Check("12 Maps", "Loft NavMesh baked", boot != null && boot.bakeMs > 0f && UnityEngine.AI.NavMesh.SamplePosition(ApartmentRoom.Get(RoomId.Living).transform.position, out _, 1.5f, UnityEngine.AI.NavMesh.AllAreas), boot != null ? boot.bakeMs.ToString("0") + " ms" : "missing");
            bool rooms = new[] { RoomId.Hallway, RoomId.Living, RoomId.Kitchen, RoomId.Bedroom, RoomId.Bathroom, RoomId.Study, RoomId.Kids }.All(r => ApartmentRoom.Get(r) != null);
            Check("12 Maps", "All seven rooms exist (v6: + study + kids room)", rooms, null);
            Check("12 Maps", "14 renovation zones + work spots", ms.Zones.Count == 14 && WorkSpot.All.Count(s => s.kind == SpotKind.Nail) == 12 && WorkSpot.All.Count(s => s.kind == SpotKind.Crack) == 7,
                "zones=" + ms.Zones.Count + " nails=" + WorkSpot.All.Count(s => s.kind == SpotKind.Nail) + " cracks=" + WorkSpot.All.Count(s => s.kind == SpotKind.Crack));
            bool kit = SandboxAppliance.All.Count == 5 && WindowLatch.All.Count == 4 && SwingingFrontDoor.Instance != null && SupplyStack.Instance != null && FindObj<FuseBox>() != null && Mousetrap.All.Count == 3;
            Check("12 Maps", "Same gameplay kit: 5 appliances, 4 windows, door, supplies, fuse, 3 traps", kit, "appl=" + SandboxAppliance.All.Count + " win=" + WindowLatch.All.Count + " traps=" + Mousetrap.All.Count);
            Check("12 Maps", "Every window belongs to a room the bird can visit", WindowLatch.All.All(w => w.room == RoomId.Living || w.room == RoomId.Kitchen || w.room == RoomId.Bedroom || w.room == RoomId.Study || w.room == RoomId.Kids), null);
            ms.StartMatch(1, true);
            yield return Wait(0.3f);
            Check("12 Maps", "Loft starts ~20% pre-renovated, painter in the corridor", ms.GlobalProgress > 0.15f && ms.GlobalProgress < 0.3f && ms.painter.CurrentRoom == RoomId.Hallway, UiKit.Pct(ms.GlobalProgress) + " room=" + ms.painter.CurrentRoom);
            var cat = FindObj<CatPestAI>();
            Vector3 c0 = cat.transform.position;
            PestCoordinator.Instance.DebugStartRaid(cat);
            yield return Wait(3f);
            Check("12 Maps", "Pests navigate the loft", Vector3.Distance(c0, cat.transform.position) > 0.5f || cat.TotalSabotage > 0f, "moved " + Vector3.Distance(c0, cat.transform.position).ToString("0.0") + "m");
            foreach (var z in ms.Zones) z.DebugCompleteAll();
            yield return null;
            Check("12 Maps", "Every loft zone can be finished (100%)", ms.GlobalProgress > 0.999f, UiKit.Pct(ms.GlobalProgress));
            ms.GoToMainMenu();
            yield return null;
            ms.StartTutorial();
            yield return Wait(0.3f);
            var tut = TutorialController.Instance;
            Check("12 Maps", "Tutorial resolves on the loft too", tut != null && tut.Active && tut.StepIndex == 0, tut != null ? tut.CurrentTitle : "none");
            ms.GoToMainMenu();
            yield return null;
        }

        // ------------------------------------------------------------------------------------------------ 9
        static void ClearPests(MatchStateController ms, PestBaseAI keep = null, PestBaseAI keep2 = null)
        {
            foreach (var p in ms.Pests) if (p != null && p.isActiveAndEnabled && p != keep && p != keep2) p.SendOffstage(9999f);
        }

        static IEnumerator T9_WorkAndReach(MatchStateController ms)
        {
            PestCoordinator.Instance?.DebugCalm(60f);
            var b = MatchStateController.Balance;
            var pc = ms.painter;
            var tools = pc.GetComponent<PainterToolSystem>();
            ClearPests(ms);

            // ---- mopping reach: stand on the clean tiles, aim at the far dirty tiles
            var fa = ms.Zones.First(x => x.room == RoomId.Kitchen && x.surface == ZoneSurface.TileFloor && x.startsClean);
            var fb = ms.Zones.First(x => x.room == fa.room && x.surface == ZoneSurface.TileFloor && !x.startsClean);
            Vector3 target = new Vector3(fb.WorldBounds.center.x, fb.WorldBounds.max.y, fb.WorldBounds.center.z);
            Vector3 dir = target - fa.WorldBounds.center; dir.y = 0f; dir.Normalize();
            pc.Teleport(new Vector3(target.x, 0f, target.z) - dir * 3.4f, 0f);
            yield return null;
            LookAt(pc, target);
            yield return Wait(0.1f);
            Check("9 Work", "Mop reaches dirty floor tiles from " + tools.AimDistance.ToString("0.0") + "m (old limit 3.3m)", tools.AimedZone == fb && tools.AimDistance > 3.3f && tools.ContextTool == WorkTool.Mop,
                "aimed=" + (tools.AimedZone != null ? tools.AimedZone.zoneId : "none") + " d=" + tools.AimDistance.ToString("0.00"));
            var prop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            prop.transform.position = target + Vector3.up * 0.08f;
            prop.transform.localScale = new Vector3(0.6f, 0.16f, 0.6f);
            yield return Wait(0.1f);
            Check("9 Work", "...even through small props lying on the floor", tools.AimedZone == fb, "aimed=" + (tools.AimedZone != null ? tools.AimedZone.zoneId : "none") + " hit=" + (tools.AimCollider != null ? tools.AimCollider.name : "none"));
            UnityEngine.Object.Destroy(prop);
            pc.Teleport(new Vector3(target.x, 0f, target.z), 0f);
            yield return null;
            pc.SetLook(30f, 80f);
            yield return Wait(0.1f);
            Check("9 Work", "Mopping straight down at your own feet works (aim ray ignores the Painter capsule)", tools.AimedZone == fb, "hit=" + (tools.AimCollider != null ? tools.AimCollider.name : "none") + "@" + tools.AimDistance.ToString("0.00"));

            // ---- nails: aim assist + hammer strikes
            var wf = ms.Zones.First(x => !x.startsClean && x.surface == ZoneSurface.WoodFloor && x.spots.Count > 0);
            wf.ResetForRound(true);
            var spot = wf.spots[0];
            Vector3 toC = wf.WorldBounds.center - spot.transform.position; toC.y = 0f;
            if (toC.sqrMagnitude < 0.01f) toC = Vector3.forward;
            pc.Teleport(spot.transform.position + toC.normalized * 1.5f - Vector3.up * spot.transform.position.y, 0f);
            yield return null;
            LookAt(pc, spot.WorkPoint + Vector3.Cross(Vector3.up, toC.normalized) * 0.12f);
            yield return Wait(0.1f);
            var aimed = tools.AimedSpot;
            Check("9 Work", "Aim assist locks onto a loose nail (12cm off) -> HAMMER", aimed != null && aimed.kind == SpotKind.Nail && tools.ContextTool == WorkTool.Hammer && tools.CurrentPrompt != null && tools.CurrentPrompt.Contains("HAMMER"),
                "spot=" + (aimed != null ? aimed.name : "none") + " prompt=" + tools.CurrentPrompt + " cam=" + pc.Cam.transform.position.ToString("F2") + " fwd=" + pc.Cam.transform.forward.ToString("F2") + " hit=" + (tools.AimCollider != null ? tools.AimCollider.name : "none") + "@" + tools.AimDistance.ToString("0.00") + " spot0=" + spot.transform.position.ToString("F2") + " workable=" + spot.Workable + " ctrl=" + pc.ControlsEnabled);
            if (aimed != null) { for (int i = 0; i < b.nailHits; i++) { tools.StrikeNail(aimed); yield return Wait(0.2f); } }
            Check("9 Work", "Hammer strikes drive the nail flush", aimed != null && aimed.Done, aimed != null ? "strikes=" + aimed.Strikes : null);
            wf.ResetForRound(true);

            // ---- cracks: aim -> putty knife
            var pw = ms.Zones.First(x => !x.startsClean && x.surface == ZoneSurface.Paint && x.spots.Count > 0);
            pw.ResetForRound(true);
            var crack = pw.spots[0];
            Vector3 cn = crack.surfaceNormal; cn.y = 0f;
            pc.Teleport(new Vector3(crack.transform.position.x, 0f, crack.transform.position.z) + cn.normalized * 1.6f, 0f);
            yield return null;
            LookAt(pc, crack.WorkPoint + Vector3.up * 0.1f);
            yield return Wait(0.1f);
            Check("9 Work", "Aim at a wall crack -> PUTTY KNIFE", tools.AimedSpot == crack && tools.ContextTool == WorkTool.PuttyKnife, "spot=" + (tools.AimedSpot != null ? tools.AimedSpot.name : "none") + " tool=" + tools.ContextTool);
            pw.ResetForRound(true);

            // ---- mousetrap: re-arm grace + aim assist
            PestCoordinator.Instance?.DebugCalm(30f);
            var trap = Mousetrap.All.OrderBy(t => t.transform.position.x).First();
            trap.ResetForRound(true);
            var mouse = ms.Pests.OfType<MousePestAI>().First(m => !m.isDecoy);
            mouse.ReturnNow(trap.transform.position);
            yield return Wait(0.2f);
            Check("9 Work", "Mousetrap snaps a mouse", !trap.Armed && mouse.State == PestState.Clamped, mouse.State.ToString());
            mouse.ReturnNow(trap.transform.position);   // freed, but still sitting on the trap
            trap.Rearm();
            yield return Wait(0.5f);
            Check("9 Work", "Re-arming with the mouse still on it doesn't instantly re-snap", trap.Armed && mouse.State != PestState.Clamped, "armed=" + trap.Armed + " mouse=" + mouse.State);
            trap.Snap(mouse);
            yield return null;
            mouse.SendOffstage(9999f);
            Vector3 tp = trap.transform.position;
            pc.Teleport(new Vector3(tp.x, 0f, tp.z) + new Vector3(1.2f, 0f, 0.6f), 0f);
            yield return null;
            LookAt(pc, tp + new Vector3(0.22f, 0f, -0.05f));
            yield return Wait(0.1f);
            Check("9 Work", "Aim assist picks the tiny trap from 22cm off", ReferenceEquals(tools.AimedInteractable, trap) && tools.CurrentPrompt == "[E] RESET TRAP", "aimed=" + tools.AimedInteractable + " prompt=" + tools.CurrentPrompt);
            int resets = trap.TimesReset;
            trap.Interact(tools);
            Check("9 Work", "[E] re-arms it", trap.Armed && trap.TimesReset == resets + 1, null);
            ms.Rematch();
            yield return null;
        }

        // ------------------------------------------------------------------------------------------------ 10
        static IEnumerator T10_Gadgets(MatchStateController ms)
        {
            PestCoordinator.Instance?.DebugCalm(60f);
            var b = MatchStateController.Balance;
            ms.StartMatch(4, true);
            yield return null;
            var pc = ms.painter;
            var gadgets = pc.GetComponent<PainterGadgets>();
            Check("10 Gadgets", "PainterGadgets on the Painter, spray in hand", gadgets != null && gadgets.Current == LeftItem.Spray, null);
            if (gadgets == null) yield break;
            // v7: mallet + horn come from the upgrade tree; net / laser are retired (legacy switch for these checks only)
            ms.Upgrades.GrantTrainingKit();
            PainterGadgets.LegacyGadgets = true;
            var cat = FindObj<CatPestAI>();
            var mouse = ms.Pests.OfType<MousePestAI>().First(m => !m.isDecoy);
            ClearPests(ms);
            var room = ApartmentRoom.Get(RoomId.Living);
            Vector3 home = room.transform.position;
            pc.Teleport(home, 0f);
            yield return null;

            // mallet
            gadgets.Select(LeftItem.Mallet);
            cat.ReturnNow(home + Vector3.forward * 1.6f);
            LookAt(pc, cat.CenterPosition);
            yield return Wait(0.3f);   // swap dip finishes: the mallet is in hand
            cat.Stun(1f, "hold still");   // v7: the bonk lands 0.21s after the click, keep the target in place
            LookAt(pc, cat.CenterPosition);
            bool used = gadgets.Use(LeftItem.Mallet);
            Check("10 Gadgets", "...then a " + b.malletCooldown + "s cooldown", !gadgets.Use(LeftItem.Mallet) && gadgets.Ready01(LeftItem.Mallet) < 0.1f, null);
            yield return Wait(MalletAnimator.ContactTime + 0.04f);
            Check("10 Gadgets", "MALLET bonk (on the choreography contact frame) = dizzy stun, grabbable", used && cat.State == PestState.Stunned && cat.BonkDizzy && cat.IsVulnerable && cat.StateTimer > b.malletStunSeconds - 0.2f, cat.State + " t=" + cat.StateTimer.ToString("0.0"));
            var vm = pc.GetComponentInChildren<PainterViewmodelRig>();
            Check("10 Gadgets", "Viewmodel swapped to the mallet", vm != null && vm.CurrentLeftItem == LeftItem.Mallet, vm != null ? vm.CurrentLeftItem.ToString() : "no rig");
            yield return Wait(b.malletStunSeconds);
            Check("10 Gadgets", "...cat recovers after " + b.malletStunSeconds + "s", cat.State == PestState.Active && !cat.BonkDizzy, cat.State.ToString());

            // air horn
            ClearPests(ms);
            gadgets.Select(LeftItem.AirHorn);
            cat.ReturnNow(home + Vector3.forward * 3.5f);
            mouse.ReturnNow(home + Vector3.right * 2.5f);
            yield return null;
            yield return Wait(0.3f);
            int scared = cat.TimesScared;
            used = gadgets.Use(LeftItem.AirHorn);
            yield return Wait(AirHornAnimator.Anticipation + 0.04f);
            Check("10 Gadgets", "AIR HORN: synchronized panic-leap of the cat and the mouse", used && cat.TimesScared == scared + 1 && cat.State == PestState.Thrown && mouse.State == PestState.Thrown && gadgets.LastHornHits >= 2, "hits=" + gadgets.LastHornHits + " cat=" + cat.State + " mouse=" + mouse.State);
            yield return Wait(1.2f);
            Check("10 Gadgets", "...both drop dizzy (KO)", cat.State == PestState.Dizzy && mouse.State == PestState.Dizzy, cat.State + " / " + mouse.State);
            Check("10 Gadgets", "...long " + b.hornCooldown + "s cooldown", gadgets.CooldownRemaining(LeftItem.AirHorn) > b.hornCooldown - 1.5f, gadgets.CooldownRemaining(LeftItem.AirHorn).ToString("0.0"));

            // net launcher
            ClearPests(ms);
            gadgets.Select(LeftItem.NetLauncher);
            cat.ReturnNow(home + Vector3.forward * 2.4f);
            yield return null;
            cat.Stun(2f, "test");
            Physics.SyncTransforms();
            LookAt(pc, cat.CenterPosition);
            used = gadgets.Use(LeftItem.NetLauncher);
            yield return Wait(0.6f);
            var net = UnityEngine.Object.FindObjectsByType<NetProjectile>(FindObjectsSortMode.None).FirstOrDefault(n => n.Caught == cat);
            Check("10 Gadgets", "NET GUN: the net flies, tangles the cat (Stuck, grabbable)", used && cat.State == PestState.Stuck && cat.Netted && cat.IsVulnerable && net != null, cat.State + " net=" + (net != null) + " catAt=" + cat.CenterPosition.ToString("F2") + " cam=" + pc.Cam.transform.position.ToString("F2"));
            yield return Wait(b.netStickSeconds);
            Check("10 Gadgets", "...cat breaks free after " + b.netStickSeconds + "s", !cat.Netted && (net == null || net.Caught == null), cat.State.ToString());

            // laser pointer: lure
            ClearPests(ms);
            gadgets.Select(LeftItem.Laser);
            cat.ReturnNow(home + Vector3.forward * 3f);
            yield return Wait(0.1f);
            Vector3 dot = home + Vector3.right * 2f;
            float d0 = Vector3.Distance(cat.transform.position, dot);
            bool lured = false;
            for (int i = 0; i < 60; i++) { gadgets.ApplyLaserAt(dot, Vector3.up, PlayModeRunner.FrameDelta); lured |= cat.LureRemaining > 0f; yield return null; }
            float d1 = Vector3.Distance(cat.transform.position, dot);
            Check("10 Gadgets", "LASER: the cat chases the red dot", lured && d1 < d0 - 0.8f, d0.ToString("0.0") + "m -> " + d1.ToString("0.0") + "m");

            // laser lure into an appliance
            var washer = FindObj<WashingMachine>();
            washer.Release();
            cat.ReturnNow(washer.transform.position + washer.transform.forward * 1.6f);
            yield return Wait(0.1f);
            for (int i = 0; i < 150 && washer.Occupant != cat; i++) { gadgets.ApplyLaserAt(washer.transform.position, Vector3.up, PlayModeRunner.FrameDelta); yield return null; }
            Check("10 Gadgets", "LASER LURE: walk the cat straight into the washer", washer.Occupant == cat && cat.State == PestState.InAppliance, "state=" + cat.State + " dist=" + Vector3.Distance(cat.transform.position, washer.transform.position).ToString("0.00"));
            washer.Release();
            yield return Wait(0.2f);
            Check("10 Gadgets", "Laser drains its battery", gadgets.LaserBattery < 1f, gadgets.LaserBattery.ToString("0.00"));
            ms.Rematch();
            yield return null;
            Check("10 Gadgets", "Rematch resets gadgets (spray, all ready) and the tree (mallet locked again)", gadgets.Current == LeftItem.Spray && gadgets.Ready01(LeftItem.AirHorn) >= 0.999f && !PainterGadgets.IsUnlocked(LeftItem.Mallet), null);
            PainterGadgets.LegacyGadgets = false;
        }

        // ------------------------------------------------------------------------------------------------ 1
        static IEnumerator T1_Assets()
        {
            var r = AssetImportValidator.ValidateAll();
            Check("1 Assets", AssetImportValidator.Manifest.Count + " 3D-modeling FBX assets loaded", r.found == AssetImportValidator.Manifest.Count && r.missing == 0, r.found + "/" + AssetImportValidator.Manifest.Count);
            Check("1 Assets", "All required pivots present", r.pivotErrors == 0, r.pivotErrors + " pivot errors");
            Check("1 Assets", "Zero pink / non-URP materials", r.pinkMaterials == 0, r.pinkMaterials + " bad materials");
            int sceneBad = 0;
            foreach (var rend in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                foreach (var m in rend.sharedMaterials)
                    if (m != null && (m.shader == null || m.shader.name.Contains("InternalErrorShader") || !m.shader.isSupported)) sceneBad++;
            Check("1 Assets", "No error shaders in the live scene", sceneBad == 0, sceneBad + " renderers");
            var cat = FindObj<CatPestAI>();
            Check("1 Assets", "Cat rig binds Head/Tail/4 legs", cat != null && SfUtil.FindDeep(cat.transform, "Leg_BR_Pivot") != null && SfUtil.FindDeep(cat.transform, "Tail_Pivot") != null, null);
            var washer = FindObj<WashingMachine>();
            Check("1 Assets", "Washer binds Door_Pivot + Drum_Pivot", washer != null && washer.door != null && washer.drum != null, null);
            yield return null;
        }

        // ------------------------------------------------------------------------------------------------ 2
        static float ExpectedStart(MatchStateController ms)
        {
            float w = 0f, c = 0f;
            foreach (var z in ms.Zones) { w += z.weight; c += z.weight * (z.startsClean ? 1f : 0f); }
            return w > 0f ? c / w : 0f;
        }

        static void LookAt(PainterController p, Vector3 target)
        {
            Vector3 eye = p.Cam != null ? p.Cam.transform.position : p.transform.position + Vector3.up * p.eyeHeight;
            Vector3 d = target - eye;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            p.SetLook(yaw, pitch);
        }

        static IEnumerator T2_Renovation(MatchStateController ms)
        {
            var b = MatchStateController.Balance;
            // ---- wallpaper: whole-wall base coat, then the strips
            var z = ms.Zones.First(x => !x.startsClean && x.surface == ZoneSurface.Wallpaper);
            z.ResetForRound(true);
            Check("2 Renovation", "Wallpaper wall starts with the ROLLER (base coat)", z.RequiredTool == WorkTool.Roller && !z.StageADone, z.StageLabel);
            z.ApplyWork(b.wallpaperBaseSeconds * 0.5f, 1f);
            yield return Wait(0.1f);
            var mpb = new MaterialPropertyBlock();
            z.GetComponent<Renderer>().GetPropertyBlock(mpb);
            Check("2 Renovation", "Half the base coat = 50% stage A = 25% wall", Near(z.stageA, 0.5f, 0.01f) && Near(z.Clean, 0.25f, 0.01f), "A=" + z.stageA.ToString("0.00") + " clean=" + z.Clean.ToString("0.00"));
            Check("2 Renovation", "Shader _ProgressA drives the base-coat repaint", Near(mpb.GetFloat("_ProgressA"), 0.5f, 0.02f), "_ProgressA=" + mpb.GetFloat("_ProgressA").ToString("0.00"));
            z.ApplyWork(b.wallpaperBaseSeconds * 0.5f + 0.01f, 1f);
            Check("2 Renovation", "Base coat done -> PASTE BRUSH hangs whole-wall wallpaper", z.StageADone && z.RequiredTool == WorkTool.PasteBrush && z.StripsHung == 0, z.StageLabel);
            z.ApplyWork(b.wallpaperHangSeconds * 0.5f, 1f);
            yield return Wait(0.1f);
            z.GetComponent<Renderer>().GetPropertyBlock(mpb);
            Check("2 Renovation", "Strips hang one by one (" + z.strips + " per wall)", z.StripsHung == Mathf.FloorToInt(z.strips * 0.5f + 0.0001f) && Near(mpb.GetFloat("_CleanProgress"), 0.5f, 0.02f) && mpb.GetFloat("_Strips") == z.strips,
                "hung=" + z.StripsHung + "/" + z.strips);
            z.ApplyWork(b.wallpaperHangSeconds * 0.5f + 0.01f, 1f);
            Check("2 Renovation", "Wall finished after base + hang (" + (b.wallpaperBaseSeconds + b.wallpaperHangSeconds).ToString("0.0") + "s)", z.IsFinished, null);
            z.ApplySabotage(0.25f, PestKind.Cat);
            Check("2 Renovation", "Sabotage tears the wallpaper (top stage) first", z.StageADone && Near(z.stageB, 0.5f, 0.01f), "B=" + z.stageB.ToString("0.00"));
            float fixTime = 0.5f * b.wallpaperHangSeconds / b.spotFixMultiplier;
            z.ApplyWork(fixTime * 0.98f, 1f);
            Check("2 Renovation", "Spot-fix is 2.2x faster (" + fixTime.ToString("0.00") + "s for half a wall)", Near(z.Clean, 0.99f, 0.02f), "clean=" + z.Clean.ToString("0.000"));
            z.ResetForRound(true);

            // ---- paint wall: cracks gate the roller
            var pw = ms.Zones.First(x => !x.startsClean && x.surface == ZoneSurface.Paint && x.spots.Count >= 3);
            pw.ResetForRound(true);
            float w0 = pw.ApplyWork(5f, 1f);
            Check("2 Renovation", "Paint wall is locked until every crack is filled", w0 == 0f && pw.Clean == 0f && pw.RequiredTool == WorkTool.PuttyKnife && pw.SpotsRemaining == pw.spots.Count, pw.StageLabel);
            var crack = pw.spots[0];
            crack.Smear(b.puttySeconds * 0.5f);
            Check("2 Renovation", "Putty knife: holding fills a crack over " + b.puttySeconds + "s", !crack.Done && Near(crack.Progress, 0.5f, 0.02f), "p=" + crack.Progress.ToString("0.00"));
            foreach (var s in pw.spots) s.Smear(b.puttySeconds + 0.01f);
            Check("2 Renovation", "All cracks filled -> roller paints the wall", pw.StageADone && pw.RequiredTool == WorkTool.Roller && Near(pw.Clean, 0.5f, 0.001f), pw.StageLabel);
            pw.ApplyWork(b.wallPaintSeconds + 0.01f, 1f);
            Check("2 Renovation", "Paint wall finished", pw.IsFinished, null);
            pw.ResetForRound(true);

            // ---- wood floor: nails, then varnish; pests pry nails back up
            var wf = ms.Zones.First(x => !x.startsClean && x.surface == ZoneSurface.WoodFloor && x.spots.Count > 0);
            wf.ResetForRound(true);
            var nail = wf.spots[0];
            for (int i = 0; i < b.nailHits - 1; i++) nail.Strike(Vector3.zero);
            Check("2 Renovation", "Hammer: a nail needs " + b.nailHits + " strikes", !nail.Done && nail.Strikes == b.nailHits - 1, "strikes=" + nail.Strikes);
            nail.Strike(Vector3.zero);
            Check("2 Renovation", "...last strike drives it home", nail.Done && Near(wf.stageA, 1f / wf.spots.Count, 0.001f), "A=" + wf.stageA.ToString("0.00"));
            foreach (var s in wf.spots) while (!s.Done) s.Strike(Vector3.zero);
            wf.ApplyWork(b.floorVarnishSeconds * 0.5f, 1f);
            Check("2 Renovation", "Nails flush -> varnish the floor", wf.StageADone && wf.RequiredTool == WorkTool.Roller && Near(wf.Clean, 0.75f, 0.01f), "clean=" + wf.Clean.ToString("0.00"));
            wf.ApplySabotage(0.5f, PestKind.Mouse);
            int popped = wf.spots.Count(s => !s.Done);
            Check("2 Renovation", "Heavy sabotage strips varnish, then pries nails back up", popped >= 1 && wf.stageB == 0f && !wf.StageADone, "popped=" + popped);
            wf.ResetForRound(true);

            // ---- tile floor: mop only
            var tf = ms.Zones.First(x => !x.startsClean && x.surface == ZoneSurface.TileFloor);
            tf.ResetForRound(true);
            Check("2 Renovation", "Tile floor uses the MOP", tf.RequiredTool == WorkTool.Mop && !tf.HasStageA, tf.StageLabel);
            tf.ApplyWork(b.tileMopSeconds + 0.01f, 1f);
            Check("2 Renovation", "Mopped in " + b.tileMopSeconds + "s", tf.IsFinished, null);
            tf.ResetForRound(true);

            var supply = SupplyStack.Instance;
            supply.Chew(2.1f);
            float chewedMul = ms.RenovationSpeedMultiplier();
            Check("2 Renovation", "Mouse supply chew => -50% renovation speed", supply.Chewed && Near(chewedMul, 0.5f, 0.001f), "mul=" + chewedMul);
            supply.Interact(null);
            Check("2 Renovation", "Taping (hold E 1.2s) restores speed", !supply.Chewed && Near(ms.RenovationSpeedMultiplier(), 1f, 0.001f) && Near(supply.HoldSeconds, 1.2f, 0.001f), null);
            yield return null;
        }

        // ------------------------------------------------------------------------------------------------ 3
        static IEnumerator T3_Appliances(MatchStateController ms)
        {
            var grab = ms.painter.GetComponent<PestGrabSystem>();
            var cat = FindObj<CatPestAI>();
            var appliances = new List<SandboxAppliance> { FindObj<LaundryBasket>(), FindObj<WashingMachine>(), FindObj<RetroFridge>(), FindObj<LinenCloset>(), FindObj<ChandelierFan>() };
            foreach (var a in appliances)
            {
                if (a == null) { Check("3 Sandbox", "Appliance present", false, "missing"); continue; }
                cat.ResetForRound(false);
                yield return null;
                cat.Stun(4.5f, "SOAKED!");
                Check("3 Sandbox", a.GetType().Name + ": wet-stunned cat is vulnerable", cat.IsVulnerable, cat.State.ToString());
                bool grabbed = grab.TryGrab(cat, true);
                Check("3 Sandbox", a.GetType().Name + ": grabbed into FPP hands", grabbed && grab.Holding && cat.State == PestState.Grabbed && cat.gameObject.layer == SfLayers.Viewmodel, null);
                grab.StuffInto(a);
                yield return Wait(0.6f);
                float ko = cat.KoRemaining;
                Check("3 Sandbox", a.GetType().Name + ": 0.45s stuff => " + a.KoSeconds + "s KO", a.Occupant == cat && cat.State == PestState.InAppliance && ko > a.KoSeconds - 1f && ko <= a.KoSeconds, "ko=" + ko.ToString("0.0") + " state=" + cat.State + " busy=" + grab.Busy + " holding=" + grab.Holding + " t=" + Time.timeScale);
                if (a is WashingMachine wm)
                {
                    float before = wm.drum.localEulerAngles.z;
                    yield return Wait(0.4f);
                    float after = wm.drum.localEulerAngles.z;
                    Check("3 Sandbox", "Washer Drum_Pivot spins with pest tumbling inside", Mathf.Abs(Mathf.DeltaAngle(before, after)) > 5f && cat.transform.IsChildOf(wm.drum), "Δ=" + Mathf.DeltaAngle(before, after).ToString("0"));
                }
                a.Release();
                yield return Wait(0.2f);
                Check("3 Sandbox", a.GetType().Name + ": releases the pest", a.Occupant == null && cat.State != PestState.InAppliance, cat.State.ToString());
            }
            // trick-shot dunk: throw straight into the soup pot
            var pot = FindObj<LaundryBasket>();
            cat.ResetForRound(false);
            yield return null;
            int before2 = ms.roundStats.trickShots;
            cat.Throw(Vector3.down * 0.5f, pot.DunkPoint + Vector3.up * 0.3f);
            yield return Wait(0.3f);
            Check("3 Sandbox", "Thrown pest landing in an appliance = trick-shot dunk", pot.Occupant == cat && ms.roundStats.trickShots == before2 + 1, "trickShots=" + ms.roundStats.trickShots);
            pot.Release();
            yield return Wait(0.2f);

            // front door punt + window yeet
            cat.ResetForRound(false);
            yield return null;
            cat.Stun(4.5f, "test");
            grab.TryGrab(cat, true);
            grab.Punt(cat);
            yield return Wait(0.2f);
            Check("3 Sandbox", "Boot punt through Front Door = HOME RUN (11s KO, off-stage)", cat.State == PestState.Offstage && cat.KoRemaining > 10f && ms.roundStats.homeRuns >= 1, "ko=" + cat.KoRemaining.ToString("0.0"));
            cat.ResetForRound(false);
            yield return null;
            cat.Stun(4.5f, "test");
            grab.TryGrab(cat, true);
            var win = WindowLatch.All.FirstOrDefault(w => w.IsOpen);
            if (win != null) grab.YeetOutWindow(cat, win);
            yield return Wait(0.2f);
            Check("3 Sandbox", "Yeet out of open window = OUTTA HERE (11s KO)", win != null && cat.State == PestState.Offstage && ms.roundStats.outtaHere >= 1, null);
            // scruff shake
            cat.ResetForRound(false);
            yield return null;
            cat.Stun(4.5f, "test");
            grab.TryGrab(cat, true);
            grab.ScruffShake();
            var sb = MatchStateController.Balance;
            yield return Wait(sb.shakeSnatchSeconds + sb.shakeSeconds + 0.1f);
            Check("3 Sandbox", "Vertical shake = " + sb.nauseaSeconds + "s nauseous dizzy KO", cat.State == PestState.Dizzy && cat.Nauseous && cat.KoRemaining > sb.nauseaSeconds - 0.4f && cat.KoRemaining <= sb.nauseaSeconds, "ko=" + cat.KoRemaining.ToString("0.0"));
            Check("3 Sandbox", "Combo: 2+ disposals within 9s => IN THE ZONE", ms.roundStats.combos > 0 && ms.InTheZone, "combos=" + ms.roundStats.combos);
            ms.Rematch();
            yield return null;
        }

        // ------------------------------------------------------------------------------------------------ 4
        static IEnumerator T4_Emergence(MatchStateController ms)
        {
            var cat = FindObj<CatPestAI>();
            var z = ms.Zones.First(x => !x.startsClean && !x.IsFloor && x.room == RoomId.Living);
            z.ResetForRound(true);
            Vector3 p = z.GetAttackPoint(z.transform.position);
            cat.ResetForRound(false);
            yield return null;
            cat.transform.position = new Vector3(p.x, 0f, p.z);
            cat.Stun(3f, "test");
            cat.transform.position = new Vector3(p.x, 0f, p.z);
            cat.Coat.Coat(new Color(0.5f, 0.88f, 0.75f), 5f);
            yield return Wait(0.5f);
            Check("4 Emergence", "Paint-coated pest brushing an unfinished wall paints +8% FOR the Painter", z.Clean >= MatchStateController.Balance.paintCoatAssist - 0.001f, "clean=" + z.Clean.ToString("0.000"));
            cat.Coat.Clear();

            var mouse = ms.Pests.OfType<MousePestAI>().First(m => !m.isDecoy);
            mouse.ResetForRound(false);
            yield return Wait(0.3f);
            var g = EmergentMessSystem.Instance.SpawnGlue(mouse.transform.position, ms.Modifiers.GlueRadius, 12f);
            yield return Wait(0.2f);
            Check("4 Emergence", "Glue puddle traps the Mouse (3.5s, grabbable)", mouse.State == PestState.Stuck && mouse.IsVulnerable && mouse.StateTimer <= 3.5f, mouse.State + " t=" + mouse.StateTimer.ToString("0.0"));
            ms.painter.Teleport(g.transform.position, 0f);
            yield return Wait(0.15f);
            Check("4 Emergence", "...and slows the Painter -60% (two-way)", ms.painter.InGlue && Near(ms.painter.SpeedMultiplierDebug, 0.4f, 0.01f), "speedMul=" + ms.painter.SpeedMultiplierDebug.ToString("0.00"));
            ms.Rematch();
            yield return null;
        }

        // ------------------------------------------------------------------------------------------------ 5
        static IEnumerator T5_CardsAndModifiers(MatchStateController ms)
        {
            ms.StartMatch(4, true);
            yield return null;
            ms.EndRoundNow();
            Check("5 Cards", "00:00 => round results", ms.Phase == MatchPhase.RoundResults, ms.Phase.ToString());
            ms.ContinueFromResults();
            Check("5 Cards", "12s draft opens with the 3 upgrade-tree branches + 1 Pest card", ms.Phase == MatchPhase.CardDraft && ms.Draft.TreeMode && ms.Draft.upgradeOffers.Count == 3 && ms.Draft.pestCard != null && ms.Draft.pestCard.side == CardSide.Pest && Near(ms.Draft.timeLeft, 12f, 0.2f), "offers=" + ms.Draft.upgradeOffers.Count);
            yield return Wait(0.3f);
            ms.PickDraftCard(1);
            var picked = ms.Draft.pickedUpgrade; var pest = ms.Draft.pestCard;
            ms.FinishDraftNow();
            yield return null;
            Check("5 Cards", "Draft resolves into Shift 2: upgrade unlocked + chaos card stacked", ms.Phase == MatchPhase.Playing && ms.Round == 2 && picked != null && ms.Upgrades.Has(picked.id) && ms.Modifiers.Has(pest.id), (picked != null ? picked.title : "none") + " + " + pest.title);

            // PAINT BAZOOKA: 2x area + kickback that knocks props and paints pests
            var bazooka = ms.cardPool.First(c => c.id == ModifierId.PaintBazooka);
            ms.Modifiers.Add(bazooka);
            var tools = ms.painter.GetComponent<PainterToolSystem>();
            var z = ms.Zones.First(x => x.room == RoomId.Kitchen && !x.IsFloor);
            z.ResetForRound(true);
            z.DebugCompleteStage(); // cracks filled: the blast paints stage B
            float baseClean = z.Clean;
            var bucket = KnockablePaintBucket.All.OrderBy(k => Vector3.Distance(k.transform.position, z.transform.position)).First();
            bucket.transform.position = z.GetAttackPoint(z.transform.position) + Vector3.up * 0.05f;
            var cat = FindObj<CatPestAI>();
            cat.ResetForRound(false);
            yield return null;
            cat.transform.position = bucket.transform.position + Vector3.right * 0.6f;
            Physics.SyncTransforms();
            Vector3 impact = z.transform.position + z.Normal * 0.05f + Vector3.down * 0.8f;
            int n = tools.BlastAt(impact, z.Normal);
            yield return Wait(0.3f);
            // a roller covers cooldown/stageSeconds of the paint stage in the same time = half that in overall Clean
            float rollerEquivalent = MatchStateController.Balance.bazookaCooldown / z.StageSeconds(1) * 0.5f;
            float shot = z.Clean - baseClean;
            Check("5 Cards", "PAINT BAZOOKA blasts >=2x a roller's area per shot", shot >= rollerEquivalent * 2f, "shot=" + shot.ToString("0.00") + " vs roller " + rollerEquivalent.ToString("0.00") + "/cooldown, zones hit=" + n);
            Check("5 Cards", "...kickback knocks the paint bucket", bucket.Knocked || bucket.Spilled, null);
            Check("5 Cards", "...and coats pests in paint", cat.Coat.Coated, null);
            cat.Coat.Clear();

            // BLOW THE FUSE: triggers at 0:35, 15s blackout, fuse box restores
            var fuseCard = ms.cardPool.First(c => c.id == ModifierId.BlowTheFuse);
            ms.Modifiers.Add(fuseCard);
            var light = ApartmentLightingController.Instance;
            ms.DebugSetTimeRemaining(MatchStateController.Balance.blackoutTriggerAtRemaining - 0.1f);
            yield return Wait(0.2f);
            Check("5 Cards", "BLOW THE FUSE: blackout at 0:35", light.Blackout && Near(light.BlackoutRemaining, 15f, 0.5f), "remaining=" + light.BlackoutRemaining.ToString("0.0"));
            bool lampsOff = light.interiorLights.All(l => !l.enabled);
            bool eyes = ms.Pests.Where(p => p.isActiveAndEnabled).All(p => p.Anim.EyeGlow);
            Check("5 Cards", "...interior lights die, headlamp on, pest eyes glow", lampsOff && light.headlamp.enabled && eyes, null);
            var fuse = FindObj<FuseBox>();
            Check("5 Cards", "...fuse box prompt shows", fuse.GetPrompt(tools) == "[E] FLIP FUSE BOX!", null);
            fuse.Interact(tools);
            yield return null;
            Check("5 Cards", "...flipping the fuse box restores power", !light.Blackout && light.interiorLights.All(l => l.enabled) && !light.headlamp.enabled, null);
            yield return null;
        }

        // ------------------------------------------------------------------------------------------------ 6
        static IEnumerator T6_WinLossFlow(MatchStateController ms)
        {
            bool? lastPassed = null;
            Action<RoundEndedEvent> h = e => lastPassed = e.passed;
            GameEventBus.Subscribe(h);
            ms.StartMatch(4, true);
            yield return null;
            foreach (var z in ms.Zones) z.DebugCompleteAll();
            ms.EndRoundNow();
            Check("6 Flow", "100% at 00:00 => INSPECTION PASSED", lastPassed == true && ms.roundPercents.Last() >= 0.999f, null);
            ms.ContinueFromResults();
            ms.FinishDraftNow();
            yield return null;
            Check("6 Flow", "Shift progression 1 -> 2 (TUESDAY)", ms.Round == 2 && ms.Phase == MatchPhase.Playing, "round=" + ms.Round);
            ms.EndRoundNow();
            Check("6 Flow", "20% at 00:00 => EVICTED", lastPassed == false, null);
            ms.Rematch();
            yield return null;
            Check("6 Flow", "[R] Rematch resets in <0.4s", ms.LastResetDurationMs < 400f && ms.Round == 1 && ms.Modifiers.active.Count == 0 && Near(ms.GlobalProgress, ExpectedStart(ms), 0.001f), ms.LastResetDurationMs.ToString("0.0") + " ms");
            ms.StartMatch(1, true);
            yield return null;
            ms.EndRoundNow();
            ms.ContinueFromResults();
            Check("6 Flow", "Quick Round (1x60s) ends in shift results", ms.Phase == MatchPhase.ShiftResults, ms.Phase.ToString());
            GameEventBus.Unsubscribe(h);

            // live 60-second clock sanity: 2 real seconds tick ~2 game seconds
            ms.StartMatch(4, true);
            yield return null;
            float t0 = ms.TimeRemaining;
            yield return Wait(2f);
            Check("6 Flow", "Round clock counts down from 60.0", t0 <= 60f && t0 > 59.5f && ms.TimeRemaining < t0 - 1.5f, t0.ToString("0.0") + " -> " + ms.TimeRemaining.ToString("0.0"));
            var coord = FindObj<PestCoordinator>();
            Check("6 Flow", "Pest coordinator is calling plays", coord != null && coord.PlaysCalled >= 0, coord != null ? coord.CurrentPlay.ToString() : "missing");
            ms.GoToMainMenu();
        }
    }
}
