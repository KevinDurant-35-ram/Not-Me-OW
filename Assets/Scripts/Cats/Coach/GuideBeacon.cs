using UnityEngine;
using UnityEngine.Rendering;

namespace SixtyFun.Cats.Coach
{
    /// <summary>
    /// "Go there and do this" in the world, the way Roblox tutorials say it: a fat bouncing arrow, a glow on the target and chevrons running along the floor to it.
    /// On a wall the glow plays the claw stroke itself. Seen only by the camera of the player it is meant for.
    /// </summary>
    public class GuideBeacon
    {
        static readonly int Tint = Shader.PropertyToID("_Tint"), Mode = Shader.PropertyToID("_Mode"), Fade = Shader.PropertyToID("_Fade"), Long = Shader.PropertyToID("_Long");
        const float TrailWide = 0.62f, Lift = 0.05f;
        static Mesh arrowMesh, columnMesh, quadMesh;
        readonly PlayerCat cat;
        readonly GameObject root;
        readonly MeshRenderer arrow, column, patch, trail;
        readonly Mesh trailMesh = new Mesh { name = "GuideTrail" };
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector3[] vs = new Vector3[96]; readonly Vector2[] uvs = new Vector2[96]; readonly int[] tris = new int[47 * 6];
        bool on;

        public GuideBeacon(PlayerCat c)
        {
            cat = c; root = new GameObject("GuideBeacon_" + c.slot);
            var solid = new Material(Resources.Load<Shader>("Cats/GuideArrow")); var light = new Material(Resources.Load<Shader>("Cats/GuideGlow"));
            trailMesh.MarkDynamic();
            if (arrowMesh == null) { arrowMesh = Arrow(); columnMesh = Column(); quadMesh = Quad(); }
            arrow = Part("Arrow", arrowMesh, solid); column = Part("Column", columnMesh, light); patch = Part("Patch", quadMesh, light); trail = Part("Trail", trailMesh, light);
            var life = root.AddComponent<Life>(); life.owner = this;
            root.SetActive(false);
        }

        MeshRenderer Part(string n, Mesh m, Material mat)
        {
            var g = new GameObject(n) { layer = 2 }; g.transform.SetParent(root.transform, false); g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return r;
        }

        /// <summary>Subscribes only while something is shown, and cleans up with the scene.</summary>
        class Life : MonoBehaviour
        {
            public GuideBeacon owner;
            void OnEnable() => RenderPipelineManager.beginCameraRendering += Before;
            void OnDisable() => RenderPipelineManager.beginCameraRendering -= Before;
            void Before(ScriptableRenderContext x, Camera c) { if (owner != null) owner.Only(c); }
            void OnDestroy() { if (owner == null) return; Destroy(owner.trailMesh); Destroy(owner.arrow.sharedMaterial); Destroy(owner.trail.sharedMaterial); }
        }

        void Only(Camera c)
        {
            bool off = cat.cam == null || c != cat.cam.cam;
            arrow.forceRenderingOff = column.forceRenderingOff = patch.forceRenderingOff = trail.forceRenderingOff = off;
        }

        public void Hide() { if (on && root != null) root.SetActive(false); on = false; }

