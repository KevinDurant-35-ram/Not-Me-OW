using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>The house itself: walls of wallpaper with a roll standing at each end, a newspaper hat for a roof, the roller as a scratching post, the bucket on its side as a bed, the lamp. Only a picture: cats walk through, his paths do not change.</summary>
    public class Attic : MonoBehaviour
    {
        const float Radius = 0.56f, High = 0.60f;
        readonly GameObject[] parts = new GameObject[5]; readonly Vector3[] at = new Vector3[5]; readonly Vector3[] size = new Vector3[5]; readonly List<Object> made = new List<Object>(); Light glow; float dropT = -1f; int dropping = -1;
        /// <summary>Where the missing thing is drawn in chalk.</summary>
        public Transform Mark { get; private set; }
        public Vector3 Door => transform.TransformPoint(0f, 0.1f, -0.75f);
        public Vector3 Spot(Thing t) => transform.TransformPoint(at[(int)t] + Vector3.up * 0.25f);
        public Vector3 Eye => transform.TransformPoint(0.35f, 1.12f, -2.15f); public Vector3 Look => transform.TransformPoint(0.02f, 0.36f, 0f);
        static readonly Vector3[] marks = { new Vector3(0f, 0.42f, -0.35f), new Vector3(0f, 1.0f, -0.25f), new Vector3(0.95f, 0.55f, -0.2f), new Vector3(-0.90f, 0.42f, -0.35f), new Vector3(0.74f, 0.36f, -0.75f) };
        /// <summary>The drawing hangs where this thing will be.</summary>
        public void Aim(Thing t) => Mark.localPosition = marks[(int)t];
        public Vector3 Seat(int i) => transform.TransformPoint(i == 0 ? new Vector3(-0.32f, 0.02f, -0.50f) : new Vector3(0.16f, 0.02f, -0.54f));
        public Quaternion SeatTurn(int i) => transform.rotation * Quaternion.Euler(0f, i == 0 ? 160f : 205f, 0f);

        public void Build(HouseKit kit, Vector3 where, float yaw)
        {
            transform.SetPositionAndRotation(where, Quaternion.Euler(0f, yaw, 0f)); Mark = new GameObject("Mark").transform; Mark.SetParent(transform, false); Mark.localPosition = new Vector3(0f, 0.55f, 0.1f);
            Transform Part(Thing t, Vector3 p) { var g = new GameObject(t.ToString()); g.transform.SetParent(transform, false); g.transform.localPosition = p; parts[(int)t] = g; at[(int)t] = p; size[(int)t] = Vector3.one; g.SetActive(false); return g.transform; }
            GameObject Model(Thing t, Transform to, Vector3 p, Quaternion r, float s) { var g = Mischief.Spawn(kit.things[(int)t], to, "SM_" + t); CatsHouse.Undress(g, t); g.transform.localPosition = p; g.transform.localRotation = r; g.transform.localScale = Vector3.one * s; return g; }

            var walls = Part(Thing.Roll, Vector3.zero); var sheet = new GameObject("Paper"); sheet.transform.SetParent(walls, false); sheet.AddComponent<MeshFilter>().sharedMesh = Wall();
            var skin = sheet.AddComponent<MeshRenderer>(); var m = Keep(new Material(kit.toon)); if (HouseLook.Print(RoomId.Living, out var print, out var per)) { m.SetTexture("_BaseMap", print); m.SetTextureScale("_BaseMap", per); } m.SetFloat("_OutlineWidth", 0f); m.SetFloat("_VertexAO", 0f); skin.sharedMaterial = m; skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            foreach (float s in new[] { -1f, 1f }) Model(Thing.Roll, walls, new Vector3(s * Radius, High * 0.5f + 0.01f, -0.30f), Quaternion.Euler(0f, 0f, 90f), 1.12f).transform.localPosition += Vector3.right * 0.06f;
            Model(Thing.Hat, Part(Thing.Hat, new Vector3(0f, High - 0.03f, 0.02f)), Vector3.zero, Quaternion.identity, 3.35f);
            Model(Thing.Roller, Part(Thing.Roller, new Vector3(0.98f, 0.02f, 0.02f)), new Vector3(0f, 0.42f, 0f), Quaternion.Euler(-90f, 25f, 0f), 1.5f);
            Model(Thing.Bucket, Part(Thing.Bucket, new Vector3(-0.88f, 0.23f, 0.02f)), new Vector3(0f, 0f, 0.26f), Quaternion.Euler(-90f, 0f, 0f), 1.35f);
            var lamp = Part(Thing.Lamp, new Vector3(0.74f, 0.01f, -0.62f)); Model(Thing.Lamp, lamp, Vector3.zero, Quaternion.Euler(0f, 145f, 0f), 0.95f);
            glow = new GameObject("Glow").AddComponent<Light>(); glow.transform.SetParent(lamp, false); glow.transform.localPosition = new Vector3(-0.35f, 0.42f, 0.42f); glow.type = LightType.Point; glow.range = 2.4f; glow.intensity = 2.2f; glow.color = new Color(1f, 0.78f, 0.46f); glow.shadows = LightShadows.None;
        }
        T Keep<T>(T o) where T : Object { made.Add(o); return o; }
        void OnDestroy() { foreach (var o in made) if (o != null) Destroy(o); }

        /// <summary>A strip of wallpaper standing on its edge in a horseshoe, open to the front, both sides printed, waving a little like paper does.</summary>
        Mesh Wall()
        {
            const int N = 40; var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float len = 0f; Vector3 last = Vector3.zero;
            foreach (float side in new[] { 1f, -1f })
            {
                int first = v.Count; len = 0f;
                for (int i = 0; i <= N; i++)
                {
                    float k = i / (float)N, a = Mathf.Lerp(-0.18f, 1.18f, k) * Mathf.PI, wave = 0.022f * Mathf.Sin(k * 26f); Vector3 dir = new Vector3(-Mathf.Cos(a), 0f, Mathf.Sin(a)), p = dir * (Radius + wave); p.z = p.z * 0.92f + 0.02f;
                    if (i > 0) len += (p - last).magnitude; last = p; for (int h = 0; h < 2; h++) { v.Add(p + dir * 0.002f * side + Vector3.up * (h * (High + 0.012f * Mathf.Sin(k * 17f)))); n.Add(dir * side); u.Add(new Vector2(len * side, h * High)); }
                    if (i == N) break; int q = first + i * 2; if (side > 0f) t.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 }); else t.AddRange(new[] { q, q + 1, q + 2, q + 1, q + 3, q + 2 });
                }
            }
            var m = Keep(new Mesh { name = "HouseWall" }); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); Vector3 c = Vector3.Cross(v[2] - v[0], v[1] - v[0]); if (Vector3.Dot(c, n[0]) < 0f) { t.Reverse(); m.SetTriangles(t, 0); } return m;
        }

        public void Show(Thing t, bool on) { parts[(int)t].SetActive(on); parts[(int)t].transform.localPosition = at[(int)t]; parts[(int)t].transform.localScale = size[(int)t]; if (dropping == (int)t) dropping = -1; }
        public bool Shown(Thing t) => parts[(int)t].activeSelf;
        /// <summary>1 = as bright as in the game; a white dust sheet next to the lamp burns out in a close-up.</summary>
        public float Shine { set { if (glow != null) glow.intensity = 2.2f * value; } }
        /// <summary>Falls into its place from under the rafters and springs.</summary>
        public void Drop(Thing t) { Show(t, true); dropping = (int)t; dropT = 0f; Update(); }
        public void Rest() { if (dropping >= 0) Show((Thing)dropping, true); dropping = -1; }

        void Update()
        {
            if (dropping < 0) return; dropT += Time.deltaTime; const float Fall = 0.30f; var p = parts[dropping].transform; Vector3 home = at[dropping];
            if (dropT < Fall) { float k = dropT / Fall; p.localPosition = home + Vector3.up * 0.9f * (1f - k * k); p.localScale = new Vector3(0.94f, 1.08f, 0.94f); return; }
            float s = dropT - Fall, w = 0.22f * Mathf.Exp(-s * 7f) * Mathf.Cos(s * 24f); p.localPosition = home; p.localScale = new Vector3(1f + w * 0.6f, 1f - w, 1f + w * 0.6f); if (s > 0.8f) { p.localScale = Vector3.one; dropping = -1; }
        }
    }
}
