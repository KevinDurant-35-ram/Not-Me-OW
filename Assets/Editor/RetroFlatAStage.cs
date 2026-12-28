using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEditor;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Renders a temporary arrangement of RetroFlat A models with the game's look, next to the open scene, and removes it again.
    /// Temp/RetroFlatA/stage.txt, one item per line:  Folder/Name x y z yaw [slot=material ...] [~PartNameEnd=eulerX,Y,Z ...]  |  @SceneObject x y z yaw  |  light x y z intensity  |  shot x y z lookX lookY lookZ fov  |  view (same, but in the open level itself)
    /// </summary>
    public static class RetroFlatAStage
    {
        [MenuItem("Tools/60s of Fun/Art/RetroFlat A - Render Stage", priority = 321)]
        public static void Render()
        {
            var made = new List<GameObject>(); var shots = new List<float[]>(); var origin = new Vector3(100f, 0f, 0f);
            RenderTexture rt = null; Texture2D tex = null;
            void Keep(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave; made.Add(g); }
            try
            {
                foreach (var line in File.ReadAllLines("Temp/RetroFlatA/stage.txt"))
                {
                    var w = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                    if (w.Length < 4) continue;
                    float F(int i) => i < w.Length && float.TryParse(w[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0f;
                    var at = origin + new Vector3(F(1), F(2), F(3));
                    if (w[0] == "shot" || w[0] == "view") { shots.Add(new[] { F(1), F(2), F(3), F(4), F(5), F(6), F(7), w[0] == "view" ? 1f : 0f }); continue; }
                    if (w[0] == "light")
                    {
                        var l = new GameObject("~light").AddComponent<Light>(); l.type = LightType.Point; l.range = 8f; l.intensity = F(4); l.color = new Color(1f, 0.86f, 0.68f); l.transform.position = at; Keep(l.gameObject); continue;
                    }
                    var src = w[0][0] == '@' ? GameObject.Find(w[0].Substring(1)) : AssetDatabase.LoadAssetAtPath<GameObject>(RetroFlatAImporter.Models + w[0] + ".fbx") ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/" + w[0] + ".fbx");
                    if (src == null) { Debug.LogWarning("[Stage] missing " + w[0]); continue; }
                    var g = Object.Instantiate(src); foreach (var b in g.GetComponentsInChildren<Behaviour>(true)) b.enabled = false;
                    g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, F(4), 0f)); Keep(g);
                    for (int i = 5; i < w.Length; i++)
                    {
                        var kv = w[i].Split('='); if (kv.Length != 2) continue;
                        if (kv[0][0] == '~')
                        {
                            var e = kv[1].Split(','); var turn = new Vector3(float.Parse(e[0], CultureInfo.InvariantCulture), float.Parse(e[1], CultureInfo.InvariantCulture), float.Parse(e[2], CultureInfo.InvariantCulture)); bool found = false;
                            foreach (var t in g.GetComponentsInChildren<Transform>()) if (t.name.EndsWith(kv[0].Substring(1)) && !t.name.StartsWith("COL_")) { t.localRotation = Quaternion.Euler(turn); found = true; }
                            if (!found) Debug.LogWarning("[Stage] no part " + kv[0] + " in " + w[0]);
                            continue;
                        }
                        var m = AssetDatabase.LoadAssetAtPath<Material>(RetroFlatAImporter.Materials + "MT_" + kv[1] + ".mat");
                        foreach (var r in g.GetComponentsInChildren<Renderer>()) { var s = r.sharedMaterials; for (int k = 0; k < s.Length; k++) if (m != null && s[k] != null && s[k].name == "MT_" + kv[0]) s[k] = m; r.sharedMaterials = s; }
                    }
                }
                var cg = new GameObject("~cam"); Keep(cg); var cam = cg.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.06f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.93f, 0.87f, 0.78f);
                cg.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
                rt = new RenderTexture(1400, 800, 24) { antiAliasing = 4 }; cam.targetTexture = rt; tex = new Texture2D(1400, 800 * shots.Count, TextureFormat.RGB24, false);
                for (int i = 0; i < shots.Count; i++)
                {
                    var s = shots[i]; cam.fieldOfView = s[6]; var o = s[7] > 0f ? Vector3.zero : origin; cg.transform.position = o + new Vector3(s[0], s[1], s[2]); cg.transform.LookAt(o + new Vector3(s[3], s[4], s[5]));
                    cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1400, 800), 0, (shots.Count - 1 - i) * 800);
                }
                tex.Apply(); File.WriteAllBytes("Temp/RetroFlatA/stage.png", tex.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = null;
                foreach (var g in made) if (g != null) Object.DestroyImmediate(g);
                if (rt != null) Object.DestroyImmediate(rt);
                if (tex != null) Object.DestroyImmediate(tex);
            }
        }
    }
}
