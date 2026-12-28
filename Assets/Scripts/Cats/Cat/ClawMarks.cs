using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Claw marks exactly where the cat ran. They vanish with the paper they are on, or once the painter has repaired the zone.</summary>
    public class ClawMarks : MonoBehaviour, IRoundResettable
    {
        public static ClawMarks Instance { get; private set; }
        const int Pool = 220;
        readonly Transform[] marks = new Transform[Pool];
        readonly RenovationZone[] zones = new RenovationZone[Pool]; readonly Panel[] panels = new Panel[Pool];
        int next, check;

        void Awake()
        {
            Instance = this;
            var mat = EmergentMessSystem.MakeTransparentUnlit("ClawMarks");
            var tex = Texture();
            mat.SetTexture("_BaseMap", tex); mat.mainTexture = tex;
            for (int i = 0; i < Pool; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(go.GetComponent<Collider>());
                go.name = "Claw"; go.transform.SetParent(transform, false);
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                go.SetActive(false);
                marks[i] = go.transform;
            }
        }

        void Start() => MatchStateController.Instance?.RegisterResettable(this);
        void OnDestroy() { if (Instance == this) Instance = null; }
        public void ResetForRound(bool full) { for (int i = 0; i < Pool; i++) { marks[i].gameObject.SetActive(false); zones[i] = null; } }

        public void Add(Vector3 p, Vector3 normal, Vector3 dir, RenovationZone z, Panel paper = null)
        {
            int i = next; next = (next + 1) % Pool;
            dir = Vector3.ProjectOnPlane(dir, normal);
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.ProjectOnPlane(Vector3.up + Vector3.forward * 0.01f, normal);
            bool floor = normal.y > 0.7f;
            marks[i].position = p + normal * (floor ? 0.016f : 0.022f) + (floor ? Vector3.zero : Vector3.up * Random.Range(-0.05f, 0.05f));
            marks[i].rotation = Quaternion.LookRotation(-normal, dir);
            marks[i].localScale = new Vector3(0.2f, 0.36f, 1f);
            zones[i] = z; panels[i] = paper;
            marks[i].gameObject.SetActive(true);
        }

        void Update()
        {
            for (int k = 0; k < 24; k++)
            {
                check = (check + 1) % Pool;
                if (zones[check] == null || zones[check].Damage > 0.01f && (panels[check] == null || panels[check].Whole(panels[check].On(marks[check].position), 0.06f, 0.06f))) continue;      // the scratch goes with its paper
                marks[check].gameObject.SetActive(false); zones[check] = null;
            }
        }

        static Texture2D Texture()
        {
            const int W = 64, H = 128;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "Claw" };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = y / (H - 1f), a = 0f, edge = 0f;
                    for (int c = 0; c < 4; c++)
                    {
                        float cx = 10f + c * 14.5f + Mathf.Sin(v * 3f + c) * 2f;
                        float from = 0.06f + (c % 3) * 0.05f, to = 0.95f - ((c + 1) % 3) * 0.06f;
                        float taper = Mathf.Clamp01((v - from) * 6f) * Mathf.Clamp01((to - v) * 6f), w = 2.6f * taper, d = Mathf.Abs(x - cx);
                        a = Mathf.Max(a, Mathf.Clamp01(w - d + 0.5f));
                        if (taper > 0.1f) edge = Mathf.Max(edge, Mathf.Clamp01(w + 1.8f - d));
                    }
                    var col = Color.Lerp(new Color(0.96f, 0.9f, 0.78f), new Color(0.34f, 0.2f, 0.15f), a);   // torn paper rim, dark groove
                    col.a = Mathf.Max(a, edge * 0.85f);
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }
    }
}
