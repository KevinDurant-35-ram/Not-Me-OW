using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// D4 tone test: stages every punishment the Painter can deal and photographs it (no HUD) into
    /// Temp/ToneTest/NN_Name.png, so testers can rate "funny / unpleasant" 1-5 on the same frames before and after
    /// the tone rework (see Docs/Playtest/D4_ToneTest.md). Version-agnostic: it shoots whatever appliances the map has.
    /// </summary>
    [InitializeOnLoad]
    public static class ToneTestShots
    {
        public const string Dir = "ToneTest";
        const string Flag = "60sOfFun.ToneShotsPending";
        static int shots;

        static ToneTestShots() { EditorApplication.playModeStateChanged += OnPlayMode; }

        [MenuItem("Tools/60s of Fun/Diagnostics/Capture Tone Test Shots (D4)", priority = 40)]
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
            shots = 0;
            string dir = Path.Combine("Temp", Dir);
            if (Directory.Exists(dir)) foreach (var f in Directory.GetFiles(dir, "*.png")) File.Delete(f);
            Directory.CreateDirectory(dir);
            PlayModeRunner.Run(Shoot(), () =>
            {
                Debug.Log("[60s] Tone test shots saved: " + shots + " in " + Path.GetFullPath(dir));
                TrailerCaptureTools.SetHudHidden(false);
                Time.timeScale = 1f;
                EditorApplication.ExitPlaymode();
            });
        }

        static PlayModeRunner.WaitSeconds Wait(float s) => new PlayModeRunner.WaitSeconds(s);

        static void Free(Vector3 pos, Vector3 look, string name)
        {
            ReviewShots.CaptureFree(pos, look, 50f, Dir + "/" + name);
            shots++;
        }

        static IEnumerator Fresh(MatchStateController ms)
        {
            ms.StartMatch(4, true);
            yield return null;
            PestCoordinator.Instance?.DebugCalm(300f);
            foreach (var p in ms.Pests) if (p != null && p.isActiveAndEnabled) p.SendOffstage(9999f);
            ms.painter.ControlsEnabled = false;
            ms.painter.Teleport(ApartmentRoom.Get(RoomId.Hallway).transform.position, 0f);
            yield return null;
        }

        static IEnumerator Shoot()
        {
            yield return Wait(0.6f);
            var ms = MatchStateController.Instance;
            if (ms == null) yield break;
            ms.autoAdvanceResults = false;
            FeelDirector.HitStopEnabled = false;
            TrailerCaptureTools.SetHudHidden(true);
            var cat = Object.FindAnyObjectByType<CatPestAI>();
            var mouse = ms.Pests.OfType<MousePestAI>().First(m => !m.isDecoy);
            int n = 1;

            // ---- every appliance (dunk): mid-gag and the moment it spits the pest back out
            foreach (var a in SandboxAppliance.All.OrderBy(x => x.kind).ToList())
            {
                yield return Fresh(ms);
                Vector3 front = a.transform.forward; front.y = 0f;
                if (front.sqrMagnitude < 0.01f) front = Vector3.forward;
                front.Normalize();
                bool high = a.kind == ApplianceKind.Chandelier;
                cat.ReturnNow(new Vector3(a.transform.position.x, 0f, a.transform.position.z) + front * 1.0f);
                yield return null;
                cat.Stun(5f, "tone");
                a.Accept(cat, false);
                yield return Wait(1.2f);
                Vector3 look = a.DunkPoint;
                Vector3 eye = high ? look + front * 1.6f + Vector3.right * 0.6f - Vector3.up * 0.9f : look + front * 1.45f + Vector3.up * 0.5f;
                Free(eye, look, n.ToString("00") + "_" + a.GetType().Name + "_In.png");
                a.Release();
                yield return Wait(0.45f);
                Free(eye, cat.CenterPosition, n.ToString("00") + "_" + a.GetType().Name + "_Out.png");
                n++;
                yield return Wait(1.5f);
            }

            // ---- shake -> dizzy (close, at pest height)
            yield return Fresh(ms);
            var pc = ms.painter;
            var grab = pc.GetComponent<PestGrabSystem>();
            Vector3 room = ApartmentRoom.Get(RoomId.Living).transform.position;
            pc.Teleport(room, 0f);
            pc.SetLook(0f, 5f);
            cat.ReturnNow(room + Vector3.forward * 1.2f);
            yield return null;
            cat.Stun(6f, "tone");
            grab.TryGrab(cat, true);
            yield return Wait(0.3f);
            grab.ScruffShake();
            var b = MatchStateController.Balance;
            yield return Wait(b.shakeSnatchSeconds + b.shakeSeconds * 0.5f);
            ReviewShots.Capture(pc.Cam, Dir + "/" + n.ToString("00") + "_Shake_InHands.png", false); shots++;
            yield return Wait(b.shakeSeconds * 0.5f + 1.4f);
            Vector3 cp = cat.transform.position;
            Vector3 toP = pc.transform.position - cp; toP.y = 0f; toP.Normalize();
            Free(cp + toP * 0.95f + Vector3.up * 0.42f, cp + Vector3.up * 0.25f, n.ToString("00") + "_Shake_After.png");
            n++;

            // ---- the F launch (boot / mop-stick): the wall splat
            yield return Fresh(ms);
            Vector3 c = room + Vector3.up * 0.4f;
            Vector3 dir = Vector3.zero; RaycastHit wall = default;
            foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                if (Physics.Raycast(c, d, out wall, 6f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore) && wall.distance > 1.6f && Mathf.Abs(wall.normal.y) < 0.3f) { dir = d; break; }
            if (dir != Vector3.zero)
            {
                pc.Teleport(wall.point - dir * 2.6f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
                pc.SetLook(Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 12f);
                Vector3 start = wall.point - dir * 1.4f; start.y = 0f;
                cat.ReturnNow(start);
                yield return null;
                yield return Wait(0.2f);
                var kick = pc.GetComponent<BootKickController>();
                kick.DebugResetCooldown();
                kick.TryKick();
                yield return Wait(BootKickChoreography.ContactTime - 0.02f);
                ReviewShots.Capture(pc.Cam, Dir + "/" + n.ToString("00") + "_Launch_Strike.png", false); shots++;
                if (!cat.InBootFlight) cat.BootLaunch(dir * 15f + Vector3.up * 2.5f, 1, false, b.bootStunSeconds);
                for (int i = 0; i < 40 && cat.Launch.WallHits == 0; i++) yield return null;
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                Free(wall.point - dir * 1.3f + side * 1.2f + Vector3.up * 0.5f, cat.Launch.Active ? cat.Launch.transform.position : wall.point, n.ToString("00") + "_Launch_WallSplat.png");
                n++;
                yield return Wait(2.5f);
            }

            // ---- mousetrap
            yield return Fresh(ms);
            var trap = Mousetrap.All.FirstOrDefault();
            if (trap != null)
            {
                mouse.ReturnNow(trap.transform.position);
                for (int i = 0; i < 60 && trap.Armed; i++) yield return null;
                yield return Wait(0.2f);
                Vector3 tp = trap.transform.position;
                Free(tp + new Vector3(0.55f, 0.35f, 0.55f), tp + Vector3.up * 0.05f, n.ToString("00") + "_Mousetrap.png");
                n++;
            }
            ms.GoToMainMenu();
            yield return null;
        }
    }
}
