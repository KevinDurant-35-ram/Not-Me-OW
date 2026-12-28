using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>Playtest player: menu first, then the flat: Builds/Cats/60sOfFun_Cats.exe</summary>
    public static class CatsBuild
    {
        public const string Exe = "Builds/Cats/60sOfFun_Cats.exe";

        [MenuItem("Tools/60s of Fun/Cats/Build Playtest EXE", priority = 130)]
        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Exe)); Directory.CreateDirectory("Temp/Cats");
            File.Delete("Temp/Cats/build.txt");
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { SixtySecondsPrototypeBuilder.CatsMenuScenePath, SixtySecondsPrototypeBuilder.CatsAtticScenePath }, locationPathName = Exe, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            // the font licence travels with the game
            if (r.summary.result == BuildResult.Succeeded) File.Copy("Assets/Art/Fonts/SofiaSans_OFL.txt", "Builds/Cats/SofiaSans_OFL.txt", true);
            string s = r.summary.result + " errors=" + r.summary.totalErrors + " size=" + (r.summary.totalSize / 1048576) + "MB time=" + r.summary.totalTime;
            File.WriteAllText("Temp/Cats/build.txt", s);
            Debug.Log("[Cats] build " + s);
        }
    }
}
