using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Two-way paint & glue physics hub. Owns pooled decals (paw prints, splats), wet paint puddles and glue puddles.
    /// Components living on props/pests (one file each): KnockablePaintBucket, GlueBucket, GluePuddle, PaintCoatedState.
    /// Decals sit 0.05m off walls and 0.03m off floors (no Z-fighting); everything is pre-pooled (zero GC in play).
    /// </summary>
    public class EmergentMessSystem : MonoBehaviour, IRoundResettable
    {
        public static EmergentMessSystem Instance { get; private set; }

        public Material decalMaterial;      // transparent, white base (tinted per decal via MPB)
        public Material glueMaterial;
        public Texture2D pawTexture, splatTexture;
        public int pawPool = 160, splatPool = 80, puddlePool = 8, gluePool = 8;

        struct Puddle { public GameObject go; public Color color; public float radius; public float until; }

        readonly List<Renderer> paws = new List<Renderer>();
        readonly List<Renderer> splats = new List<Renderer>();
        readonly List<Puddle> puddles = new List<Puddle>();
        readonly List<GluePuddle> glues = new List<GluePuddle>();
        int pawCursor, splatCursor, puddleCursor, glueCursor;
        MaterialPropertyBlock mpb;
        Material pawMat, splatMat;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            Instance = this;
            mpb = new MaterialPropertyBlock();
            if (pawTexture == null) pawTexture = MakePawTexture();
            if (splatTexture == null) splatTexture = MakeSplatTexture();
            if (decalMaterial == null) decalMaterial = MakeTransparentUnlit("Decal");
            pawMat = new Material(decalMaterial) { name = "PawDecal" }; SetTex(pawMat, pawTexture);
            splatMat = new Material(decalMaterial) { name = "SplatDecal" }; SetTex(splatMat, splatTexture);
            if (glueMaterial == null)
            {
                glueMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "GlueGloss" };
                glueMaterial.SetColor("_BaseColor", new Color(1f, 0.96f, 0.78f));
                glueMaterial.SetFloat("_Smoothness", 0.95f);
            }
            for (int i = 0; i < pawPool; i++) paws.Add(MakeQuad("Paw", pawMat));
            for (int i = 0; i < splatPool; i++) splats.Add(MakeQuad("Splat", splatMat));
            for (int i = 0; i < puddlePool; i++)
            {
                var r = MakeQuad("PaintPuddle", splatMat);
                puddles.Add(new Puddle { go = r.gameObject, until = -1f });
            }
            for (int i = 0; i < gluePool; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "GluePuddle";
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(transform, false);
                go.GetComponent<Renderer>().sharedMaterial = glueMaterial;
                go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var g = go.AddComponent<GluePuddle>();
                go.SetActive(false);
                glues.Add(g);
            }
        }

        void Start() { MatchStateController.Instance?.RegisterResettable(this); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void ResetForRound(bool full)
        {
            foreach (var r in paws) r.gameObject.SetActive(false);
            foreach (var r in splats) r.gameObject.SetActive(false);
            for (int i = 0; i < puddles.Count; i++) { var p = puddles[i]; p.go.SetActive(false); p.until = -1f; puddles[i] = p; }
            foreach (var g in glues) g.Despawn();
        }

        static void SetTex(Material m, Texture t)
        {
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
            m.mainTexture = t;
        }

        public static Material MakeTransparentUnlit(string name)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(sh) { name = name };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3001;
            return m;
        }

        Renderer MakeQuad(string n, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = n;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
            return r;
        }

        void Place(Renderer r, Vector3 pos, Vector3 normal, float yaw, float size, Color c)
        {
            float off = normal.y > 0.7f ? 0.03f : 0.05f;
            var t = r.transform;
            t.position = pos + normal * off;
            t.rotation = Quaternion.LookRotation(-normal, normal.y > 0.7f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0, 0, yaw);
            t.localScale = Vector3.one * size;
            mpb.SetColor(BaseColorId, c);
            r.SetPropertyBlock(mpb);
            r.gameObject.SetActive(true);
        }

        public static Vector3 ProjectToFloor(Vector3 pos)
        {
            int mask = SfLayers.WorldMask & ~(1 << SfLayers.Pest);
            if (Physics.Raycast(pos + Vector3.up * 0.08f, Vector3.down, out var hit, 1.8f, mask, QueryTriggerInteraction.Ignore)
                && hit.normal.y > 0.55f)
                return hit.point;
            return pos;
        }

        public void PawPrint(Vector3 pos, float yaw, Color c)
        {
            var r = paws[pawCursor]; pawCursor = (pawCursor + 1) % paws.Count;
            Place(r, ProjectToFloor(pos), Vector3.up, yaw, 0.14f, c);
        }

        /// <summary>Somebody has wiped the floor here.</summary>
        public void WipePaws(Vector3 at, float r) { foreach (var p in paws) if (p.gameObject.activeSelf && (p.transform.position - at).sqrMagnitude < r * r) p.gameObject.SetActive(false); }

        public void Splat(Vector3 pos, Vector3 normal, Color c, float size)
        {
            var r = splats[splatCursor]; splatCursor = (splatCursor + 1) % splats.Count;
            Place(r, pos, normal, Random.Range(0f, 360f), size, c);
        }

        public void SpawnPaintPuddle(Vector3 pos, Color c, float radius, float life = 15f)
        {
            var p = puddles[puddleCursor];
            var r = p.go.GetComponent<Renderer>();
            Place(r, pos, Vector3.up, Random.Range(0f, 360f), radius * 2.2f, c);
            p.color = c; p.radius = radius; p.until = Time.time + life;
            puddles[puddleCursor] = p;
            puddleCursor = (puddleCursor + 1) % puddles.Count;
        }

        public bool IsInPaintPuddle(Vector3 pos, out Color c)
        {
            for (int i = 0; i < puddles.Count; i++)
            {
                var p = puddles[i];
                if (p.until < Time.time || !p.go.activeSelf) continue;
                Vector3 d = pos - p.go.transform.position;
                if (Mathf.Abs(d.y) > 0.55f) continue;
                d.y = 0f;
                if (d.sqrMagnitude < p.radius * p.radius) { c = p.color; return true; }
            }
            c = Color.white;
            return false;
        }

        public GluePuddle SpawnGlue(Vector3 pos, float radius, float life)
        {
            var g = glues[glueCursor]; glueCursor = (glueCursor + 1) % glues.Count;
            g.Spawn(ProjectToFloor(pos) + Vector3.up * 0.012f, radius, life);
            return g;
        }

        public static bool IsInGlue(Vector3 p, out GluePuddle puddle)
        {
            puddle = null;
            var inst = Instance;
            if (inst == null) return false;
            for (int i = 0; i < inst.glues.Count; i++)
            {
                var g = inst.glues[i];
                if (g.Active && g.Contains(p)) { puddle = g; return true; }
            }
            return false;
        }

        public int ActiveGlueCount { get { int n = 0; foreach (var g in glues) if (g.Active) n++; return n; } }

        void Update()
        {
            for (int i = 0; i < puddles.Count; i++)
            {
                var p = puddles[i];
                if (p.go.activeSelf && p.until > 0f && Time.time > p.until) { p.go.SetActive(false); p.until = -1f; puddles[i] = p; }
            }
        }

        // -------- procedural decal textures
        static Texture2D MakePawTexture()
        {
            const int S = 64;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { name = "PawPrint", wrapMode = TextureWrapMode.Clamp };
            Vector2[] toes = { new Vector2(18, 44), new Vector2(28, 52), new Vector2(38, 52), new Vector2(47, 44) };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float a = 0f;
                    float pad = (new Vector2((p.x - 32f) / 15f, (p.y - 24f) / 12f)).magnitude;
                    a = Mathf.Max(a, Mathf.Clamp01((1f - pad) * 6f));
                    foreach (var toe in toes) a = Mathf.Max(a, Mathf.Clamp01((6.5f - Vector2.Distance(p, toe)) * 0.8f));
                    t.SetPixel(x, y, new Color(1, 1, 1, a * 0.9f));
                }
            t.Apply();
            return t;
        }

        static Texture2D MakeSplatTexture()
        {
            const int S = 128;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { name = "Splat", wrapMode = TextureWrapMode.Clamp };
            var rnd = new System.Random(7);
            var blobs = new List<Vector3>();
            blobs.Add(new Vector3(64, 64, 34));
            for (int i = 0; i < 9; i++)
            {
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2f; float dist = 28f + (float)rnd.NextDouble() * 26f;
                blobs.Add(new Vector3(64 + Mathf.Cos(ang) * dist, 64 + Mathf.Sin(ang) * dist, 5f + (float)rnd.NextDouble() * 9f));
            }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float a = 0f;
                    foreach (var b in blobs) a = Mathf.Max(a, Mathf.Clamp01((b.z - Vector2.Distance(new Vector2(x, y), new Vector2(b.x, b.y))) * 0.5f));
                    t.SetPixel(x, y, new Color(1, 1, 1, a * 0.95f));
                }
            t.Apply();
            return t;
        }
    }
}
