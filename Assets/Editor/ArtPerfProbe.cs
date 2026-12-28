using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using SixtyFun;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// v8 art pass: fixed-camera-path performance probe. For each map scene it places the main camera at a
    /// deterministic pose inside every room (room centre, eye height 1.6 m, looking along the room's long axis), renders
    /// 1920x1080 a number of times and records draw calls, SetPass calls, triangles and CPU render time.
    /// Output: Recordings/ArtRework/perf_&lt;label&gt;.csv + a summary line per map in the Console.
    /// </summary>
    public static class ArtPerfProbe
    {
        public static readonly string[] Scenes = { "Assets/Scenes/60sOfFun_RetroFlat.unity", "Assets/Scenes/60sOfFun_SunnyLoft.unity" };
        const int Warmup = 3, Samples = 12;

        [MenuItem("Tools/60s of Fun/Art/Profile Fixed Camera Path", priority = 40)]
        public static void RunMenu() => Run("latest");

        public static string Run(string label)
        {
            if (EditorApplication.isPlaying) { UnityEngine.Debug.LogError("[ArtPerf] stop Play Mode first"); return null; }
            var sb = new StringBuilder("map,room,estDrawCalls,materials,estTris,medianCpuMs\n");
            var summary = new StringBuilder();
            string prev = EditorSceneManager.GetActiveScene().path;
            foreach (var scenePath in Scenes)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var cam = Camera.main != null ? Camera.main : Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).OrderByDescending(c => c.depth).FirstOrDefault();
                if (cam == null) { UnityEngine.Debug.LogError("[ArtPerf] no camera in " + scenePath); continue; }
                var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
                var oldTarget = cam.targetTexture;
                var oldPos = cam.transform.position; var oldRot = cam.transform.rotation;
                cam.targetTexture = rt;
                var rooms = Object.FindObjectsByType<ApartmentRoom>(FindObjectsSortMode.None).OrderBy(r => (int)r.id).ToList();
                double sumMs = 0; long sumDc = 0; int n = 0;
                foreach (var room in rooms)
                {
                    Vector3 c = room.transform.position;
                    bool alongX = room.size.x >= room.size.z;
                    Vector3 dir = alongX ? Vector3.right : Vector3.forward;
                    float back = (alongX ? room.size.x : room.size.z) * 0.42f;
                    cam.transform.position = new Vector3(c.x, room.transform.position.y + 1.6f, c.z) - dir * back;
                    cam.transform.rotation = Quaternion.LookRotation(dir + Vector3.down * 0.12f);
                    var m = Measure(cam);
                    sb.AppendFormat(System.Globalization.CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5:F3}\n",
                        Path.GetFileNameWithoutExtension(scenePath), room.id, m.dc, m.sp, m.tris, m.ms);
                    sumMs += m.ms; sumDc += m.dc; n++;
                }
                cam.targetTexture = oldTarget; cam.transform.SetPositionAndRotation(oldPos, oldRot);
                Object.DestroyImmediate(rt);
                summary.AppendFormat("{0}: rooms={1} avgDrawCalls={2:F0} avgCpuMs={3:F2}; ", Path.GetFileNameWithoutExtension(scenePath), n,
                    n > 0 ? sumDc / (double)n : 0, n > 0 ? sumMs / n : 0);
            }
            Directory.CreateDirectory("Recordings/ArtRework");
            string outPath = "Recordings/ArtRework/perf_" + label + ".csv";
            File.WriteAllText(outPath, sb.ToString());
            if (!string.IsNullOrEmpty(prev)) EditorSceneManager.OpenScene(prev, OpenSceneMode.Single);
            UnityEngine.Debug.Log("[ArtPerf] " + summary + "-> " + outPath);
            return outPath;
        }

        struct Sample { public long dc, sp, tris; public double ms; }

        /// <summary>Deterministic cost estimate (UnityStats / ProfilerRecorder do not report Camera.Render in edit mode):
        /// dc = visible renderers x sub-meshes x forward passes (ToonLit draws lit + outline), sp = distinct
        /// shader+material pairs, tris = visible triangles. ms = median CPU time of Camera.Render at 1920x1080.</summary>
        static Sample Measure(Camera cam)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            long dc = 0, tris = 0;
            var mats = new HashSet<Material>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer) continue;
                if (((1 << r.gameObject.layer) & cam.cullingMask) == 0) continue;
                if (!GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
                Mesh mesh = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    var m = shared[i];
                    if (m == null) continue;
                    mats.Add(m);
                    int passes = m.shader != null && m.shader.name == "SixtyFun/ToonLit" ? 2 : 1;
                    dc += passes;
                    if (mesh != null && i < mesh.subMeshCount) tris += (long)mesh.GetIndexCount(i) / 3 * passes;
                }
            }
            for (int i = 0; i < Warmup; i++) cam.Render();
            var times = new List<double>();
            for (int i = 0; i < Samples; i++)
            {
                var sw = Stopwatch.StartNew();
                cam.Render();
                sw.Stop();
                times.Add(sw.Elapsed.TotalMilliseconds);
            }
            times.Sort();
            return new Sample { dc = dc, sp = mats.Count, tris = tris, ms = times[times.Count / 2] };
        }
    }
}
