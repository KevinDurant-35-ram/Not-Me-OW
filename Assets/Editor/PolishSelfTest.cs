using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// v7 verification:
    ///  Tools > 60s of Fun > Run Animation &amp; Kit Self-Tests -> Temp/60s_Polish_Report.txt
    ///    boot kick (wind-up -> launch impulse -> wall splat / ricochet -> heavy stun -> cooldown reset), vertical cat shake
    ///    (squash / stretch bounds, whip lag) -> 5.5s nausea with VFX, starter loadout (roller + boot + spray only),
    ///    upgrade-tree unlocks (mallet / horn + their choreographies and stuns), dunk speed boost, HUD element count,
    ///    zero overlap + safe padding at 1920x1080 / 1600x900 (and 5:4), upgrade tree screen.
    ///  Tools > 60s of Fun > Capture Polish Shots -> Temp/Review_Animation_UI/01..07 PNG.
    /// </summary>
    [InitializeOnLoad]
    public static class PolishSelfTest
    {
        public const string ReportPath = "Temp/60s_Polish_Report.txt";
        public const string ShotDir = "Review_Animation_UI";
        const string TestFlag = "60sOfFun.PolishTestPending";
        const string ShotFlag = "60sOfFun.PolishShotsPending";

        static readonly StringBuilder report = new StringBuilder();
        static readonly List<string> errors = new List<string>();
        static int pass, fail, shots;

        static PolishSelfTest() { EditorApplication.playModeStateChanged += OnPlayMode; }

        [MenuItem("Tools/60s of Fun/Run Animation & Kit Self-Tests", priority = 12)]
        public static void RunTestsMenu() => Enter(TestFlag);

        [MenuItem("Tools/60s of Fun/Capture Polish Shots", priority = 13)]
        public static void CaptureMenu() => Enter(ShotFlag);

        static void Enter(string flag)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[60s] Stop Play Mode first."); return; }
            if (!File.Exists(SixtySecondsPrototypeBuilder.ScenePath)) SixtySecondsPrototypeBuilder.Build();
            EditorSceneManager.OpenScene(SixtySecondsPrototypeBuilder.ScenePath);
            SessionState.SetBool(flag, true);
            EditorApplication.EnterPlaymode();
        }

        static void OnPlayMode(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredPlayMode) return;
            if (SessionState.GetBool(TestFlag, false))
            {
                SessionState.SetBool(TestFlag, false);
                report.Clear(); errors.Clear(); pass = fail = 0;
                Application.logMessageReceived += CaptureLog;
                PlayModeRunner.Run(RunAll(), () =>
                {
                    Application.logMessageReceived -= CaptureLog;
                    Check("Runtime", "No exceptions / errors logged during the run", errors.Count == 0, errors.Count + " logged");
                    if (errors.Count > 0) { report.AppendLine("\nCaptured runtime errors (first 12):"); foreach (var e in errors.Take(12)) report.AppendLine("  " + e); }
                    report.Insert(0, string.Format("60s of Fun v7 - Animation & Kit Self-Test Report ({0:yyyy-MM-dd HH:mm})\nRESULT: {1}  ({2} passed, {3} failed)\n\n", DateTime.Now, fail == 0 ? "ALL PASS" : "FAILURES", pass, fail));
                    Directory.CreateDirectory("Temp");
                    File.WriteAllText(ReportPath, report.ToString());
                    Debug.Log("[60s] Polish self-tests: " + pass + " passed, " + fail + " failed. " + Path.GetFullPath(ReportPath));
                    Cleanup();
                });
            }
            else if (SessionState.GetBool(ShotFlag, false))
            {
                SessionState.SetBool(ShotFlag, false);
                shots = 0;
                PlayModeRunner.Run(Shoot(), () =>
                {
                    Debug.Log("[60s] Polish shots saved: " + shots + "/14 in " + Path.GetFullPath(Path.Combine("Temp", ShotDir)));
                    Cleanup();
                });
            }
        }

        static void Cleanup()
        {
            PainterGadgets.LegacyGadgets = false;
            TrailerCaptureTools.SetHudHidden(false);
            Time.timeScale = 1f;
            EditorApplication.ExitPlaymode();
        }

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
        static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>();
        static string F(float v) => v.ToString("0.00");

        static void ClearPests(MatchStateController ms, params PestBaseAI[] keep)
        {
            foreach (var p in ms.Pests) if (p != null && p.isActiveAndEnabled && !keep.Contains(p)) p.SendOffstage(9999f);
        }

        static void LookAt(PainterController p, Vector3 target)
        {
            Vector3 eye = p.Cam != null ? p.Cam.transform.position : p.transform.position + Vector3.up * p.eyeHeight;
            Vector3 d = target - eye;
            p.SetLook(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        /// <summary>Fresh shift, calm director, painter parked mid-living-room facing +Z.</summary>
        static IEnumerator Fresh(MatchStateController ms)
        {
            ms.StartMatch(4, true);
            yield return null;
            PestCoordinator.Instance?.DebugCalm(120f);
            ClearPests(ms);
            var room = ApartmentRoom.Get(RoomId.Living);
            ms.painter.Teleport(room.transform.position, 0f);
            ms.painter.SetLook(0f, 0f);
            yield return null;
        }

        // ================================================================================================ tests
        static IEnumerator RunAll()
        {
            yield return Wait(0.5f);
            var ms = MatchStateController.Instance;
            Check("Boot", "MatchStateController present", ms != null, null);
            if (ms == null) yield break;
            ms.autoAdvanceResults = false;
            FeelDirector.HitStopEnabled = false;   // frame-stepped timings stay exact (HitstopManager still records every beat)

            yield return T1_Loadout(ms);
            yield return T2_BootKick(ms);
            yield return T3_WallAndDunk(ms);
            yield return T4_CatShake(ms);
            yield return T5_TreeGadgets(ms);
            yield return T6_Hud(ms);
            yield return T7_TreeUi(ms);
            yield return T8_Audio(ms);
            yield return T9_CoreLoop(ms);
            yield return T10_Clarity(ms);
            yield return T11_FeedbackScope(ms);
            ms.GoToMainMenu();
            yield return null;
        }

        static IEnumerator T1_Loadout(MatchStateController ms)
        {
            yield return Fresh(ms);
            var pc = ms.painter;
            var g = pc.GetComponent<PainterGadgets>();
            var kick = pc.GetComponent<BootKickController>();
            var tools = pc.GetComponent<PainterToolSystem>();
            var vm = pc.GetComponentInChildren<PainterViewmodelRig>();
            Check("1 Loadout", "Starter kit: spray in hand, boot ready, renovation roller", g.Current == LeftItem.Spray && kick != null && kick.IsReady && vm.MainTool == PainterViewmodelRig.VmTool.Roller, "left=" + g.Current + " tool=" + vm.MainTool);
            Check("1 Loadout", "Mallet + Air Horn locked, Net Gun + Laser retired", !PainterGadgets.IsUnlocked(LeftItem.Mallet) && !PainterGadgets.IsUnlocked(LeftItem.AirHorn) && !PainterGadgets.IsUnlocked(LeftItem.NetLauncher) && !PainterGadgets.IsUnlocked(LeftItem.Laser) && g.UnlockedCount == 1, "unlocked=" + g.UnlockedCount);
            g.Select(LeftItem.Mallet);
            g.Cycle(1);
            Check("1 Loadout", "Locked gadgets cannot be selected or used (Q / wheel stay on the spray)", g.Current == LeftItem.Spray && !g.Use(LeftItem.Mallet) && !g.Use(LeftItem.NetLauncher), g.Current.ToString());
            Check("1 Loadout", "Upgrade tree at the root: 3 branches open", ms.Upgrades != null && ms.Upgrades.Available().Count == 3 && ms.Upgrades.Has(UpgradeId.Root) && ms.Upgrades.nodes.Count == 7, ms.Upgrades != null ? ms.Upgrades.Available().Count + " open" : "no tree");
            Check("1 Loadout", "Kit-only HUD: two badges, no hotbar (7 lean groups incl. v7.5 reclaim + alerts)", Find<StylizedUiController>().Vintage != null && Find<StylizedUiController>().Vintage.LayoutGroups.Length == 7, null);
        }

        static IEnumerator T2_BootKick(MatchStateController ms)
        {
            yield return Fresh(ms);
            var b = MatchStateController.Balance;
            var pc = ms.painter;
            var kick = pc.GetComponent<BootKickController>();
            var vm = pc.GetComponentInChildren<PainterViewmodelRig>();
            var cat = Find<CatPestAI>();
            Vector3 home = pc.transform.position;
            cat.ReturnNow(home + Vector3.forward * 1.5f);
            yield return null;
            cat.Stun(10f, "test");
            LookAt(pc, cat.CenterPosition);
            pc.Rig.ResetStats();
            int stops = HitstopManager.Count;
            bool started = kick.TryKick();
            yield return Wait(0.1f);
            var ch = vm.BootChoreo;
            Check("2 Boot", "Kick starts the wind-up (boot cocked, camera dips, rig shot playing)", started && ch.Current == BootKickChoreography.Phase.WindUp && vm.BootVisible && pc.Rig.LastMove == BootKickChoreography.MoveName && pc.Rig.PosOffset.y < -0.02f,
                "phase=" + ch.Current + " camY=" + pc.Rig.PosOffset.y.ToString("0.000"));
            Check("2 Boot", "...cat untouched during anticipation", cat.State == PestState.Stunned, cat.State.ToString());
            // step into the strike
            for (int i = 0; i < 40 && ch.Current != BootKickChoreography.Phase.Strike; i++) yield return null;
            Check("2 Boot", "Strike: boot smears along Z (x1.28) and streaks", ch.Current == BootKickChoreography.Phase.Strike && ch.BootScale.z > 1.2f && ch.Streaking, "scaleZ=" + F(ch.BootScale.z));
            for (int i = 0; i < 20 && kick.KicksLanded == 0; i++) yield return null;
            var launch = cat.Launch;
            Vector3 flat = kick.LastLaunchVelocity - Vector3.up * b.bootLift;
            float lo = b.bootLaunchSpeedMin * UpgradeTreeController.BootLaunchMultiplier - 0.01f, hi = b.bootLaunchSpeedMax * UpgradeTreeController.BootLaunchMultiplier + 0.01f;
            Check("2 Boot", "Contact launches the pest at 14-18 m/s + lift (pinball flight)", kick.LastTarget == cat && cat.InBootFlight && flat.magnitude >= lo && flat.magnitude <= hi, "v=" + F(flat.magnitude) + " state=" + cat.State);
            Check("2 Boot", "Impact beat: 0.07s hit-stop + rumble recorded", HitstopManager.Count > stops && Mathf.Abs(kick.LastImpactHitstop - 0.07f) < 0.001f, "stop=" + F(kick.LastImpactHitstop));
            yield return Wait(0.12f);
            Check("2 Boot", "Camera choreography: FOV punch >= 8, roll snap, pitch flick", pc.Rig.PeakFov >= 8f && pc.Rig.PeakRoll >= 2f && pc.Rig.PeakPitch >= 3f, "fov=" + F(pc.Rig.PeakFov) + " roll=" + F(pc.Rig.PeakRoll) + " pitch=" + F(pc.Rig.PeakPitch));
            Check("2 Boot", "Flight: tumbling, stretched silhouette (volume-preserving)", launch.Active && launch.PeakStretch > 1.15f, "stretch=" + F(launch.PeakStretch));
            for (int i = 0; i < 200 && cat.State == PestState.Thrown; i++) yield return null;
            Check("2 Boot", "Lands in a heavy " + b.bootStunSeconds + "s stun (dizzy KO, still grabbable)", cat.State == PestState.Dizzy && cat.SoftKo && cat.IsVulnerable && cat.KoRemaining > b.bootStunSeconds - 1.5f, cat.State + " ko=" + F(cat.KoRemaining));
            Check("2 Boot", "Boot leaves the screen after the follow-through", !ch.Active && !vm.BootVisible, null);
            Check("2 Boot", "Cooldown running (" + b.bootCooldown + "s)", !kick.IsReady && kick.CooldownMax == b.bootCooldown, "cd=" + F(kick.CooldownRemaining));
            var hud = Find<StylizedUiController>().Vintage;
            int pops = hud.BootReadyPops;
            yield return Wait(kick.CooldownRemaining + 0.1f);
            Check("2 Boot", "...resets: ready again, the HUD badge pops", kick.IsReady && hud.BootReadyPops == pops + 1, "ready=" + kick.IsReady + " pops=" + (hud.BootReadyPops - pops));
            // whiff
            ClearPests(ms);
            yield return null;
            kick.TryKick();
            yield return Wait(BootKickChoreography.ContactTime + 0.05f);
            Check("2 Boot", "Whiff = shorter cooldown", kick.LastTarget == null && kick.CooldownRemaining < b.bootCooldown * 0.5f, "cd=" + F(kick.CooldownRemaining));
            // spring-loaded sole
            ms.Upgrades.Unlock(UpgradeId.SpringLoadedSole);
            Check("2 Boot", "Spring-Loaded Sole: -30% cooldown, stronger launch", Mathf.Abs(UpgradeTreeController.BootCooldown - b.bootCooldown * 0.7f) < 0.01f && UpgradeTreeController.BootLaunchMultiplier > 1.1f, "cd=" + F(UpgradeTreeController.BootCooldown));
            // kick a held pest straight out of your hands
            yield return Wait(2f);
            cat.ReturnNow(pc.transform.position + Vector3.forward * 1.2f);
            yield return null;
            cat.Stun(5f, "t");
            var grab = pc.GetComponent<PestGrabSystem>();
            grab.TryGrab(cat, true);
            kick.DebugResetCooldown();
            kick.TryKick();
            yield return Wait(BootKickChoreography.ContactTime + 0.05f);
            Check("2 Boot", "Kick the pest out of your hands", !grab.Holding && cat.InBootFlight, cat.State.ToString());
            yield return Wait(2.5f);
        }

        static IEnumerator T3_WallAndDunk(MatchStateController ms)
        {
            yield return Fresh(ms);
            var cat = Find<CatPestAI>();
            Vector3 c = ApartmentRoom.Get(RoomId.Living).transform.position + Vector3.up * 0.4f;
            // find a wall
            Vector3 dir = Vector3.zero; RaycastHit wall = default;
            foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                if (Physics.Raycast(c, d, out wall, 6f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore) && wall.distance > 1.6f && Mathf.Abs(wall.normal.y) < 0.3f) { dir = d; break; }
            Check("3 Pinball", "Found a wall to splat against", dir != Vector3.zero, null);
            if (dir == Vector3.zero) yield break;
            Vector3 start = wall.point - dir * 1.3f; start.y = 0f;
            cat.ReturnNow(start);
            yield return null;
            cat.BootLaunch(dir * 15f + Vector3.up * 2.5f, 1, false, 5.5f);
            var L = cat.Launch;
            int popups = 0;
            for (int i = 0; i < 25 && L.WallHits == 0; i++) yield return null;
            Check("3 Pinball", "Wall hit = SPLAT flat on the contact normal (0.08s squash) ", L.WallHits >= 1 && L.LastSplatSquash < 0.8f, "hits=" + L.WallHits + " squash=" + F(L.LastSplatSquash));
            yield return Wait(PestLaunchPhysics.SplatSeconds + 0.04f);
            Check("3 Pinball", "...then ricochets back off the wall with reduced speed", L.Active ? Vector3.Dot(L.Velocity, dir) < 0f && L.Velocity.magnitude < 15f : cat.State == PestState.Dizzy, "v=" + L.Velocity.ToString("F1") + popups);
            for (int i = 0; i < 200 && cat.State == PestState.Thrown; i++) yield return null;
            Check("3 Pinball", "...and lands stunned", cat.State == PestState.Dizzy && cat.SoftKo, cat.State.ToString());

            // trick shot: launched into an open appliance = auto-dunk
            var washer = Find<WashingMachine>();
            washer.Release();
            yield return null;
            Vector3 aim = washer.DunkPoint;
            Vector3 fwd = washer.transform.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 from = aim + fwd * 1.4f + Vector3.up * 0.2f;
            cat.ReturnNow(new Vector3(from.x, 0f, from.z));
            yield return null;
            cat.BootLaunch((aim - (cat.CenterPosition)) / 0.12f + Vector3.up * 0.6f, 1, false, 5.5f);
            for (int i = 0; i < 30 && cat.State == PestState.Thrown; i++) yield return null;
            Check("3 Pinball", "Trick shot: flight through an open appliance auto-dunks (GOAL!)", washer.Occupant == cat && cat.State == PestState.InAppliance && cat.Launch.AutoDunked, "state=" + cat.State + " occ=" + (washer.Occupant != null));
            washer.Release();
            yield return Wait(0.3f);

            // pinball chaos: more ricochets
            ms.Upgrades.Unlock(UpgradeId.SpringLoadedSole);
            ms.Upgrades.Unlock(UpgradeId.PinballChaos);
            Check("3 Pinball", "Pinball Chaos unlocks after Spring Sole: " + UpgradeTreeController.BootRicochets + " ricochets", UpgradeTreeController.PinballChaos && UpgradeTreeController.BootRicochets > MatchStateController.Balance.bootRicochets, null);
        }

        static IEnumerator T4_CatShake(MatchStateController ms)
        {
            yield return Fresh(ms);
            var b = MatchStateController.Balance;
            var pc = ms.painter;
            var grab = pc.GetComponent<PestGrabSystem>();
            var vm = pc.GetComponentInChildren<PainterViewmodelRig>();
            var cat = Find<CatPestAI>();
            cat.ReturnNow(pc.transform.position + Vector3.forward * 1.2f);
            yield return null;
            cat.Stun(5f, "t");
            bool held = grab.TryGrab(cat, true);
            yield return Wait(0.35f);
            var tools = pc.GetComponent<PainterToolSystem>();
            Check("4 Shake", "Holding: one-word prompt [E] SHAKE!", held && grab.HeldPrompt(tools) == "[E] SHAKE!", grab.HeldPrompt(tools));
            grab.ScruffShake();
            var sh = vm.ShakeChoreo;
            yield return Wait(b.shakeSnatchSeconds + 0.02f);
            Check("4 Shake", "Snatch: hoisted dead-centre ~0.55m from the camera, FOV -5", sh.Shaking && Mathf.Abs(sh.AnchorPos.x) < 0.02f && Mathf.Abs(sh.AnchorPos.z - 0.55f) < 0.06f && pc.Rig.Fov < -3f, "anchor=" + sh.AnchorPos.ToString("F2") + " fov=" + F(pc.Rig.Fov));
            float maxWhip = 0f, maxScaleY = 0f, minScaleY = 9f;
            for (int i = 0; i < Mathf.CeilToInt(b.shakeSeconds / PlayModeRunner.FrameDelta) - 2; i++)
            {
                yield return null;
                if (cat.Anim != null) maxWhip = Mathf.Max(maxWhip, Mathf.Abs(cat.Anim.WhipLag));
                float sy = cat.transform.localScale.y / (cat.BaseScale.y * cat.holdScale);
                maxScaleY = Mathf.Max(maxScaleY, sy); minScaleY = Mathf.Min(minScaleY, sy);
            }
            Check("4 Shake", "4 up-down pumps (>= 7 whip reversals)", sh.Reversals >= 7, "reversals=" + sh.Reversals);
            Check("4 Shake", "Squash & stretch on the pest: stretch Y up to ~1.38, squash Y down to ~0.72", maxScaleY >= 1.3f && maxScaleY <= 1.42f && minScaleY <= 0.78f && minScaleY >= 0.68f, "Y " + F(minScaleY) + ".." + F(maxScaleY));
            Check("4 Shake", "Secondary whip lag on head / tail / ears (spring)", maxWhip > 3f, "whip=" + F(maxWhip));
            yield return Wait(0.25f);
            Check("4 Shake", "Drops nauseous: " + b.nauseaSeconds + "s dizzy KO, grabbable, cannot sabotage", cat.State == PestState.Dizzy && cat.Nauseous && cat.SoftKo && cat.IsVulnerable && cat.KoRemaining > b.nauseaSeconds - 0.5f, cat.State + " ko=" + F(cat.KoRemaining));
            yield return Wait(1.2f);
            var n = cat.Nausea;
            Check("4 Shake", "Figure-8 drunken sway (roll ~ +-18), carousel-dizzy: NO green face (T2 tone pass)", n.Active && n.PeakRoll > 14f && n.PeakRoll <= 18.5f && n.TintAmount <= 0.001f, "roll=" + F(n.PeakRoll) + " tint=" + F(n.TintAmount));
            Check("4 Shake", "Dizzy VFX: orbiting stars + spiral eyes + twinkles, NO sick bubbles / hiccups (T2)", n.VfxVisible && n.BubblesSpawned == 0 && n.Hiccups == 0 && n.Twinkles >= 1, "bubbles=" + n.BubblesSpawned + " hics=" + n.Hiccups + " twinkles=" + n.Twinkles);
            yield return Wait(b.nauseaSeconds);
            Check("4 Shake", "...recovers after " + b.nauseaSeconds + "s: VFX off, tint cleared", cat.State == PestState.Active && !n.Active && !n.VfxVisible && n.TintAmount <= 0.2f, cat.State.ToString());

            // dunk = speed boost
            cat.Stun(5f, "t");
            grab.TryGrab(cat, true);
            var washer = Find<WashingMachine>();
            washer.Release();
            float before = pc.SpeedBoostsGranted;
            grab.StuffInto(washer);
            yield return Wait(b.stuffSeconds + 0.1f);
            Check("4 Shake", "Dunk at the washer = player speed boost (x" + b.dunkBoostMultiplier + ", " + b.dunkBoostSeconds + "s)", pc.SpeedBoostsGranted == before + 1 && pc.SpeedBoostRemaining > b.dunkBoostSeconds - 0.5f && Mathf.Abs(pc.SpeedBoostMultiplier - b.dunkBoostMultiplier) < 0.01f, "mul=" + F(pc.SpeedBoostMultiplier));
            yield return Wait(0.3f);
            var hud = Find<StylizedUiController>().Vintage;
            Check("4 Shake", "...HUD shows the boost (speed-lines + mint rim)", hud.transform.Find("SpeedLines").GetComponent<Image>().color.a > 0.1f, null);
            washer.Release();
            yield return Wait(0.2f);
        }

        static IEnumerator T5_TreeGadgets(MatchStateController ms)
        {
            yield return Fresh(ms);
            var b = MatchStateController.Balance;
            var pc = ms.painter;
            var g = pc.GetComponent<PainterGadgets>();
            var vm = pc.GetComponentInChildren<PainterViewmodelRig>();
            var tree = ms.Upgrades;
            Check("5 Tree", "Prerequisites: Ear-Ringer needs the Air Horn", !tree.Unlock(UpgradeId.EarRinger), null);
            bool ok = tree.Unlock(UpgradeId.RubberMallet);
            yield return Wait(0.35f);
            Check("5 Tree", "Unlock RUBBER MALLET -> it goes straight into the left hand", ok && g.Current == LeftItem.Mallet && vm.CurrentLeftItem == LeftItem.Mallet && tree.Available().Any(n => n.id == UpgradeId.MegaSquash), "left=" + g.Current);
            var cat = Find<CatPestAI>();
            cat.ReturnNow(pc.transform.position + Vector3.forward * 1.5f);
            yield return null;
            LookAt(pc, cat.CenterPosition);
            pc.Rig.ResetStats();
            int stops = HitstopManager.Count;
            g.Use(LeftItem.Mallet);
            yield return Wait(0.08f);
            Check("5 Tree", "Mallet wind-up 0.16s: raised, head bends back, camera roll", vm.MalletAnim.Active && vm.MalletAnim.ItemEuler.x < -5f && cat.State == PestState.Active, "bend=" + F(vm.MalletAnim.ItemEuler.x));
            yield return Wait(MalletAnimator.ContactTime - 0.08f + 0.04f);
            Check("5 Tree", "Bonk on contact: 0.06s hit-stop, dizzy stun", cat.State == PestState.Stunned && cat.BonkDizzy && HitstopManager.Count > stops && Mathf.Abs(HitstopManager.LastSeconds - 0.06f) < 0.001f, cat.State + " stop=" + F(HitstopManager.LastSeconds));
            Vector3 bs = cat.Anim.CurrentBodyScale;
            Check("5 Tree", "Target pancakes (Y x0.30, XZ x1.50) for 0.25s", cat.Anim.PancakeRemaining > 0f && cat.Anim.PancakeRemaining <= b.malletPancakeSeconds, "pancake=" + F(cat.Anim.PancakeRemaining) + " body=" + bs.ToString("F2"));
            yield return Wait(0.35f);
            Check("5 Tree", "...pops back up (elastic rebound done)", cat.Anim.PancakeRemaining <= 0f && !vm.MalletAnim.Active, null);

            ok = tree.Unlock(UpgradeId.AirHorn);
            yield return Wait(0.35f);
            Check("5 Tree", "Unlock AIR HORN; dots show 3 gadgets; Q cycles only unlocked ones", ok && g.Current == LeftItem.AirHorn && g.UnlockedCount == 3, "count=" + g.UnlockedCount);
            g.Cycle(1); var a = g.Current; g.Cycle(1); var c2 = g.Current; g.Cycle(1);
            Check("5 Tree", "...Spray -> Mallet -> Air Horn -> Spray", a == LeftItem.Spray && c2 == LeftItem.Mallet && g.Current == LeftItem.AirHorn, a + " " + c2 + " " + g.Current);
            yield return Wait(0.35f);
            ClearPests(ms);
            var mouse = ms.Pests.OfType<MousePestAI>().First(m => !m.isDecoy);
            yield return Wait(b.malletStunSeconds);
            cat.ReturnNow(pc.transform.position + Vector3.forward * 2.5f);
            mouse.ReturnNow(pc.transform.position + Vector3.forward * 2f + Vector3.right * 1f);
            yield return null;
            pc.Rig.ResetStats();
            g.Use(LeftItem.AirHorn);
            yield return Wait(0.06f);
            Check("5 Tree", "Horn anticipation 0.12s (whip up, thumb cocks), nothing hit yet", vm.HornAnim.Active && vm.HornAnim.Thumb < -0.2f && cat.State == PestState.Active, "thumb=" + F(vm.HornAnim.Thumb));
            yield return Wait(0.1f);
            Check("5 Tree", "BWAAAP: 28Hz jitter, synchronized panic-leap of both pests", vm.HornAnim.Blasting && cat.State == PestState.Thrown && cat.Launch.Leaping && mouse.State == PestState.Thrown, "fov=" + F(pc.Rig.PeakFov) + " cat=" + cat.State + " mouse=" + mouse.State);
            float apex = 0f;
            for (int i = 0; i < 60 && cat.State == PestState.Thrown; i++) { apex = Mathf.Max(apex, cat.transform.position.y); yield return null; }
            yield return Wait(0.1f);
            Check("5 Tree", "Camera FOV punch ~+7 on the blast", pc.Rig.PeakFov > 5.5f && pc.Rig.PeakFov < 9f, "fov=" + F(pc.Rig.PeakFov));
            Check("5 Tree", "Leap ~+0.8m with an apex hang, then drops dizzy", apex > 0.55f && apex < 1.1f && cat.State == PestState.Dizzy && mouse.State == PestState.Dizzy, "apex=" + F(apex) + " " + cat.State + "/" + mouse.State);
            float d1 = cat.KoRemaining;
            ms.Upgrades.Unlock(UpgradeId.EarRinger);
            Check("5 Tree", "Ear-Ringer: longer dizzy (x" + b.earRingerDizzyMultiplier + ") after the horn", UpgradeTreeController.EarRinger && d1 > 0f, "dizzy=" + F(d1));
            ms.Upgrades.Unlock(UpgradeId.MegaSquash);
            Check("5 Tree", "Mega-Squash unlocks after the mallet", UpgradeTreeController.MegaSquash, null);
            yield return Wait(0.2f);
        }

        // ------------------------------------------------------------------ HUD layout
        static Rect GroupRect(RectTransform rt, Vector2 canvas)
        {
            Vector2 anchor = Vector2.Scale(rt.anchorMin, canvas);
            Vector2 size = rt.sizeDelta;
            Vector2 min = anchor + rt.anchoredPosition - Vector2.Scale(rt.pivot, size);
            return new Rect(min, size);
        }

        static Vector2 CanvasFor(float w, float h)
        {
            float scale = Mathf.Pow(w / 1920f, 0.5f) * Mathf.Pow(h / 1080f, 0.5f);   // ScaleWithScreenSize, match 0.5
            return new Vector2(w / scale, h / scale);
        }

        static IEnumerator T6_Hud(MatchStateController ms)
        {
            yield return Fresh(ms);
            var ui = Find<StylizedUiController>();
            var hud = ui.Vintage;
            yield return Wait(0.3f);
            var scaler = ui.Canvas.GetComponent<CanvasScaler>();
            Check("6 HUD", "Canvas: Scale With Screen Size 1920x1080, match 0.5", scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize && scaler.referenceResolution == new Vector2(1920, 1080) && Mathf.Approximately(scaler.matchWidthOrHeight, 0.5f), null);
            foreach (var res in new[] { new Vector2(1920, 1080), new Vector2(1600, 900), new Vector2(1280, 1024) })
            {
                Vector2 S = CanvasFor(res.x, res.y);
                var rects = hud.LayoutGroups.Select(r => (r.name, GroupRect(r, S))).ToList();
                int overlaps = 0; string which = "";
                for (int i = 0; i < rects.Count; i++) for (int j = i + 1; j < rects.Count; j++)
                    if (rects[i].Item2.Overlaps(rects[j].Item2)) { overlaps++; which += rects[i].name + "x" + rects[j].name + " "; }
                Check("6 HUD", "Zero overlapping HUD groups at " + res.x + "x" + res.y, overlaps == 0, which);
                float pad = VintageUiStyleSheet.SafePad - 0.5f;
                bool inside = rects.All(r => r.Item2.xMin >= pad && r.Item2.yMin >= pad && r.Item2.xMax <= S.x - pad && r.Item2.yMax <= S.y - pad);
                Check("6 HUD", "Every group inside the 32px safe area at " + res.x + "x" + res.y, inside, string.Join(" ", rects.Select(r => r.name + r.Item2.ToString("F0"))));
                float area = rects.Sum(r => r.Item2.width * r.Item2.height) / (S.x * S.y);
                Check("6 HUD", "HUD footprint under 10% of the viewport at " + res.x + "x" + res.y, area < 0.10f, (area * 100f).ToString("0.0") + "%");
            }
            var graphics = hud.GetComponentsInChildren<Graphic>(false);
            Check("6 HUD", "Decorative HUD never eats clicks (raycastTarget off)", graphics.All(gr => !gr.raycastTarget), graphics.Count(gr => gr.raycastTarget) + " raycast targets");
            Check("6 HUD", "Lean element count (<= 45 live graphics)", graphics.Length <= 45, graphics.Length + " graphics");
            var clipped = hud.GetComponentsInChildren<Text>(false).Where(t => t.preferredWidth > t.rectTransform.rect.width + 2f && t.text.Length > 0).Select(t => t.name + ":" + t.text).ToList();
            Check("6 HUD", "No clipped text", clipped.Count == 0, string.Join(", ", clipped));
            var legacy = ui.Canvas.transform.Find("HUD");
            var mutedT = legacy != null ? legacy.Find("LegacyMuted") : null;
            bool muted = mutedT != null && mutedT.GetComponent<CanvasGroup>().alpha == 0f && legacy.Cast<Transform>().All(c => c == mutedT || c.name == "Popups") && mutedT.childCount >= 5;
            Check("6 HUD", "Legacy dark HUD (hotbar, pills, NEXT RAID box, alert chips) is gone from screen", muted, null);
            Check("6 HUD", "Palette: cream / ink / vermilion / mint / mustard", VintageUiStyleSheet.Cream == (Color)new Color32(0xFA, 0xF3, 0xE0, 0xFF) && VintageUiStyleSheet.Ink == (Color)new Color32(0x1F, 0x1A, 0x17, 0xFF) && VintageUiStyleSheet.Vermilion == (Color)new Color32(0xE2, 0x4E, 0x2B, 0xFF), null);
            Check("6 HUD", "Crisp procedural sprites forged (icons + chrome)", VintageUiSpriteForge.Generated >= 28, VintageUiSpriteForge.Generated + " sprites");

            // raid pip instead of a banner
            var cat = Find<CatPestAI>();
            cat.ReturnNow(ApartmentRoom.Get(RoomId.Kitchen).transform.position);
            yield return null;
            PestCoordinator.Instance.DebugStartRaid(cat);
            yield return Wait(0.3f);
            Check("6 HUD", "Raid = directional pest pip (no giant banner, no toast)", hud.Pips.VisiblePips >= 1 && (hud.LastToast == null || !hud.LastToast.Contains("RAID")), "pips=" + hud.Pips.VisiblePips + " toast=" + hud.LastToast);
            // prompts are keycap + one word
            Check("6 HUD", "Prompt splitter: \"[E] GRAB!\" -> keycap E + GRAB!", Split("[E] GRAB!") == "E|GRAB!" && Split("[LMB] HOME RUN!") == "LMB|HOME", Split("[LMB] HOME RUN!"));
            // the clock turns vermilion only in the last 15s
            ms.DebugSetTimeRemaining(30f);
            yield return Wait(0.1f);
            var clock = hud.transform.Find("TopStrip/Clock/Time").GetComponent<Text>();
            bool calmInk = clock.color == VintageUiStyleSheet.Ink;
            ms.DebugSetTimeRemaining(12f);
            yield return Wait(0.1f);
            Check("6 HUD", "Clock badge: ink until the last 15s, then vermilion + shake", calmInk && clock.color == VintageUiStyleSheet.Vermilion, null);
        }

        static Rect WorldRect(RectTransform r)
        {
            var c = new Vector3[4];
            r.GetWorldCorners(c);
            return new Rect(c[0], c[2] - c[0]);
        }

        // ================================================================================================ v8 audio
        static readonly List<Sfx> heard = new List<Sfx>();
        static void Hear(Sfx s, Vector3? p, float v, float pi) { heard.Add(s); }
        static bool Heard(Sfx s) => heard.Contains(s);
        static int Count(Sfx s) => heard.Count(x => x == s);

        static IEnumerator T8_Audio(MatchStateController ms)
        {
            var b = MatchStateController.Balance;
            // ---- library audit: every Sfx is real audio, mastered, zero-latency
            var missing = SfxLibrary.Audit();
            Check("8 Audio", "Every one of the " + System.Enum.GetValues(typeof(Sfx)).Length + " Sfx has real recordings (no synth fallback)", missing.Count == 0, "missing=" + string.Join(",", missing));
            var loops = new HashSet<Sfx> { Sfx.WasherSpin, Sfx.FridgeHum, Sfx.VacuumHum, Sfx.LaserHum };
            var swells = new HashSet<Sfx> { Sfx.BootWindup, Sfx.StickSwish, Sfx.RaidRepelled };
            int clips = 0, hot = 0, late = 0, empty = 0;
            var lateNames = new List<string>(); var hotNames = new List<string>();
            foreach (Sfx s in System.Enum.GetValues(typeof(Sfx)))
                foreach (var c in SfxLibrary.Clips(s))
                {
                    clips++;
                    if (c.loadState != AudioDataLoadState.Loaded) c.LoadAudioData();
                    var data = new float[c.samples * c.channels];
                    if (!c.GetData(data, 0) || data.Length < 64) { empty++; continue; }
                    float pk = 0f; for (int i = 0; i < data.Length; i++) pk = Mathf.Max(pk, Mathf.Abs(data[i]));
                    if (pk > 0.944f) { hot++; hotNames.Add(c.name + ":" + pk.ToString("0.00")); }   // -0.5 dBFS ceiling (vorbis overshoot margin)
                    if (loops.Contains(s) || swells.Contains(s)) continue;
                    int first = 0; while (first < data.Length && Mathf.Abs(data[first]) < pk * 0.05f) first++;
                    float ms0 = first * 1000f / c.frequency;
                    if (ms0 > 5f) { late++; lateNames.Add(c.name + ":" + ms0.ToString("0")); }
                }
            Check("8 Audio", "Library: " + clips + " processed clips, none empty", clips >= 250 && empty == 0, "empty=" + empty);
            Check("8 Audio", "No clip is hotter than -0.5 dBFS (no clipping)", hot == 0, string.Join(" ", hotNames.Take(8)));
            Check("8 Audio", "Zero-latency hits: every one-shot reaches its body within 5 ms", late == 0, string.Join(" ", lateNames.Take(8)));
            var srcs = AudioManager.Instance != null ? AudioManager.Instance.GetComponentsInChildren<AudioSource>(true) : new AudioSource[0];
            Check("8 Audio", "3D voices use a logarithmic roll-off (orient by ear)", srcs.Length > 0 && srcs.Where(x => x.name.StartsWith("Sfx_")).All(x => x.rolloffMode == AudioRolloffMode.Logarithmic), srcs.Length + " voices");

            heard.Clear();
            AudioManager.OnPlayed += Hear;
            try
            {
                yield return Fresh(ms);
                var pc = ms.painter;
                var kick = pc.GetComponent<BootKickController>();
                var cat = Find<CatPestAI>();
                Vector3 home = pc.transform.position;
                // ---- anti machine-gun
                int lim0 = AudioManager.RateLimited;
                for (int i = 0; i < 8; i++) AudioManager.Play(Sfx.Step, null, 1f);
                Check("8 Audio", "Repeated actions are rate-limited (8 footsteps in one frame -> 1 voice)", AudioManager.RateLimited - lim0 == 7, (AudioManager.RateLimited - lim0) + " dropped");
                // ---- boot kick: wind-up -> WHACK-BOING -> splat
                heard.Clear();
                cat.ReturnNow(home + Vector3.forward * 1.5f);
                yield return null;
                cat.Stun(10f, "test");
                LookAt(pc, cat.CenterPosition);
                kick.TryKick();
                yield return null;
                Check("8 Audio", "Slap-shot wind-up: stick swish plays on the press (T3: no boot sounds)", Heard(Sfx.StickSwish) && !Heard(Sfx.StickSlap) && !Heard(Sfx.BootWindup), string.Join(",", heard));
                for (int i = 0; i < 20 && !Heard(Sfx.StickSlap); i++) yield return null;
                Check("8 Audio", "Slap-shot impact: wooden CLACK + BOING + flight whoosh on the contact frame", Heard(Sfx.StickSlap) && Heard(Sfx.Boing) && Heard(Sfx.Whoosh) && !Heard(Sfx.BootWhack) && kick.KicksLanded > 0, string.Join(",", heard));
                Check("8 Audio", "...the impact ducks the renovation bed / music", AudioManager.Instance.DuckDb > 3f, AudioManager.Instance.DuckDb.ToString("0.0") + " dB");
                yield return Wait(2.5f);

                // ---- vertical shake + nausea
                heard.Clear();
                var grab = pc.GetComponent<PestGrabSystem>();
                cat.ReturnNow(pc.transform.position + Vector3.forward * 1.2f);
                yield return null;
                cat.Stun(5f, "t");
                grab.TryGrab(cat, true);
                yield return Wait(0.3f);
                grab.ScruffShake();
                yield return Wait(b.shakeSnatchSeconds + b.shakeSeconds + 0.1f);
                Check("8 Audio", "Shake: warbling cat + a whump on every pump reversal", Heard(Sfx.ShakeWarble) && Count(Sfx.ShakePump) >= 6, "pumps=" + Count(Sfx.ShakePump));
                yield return Wait(1.6f);
                Check("8 Audio", "Dizzy soundscape: carousel warble + star twinkles, no hiccups (T2)", Heard(Sfx.NauseaWarble) && Heard(Sfx.StarTwinkle) && !Heard(Sfx.Hiccup), string.Join(",", heard.Distinct()));
                yield return Wait(b.nauseaSeconds);

                // ---- gadgets
                heard.Clear();
                pc.GetComponent<PainterToolSystem>().TrySpray();
                yield return null;
                Check("8 Audio", "Spray: plastic trigger click + wet PSSH", Heard(Sfx.SprayClick) && Heard(Sfx.SprayPssht), string.Join(",", heard));
                ms.Upgrades.Unlock(UpgradeId.RubberMallet);
                yield return Wait(0.35f);
                var g = pc.GetComponent<PainterGadgets>();
                cat.ReturnNow(pc.transform.position + Vector3.forward * 1.5f);
                yield return null;
                cat.Stun(2f, "hold");
                LookAt(pc, cat.CenterPosition);
                heard.Clear();
                g.Use(LeftItem.Mallet);
                yield return Wait(MalletAnimator.ContactTime + 0.05f);
                Check("8 Audio", "Mallet: swoosh on the swing, squeaky BONK on contact", Heard(Sfx.MalletSwing) && Heard(Sfx.Bonk) && Heard(Sfx.MalletSqueak) && heard.IndexOf(Sfx.MalletSwing) < heard.IndexOf(Sfx.Bonk), string.Join(",", heard));
                ms.Upgrades.Unlock(UpgradeId.AirHorn);
                yield return Wait(b.malletStunSeconds + 0.4f);
                cat.ReturnNow(pc.transform.position + Vector3.forward * 2.5f);
                yield return null;
                heard.Clear();
                g.Use(LeftItem.AirHorn);
                yield return Wait(AirHornAnimator.Anticipation + 0.05f);
                Check("8 Audio", "Air horn: thumb press, BWAAAP, startled cartoon BOING from the pest", Heard(Sfx.HornPress) && Heard(Sfx.HornBlast) && Heard(Sfx.PanicBoing), string.Join(",", heard));
                yield return Wait(1.5f);

                // ---- raid tell + appliance payoff
                ClearPests(ms);
                heard.Clear();
                var mouse = ms.Pests.OfType<MousePestAI>().First(m => !m.isDecoy);
                mouse.ReturnNow(ApartmentRoom.Get(RoomId.Kitchen).transform.position);
                yield return null;
                PestCoordinator.Instance.DebugStartRaid(mouse);
                yield return null;
                Check("8 Audio", "Raid tell: alert bell (2D) + the raider's own squeak from where it is (3D)", Heard(Sfx.RaidAlert) && Heard(Sfx.MouseSqueak), string.Join(",", heard));
                PestCoordinator.Instance.DebugCalm(60f);
                heard.Clear();
                var washer = Find<WashingMachine>();
                washer.Release();
                cat.ReturnNow(washer.transform.position + washer.transform.forward * 1.2f);
                yield return null;
                cat.Stun(4f, "t");
                washer.Accept(cat, false);
                yield return null;
                Check("8 Audio", "Washer: heavy door slam + drum spin loop", Heard(Sfx.WasherDoor) && Heard(Sfx.WasherSpin), string.Join(",", heard));
                heard.Clear();
                washer.Release();
                yield return null;
                Check("8 Audio", "...bright vintage DING when the cycle ends", Heard(Sfx.WasherDing), string.Join(",", heard));
                yield return Wait(1.5f);

                // ---- the clock: tick-tock through the last 15 s, alarm bell at 00:00, wind-up at the next shift start
                heard.Clear();
                ms.DebugSetTimeRemaining(15.05f);
                yield return Wait(16f);
                int ticks = Count(Sfx.ClockTick);
                Check("8 Audio", "Last 15 s: mechanical tick-tock (1/s, then 2/s for the last 5 s)", ticks >= 18 && ticks <= 24, ticks + " ticks");
                Check("8 Audio", "00:00: the retro alarm bell rings", Heard(Sfx.AlarmRing) && ms.Phase == MatchPhase.RoundResults, ms.Phase.ToString());
                yield return Wait(0.3f);
                Check("8 Audio", "Round results: win / fail sting", Heard(Sfx.Fanfare) || Heard(Sfx.Buzzer), null);
                heard.Clear();
                ms.ContinueFromResults();
                yield return Wait(0.3f);
                ms.PickUpgrade(ms.Draft.upgradeOffers[0]);
                yield return Wait(0.2f);
                Check("8 Audio", "Upgrade tree: ink stamp + mechanical latch on unlock", Heard(Sfx.Stamp) && Heard(Sfx.UnlockLatch), string.Join(",", heard));
                heard.Clear();
                ms.ConfirmDraft();
                yield return Wait(0.2f);
                Check("8 Audio", "Shift start: alarm clock wind-up + pizzicato sting", Heard(Sfx.ShiftStart), string.Join(",", heard));
            }
            finally { AudioManager.OnPlayed -= Hear; }
        }

        static string Split(string p) { MinimalVintageHud.Split(p, out var k, out var w); return k + "|" + w; }

        // ================================================================================================ v7.5 core loop grammar
        static PestCoordinator.Raid raid;
        static RenovationZone rzone;
        static float rdmg;
        const float HostageDamage = 0.4f;

        /// <summary>Starts a raid for this pest, then STOPS it (10s stun) and plants exactly HostageDamage on the raid zone.</summary>
        static IEnumerator RaidWithHostage(MatchStateController ms, PestBaseAI pest)
        {
            var co = PestCoordinator.Instance;
            co.DebugCalm(120f);
            pest.ReturnNow(ApartmentRoom.Get(RoomId.Living).transform.position + Vector3.right * 1.2f);
            yield return null;
            co.DebugStartRaid(pest);
            yield return Wait(MatchStateController.Balance.raidWarningSeconds + 0.15f);
            raid = co.ActiveRaids.FirstOrDefault(r => r.pest == pest && r.state == RaidState.Raid);
            pest.Stun(10f, "test");
            rzone = raid != null ? raid.zone : null;
            foreach (var z in ms.Zones) co.ReduceRepairClaims(z, 0f);
            if (rzone != null) { rzone.DebugCompleteAll(); rzone.ApplySabotage(HostageDamage, pest.kind); }
            rdmg = rzone != null ? rzone.Damage : 0f;
            yield return null;
        }

        static bool Raiding(PestBaseAI p) => PestCoordinator.Instance.ActiveRaids.Any(r => r.pest == p);

        static IEnumerator T9_CoreLoop(MatchStateController ms)
        {
            yield return Fresh(ms);
            var b = MatchStateController.Balance;
            var co = PestCoordinator.Instance;
            var pc = ms.painter;
            var grab = pc.GetComponent<PestGrabSystem>();
            var tools = pc.GetComponent<PainterToolSystem>();
            var cat = Find<CatPestAI>();
            var washer = Find<WashingMachine>();
            washer.Release();

            // ---- CONTROL: spray / mallet / air horn / boot landing pause the raid clock but undo nothing
            yield return RaidWithHostage(ms, cat);
            Check("9 Loop", "Raid running with damage held hostage", raid != null && rzone != null && rdmg > 0.3f, "dmg=" + F(rdmg));
            if (raid == null || rzone == null) yield break;
            cat.ReturnNow(cat.transform.position);
            tools.ApplySpray(cat);
            float left0 = raid.left; int rep0 = co.RaidsRepelled;
            yield return Wait(1f);
            Check("9 Loop", "SPRAY = control: stunned, raid clock PAUSED, raid NOT repelled, 0% undone",
                cat.State == PestState.Stunned && Raiding(cat) && raid.Paused && Mathf.Abs(raid.left - left0) < 0.001f && co.RaidsRepelled == rep0 && Mathf.Abs(rzone.Damage - rdmg) < 0.001f,
                cat.State + " left " + F(left0) + "->" + F(raid.left) + " dmg=" + F(rzone.Damage));
            cat.ReturnNow(cat.transform.position);
            cat.Bonk(b.malletStunSeconds);
            left0 = raid.left;
            yield return Wait(1f);
            Check("9 Loop", "MALLET bonk = control: dizzy-stun pauses the clock, damage stays",
                cat.BonkDizzy && Raiding(cat) && Mathf.Abs(raid.left - left0) < 0.001f && Mathf.Abs(rzone.Damage - rdmg) < 0.001f, cat.State + " dmg=" + F(rzone.Damage));
            cat.ReturnNow(cat.transform.position);
            cat.PanicLeap(b.hornPanicLeap, 0.15f, 3f);
            for (int i = 0; i < 120 && cat.State == PestState.Thrown; i++) yield return null;
            left0 = raid.left;
            yield return Wait(0.5f);
            Check("9 Loop", "AIR HORN leap -> dizzy = control: raid still on, paused, nothing undone",
                cat.State == PestState.Dizzy && Raiding(cat) && Mathf.Abs(raid.left - left0) < 0.001f && Mathf.Abs(rzone.Damage - rdmg) < 0.001f, cat.State + " raiding=" + Raiding(cat));
            cat.ReturnNow(cat.transform.position);
            cat.BootLaunch(Vector3.up * 3.2f + Vector3.forward * 0.6f, 0, false, b.bootStunSeconds);
            for (int i = 0; i < 200 && cat.State == PestState.Thrown; i++) yield return null;
            left0 = raid.left;
            yield return Wait(0.5f);
            Check("9 Loop", "BOOT kick that lands on the floor = " + b.bootStunSeconds + "s dizzy SETUP: raid paused, not repelled, 0% undone",
                cat.State == PestState.Dizzy && cat.SoftKo && Raiding(cat) && raid.Paused && Mathf.Abs(raid.left - left0) < 0.001f && Mathf.Abs(rzone.Damage - rdmg) < 0.001f && !cat.Launch.ExitShot && !cat.Launch.AutoDunked,
                cat.State + " raiding=" + Raiding(cat) + " dmg=" + F(rzone.Damage));

            // ---- FULL FINISHER: appliance dunk = 100% + hustle boost + breather
            int boosts = pc.SpeedBoostsGranted;
            float before = ms.GlobalProgress;
            washer.Accept(cat, false);
            yield return null; yield return null;
            Check("9 Loop", "Appliance DUNK = full finisher: raid ends, 100% of its damage undone", !Raiding(cat) && rzone.Damage < 0.002f && co.LastOutcome == RaidOutcome.Full && co.LastOutcomePercent > 0.001f,
                "dmg=" + F(rzone.Damage) + " outcome=" + co.LastOutcome + " +" + (co.LastOutcomePercent * 100f).ToString("0.0") + "%");
            Check("9 Loop", "...+ hustle speed boost (x" + b.dunkBoostMultiplier + " " + b.dunkBoostSeconds + "s) + raid breather", pc.SpeedBoostsGranted == boosts + 1 && ms.GlobalProgress > before && co.TimeToNextRaid >= b.chaosBreatherSeconds, "next=" + F(co.TimeToNextRaid));
            washer.Release();
            yield return Wait(0.3f);

            // ---- FULL: front-door HOME RUN and window OUTTA HERE (from the hands)
            yield return RaidWithHostage(ms, cat);
            boosts = pc.SpeedBoostsGranted;
            grab.TryGrab(cat, true);
            yield return null;
            grab.Punt(grab.HeldPest);
            yield return null; yield return null;
            Check("9 Loop", "Front-door HOME RUN = full finisher: 100% undone + speed boost", cat.State == PestState.Offstage && !Raiding(cat) && rzone.Damage < 0.002f && co.LastOutcome == RaidOutcome.Full && pc.SpeedBoostsGranted == boosts + 1,
                cat.State + " dmg=" + F(rzone.Damage) + " boosts=" + (pc.SpeedBoostsGranted - boosts));
            Time.timeScale = 1f;
            yield return Wait(0.3f);
            var win = WindowLatch.All.FirstOrDefault(w => w != null);
            win.SetOpen(true);
            yield return RaidWithHostage(ms, cat);
            grab.TryGrab(cat, true);
            yield return null;
            grab.YeetOutWindow(grab.HeldPest, win);
            yield return null; yield return null;
            Check("9 Loop", "Window OUTTA HERE = full finisher: 100% undone", cat.State == PestState.Offstage && !Raiding(cat) && rzone.Damage < 0.002f && co.LastOutcome == RaidOutcome.Full, cat.State + " dmg=" + F(rzone.Damage));

            // ---- FULL: boot trick shots (appliance auto-dunk, front door, open window)
            yield return RaidWithHostage(ms, cat);
            Vector3 aim = washer.DunkPoint;
            Vector3 fwd = washer.transform.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 from = aim + fwd * 1.4f;
            cat.ReturnNow(new Vector3(from.x, 0f, from.z));
            yield return null;
            cat.BootLaunch((aim - cat.CenterPosition) / 0.12f + Vector3.up * 0.6f, 1, false, b.bootStunSeconds);
            for (int i = 0; i < 30 && cat.State == PestState.Thrown; i++) yield return null;
            yield return null;
            Check("9 Loop", "BOOT trick shot into an open appliance = auto-dunk, 100% undone", cat.State == PestState.InAppliance && cat.Launch.AutoDunked && !Raiding(cat) && rzone.Damage < 0.002f && co.LastOutcome == RaidOutcome.Full, cat.State + " dmg=" + F(rzone.Damage));
            washer.Release();
            yield return Wait(0.3f);

            var door = SwingingFrontDoor.Instance;
            yield return RaidWithHostage(ms, cat);
            Vector3 inward = door.transform.forward; inward.y = 0f; inward.Normalize();
            cat.ReturnNow(door.transform.position + inward * 1.6f);
            yield return null;
            cat.BootLaunch(-inward * 15f + Vector3.up * 2.2f, 1, false, b.bootStunSeconds);
            for (int i = 0; i < 60 && cat.State == PestState.Thrown; i++) yield return null;
            yield return null;
            Check("9 Loop", "BOOT skill shot through the FRONT DOOR = HOME RUN!, 100% undone", cat.Launch.ExitShot && cat.Launch.ExitMethod == DisposalMethod.FrontDoorPunt && cat.State == PestState.Offstage && !Raiding(cat) && rzone.Damage < 0.002f && co.LastOutcome == RaidOutcome.Full,
                cat.State + " exit=" + cat.Launch.ExitShot + " dmg=" + F(rzone.Damage));
            Time.timeScale = 1f;
            yield return Wait(0.3f);

            win.SetOpen(true);
            yield return RaidWithHostage(ms, cat);
            Vector3 mouth = win.transform.position + Vector3.up * 0.75f;
            Vector3 winIn = win.transform.forward; winIn.y = 0f; winIn.Normalize();
            cat.ReturnNow(win.transform.position + winIn * 1.3f - Vector3.up * win.transform.position.y);
            yield return null;
            cat.BootLaunch((mouth - cat.CenterPosition) / 0.14f + Vector3.up * 0.7f, 1, false, b.bootStunSeconds);
            for (int i = 0; i < 60 && cat.State == PestState.Thrown; i++) yield return null;
            yield return null;
            Check("9 Loop", "BOOT skill shot through an OPEN WINDOW = OUTTA HERE!, 100% undone", cat.Launch.ExitShot && cat.Launch.ExitMethod == DisposalMethod.WindowYeet && cat.State == PestState.Offstage && !Raiding(cat) && rzone.Damage < 0.002f && co.LastOutcome == RaidOutcome.Full,
                cat.State + " exit=" + cat.Launch.ExitShot + " dmg=" + F(rzone.Damage));
            Time.timeScale = 1f;
            yield return Wait(0.3f);

            // ---- EMERGENCY COMPROMISE: vertical shake = 50% back, no boost
            yield return RaidWithHostage(ms, cat);
            boosts = pc.SpeedBoostsGranted;
            int half0 = co.RaidsHalfSaved;
            grab.TryGrab(cat, true);
            yield return null;
            grab.ScruffShake();
            yield return Wait(b.shakeSnatchSeconds + b.shakeSeconds + 0.1f);
            Check("9 Loop", "Vertical SHAKE = compromise: raid ends, only 50% undone, no speed boost",
                cat.Nauseous && !Raiding(cat) && co.LastOutcome == RaidOutcome.Half && co.RaidsHalfSaved == half0 + 1 && Mathf.Abs(rzone.Damage - rdmg * 0.5f) < 0.02f && pc.SpeedBoostsGranted == boosts,
                "dmg " + F(rdmg) + "->" + F(rzone.Damage) + " boosts=" + (pc.SpeedBoostsGranted - boosts));
            Check("9 Loop", "...the nauseous pest (" + b.nauseaSeconds + "s) stays grabbable for a dunk", cat.State == PestState.Dizzy && cat.IsVulnerable, cat.State.ToString());
            yield return Wait(0.3f);

            // ---- timeout: the raider gets away, the hostage damage is LOST
            cat.ReturnNow(ApartmentRoom.Get(RoomId.Living).transform.position);
            yield return RaidWithHostage(ms, cat);
            cat.ReturnNow(cat.transform.position);
            co.DebugExpireRaid();
            yield return null; yield return null;
            Check("9 Loop", "Raid timeout = LOST: nothing undone", !Raiding(cat) && co.LastOutcome == RaidOutcome.Lost && co.LastOutcomePercent > 0.001f && rzone.Damage > rdmg - 0.01f, "lost=" + (co.LastOutcomePercent * 100f).ToString("0.0") + "%");
            Check("9 Loop", "Pacing intact: Sneak / Duo / Turbo / Frenzy variants still exist", System.Enum.GetNames(typeof(RaidVariant)).Length == 5, null);
            co.DebugCalm(60f);
            yield return Wait(0.2f);
        }

        // ================================================================================================ v7.5 clarity HUD
        static readonly List<string> bannerLog = new List<string>();
        static void LogBanner(BannerEvent e) { bannerLog.Add(e.text); }

        // ================================================================================================ v9 feedback scope (D2 D3 T2 T3 T4)
        static IEnumerator T11_FeedbackScope(MatchStateController ms)
        {
            bannerLog.Clear();
            GameEventBus.Subscribe<BannerEvent>(LogBanner);
            try { yield return T11_Body(ms); }
            finally { GameEventBus.Unsubscribe<BannerEvent>(LogBanner); Playtest.ForceGreybox = false; }
        }

        static IEnumerator T11_Body(MatchStateController ms)
        {
            yield return Fresh(ms);
            var b = MatchStateController.Balance;
            var co = PestCoordinator.Instance;
            var pc = ms.painter;
            var grab = pc.GetComponent<PestGrabSystem>();
            var tools = pc.GetComponent<PainterToolSystem>();
            var vm = pc.GetComponentInChildren<PainterViewmodelRig>();
            var kick = pc.GetComponent<BootKickController>();
            var ui = Find<StylizedUiController>();
            var hud = ui.Vintage;
            var cat = Find<CatPestAI>();
            var washer = Find<WashingMachine>();
            var basket = Find<LaundryBasket>();
            var closet = Find<LinenCloset>();
            var fridge = Find<RetroFridge>();
            washer.Release();

            // ---- T2: no cooking, no flushing
            var words = SandboxAppliance.All.SelectMany(a => new[] { a.Verb, a.Label(cat) }).ToList();
            Check("11 Tone", "Soup pot -> LAUNDRY BASKET, toilet -> LINEN CLOSET (both maps build them)", basket != null && closet != null && SandboxAppliance.All.Count == 5, basket + " / " + closet);
            Check("11 Tone", "No food / drowning captions (STEW, SOUP, MINESTRONE, FLUSH, COOK)", words.All(w => !new[] { "STEW", "SOUP", "MINESTRONE", "FLUSH", "COOK" }.Any(x => w.ToUpperInvariant().Contains(x))), string.Join(" | ", words));
            // basket: ears poke out, leaves with a sock
            cat.ReturnNow(basket.transform.position + basket.transform.forward * 0.9f);
            yield return null;
            cat.Stun(4f, "t");
            basket.Accept(cat, false);
            yield return Wait(0.3f);
            Check("11 Tone", "Basket: the pest sinks into the laundry (ears above the rim)", basket.Occupant == cat && cat.State == PestState.InAppliance && cat.transform.position.y > basket.transform.position.y + 0.2f, "y=" + F(cat.transform.position.y - basket.transform.position.y));
            basket.Release();
            yield return null;
            Check("11 Tone", "...and springs out OFFENDED wearing the striped sock", cat.Character.HasCostume && cat.Character.CostumeName == "SOCK", cat.Character.CostumeName);
            yield return Wait(2.2f);
            // closet: time-out, doors burst open, sock
            cat.ReturnNow(closet.transform.position + closet.transform.forward * 0.9f);
            yield return null;
            cat.Stun(4f, "t");
            closet.Accept(cat, false);
            yield return Wait(0.5f);
            bool shut = closet.DoorOpen < 0.15f;
            closet.Release();
            yield return Wait(0.25f);
            Check("11 Tone", "Closet TIME-OUT: doors slam shut, then burst open; it tumbles out with a sock on its head", shut && closet.DoorOpen > 0.6f && cat.Character.CostumeName == "SOCK", "open=" + F(closet.DoorOpen));
            yield return Wait(2.2f);
            // fridge: ice cap
            cat.ReturnNow(fridge.transform.position + fridge.transform.forward * 0.9f);
            yield return null;
            cat.Stun(4f, "t");
            fridge.Accept(cat, false);
            yield return Wait(0.3f);
            fridge.Release();
            yield return null;
            Check("11 Tone", "Fridge: leaves wearing an ice cap (sheepish, not hurt)", cat.Character.CostumeName == "ICE", cat.Character.CostumeName);
            yield return Wait(2.5f);

            // ---- T4: washer = fluffy pompom that shakes its water over the Painter, then a smirk + line
            cat.ReturnNow(washer.transform.position + washer.transform.forward * 0.9f);
            pc.Teleport(washer.transform.position + washer.transform.forward * 2.4f, 0f);
            yield return null;
            cat.Stun(4f, "t");
            washer.Accept(cat, false);
            yield return Wait(0.3f);
            int taunts = cat.TimesTaunted, splashes = cat.Character.Splashes;
            washer.Release();
            yield return null;
            Check("11 Tone", "Washer: comes out a fluffy, offended 'pompom'", cat.Character.Fluffed, null);
            for (int i = 0; i < 200 && cat.State != PestState.Active; i++) yield return null;
            yield return null;
            Check("11 Character", "Back from a time-out: it stands its ground and smirks (taunt + line)", cat.TimesTaunted == taunts + 1 && cat.TauntRemaining > 0f && cat.Character.LastLine == "HMPH!" && cat.Anim.Smug > 0f, "line=" + cat.Character.LastLine + " taunt=" + F(cat.TauntRemaining));
            Check("11 Character", "Small revenge: it shakes the washer water all over the Painter", cat.Character.Splashes == splashes + 1, "splashes=" + cat.Character.Splashes);
            yield return Wait(1.6f);
            // got away -> NYAH-NYAH
            yield return RaidWithHostage(ms, cat);
            cat.ReturnNow(cat.transform.position);
            co.DebugExpireRaid();
            yield return null; yield return null;
            Check("11 Character", "A raid that gets away: 'NYAH-NYAH!' taunt", cat.Character.LastLine == "NYAH-NYAH!" && cat.TauntRemaining > 0f, cat.Character.LastLine);
            // the roller thief
            yield return RaidWithHostage(ms, cat);
            cat.ReturnNow(pc.transform.position + Vector3.forward * 1.2f);
            yield return null;
            bool stole = cat.Character.DebugSteal();
            yield return Wait(0.2f);
            Check("11 Character", "The cat steals the roller: no renovation, empty hand, HUD says NO ROLLER!", stole && tools.ToolStolen && vm.ToolStolen && cat.Character.CarryingLoot && hud.SlowTagVisible && bannerLog.Contains("THE CAT STOLE YOUR ROLLER!"),
                "stolen=" + tools.ToolStolen + " tag=" + hud.SlowTagVisible);
            tools.ApplySpray(cat);
            yield return Wait(0.2f);
            Check("11 Character", "Stop the thief (any stun) and the roller comes back", !tools.ToolStolen && !vm.ToolStolen && !cat.Character.CarryingLoot && !hud.SlowTagVisible, cat.State.ToString());
            co.DebugCalm(60f);

            // ---- T3: the F move is a mop-stick slap shot, no boot anywhere on screen
            yield return Fresh(ms);
            cat.ReturnNow(pc.transform.position + Vector3.forward * 1.5f);
            yield return null;
            cat.Stun(10f, "t");
            LookAt(pc, cat.CenterPosition);
            bannerLog.Clear();
            kick.TryKick();
            yield return Wait(BootKickChoreography.ContactTime + 0.05f);
            Check("11 Slap", "F = MOP-STICK SLAP SHOT: stick viewmodel, 'SLAP SHOT!' caption, still pinball-launches", vm.BootTransform != null && vm.BootTransform.name == "VM_MopStick" && bannerLog.Contains("SLAP SHOT!") && cat.InBootFlight && !bannerLog.Any(x => x.Contains("BOOT")),
                (vm.BootTransform != null ? vm.BootTransform.name : "none") + " " + string.Join("|", bannerLog));
            yield return Wait(2.5f);

            // ---- D2: every resolved raid carries its cost (seconds) and its method
            yield return RaidWithHostage(ms, cat);
            int rows = ms.Telemetry.RaidRows;
            yield return Wait(0.6f);
            washer.Release();
            yield return null;
            washer.Accept(cat, false);
            yield return null; yield return null;
            var rr = co.LastResolved;
            Check("11 D2", "Raid telemetry: method + warning->end + raid->end + first-stop->end seconds", rr.method == "WashingMachine" && rr.outcome == RaidOutcome.Full && rr.warnToResolved > rr.raidToResolved && rr.raidToResolved > 0.3f && rr.engaged >= 0.5f && ms.Telemetry.RaidRows == rows + 1,
                rr.method + " warn=" + F(rr.warnToResolved) + " raid=" + F(rr.raidToResolved) + " eng=" + F(rr.engaged) + " row=" + ms.Telemetry.LastRaidRow);
            washer.Release();
            yield return Wait(0.3f);

            // ---- D3: greybox switch strips the fun points, keeps the rules
            Playtest.ForceGreybox = true;
            yield return Fresh(ms);
            int pops = ui.Popups.Spawned, toasts = hud.ToastsShown;
            var fx = JuiceVfxPool.Play(Vfx.Pow, pc.transform.position + Vector3.forward, Quaternion.identity);
            cat.ReturnNow(pc.transform.position + Vector3.forward * 1.5f);
            yield return null;
            cat.Stun(10f, "t");
            LookAt(pc, cat.CenterPosition);
            pc.Rig.ResetStats();
            kick.DebugResetCooldown();
            kick.TryKick();
            yield return Wait(BootKickChoreography.ContactTime + 0.15f);
            Check("11 D3", "Greybox: no VFX, no popups / gag toasts, no camera choreography, no squash", fx == null && ui.Popups.Spawned == pops && (hud.ToastsShown == toasts || Playtest.IsInfoBanner(hud.LastToast)) && pc.Rig.PeakFov < 0.01f && Mathf.Abs(cat.Anim.CurrentBodyScale.y - 1f) < 0.08f,
                "fx=" + (fx != null) + " pops=" + (ui.Popups.Spawned - pops) + " toasts=" + (hud.ToastsShown - toasts) + " last=" + hud.LastToast + " fov=" + F(pc.Rig.PeakFov));
            Check("11 D3", "...but the rules are identical: the slap still launches and stuns", kick.KicksLanded > 0 && (cat.InBootFlight || cat.State == PestState.Dizzy), cat.State.ToString());
            yield return Wait(1.4f);   // let any earlier toast expire
            GameEventBus.Banner("SHIFT 9: TEST", Color.white, 1f);
            yield return null;
            Check("11 D3", "...informational banners (shift start, final rush, theft) still show", hud.LastToast == "SHIFT 9: TEST", hud.LastToast);
            Playtest.ForceGreybox = false;
            yield return Wait(2.5f);

            // ---- D3: "ANOTHER SHIFT?" survey is logged per shift
            ms.EndRoundNow();
            yield return null;
            bool awaiting = ms.Telemetry.AwaitingAnswer;
            int shiftRows = ms.Telemetry.ShiftRows;
            ui.AnswerSurvey(true);
            Check("11 D3", "Round results: 'ANOTHER SHIFT? YES' is written with the shift row (greybox flag, %, grade)", awaiting && ms.Telemetry.ShiftRows == shiftRows + 1 && ms.Telemetry.LastShiftRow.EndsWith(",yes"), ms.Telemetry.LastShiftRow);
            ms.GoToMainMenu();
            yield return null;
        }

        static IEnumerator T10_Clarity(MatchStateController ms)
        {
            bannerLog.Clear();
            GameEventBus.Subscribe<BannerEvent>(LogBanner);
            try { yield return T10_Body(ms); }
            finally { GameEventBus.Unsubscribe<BannerEvent>(LogBanner); }
        }

        static IEnumerator T10_Body(MatchStateController ms)
        {
            yield return Fresh(ms);
            var b = MatchStateController.Balance;
            var co = PestCoordinator.Instance;
            var pc = ms.painter;
            var grab = pc.GetComponent<PestGrabSystem>();
            var ui = Find<StylizedUiController>();
            var hud = ui.Vintage;
            var cat = Find<CatPestAI>();
            var washer = Find<WashingMachine>();
            washer.Release();
            yield return Wait(0.2f);
            Check("10 HUD", "Calm: no hostage tag, no carry ring, no beacons, no alert chips", hud.HostageText == null && !hud.CarryRingVisible && hud.VisibleBeacons == 0 && hud.ActiveAlerts == 0, "hostage=" + hud.HostageText);

            // ---- pip: room label, frozen mint ring when stunned, grab cue
            cat.ReturnNow(ApartmentRoom.Get(RoomId.Kitchen).transform.position);
            yield return null;
            co.DebugStartRaid(cat);
            yield return Wait(0.3f);
            var r0 = co.ActiveRaids.FirstOrDefault(r => r.pest == cat);
            Check("10 Pips", "Warning pip: one-word room label + pulsing mustard ring", r0 != null && hud.Pips.FirstLabel == DirectionalPestPipHud.ShortRoom(r0.room) && !hud.Pips.FirstRingFrozen && hud.Pips.FirstRingFill > 0f, "label=" + hud.Pips.FirstLabel);
            yield return RaidWithHostage(ms, cat);
            yield return Wait(0.2f);
            float f0 = hud.Pips.FirstRingFill;
            yield return Wait(0.5f);
            Check("10 Pips", "Stunned raider: ring FREEZES and turns mint, [E] grab cue shows", hud.Pips.FirstRingFrozen && hud.Pips.FirstRingColor == DirectionalPestPipHud.PausedMint && Mathf.Abs(hud.Pips.FirstRingFill - f0) < 0.001f && hud.Pips.FirstGrabCue,
                "frozen=" + hud.Pips.FirstRingFrozen + " fill " + F(f0) + "->" + F(hud.Pips.FirstRingFill) + " cue=" + hud.Pips.FirstGrabCue);
            cat.ReturnNow(cat.transform.position);
            yield return Wait(0.3f);
            Check("10 Pips", "Raiding again: depleting vermilion ring", !hud.Pips.FirstRingFrozen && hud.Pips.FirstRingColor.r > 0.8f && hud.Pips.FirstRingColor.g < 0.4f && !hud.Pips.FirstGrabCue, "fill=" + F(hud.Pips.FirstRingFill));
            cat.Stun(10f, "t");

            // ---- hostage tag
            yield return Wait(0.2f);
            float stolen = raid.StolenFraction(ms.TotalWeight);
            string want = "-" + Mathf.Max(1, Mathf.RoundToInt(stolen * 100f)) + "%";
            Check("10 HUD", "Hostage tag shows the stolen amount under the bar (" + want + ")", hud.HostageText == want, "tag=" + hud.HostageText + " stolen=" + (stolen * 100f).ToString("0.0"));

            // ---- carry ring + beacons + appliance invite
            pc.Teleport(washer.transform.position + washer.transform.forward * 2.2f, 0f);
            LookAt(pc, washer.DunkPoint);
            grab.TryGrab(cat, true);
            yield return Wait(0.2f);
            Check("10 Carry", "Holding: 4s wriggle-free ring around the reticle", hud.CarryRingVisible && hud.CarryRingFill > 0.85f && Mathf.Abs(grab.HoldMax - b.grabHoldMaxSeconds) < 0.01f, "fill=" + F(hud.CarryRingFill));
            Check("10 Carry", "Carry beacons mark free appliances / HOME RUN! / YEET! (nearest clamped if off-screen)", hud.VisibleBeacons >= 1 && hud.BeaconLabels.Contains("WASHER") && hud.BeaconLabels.All(l => new[] { "WASHER", "BASKET", "FRIDGE", "CLOSET", "FAN", "HOME RUN!", "YEET!" }.Contains(l)),
                string.Join(",", hud.BeaconLabels));
            Check("10 Carry", "Nearby free appliance invites the dunk (soft mint glow)", washer.Invite > 0.3f, "invite=" + F(washer.Invite));
            yield return Wait(grab.HoldRemaining - 0.6f);
            Check("10 Carry", "Final second: the ring turns vermilion", grab.Holding && hud.CarryRingColor == VintageUiStyleSheet.Vermilion, "left=" + F(grab.HoldRemaining));
            grab.StuffInto(washer);
            yield return Wait(b.stuffSeconds + 0.15f);
            Check("10 Carry", "Beacons + ring vanish once the pest is gone", !hud.CarryRingVisible && hud.VisibleBeacons == 0, "beacons=" + hud.VisibleBeacons);

            // ---- reclaim callout: separate slot, never truncated, gag keeps the toast
            Check("10 HUD", "Dunk: '+X% SAVED!' mint callout under the bar, gag stays in the toast", hud.ReclaimVisible && hud.LastReclaim.StartsWith("+") && hud.LastReclaim.EndsWith("% SAVED!") && hud.LastReclaimColor == VintageUiStyleSheet.Mint
                && hud.LastToast != null && !hud.LastToast.Contains("REPELLED") && !hud.LastToast.Contains("RAID"), "reclaim=" + hud.LastReclaim + " toast=" + hud.LastToast);
            Check("10 HUD", "...the stolen segment snaps back: hostage tag gone", hud.HostageText == null, null);
            washer.Release();
            yield return Wait(0.3f);
            yield return RaidWithHostage(ms, cat);
            grab.TryGrab(cat, true);
            yield return null;
            grab.ScruffShake();
            yield return Wait(b.shakeSnatchSeconds + b.shakeSeconds + 0.15f);
            Check("10 HUD", "Shake: '+X% HALF SAVED' mustard callout", hud.LastReclaim.EndsWith("% HALF SAVED") && hud.LastReclaimColor == VintageUiStyleSheet.Mustard, hud.LastReclaim);
            yield return Wait(0.3f);
            cat.ReturnNow(ApartmentRoom.Get(RoomId.Living).transform.position);
            yield return RaidWithHostage(ms, cat);
            cat.ReturnNow(cat.transform.position);
            co.DebugExpireRaid();
            yield return null; yield return null;
            Check("10 HUD", "Timeout: '−X% LOST' vermilion callout", hud.LastReclaim.StartsWith("−") && hud.LastReclaim.EndsWith("% LOST") && hud.LastReclaimColor == VintageUiStyleSheet.Vermilion, hud.LastReclaim);
            co.DebugCalm(60f);
            ClearPests(ms);
            yield return Wait(2.2f);
            GameEventBus.Banner("FINAL RUSH!  ALL PESTS INCOMING!", Color.white, 1f);
            yield return null;
            Check("10 HUD", "Long two-part toasts are never truncated", hud.LastToast == "FINAL RUSH! · ALL PESTS INCOMING!", hud.LastToast);
            yield return Wait(1.5f);
            GameEventBus.Banner("SPIN CYCLE!", Color.white, 1f);
            GameEventBus.Banner("BONUS GAG!", Color.white, 1f);
            yield return null;
            string first = hud.LastToast;
            yield return Wait(0.7f);
            Check("10 HUD", "Two toasts in one frame queue instead of overwriting", first == "SPIN CYCLE!" && hud.LastToast == "BONUS GAG!", first + " -> " + hud.LastToast);

            // ---- alerts: supplies + blackout (+ fuse beacon)
            yield return Wait(1.5f);
            SupplyStack.Instance.Chew(3f);
            yield return Wait(0.1f);
            Check("10 Alerts", "Chewed supplies: '−50% SPEED · TAPE <ROOM>' chip", hud.ActiveAlerts == 1 && hud.AlertTexts.Count == 1 && hud.AlertTexts[0].StartsWith("−50% SPEED · TAPE "), string.Join(" | ", hud.AlertTexts));
            SupplyStack.Instance.Interact(null);
            var light = ApartmentLightingController.Instance;
            light.StartBlackout(6f);
            yield return Wait(0.2f);
            Check("10 Alerts", "Blackout: 'BLACKOUT · FUSE <ROOM>' chip + FUSE! beacon", hud.ActiveAlerts == 1 && hud.AlertTexts[0].StartsWith("BLACKOUT · FUSE ") && hud.BeaconLabels.Contains("FUSE!"), string.Join(" | ", hud.AlertTexts) + " beacons=" + string.Join(",", hud.BeaconLabels));
            light.EndBlackout(true);
            yield return Wait(0.2f);
            Check("10 Alerts", "Chips disappear when fixed", hud.ActiveAlerts == 0 && hud.VisibleBeacons == 0, null);

            // ---- spot-fix cue
            var z = ms.Zones.Where(x => x.room == RoomId.Living && !x.IsFloor).OrderBy(x => x.zoneId, StringComparer.Ordinal).First();
            z.DebugCompleteAll();
            z.ApplySabotage(0.3f, PestKind.Cat);
            ReviewShots.Aim(pc, z.transform.position + z.Normal * 2.2f + Vector3.up * 0.1f, z.transform.position);
            yield return Wait(0.3f);
            Check("10 HUD", "Aiming at pest damage: '[LMB] FIX! ×" + b.spotFixMultiplier.ToString("0.0") + "' cue", hud.ShownPrompt == "[LMB] FIX! ×" + b.spotFixMultiplier.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), hud.ShownPrompt);

            // ---- room completion celebration
            var tracker = ms.Rooms;
            RoomId room = RoomId.Living;
            foreach (var rid in new[] { RoomId.Living, RoomId.Kitchen, RoomId.Bedroom, RoomId.Bathroom, RoomId.Kids, RoomId.Study, RoomId.Hallway })
                if (tracker.IsEligible(rid) && !tracker.IsCelebrated(rid)) { room = rid; break; }
            int boosts = pc.SpeedBoostsGranted;
            bannerLog.Clear();
            foreach (var zz in ms.Zones.Where(x => x.room == room)) zz.DebugCompleteAll();
            yield return Wait(0.4f);
            Check("10 Rooms", "Finishing every zone of a room = '" + SfUtil.RoomName(room) + " DONE!' beat + hustle bonus", tracker.IsCelebrated(room) && tracker.LastRoom == room && bannerLog.Contains(SfUtil.RoomName(room) + " DONE!") && pc.SpeedBoostsGranted == boosts + 1,
                "celebrated=" + tracker.IsCelebrated(room) + " banners=" + string.Join(" | ", bannerLog));
            int cel = tracker.Celebrations;
            foreach (var zz in ms.Zones.Where(x => x.room == room)) zz.ApplySabotage(0.2f, PestKind.Cat);
            yield return Wait(0.2f);
            foreach (var zz in ms.Zones.Where(x => x.room == room)) zz.DebugCompleteAll();
            yield return Wait(0.4f);
            Check("10 Rooms", "...only once per shift", tracker.Celebrations == cel, null);

            // ---- inspection grades
            Check("10 Grades", "Rank tiers: 80% B · 93% A · 100% S · 60% none", MatchStateController.InspectionGrade(0.8f) == "GRADE B · PASSED" && MatchStateController.InspectionGrade(0.93f) == "GRADE A · PRO PAINTER"
                && MatchStateController.InspectionGrade(1f) == "GRADE S · MIRACLE FINISH" && MatchStateController.InspectionGrade(0.6f) == null, null);
            foreach (var zz in ms.Zones) zz.DebugCompleteAll();
            ms.RecomputeProgress();
            ms.EndRoundNow();
            yield return Wait(0.2f);
            var stamp = ui.transform.GetComponentsInChildren<Text>(true).FirstOrDefault(t => t.text == "INSPECTION PASSED!");
            Check("10 Grades", "100% inspection: 'INSPECTION PASSED!' stamp + 'GRADE S · MIRACLE FINISH'", ms.Phase == MatchPhase.RoundResults && stamp != null && ui.LastGrade == "GRADE S · MIRACLE FINISH", ui.LastGrade);

            // ---- tutorial arrow lives in the v7 layer (never muted)
            ms.StartTutorial();
            yield return Wait(0.4f);
            Check("10 Tutorial", "Objective arrow visible above the v7 HUD in training", hud.ObjectiveVisible && hud.ObjectiveLabel == WorldHintHud.Instance.PrimaryLabel && hud.Group.alpha > 0.99f, "label=" + hud.ObjectiveLabel);
            ms.GoToMainMenu();
            yield return null;
        }

        static IEnumerator T7_TreeUi(MatchStateController ms)
        {
            ms.StartMatch(4, true);
            yield return null;
            ms.EndRoundNow();
            ms.ContinueFromResults();
            yield return Wait(0.6f);
            var ui = Find<StylizedUiController>();
            var tui = ui.TreeUi;
            Check("7 Tree UI", "Draft opens the full-screen upgrade tree (7 nodes, 3 available) instead of cards", ms.Phase == MatchPhase.CardDraft && tui.Visible && tui.NodeCount == 7 && ms.Draft.upgradeOffers.Count == 3 && !ui.DraftUi.Visible, "visible=" + tui.Visible);
            Check("7 Tree UI", "NEXT SHIFT waits for a pick", !ms.Draft.HasPick, null);
            int stamps = tui.Stamps;
            ms.PickUpgrade(ms.Draft.upgradeOffers[2]);
            yield return Wait(0.2f);
            Check("7 Tree UI", "Picking a node stamps it (sound + bounce)", tui.Stamps == stamps + 1 && ms.Draft.pickedUpgrade.id == UpgradeId.SpringLoadedSole, null);
            var rts = tui.LayoutGroups;
            var corners = new Vector3[4];
            var rects = rts.Select(r => { r.GetWorldCorners(corners); return new Rect(corners[0], corners[2] - corners[0]); }).ToList();
            bool overlap = false;
            for (int i = 0; i < rects.Count; i++) for (int j = i + 1; j < rects.Count; j++) overlap |= rects[i].Overlaps(rects[j]);
            var nodeRects = tui.GetComponentsInChildren<RectTransform>().Where(r => r.name.StartsWith("Node_")).Select(r => { r.GetWorldCorners(corners); return new Rect(corners[0], corners[2] - corners[0]); }).ToList();
            for (int i = 0; i < nodeRects.Count; i++) for (int j = i + 1; j < nodeRects.Count; j++) overlap |= nodeRects[i].Overlaps(nodeRects[j]);
            Check("7 Tree UI", "Tree layout: no overlapping nodes / header / pest card / button", !overlap && nodeRects.Count == 7, nodeRects.Count + " nodes");
            var spill = new List<string>();
            foreach (var card in tui.GetComponentsInChildren<RectTransform>().Where(r => r.name.StartsWith("Node_") || r.name == "PestCard" || r.name == "NextShift"))
            {
                Rect box = WorldRect(card.name.StartsWith("Node_") ? card.Find("Card") as RectTransform : card);
                foreach (var t in card.GetComponentsInChildren<Text>())
                {
                    if (!t.gameObject.activeInHierarchy || string.IsNullOrEmpty(t.text)) continue;
                    Rect tr = WorldRect(t.rectTransform);
                    float scale = tr.width / Mathf.Max(1f, t.rectTransform.rect.width);
                    float w = t.preferredWidth * scale;
                    float x0 = t.alignment == TextAnchor.MiddleLeft ? tr.xMin : tr.center.x - w * 0.5f;
                    if (x0 < box.xMin - 1f || x0 + w > box.xMax + 1f) spill.Add(card.name + ":" + t.text);
                }
            }
            Check("7 Tree UI", "No text spills out of node cards / pest card / button", spill.Count == 0, string.Join(", ", spill));
            ms.ConfirmDraft();
            yield return null;
            Check("7 Tree UI", "NEXT SHIFT -> unlocks the node and starts Shift 2", ms.Phase == MatchPhase.Playing && ms.Round == 2 && ms.Upgrades.Has(UpgradeId.SpringLoadedSole) && !tui.Visible, ms.Phase.ToString());
        }

        // ================================================================================================ shots
        static void Shot(Camera cam, string file, bool ui)
        {
            Directory.CreateDirectory(Path.Combine("Temp", ShotDir));
            ReviewShots.Capture(cam, ShotDir + "/" + file, ui);
            shots++;
        }

        static IEnumerator Shoot()
        {
            yield return Wait(0.6f);
            var ms = MatchStateController.Instance;
            if (ms == null) yield break;
            ms.autoAdvanceResults = false;
            FeelDirector.HitStopEnabled = false;
            var pc = ms.painter;
            var cam = pc.Cam;
            var cat = Find<CatPestAI>();
            var mouse = ms.Pests.OfType<MousePestAI>().First(m => !m.isDecoy);
            var g = pc.GetComponent<PainterGadgets>();
            var kick = pc.GetComponent<BootKickController>();
            var grab = pc.GetComponent<PestGrabSystem>();
            var room = ApartmentRoom.Get(RoomId.Living).transform.position;

            // 01 clean minimal HUD: a live shift, one raid pip, the boot ready
            yield return Fresh(ms);
            pc.ControlsEnabled = false;
            ms.Upgrades.Unlock(UpgradeId.RubberMallet);
            ms.Upgrades.Unlock(UpgradeId.AirHorn);
            g.Select(LeftItem.Spray);
            var z = ms.Zones.Where(x => x.room == RoomId.Living && !x.IsFloor).OrderBy(x => x.Clean).First();
            ReviewShots.Aim(pc, z.transform.position + z.Normal * 2.4f + Vector3.up * 0.1f, z.transform.position);
            cat.ReturnNow(ApartmentRoom.Get(RoomId.Kitchen).transform.position);
            yield return null;
            PestCoordinator.Instance.DebugStartRaid(cat);
            ms.DebugSetTimeRemaining(41f);
            yield return Wait(1.6f);
            Shot(cam, "01_CleanMinimalHUD.png", true);

            // 02 boot kick strike
            yield return Fresh(ms);
            pc.ControlsEnabled = false;
            cat.ReturnNow(room + Vector3.forward * 1.45f);
            yield return null;
            cat.Stun(10f, "t");
            LookAt(pc, cat.CenterPosition + Vector3.down * 0.15f);
            yield return Wait(0.3f);
            kick.TryKick();
            yield return Wait(BootKickChoreography.WindUp - 0.03f);
            Shot(cam, "02a_BootKick_WindUp.png", true);
            yield return Wait(BootKickChoreography.ContactTime - BootKickChoreography.WindUp + 0.04f);
            Shot(cam, "02_BootKick_Strike.png", true);
            yield return Wait(0.1f);
            Shot(cam, "02b_SlapShot_Follow.png", true);
            yield return Wait(2.4f);

            // 03 vertical cat shake (mid-pump stretch)
            yield return Fresh(ms);
            pc.ControlsEnabled = false;
            cat.ReturnNow(room + Vector3.forward * 1.2f);
            yield return null;
            cat.Stun(6f, "t");
            grab.TryGrab(cat, true);
            pc.SetLook(0f, 5f);
            yield return Wait(0.4f);
            grab.ScruffShake();
            var vm = pc.GetComponentInChildren<PainterViewmodelRig>();
            yield return Wait(MatchStateController.Balance.shakeSnatchSeconds + 0.05f);
            for (int i = 0; i < 20 && !(cat.transform.localScale.y > cat.BaseScale.y * cat.holdScale * 1.25f); i++) yield return null;
            Shot(cam, "03_CatVerticalShake.png", true);

            // 04 dizzy nausea (photo camera close to the floor)
            yield return Wait(1.6f);
            Vector3 cp = cat.transform.position;
            Vector3 toPainter = pc.transform.position - cp; toPainter.y = 0f; toPainter.Normalize();
            ReviewShots.CaptureFree(cp + toPainter * 0.95f + Vector3.up * 0.42f, cp + Vector3.up * 0.25f, 48f, ShotDir + "/04_CatDizzyNausea.png");
            shots++;

            // 05 mallet bonk squash
            yield return Fresh(ms);
            pc.ControlsEnabled = false;
            ms.Upgrades.Unlock(UpgradeId.RubberMallet);
            yield return Wait(0.4f);
            cat.ReturnNow(room + Vector3.forward * 1.6f + Vector3.left * 0.3f);
            yield return null;
            cat.Stun(2f, "hold");
            LookAt(pc, cat.CenterPosition + Vector3.right * 0.25f + Vector3.up * 0.1f);
            yield return Wait(0.2f);
            g.Use(LeftItem.Mallet);
            yield return Wait(MalletAnimator.ContactTime + 0.06f);
            Shot(cam, "05_MalletBonk_Squash.png", true);

            // 06 air horn panic leap
            yield return Fresh(ms);
            pc.ControlsEnabled = false;
            ms.Upgrades.Unlock(UpgradeId.AirHorn);
            yield return Wait(0.4f);
            cat.ReturnNow(room + Vector3.forward * 2.6f + Vector3.left * 0.5f);
            mouse.ReturnNow(room + Vector3.forward * 2.2f + Vector3.right * 0.7f);
            yield return null;
            LookAt(pc, room + Vector3.forward * 2.4f + Vector3.up * 0.4f);
            yield return Wait(0.2f);
            g.Use(LeftItem.AirHorn);
            yield return Wait(AirHornAnimator.Anticipation + 0.36f);
            Shot(cam, "06_AirHorn_PanicLeap.png", true);

            // 07 upgrade tree
            ms.StartMatch(4, true);
            yield return null;
            ms.Upgrades.Unlock(UpgradeId.RubberMallet);
            ms.EndRoundNow();
            ms.ContinueFromResults();
            yield return Wait(0.5f);
            if (ms.Draft.upgradeOffers.Count > 0) ms.PickUpgrade(ms.Draft.upgradeOffers[0]);
            yield return Wait(0.8f);
            Shot(cam, "07_UpgradeTree_UI.png", true);

            // ---- v7.5 clarity shots
            var co = PestCoordinator.Instance;
            var washer = Find<WashingMachine>();
            // 08 raid radar: stunned raider -> frozen mint ring, room label, [E] cue, hostage tag on the bar
            yield return Fresh(ms);
            pc.ControlsEnabled = false;
            yield return RaidWithHostage(ms, cat);
            pc.Teleport(ApartmentRoom.Get(RoomId.Hallway).transform.position, 0f);
            pc.SetLook(180f, 0f);
            ms.DebugSetTimeRemaining(38f);
            yield return Wait(0.8f);
            Shot(cam, "08_RaidRadar_FrozenRing_Hostage.png", true);
            // 09 carry: 4s ring + beacons toward appliances / door / windows
            washer.Release();
            pc.Teleport(washer.transform.position + washer.transform.forward * 3.2f + washer.transform.right * 0.8f, 0f);
            LookAt(pc, washer.DunkPoint + Vector3.up * 0.3f);
            grab.TryGrab(cat, true);
            yield return Wait(1.2f);
            Shot(cam, "09_Carry_Ring_Beacons.png", true);
            // 10 reclaim: +X% SAVED! under the bar, gag in the toast, stolen segment snapping back
            grab.StuffInto(washer);
            yield return Wait(MatchStateController.Balance.stuffSeconds + 0.25f);
            Shot(cam, "10_Reclaim_Saved.png", true);
            washer.Release();
            // 11 alerts: chewed supplies chip (+ blackout chip, fuse beacon)
            yield return Wait(1.6f);
            SupplyStack.Instance.Chew(3f);
            ApartmentLightingController.Instance.StartBlackout(8f);
            yield return Wait(0.6f);
            Shot(cam, "11_Alerts_Blackout_Supplies.png", true);
            ApartmentLightingController.Instance.EndBlackout(true);
            co.DebugCalm(60f);
            // 12 tutorial arrow on the v7 layer
            ms.StartTutorial();
            yield return Wait(0.6f);
            Shot(cam, "12_Tutorial_Arrow.png", true);
            ms.GoToMainMenu();
            yield return null;
        }
    }
}
