using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>The players' build for Windows and macOS (Intel and Apple Silicon), only ever into Builds/Final. Packing and checks: Docs/Final_Build.md. One line per platform in Temp/Cats/final_build.txt, "done" at the end.</summary>
    public static class FinalBuild
    {
        const string Dir = "Builds/Final/", Log = "Temp/Cats/final_build.txt";

        [MenuItem("Tools/60s of Fun/Cats/Build Final (Windows + macOS)", priority = 132)]
        public static void Go() { Directory.CreateDirectory("Temp/Cats"); File.WriteAllText(Log, ""); EditorApplication.delayCall += Run; }

        static void Run()
        {
            One(BuildTarget.StandaloneOSX, Dir + "macOS/Not Me-Ow.app"); One(BuildTarget.StandaloneWindows64, Dir + "Windows/Not Me-Ow/Not Me-Ow.exe"); File.AppendAllText(Log, "done\n");
        }

        static void One(BuildTarget t, string to)
        {
            string dir = Path.GetDirectoryName(to); Directory.CreateDirectory(dir);
#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX || UNITY_STANDALONE
            EditorUserBuildSettings.SetPlatformSettings("Standalone", "OSXUniversal", "Architecture", "x64ARM64");
#endif
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { SixtySecondsPrototypeBuilder.CatsMenuScenePath, SixtySecondsPrototypeBuilder.CatsAtticScenePath }, locationPathName = to, target = t, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.None });
            if (r.summary.result == BuildResult.Succeeded) { File.Copy("Assets/Art/Fonts/SofiaSans_OFL.txt", dir + "/SofiaSans_OFL.txt", true); File.Copy("Assets/Audio/CATS_AUDIO_LICENSES.md", dir + "/AUDIO_LICENSES.md", true); }
            string s = t + " " + r.summary.result + " errors=" + r.summary.totalErrors + " warnings=" + r.summary.totalWarnings + " size=" + r.summary.totalSize / 1048576 + "MB time=" + r.summary.totalTime; File.AppendAllText(Log, s + "\n"); Debug.Log("[Cats] final build " + s);
        }
    }
}
