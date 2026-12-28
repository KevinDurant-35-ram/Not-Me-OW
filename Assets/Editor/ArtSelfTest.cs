using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SixtyFun;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// v8 art rework verification (Docs/v8_Art_Rework_Directive.md, 5.7). Tools > 60s of Fun > Art > Run Art Self-Tests.
    /// Edit-mode checks over the imported models and the generated scenes:
    ///  A  every manifest model exists, keeps its required pivots and stays inside the v8 triangle budget (visible renderers)
    ///  B  material slots per renderer (palette pipeline: 1-3, never more than 4)
    ///  C  pests carry the face rig (5 mouths, exactly one shown, pupils, brows, spirals hidden)
    ///  D  shaders compile / are supported, no pink materials in the scenes, room surfaces are ToonLit
    ///  E  shared palette texture + material exist and are configured
    /// Report: Temp/60s_Art_Report.txt (copied to Recordings/ArtRework/).
    /// </summary>
    public static class ArtSelfTest
    {
        public const string ReportPath = "Temp/60s_Art_Report.txt";
        static readonly List<(bool ok, string name, string info)> results = new List<(bool, string, string)>();

        static void Check(bool ok, string name, string info = "") => results.Add((ok, name, info));

        public static int Budget(string rel)
        {
            string n = Path.GetFileNameWithoutExtension(rel);
            if (rel.StartsWith("Pests/")) return 6000;
            if (n.Contains("Painter_Hands")) return 8000;
            if (rel.StartsWith("Viewmodels/")) return 4000;
            string[] decor = { "Picture", "Record", "Sunrise", "Pendant", "Rug", "Nail", "Boxes" };
            if (decor.Any(k => n.Contains(k))) return 500;
            if (rel.StartsWith("Environment/")) return 3000;
            return 6000;
        }

        /// <summary>Visible triangles of an imported model (renderers disabled on import, e.g. sf_hidden variants, excluded).</summary>
        public static int VisibleTris(GameObject root)
        {
            int tris = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || !r.enabled || mf.sharedMesh == null) continue;
                for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) tris += (int)mf.sharedMesh.GetIndexCount(s) / 3;
            }
            foreach (var sm in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (sm.enabled && sm.sharedMesh != null) tris += sm.sharedMesh.triangles.Length / 3;
            return tris;
        }

        [MenuItem("Tools/60s of Fun/Art/Run Art Self-Tests", priority = 41)]
        public static void RunMenu() => Run();

        public static bool Run()
        {
            results.Clear();
            ModelChecks();
            PestFaceChecks();
            ShaderAndSceneChecks();
            PaletteChecks();
            return WriteReport();
        }

        // ------------------------------------------------------------------ A + B
        static void ModelChecks()
        {
            int found = 0, overBudget = 0, total = 0;
            foreach (var kv in AssetImportValidator.Manifest)
            {
                string path = AssetImportValidator.ModelRoot + kv.Key;
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) { Check(false, "[A Model] " + kv.Key + " exists"); continue; }
                found++;
                var missing = kv.Value.Where(n => SfUtil.FindDeep(go.transform, n) == null).ToArray();
                if (missing.Length > 0) Check(false, "[A Pivots] " + kv.Key, "missing " + string.Join(",", missing));
                int tris = VisibleTris(go), budget = Budget(kv.Key);
                total += tris;
                bool ok = tris <= budget * 1.05f;
                if (!ok) overBudget++;
                Check(ok, "[A Budget] " + kv.Key, tris + " / " + budget + " tris");
                int maxSlots = go.GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterials.Length).DefaultIfEmpty(0).Max();
                Check(maxSlots <= 4, "[B Materials] " + kv.Key + " <= 4 slots per renderer", "max " + maxSlots);
            }
            Check(found == AssetImportValidator.Manifest.Count, "[A Model] manifest complete", found + "/" + AssetImportValidator.Manifest.Count);
            Check(overBudget == 0, "[A Budget] every model inside its budget (+5%)", overBudget + " over, " + total + " tris in the pack");
        }

        // ------------------------------------------------------------------ C
        static void PestFaceChecks()
        {
            string[] exprs = { "Neutral", "Smug", "Alarmed", "Offended", "Dizzy" };
            foreach (var rel in new[] { "Pests/Cat_LowPoly.fbx", "Pests/Mouse_LowPoly.fbx", "Pests/Bird_LowPoly.fbx" })
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetImportValidator.ModelRoot + rel);
                if (go == null) { Check(false, "[C Face] " + rel + " loads"); continue; }
                int mouths = 0, shown = 0;
                foreach (var e in exprs)
                {
                    var m = SfUtil.FindDeep(go.transform, "Mouth_" + e);
                    if (m == null) continue;
                    mouths++;
                    if (m.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled)) shown++;
                }
                Check(mouths == 5 && shown == 1, "[C Face] " + rel + " has 5 mouths, one shown", mouths + " mouths, " + shown + " shown");
                bool rig = new[] { "Pupil_L_Pivot", "Pupil_R_Pivot", "Brow_L_Pivot", "Brow_R_Pivot", "Mouth_Pivot" }.All(n => SfUtil.FindDeep(go.transform, n) != null);
                Check(rig, "[C Face] " + rel + " pupils / brows / mouth pivot");
                bool spiralsHidden = new[] { "Pupil_Spiral_L", "Pupil_Spiral_R" }.All(n =>
                {
                    var t = SfUtil.FindDeep(go.transform, n);
                    return t != null && t.GetComponentsInChildren<Renderer>(true).All(r => !r.enabled);
                });
                Check(spiralsHidden, "[C Face] " + rel + " dizzy spirals hidden by default");
                bool eye = go.GetComponentsInChildren<Renderer>(true).Any(r => r.sharedMaterials.Any(m => m != null && m.name.Contains("__eye")));
                Check(eye, "[C Face] " + rel + " keeps an __eye material (blackout glow)");
            }
        }

        // ------------------------------------------------------------------ D
        static void ShaderAndSceneChecks()
        {
            foreach (var sn in new[] { "SixtyFun/ToonLit", "SixtyFun/RenovationSurface" })
            {
                var sh = Shader.Find(sn);
                bool ok = sh != null && sh.isSupported && ShaderUtil.GetShaderMessages(sh).All(m => m.severity != UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error);
                Check(ok, "[D Shader] " + sn + " compiles and is supported");
            }
            var active = EditorSceneManager.GetActiveScene().path;
            foreach (var scene in ArtPerfProbe.Scenes)
            {
                if (!File.Exists(scene)) { Check(false, "[D Scene] " + scene + " exists"); continue; }
                EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
                int bad = 0, toon = 0, lit = 0;
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null) continue;
                        if (m.shader == null || !m.shader.isSupported || m.shader.name.Contains("InternalErrorShader")) bad++;
                        if (m.name.StartsWith("M_") && (m.name.Contains("Plaster") || m.name.Contains("Parquet") || m.name.Contains("Herringbone") || m.name.Contains("Wallpaper") && !m.name.Contains("Reno")))
                        { if (m.shader.name == AssetImportValidator.ToonShaderName) toon++; else lit++; }
                    }
                string id = Path.GetFileNameWithoutExtension(scene);
                Check(bad == 0, "[D Scene] " + id + " has no pink / unsupported materials", bad + " bad");
                Check(toon > 0 && lit == 0, "[D Scene] " + id + " room surfaces are ToonLit", toon + " toon, " + lit + " other");
            }
            if (!string.IsNullOrEmpty(active) && File.Exists(active)) EditorSceneManager.OpenScene(active, OpenSceneMode.Single);
        }

        // ------------------------------------------------------------------ E
        static void PaletteChecks()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetImportValidator.PaletteTexturePath);
            Check(tex != null && tex.width == 512 && tex.height == 512, "[E Palette] T_Palette.png 512x512", tex != null ? tex.width + "x" + tex.height : "missing");
            var ti = AssetImporter.GetAtPath(AssetImportValidator.PaletteTexturePath) as TextureImporter;
            Check(ti != null && ti.textureCompression == TextureImporterCompression.Uncompressed && ti.wrapMode == TextureWrapMode.Clamp,
                  "[E Palette] atlas uncompressed + clamp (no colour bleed between cells)");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetImportValidator.PaletteMaterialPath);
            Check(mat != null && mat.shader != null && mat.shader.name == AssetImportValidator.ToonShaderName && mat.enableInstancing,
                  "[E Palette] M_ToonPalette is ToonLit + instanced");
            Check(mat != null && mat.GetFloat("_MapGloss") > 0.5f && mat.GetFloat("_VertexAO") > 0.5f, "[E Palette] map gloss + vertex AO enabled");
        }

        static bool WriteReport()
        {
            int pass = results.Count(r => r.ok), fail = results.Count - pass;
            var sb = new StringBuilder();
            sb.AppendLine("60s of Fun v8 - Art Self-Test Report (" + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ")");
            sb.AppendLine(fail == 0 ? "RESULT: ALL PASS  (" + pass + " passed, 0 failed)" : "RESULT: " + fail + " FAILED  (" + pass + " passed)");
            sb.AppendLine();
            foreach (var r in results) sb.AppendLine((r.ok ? "PASS " : "FAIL ") + r.name + (string.IsNullOrEmpty(r.info) ? "" : "  -- " + r.info));
            Directory.CreateDirectory("Temp");
            File.WriteAllText(ReportPath, sb.ToString());
            Directory.CreateDirectory("Recordings/ArtRework");
            File.WriteAllText("Recordings/ArtRework/art_selftest_report.txt", sb.ToString());
            Debug.Log("[ArtSelfTest] " + (fail == 0 ? "ALL PASS" : fail + " FAILED") + " (" + pass + "/" + results.Count + ") -> " + ReportPath);
            return fail == 0;
        }
    }
}
