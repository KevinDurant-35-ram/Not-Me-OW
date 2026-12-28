using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using SixtyFun.Cats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SixtyFun.EditorTools
{
    [InitializeOnLoad]
    public static class CatsAtticVerification
    {
        const string SessionKey = "Cats.Attic.Verify";
        const string Report = "Temp/RetroFlat-A-verification.txt";
        static readonly StringBuilder Log = new StringBuilder();
        static int failures;

        static CatsAtticVerification() => EditorApplication.playModeStateChanged += OnPlay;

        [MenuItem("Tools/60s of Fun/Cats/Verify RetroFlat A", priority = 102)]
        public static void Start()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string path = SixtySecondsPrototypeBuilder.CatsAtticScenePath;
            if (!File.Exists(path)) SixtySecondsPrototypeBuilder.BuildCatsAttic();
            if (EditorSceneManager.GetActiveScene().path != path) EditorSceneManager.OpenScene(path);
            SessionState.SetBool(SessionKey, true);
            EditorApplication.EnterPlaymode();
        }

        static void OnPlay(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(SessionKey, false)) return;
            SessionState.SetBool(SessionKey, false);
            Log.Clear();
            failures = 0;
            Application.logMessageReceived += RuntimeLog;
            PlayModeRunner.Run(Verify(), Finish);
        }

        static void RuntimeLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            failures++;
            Log.AppendLine($"ERROR {message}\n{stack}");
        }

        static void Check(string label, bool ok, string detail = "")
        {
            if (!ok) failures++;
            Log.AppendLine($"{(ok ? "PASS" : "FAIL")} {label} {detail}");
            File.WriteAllText(Report, Log.ToString());
        }

        static void Finish()
        {
            Application.logMessageReceived -= RuntimeLog;
            Log.AppendLine($"Failures: {failures}");
            File.WriteAllText(Report, Log.ToString());
            Debug.Log($"[RetroFlat A] {failures} failures. {Report}");
            EditorApplication.ExitPlaymode();
        }

        sealed class IdlePlayer : ICatInput
        {
            public string DeviceName => "Test";
            public bool Connected => true;
            public bool HasLook => true;
            public string Key(CatAction action) => "–";
            public bool PawHeld;
            public CatCommands Read() => new CatCommands { pawHeld = PawHeld };
        }

        static IEnumerator Verify()
        {
            var round = CatsRound.Instance;
            round.Headless = true;
            var match = MatchStateController.Instance;
            round.Join(new IdlePlayer());
            var helper = new IdlePlayer();
            round.Join(helper);
            round.Begin();
            yield return null;
            yield return null;
            var cats = round.cats;
            var painter = round.painter;
            var body = painter.body;
            var drop = Object.FindObjectsByType<ToyBucket>(FindObjectsSortMode.None).Single(t => t.galleryDrop);
            var bucket = drop.GetComponent<KnockablePaintBucket>();
            var vent = GameObject.Find("AtticVentEntry").GetComponent<ToyVent>();
            var dropRoom = match.Zones.Single(z => z.zoneId == "Dining_DropFloor");
            float upperY = vent.Point.y;
            Vector3 bucketHome = drop.transform.position;
            var attic = new Vector3(2.35f, upperY, 2.2f);

            Check("two split-screen cats and 60-second round", cats.Length == 2 && round.cameras[0].cam.rect.width < 0.51f
                && Mathf.Abs(MatchStateController.Balance.roundDuration - 60f) < 0.01f);
            Check("active zones", match.Zones.Count == 15, match.Zones.Count.ToString());
            float route = body.PathLength(attic);
            Check("physical stair path from painter's spawn", route < 38f, route.ToString("F2"));
            painter.enabled = false;
            for (int i = 0; i < 550 && !body.Near(attic, 0.43f); i++)
            {
                body.MoveTo(attic, 4f, 0.43f);
                body.Tick(0.02f);
                yield return null;
            }
            Check("painter walks onto attic floor", body.Near(attic, 0.43f), painter.transform.position.ToString("F2"));
            var upperWork = match.Zones.Single(z => z.zoneId == "Study_WalkLane");
            foreach (var z in match.Zones) if (z != upperWork) z.DebugCompleteAll();
            upperWork.startsClean = false;
            upperWork.ResetForRound(false);
            painter.work.Reset();
            for (int i = 0; i < 240 && upperWork.Clean < 0.1f; i++)
            {
                painter.work.Tick(0.02f, 4.5f, true);
                body.Tick(0.02f);
                yield return null;
            }
            Check("painter repairs the upper floor", upperWork.Clean >= 0.1f
                && Mathf.Abs(painter.transform.position.y - upperY) < 0.3f, upperWork.Clean.ToString("F2"));

            cats[0].Teleport(vent.Point + Vector3.back * 0.47f + Vector3.up * 0.025f, Quaternion.Euler(0, 0, 0));
            Check("vent is one way", vent.CanUse(cats[0]) && !vent.exit.CanUse(cats[0]));
            vent.Use(cats[0]);
            yield return new PlayModeRunner.WaitSeconds(0.94f);
            Check("attic vent arrives on kitchen floor", !cats[0].InVent && cats[0].transform.position.y < 0.35f
                && Vector3.Distance(cats[0].transform.position, vent.exit.Point) < 2f, cats[0].transform.position.ToString("F2"));

            body.Teleport(new Vector3(0f, 0f, 1.34f), Quaternion.identity);
            cats[1].Teleport(new Vector3(0f, upperY + 0.02f, -0.1f), Quaternion.identity);
            drop.Use(cats[1]);
            yield return new PlayModeRunner.WaitSeconds(1.24f);
            Check("assisted bucket hits painter", painter.CurrentGag == Gag.Bucket, painter.CurrentGag.ToString());

            round.Begin();
            yield return null;
            yield return null;
            Check("restart recovers bucket and player state", !bucket.Spilled && !cats.Any(c => c.InVent)
                && Vector3.Distance(drop.transform.position, bucketHome) < 0.08f
                && painter.State != PainterState.Gagged);

            body.Teleport(new Vector3(5.75f, 0f, 2.65f), Quaternion.identity);
            dropRoom.DebugCompleteAll();
            cats[1].Teleport(new Vector3(0f, upperY + 0.02f, -0.1f), Quaternion.identity);
            drop.Use(cats[1]);
            yield return new PlayModeRunner.WaitSeconds(1.5f);
            var mess = EmergentMessSystem.Instance;
            Check("miss creates spill in dining renovation zone", bucket.Spilled
                && dropRoom.WorldBounds.SqrDistance(bucket.SpillPoint) < 0.10f && dropRoom.Clean < 0.999f,
                bucket.SpillPoint.ToString("F2") + " clean=" + dropRoom.Clean.ToString("F2"));
            Check("puddle affects only landing floor", mess.IsInPaintPuddle(bucket.SpillPoint, out _)
                && !mess.IsInPaintPuddle(bucket.SpillPoint + Vector3.up * upperY, out _));

            cats[0].Teleport(new Vector3(-2.55f, 0.02f, 1.35f), Quaternion.Euler(0f, 90f, 0f));
            cats[0].cam.Snap();
            cats[1].cam.Snap();
            yield return new PlayModeRunner.WaitSeconds(0.12f);
            Directory.CreateDirectory("Temp/Cats");
            CatsLab.Shot("retroflat_a_split", 1280, 720);

            var washer = GameObject.Find("WashingMachine").GetComponent<WashingMachine>();
            washer.Accept(cats[0], false);
            Check("washing machine can contain a cat", washer.Occupant == cats[0] && cats[0].Jailed);
            Vector3 rescue = washer.transform.position + washer.transform.forward * 1.0f + Vector3.up * 0.02f;
            cats[1].Teleport(rescue, Quaternion.LookRotation(-washer.transform.forward));
            helper.PawHeld = true;
            yield return new PlayModeRunner.WaitSeconds(1.84f);
            helper.PawHeld = false;
            Check("second cat holds paw to rescue the first", washer.Occupant == null && !cats[0].Jailed
                && round.tally[1].rescued > 0);
            round.Begin();
            yield return null;
            yield return null;
            Check("restart clears paint puddle", !mess.IsInPaintPuddle(bucket.SpillPoint, out _) && !bucket.Spilled);

            // ---- furniture: every job and every prank must be reachable, and he must not get stuck on the way
            Vector3 home = GameObject.Find("PainterSpawn").transform.position;
            body.Teleport(home, Quaternion.identity);
            yield return null;
            foreach (var z in match.Zones)
            {
                var wb = z.WorldBounds;
                Vector3 at = z.IsFloor ? new Vector3(wb.center.x, wb.max.y, wb.center.z) : new Vector3(wb.center.x, wb.min.y, wb.center.z) + z.Normal * 0.8f;
                float len = 99f;
                for (int k = -2; k <= 2 && len > 98f; k++) len = body.PathLength(at + (z.IsFloor ? Vector3.right * k * 0.4f : Vector3.Cross(Vector3.up, z.Normal) * k * 0.7f));
                Check("painter can reach zone " + z.zoneId, len < 45f, len.ToString("F1"));
            }
            foreach (var t in CatToy.All)
            {
                if (t is ToyVent) continue;
                Vector3 at = t is ToyFuse f ? f.Stand : t.transform.position + t.transform.forward * 0.9f; at.y = t.transform.position.y > 2.9f ? upperY : 0f;
                float len = body.PathLength(at); if (len > 98f) len = body.PathLength(new Vector3(t.transform.position.x, at.y, t.transform.position.z));
                Check("painter can reach " + t.name, len < 45f, len.ToString("F1"));
            }

            painter.enabled = true;                                        // switched off for the walking test above
            round.Begin();
            yield return null;
            var worked = new System.Collections.Generic.HashSet<string>();
            Vector3 mark = painter.transform.position; float still = 0f, worst = 0f; string worstAt = "";
            for (int i = 0; i < 2800; i++)
            {
                // both cats sit out in the attic corner, so this is only him, his work and the furniture
                if (i % 50 == 0) for (int c = 0; c < 2; c++) if (cats[c].Free) cats[c].Teleport(new Vector3(3.6f + c * 0.5f, upperY + 0.02f, 1.7f), Quaternion.identity);
                if (painter.work.Working && painter.work.Zone != null) worked.Add(painter.work.Zone.zoneId);
                bool idle = Vector3.Distance(mark, painter.transform.position) < 0.25f && !painter.work.Working;
                if (!idle) { mark = painter.transform.position; still = 0f; }
                else { still += 0.02f; if (still > worst) { worst = still; worstAt = mark.ToString("F1") + " " + painter.State; } }
                yield return null;
            }
            Check("painter works through a whole round", worked.Count >= 7, worked.Count + " zones: " + string.Join(", ", worked));
            Check("painter is never stuck", worst < 4f, worst.ToString("F1") + " s at " + worstAt);
        }
    }
}
