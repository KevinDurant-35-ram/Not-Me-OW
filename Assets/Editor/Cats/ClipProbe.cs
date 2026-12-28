using System.Collections.Generic;
using System.Linq;
using System.Text;
using SixtyFun.Cats;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// Finds things that go through each other in a cutscene: a surface between a point of the skin and the bone that carries it. Used by StoryLab with the word "probe"; result Temp/Cats/clip_report.txt.
    /// Looks at every actor against the set, the props, the other actors, and at his own arms against his own body.
    /// </summary>
    public static class ClipProbe
    {
        class Skin { public SkinnedMeshRenderer r; public Mesh baked; public int[] bone; public string[] names; public int[] body; public MeshCollider solid, own; public Mesh solidMesh, ownMesh; }
        class Hit { public int most; public float deep, at; public Vector3 where; public int times; }
        static readonly Dictionary<SkinnedMeshRenderer, Skin> skins = new Dictionary<SkinnedMeshRenderer, Skin>(); static readonly Dictionary<Renderer, MeshCollider> set = new Dictionary<Renderer, MeshCollider>(); static readonly Dictionary<string, Hit> hits = new Dictionary<string, Hit>();
        const int Step = 5; static readonly string[] Trunk = { "Hips", "Spine", "Spine2", "Chest", "Belly", "Neck", "Head" }, Arm = { "LoArm", "Hand", "Fingers", "Thumb" };

        public static void Begin() { skins.Clear(); set.Clear(); hits.Clear(); }
        static MeshCollider Solid(string n) { var g = new GameObject("Probe_" + n) { layer = 2 }; return g.AddComponent<MeshCollider>(); }
        static string Part(string b) { int dot = b.IndexOf('.'); string s = dot > 0 ? b.Substring(0, dot) : b; return s.StartsWith("Tail") ? "Tail" : s; }

        static Skin Of(SkinnedMeshRenderer r)
        {
            if (skins.TryGetValue(r, out var s)) return s; s = new Skin { r = r, baked = new Mesh(), names = r.bones.Select(b => b != null ? b.name : "-").ToArray() }; s.bone = r.sharedMesh.boneWeights.Select(w => w.boneIndex0).ToArray(); var t = r.sharedMesh.triangles; var body = new List<int>();
            for (int i = 0; i < t.Length; i += 3) if (Trunk.Contains(s.names[s.bone[t[i]]])) { body.Add(t[i]); body.Add(t[i + 1]); body.Add(t[i + 2]); }
            s.body = body.ToArray(); s.solid = Solid(r.name); s.own = Solid(r.name + "_own"); s.solidMesh = new Mesh(); s.ownMesh = new Mesh(); return skins[r] = s;
        }
        static MeshCollider Of(MeshRenderer r)
        {
            if (set.TryGetValue(r, out var c)) { if (c != null && !r.isPartOfStaticBatch) Place(c, r); return c; } var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) return set[r] = null; Mesh m = f.sharedMesh; if (!m.isReadable) return set[r] = null;
            if (r.isPartOfStaticBatch) { var all = new List<int>(); for (int i = 0; i < r.sharedMaterials.Length && r.subMeshStartIndex + i < m.subMeshCount; i++) all.AddRange(m.GetTriangles(r.subMeshStartIndex + i)); var map = new Dictionary<int, int>(); var v = m.vertices; var nv = new List<Vector3>(); for (int i = 0; i < all.Count; i++) { if (!map.TryGetValue(all[i], out int k)) { map[all[i]] = k = nv.Count; nv.Add(v[all[i]]); } all[i] = k; } if (nv.Count == 0) return set[r] = null; m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(nv); m.SetTriangles(all, 0); }
            c = Solid(r.name); c.sharedMesh = m; if (!r.isPartOfStaticBatch) Place(c, r); return set[r] = c;
        }
        static void Place(MeshCollider c, Renderer r) { c.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); c.transform.localScale = r.transform.lossyScale; if (r.name == "Story_Sheet" || r.name == "Story_RagOnPlan") c.sharedMesh = r.GetComponent<MeshFilter>().sharedMesh; }

        public static void Sample(string shot, float t)
        {
            bool back = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; var R = CatsRound.Instance; var who = new List<(string name, Transform root)>(); foreach (var c in R.allCats) who.Add((c.slot == 0 ? "Ginger" : "Bordo", c.transform)); who.Add(("Painter", R.painter.transform)); who.Add(("Inspector", R.finale.inspector.transform)); who = who.Where(w => w.root.gameObject.activeInHierarchy && w.root.position.y > -5f).ToList();
            var live = new List<(string name, Transform root, Skin s, Vector3[] v, Bounds b)>();
            foreach (var w in who) { var r = w.root.GetComponentsInChildren<SkinnedMeshRenderer>().Where(x => x.enabled).OrderByDescending(x => x.sharedMesh.vertexCount).FirstOrDefault(); if (r == null) continue; var s = Of(r); r.BakeMesh(s.baked, true); var v = s.baked.vertices; var m = r.transform.localToWorldMatrix; for (int i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(v[i]); var b = new Bounds(v[0], Vector3.zero); foreach (var p in v) b.Encapsulate(p);
                s.solid.sharedMesh = null; s.solidMesh.Clear(); s.solidMesh.vertices = v; s.solidMesh.triangles = r.sharedMesh.triangles; s.solid.sharedMesh = s.solidMesh; s.own.sharedMesh = null; s.ownMesh.Clear(); s.ownMesh.vertices = v; s.ownMesh.triangles = s.body; s.own.sharedMesh = s.ownMesh; live.Add((w.name, w.root, s, v, b)); }
            var things = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.name != "Story_Pic" && r.name != "Story_Claw" && r.name != "Cylinder" && !r.name.StartsWith("Quad") && !who.Any(w => r.transform.IsChildOf(w.root))).ToArray(); Physics.SyncTransforms();
            foreach (var a in live)
            {
                var near = new List<(string n, Collider c, int kind)>(); foreach (var r in things) if (r.bounds.Intersects(a.b)) { var c = Of(r); if (c != null) near.Add((r.name, c, r.name.Contains("Floor") || r.name.Contains("DropCloth") || r.name.Contains("Carpet") || r.name.Contains("Rug") ? 1 : 0)); }
                foreach (var o in live) if (o.root != a.root && o.b.Intersects(a.b)) near.Add((o.name, o.s.solid, 0)); near.Add(("own body", a.s.own, 2)); Physics.SyncTransforms();
                var bones = a.s.r.bones; var count = new Dictionary<string, (int n, float d, Vector3 at)>();
                void Ray(Vector3 from, Vector3 to, string part, int weight) { Vector3 d = to - from; float len = d.magnitude; if (len < 0.004f) return; d /= len; foreach (var x in near) { if (x.kind == 1 && (part == "Foot" || part.StartsWith("Paw") || part.StartsWith("LoLeg"))) continue; if (x.kind == 2 && !Arm.Contains(part)) continue; if (!x.c.Raycast(new Ray(from, d), out var h, len)) continue; float deep = len - h.distance; if (deep < 0.012f) continue; string k = part + " in " + x.n; count.TryGetValue(k, out var q); count[k] = (q.n + weight, Mathf.Max(q.d, deep), deep > q.d ? h.point : q.at); } }
                for (int i = 0; i < a.v.Length; i += Step) { var b = bones[a.s.bone[i]]; if (b != null) Ray(b.position, a.v[i], Part(b.name), 1); }
                foreach (var b in bones) if (b != null && b.parent != null && bones.Contains(b.parent) && Arm.Contains(Part(b.name)) && Part(b.name) != "LoArm") Ray(b.parent.position, b.position, Part(b.name), 8);
                foreach (var kv in count) { if (kv.Value.n < 3) continue; string k = shot + " | " + a.name + " | " + kv.Key; if (!hits.TryGetValue(k, out var h)) hits[k] = h = new Hit(); h.times++; h.most = Mathf.Max(h.most, kv.Value.n); if (kv.Value.d > h.deep) { h.deep = kv.Value.d; h.at = t; h.where = kv.Value.at; } }
            }
            Physics.queriesHitBackfaces = back;
        }
        public static string Report() { var sb = new StringBuilder("shot | who | part in what | points (of a fifth) | deep, cm | samples | worst at, s | where\n"); foreach (var g in hits.GroupBy(x => x.Key.Split('|')[0])) foreach (var x in g.OrderByDescending(x => x.Value.most * x.Value.deep)) sb.AppendLine(x.Key + " | " + x.Value.most + " | " + (x.Value.deep * 100f).ToString("0.0") + " | " + x.Value.times + " | " + x.Value.at.ToString("0.0") + " | " + x.Value.where.ToString("F2")); return sb.ToString(); }
    }
}
