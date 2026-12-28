using System;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Playtest switches (feedback diagnostics D2 / D3). Persisted in PlayerPrefs, also settable from the command line
    /// (-playtest, -greybox) so a tester build can be launched straight into a session.
    ///  Survey  : after every 60s shift the results screen asks "ANOTHER SHIFT? [Y] / [N]" and logs the answer.
    ///  Greybox : D3 "no fun points" build. Turns OFF the polish layer only, never the rules: hit-stops, camera
    ///            choreography + view punches, world popups, gag captions / toasts, comic VFX, squash & stretch,
    ///            dizzy stars, speed-lines. Timings, stuns, raids, scoring and audio stay identical.
    ///  LogToDisk: raid / shift CSVs under Application.persistentDataPath/Playtest (editor automation turns it off).
    /// </summary>
    public static class Playtest
    {
        const string Prefix = "60sOfFun.Playtest.";
        static bool greybox, survey;
        /// <summary>Editor automation (self-tests, shots, the D1 bot): the switches read OFF and nothing is written to disk,
        /// except what the automation turns on itself through ForceGreybox (the D3 test).</summary>
        public static bool Automation;
        public static bool ForceGreybox;
        public static bool Greybox => Automation ? ForceGreybox : greybox;
        public static bool Survey => !Automation && survey;
        public static bool LogToDisk = true;
        public static event Action Changed;
        static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { loaded = false; LogToDisk = true; Changed = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            greybox = PlayerPrefs.GetInt(Prefix + "greybox", 0) == 1;
            survey = PlayerPrefs.GetInt(Prefix + "survey", 0) == 1;
            foreach (var a in Environment.GetCommandLineArgs())
            {
                if (a == "-greybox") greybox = true;
                if (a == "-playtest") survey = true;
            }
        }

        public static void SetGreybox(bool on) { greybox = on; PlayerPrefs.SetInt(Prefix + "greybox", on ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        public static void SetSurvey(bool on) { survey = on; PlayerPrefs.SetInt(Prefix + "survey", on ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }

        /// <summary>Greybox keeps only informational banners (shift start, final rush, the 75% line, blackout, theft).</summary>
        public static bool IsInfoBanner(string t) =>
            t.StartsWith("SHIFT ") || t.StartsWith("QUICK ROUND") || t.StartsWith("FINAL RUSH") || t.StartsWith("75%") || t.StartsWith("BLACKOUT") || t.Contains("STOLE");
    }
}