        /// <param name="age">Seconds since this goal appeared: the arrow drops in.</param>
        public void Show(Vector3 at, Vector3? wall, Color c, float age, Vector3[] corners, int count)
        {
            if (root == null) return;
            if (!on) { on = true; root.SetActive(true); }
            Vector3 eye = cat.cam.transform.position; float t = Time.time, far = Vector3.Distance(eye, at + Vector3.up * 0.3f), s = Mathf.Clamp(far * 0.22f, 0.45f, 2.2f), pop = Mathf.Clamp01(age / 0.35f);
            pop = 1f + 2.7f * Mathf.Pow(pop - 1f, 3f) + 1.7f * (pop - 1f) * (pop - 1f);                     // a little too far, then back
            float hop = Mathf.Abs(Mathf.Sin(t * 3.6f));

            // the arrow: down on things, slanting into walls
            Vector3 dir = wall.HasValue ? (-wall.Value + Vector3.down * 0.9f).normalized : Vector3.down;
            var a = arrow.transform; a.position = at - dir * ((0.16f + 0.24f * hop) * s) + Vector3.up * (wall.HasValue ? 0.25f : 0.12f);
            a.rotation = wall.HasValue ? Quaternion.LookRotation(Vector3.Cross(dir, Vector3.Cross(Vector3.up, dir)), -dir) * Quaternion.Euler(0f, Mathf.Sin(t * 1.8f) * 22f, 0f) : Quaternion.Euler(0f, cat.cam.transform.eulerAngles.y + Mathf.Sin(t * 1.8f) * 38f, 0f);
            float squash = 1f - 0.16f * Mathf.Clamp01(1f - hop * 4f); a.localScale = new Vector3(s / Mathf.Sqrt(squash), s * squash, s / Mathf.Sqrt(squash)) * pop;
            // never between the player and the cat, never in the lens
            Vector3 body = a.position - dir * (0.25f * s), sight = cat.Mid - eye; float along = Mathf.Clamp01(Vector3.Dot(body - eye, sight) / Mathf.Max(0.01f, sight.sqrMagnitude));
            arrow.enabled = (body - eye).magnitude > 1.5f && (along > 0.98f || (body - eye - sight * along).magnitude > 0.35f * s);
            Paint(arrow, c, 0f, 1f, 0f);

            // the glow: a pool of light on the floor under it, or the stroke on the wall
            column.enabled = !wall.HasValue; patch.enabled = wall.HasValue;
            if (wall.HasValue)
            {
                patch.transform.SetPositionAndRotation(at + wall.Value * 0.035f, Quaternion.LookRotation(-wall.Value, Vector3.up)); patch.transform.localScale = new Vector3(1.15f, 1.15f, 1f) * pop;
                Paint(patch, c, 2f, 1f, 0f);
            }
            else
            {
                float floor = Physics.Raycast(at + Vector3.up * 0.1f, Vector3.down, out var h, 2.6f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore) ? h.point.y : at.y - 0.3f;
                column.transform.position = new Vector3(at.x, floor + 0.02f, at.z); column.transform.localScale = new Vector3(0.62f, Mathf.Max(0.7f, at.y - floor + 0.5f), 0.62f) * pop;
                Paint(column, c, 1f, 1f, 0f);
            }
            trail.enabled = count > 1; if (count > 1) Trail(corners, Mathf.Min(count, 47), c, Mathf.Clamp01(age / 0.5f));
        }

        void Paint(MeshRenderer r, Color c, float mode, float fade, float length)
        {
            block.SetColor(Tint, c); block.SetFloat(Mode, mode); block.SetFloat(Fade, fade); block.SetFloat(Long, length); r.SetPropertyBlock(block);
        }

        /// <summary>One flat ribbon through the corners of the path. It starts at the cat, so it is redrawn every frame.</summary>
        void Trail(Vector3[] p, int n, Color c, float fade)
        {
            // the corners are up to a third of a second old: the ones already behind the cat are dropped
            int first = 1; Vector3 me = cat.transform.position;
            while (first < n - 1 && Vector3.Dot(p[first] - me, p[first + 1] - p[first]) < 0f && (p[first] - me).sqrMagnitude < 1.5f) first++;
            int k = 0; float len = 0f; Vector3 last = me;
            for (int i = first - 1; i < n; i++)
            {
                Vector3 q = i == first - 1 ? me : p[i], before = i == first - 1 ? q : i == first ? me : p[i - 1], after = i < n - 1 ? p[i + 1] : q;
                Vector3 inDir = Flat(q - before), outDir = Flat(after - q), d = (inDir + outDir).normalized; if (d == Vector3.zero) continue;
                float corner = inDir == Vector3.zero || outDir == Vector3.zero ? 1f : Mathf.Max(0.55f, Vector3.Dot(d, outDir)); Vector3 side = Vector3.Cross(Vector3.up, d) * (TrailWide * 0.5f / corner);
                len += k == 0 ? 0f : Vector3.Distance(q, last); last = q; q.y += Lift;
                vs[k * 2] = q - side; vs[k * 2 + 1] = q + side; uvs[k * 2] = new Vector2(len, 0f); uvs[k * 2 + 1] = new Vector2(len, 1f); k++;
            }
            trail.enabled = k > 1; if (k < 2) return;
            for (int i = 0; i < k - 1; i++) { int a = i * 2, b = i * 6; tris[b] = a; tris[b + 1] = a + 2; tris[b + 2] = a + 1; tris[b + 3] = a + 1; tris[b + 4] = a + 2; tris[b + 5] = a + 3; }
            trailMesh.Clear(); trailMesh.SetVertices(vs, 0, k * 2); trailMesh.SetUVs(0, uvs, 0, k * 2); trailMesh.SetTriangles(tris, 0, (k - 1) * 6, 0);
            Paint(trail, c, 3f, fade, len);
        }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 1e-6f ? Vector3.zero : v.normalized; }

