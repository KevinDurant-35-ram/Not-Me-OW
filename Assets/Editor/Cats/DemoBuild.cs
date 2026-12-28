using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>Stage 7: the demo for Windows, only ever into Builds/Demo. Check it with -demosmoke (DemoSmoke.cs).</summary>
    public static class DemoBuild
    {
        public const string Dir = "Builds/Demo/Not Me-Ow Demo", Exe = Dir + "/Not Me-Ow.exe";

        [MenuItem("Tools/60s of Fun/Cats/Build Demo (Windows)", priority = 131)]
        public static void Build()
        {
            Directory.CreateDirectory(Dir); Directory.CreateDirectory("Temp/Cats"); File.Delete("Temp/Cats/demo_build.txt");
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { SixtySecondsPrototypeBuilder.CatsMenuScenePath, SixtySecondsPrototypeBuilder.CatsAtticScenePath }, locationPathName = Exe, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            if (r.summary.result == BuildResult.Succeeded) { File.Copy("Assets/Art/Fonts/SofiaSans_OFL.txt", Dir + "/SofiaSans_OFL.txt", true); File.Copy("Assets/Audio/CATS_AUDIO_LICENSES.md", Dir + "/AUDIO_LICENSES.md", true); }
            string s = r.summary.result + " errors=" + r.summary.totalErrors + " warnings=" + r.summary.totalWarnings + " size=" + r.summary.totalSize / 1048576 + "MB time=" + r.summary.totalTime; File.WriteAllText("Temp/Cats/demo_build.txt", s); Debug.Log("[Cats] demo build " + s);
        }
    }
}