        // ------------------------------------------------------------------ shapes
        /// <summary>A thick toy arrow, tip at the origin, pointing down. Every face has its own corners so the light stays flat.</summary>
        static Mesh Arrow()
        {
            var o = new[] { new Vector2(0f, 0f), new Vector2(0.21f, 0.22f), new Vector2(0.09f, 0.22f), new Vector2(0.09f, 0.48f), new Vector2(-0.09f, 0.48f), new Vector2(-0.09f, 0.22f), new Vector2(-0.21f, 0.22f) };
            const float D = 0.065f; var v = new System.Collections.Generic.List<Vector3>(); var n = new System.Collections.Generic.List<Vector3>(); var f = new System.Collections.Generic.List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 want) { if (Vector3.Dot(Vector3.Cross(b - a, c - a), want) < 0f) (b, c) = (c, b); foreach (var x in new[] { a, b, c }) { f.Add(v.Count); v.Add(x); n.Add(want); } }
            foreach (float z in new[] { -D, D })
            {
                Vector3 P(int i) => new Vector3(o[i].x, o[i].y, z); Vector3 w = Vector3.forward * Mathf.Sign(z);
                Tri(P(0), P(1), P(6), w); Tri(P(2), P(3), P(4), w); Tri(P(2), P(4), P(5), w);
            }
            for (int i = 0; i < o.Length; i++)
            {
                Vector2 a = o[i], b = o[(i + 1) % o.Length], e = (b - a).normalized; Vector3 w = new Vector3(e.y, -e.x, 0f);
                Vector3 a0 = new Vector3(a.x, a.y, -D), a1 = new Vector3(a.x, a.y, D), b0 = new Vector3(b.x, b.y, -D), b1 = new Vector3(b.x, b.y, D); Tri(a0, b0, b1, w); Tri(a0, b1, a1, w);
            }
            // where the outline grows: away from the middle, the same for every copy of a corner
            var grow = new System.Collections.Generic.List<Vector3>(); foreach (var x in v) grow.Add(new Vector3(Mathf.Sign(x.x) * (Mathf.Abs(x.x) < 0.001f ? 0f : 1f), x.y < 0.001f ? -1.4f : x.y > 0.4f ? 1f : Mathf.Abs(x.x) > 0.15f ? 0.45f : 0f, Mathf.Sign(x.z)));
            var m = new Mesh { name = "GuideArrow" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, grow); m.SetTriangles(f, 0); m.bounds = new Bounds(Vector3.up * 0.25f, Vector3.one); return m;
        }

        /// <summary>Open cylinder, radius 1, height 1, plus a disc on the floor (uv.x above 1 marks the disc).</summary>
        static Mesh Column()
        {
            const int N = 28; var v = new Vector3[(N + 1) * 4]; var u = new Vector2[v.Length]; var t = new int[N * 12];
            for (int i = 0; i <= N; i++)
            {
                float a = i * Mathf.PI * 2f / N; Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); int k = i * 4;
                v[k] = d; v[k + 1] = d + Vector3.up; v[k + 2] = Vector3.zero; v[k + 3] = d; u[k] = new Vector2(0f, 0f); u[k + 1] = new Vector2(0f, 1f); u[k + 2] = new Vector2(2f, 0f); u[k + 3] = new Vector2(2f, 1f);
                if (i == N) break; int j = i * 12;
                t[j] = k; t[j + 1] = k + 1; t[j + 2] = k + 5; t[j + 3] = k; t[j + 4] = k + 5; t[j + 5] = k + 4; t[j + 6] = k + 2; t[j + 7] = k + 7; t[j + 8] = k + 3; t[j + 9] = t[j + 10] = t[j + 11] = k + 2;
            }
            return new Mesh { name = "GuideColumn", vertices = v, uv = u, triangles = t };
        }

        static Mesh Quad() => new Mesh
        {
            name = "GuidePatch", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
            uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 }
        };
    }
}
