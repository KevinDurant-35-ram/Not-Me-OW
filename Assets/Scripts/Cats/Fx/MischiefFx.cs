using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Все бумажные эффекты одной сеткой: один материал, один вызов отрисовки на камеру, в кадре память не выделяется.
    /// Наклейку к камере поворачивает шейдер, поэтому на разделённом экране она верна у обоих игроков.
    /// Файлы: Resources/Fx/fx_timeline.json, T_Fx_A.png, T_Fx_B.png, T_Fx_Scraps.png; шейдер Cats/FxPaper.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public class MischiefFx : MonoBehaviour
    {
        const int MaxQuads = 160, MaxLive = 32;
        /// <summary>0 «Низкое», 1 среднее, 2 высокое. Слои с большим tier не рисуются.</summary>
        public static int Tier = 2;
        /// <summary>1 при свете, 0,8 когда выбиты пробки.</summary>
        public static float Dim = 1f;
        public static int QuadsNow { get; private set; }
        /// <summary>Таблица эффектов для лаборатории и проверок. Пусто, пока не вызван Warm.</summary>
        public static IEnumerable<FxEffect> All => me != null ? me.map.Values : (IEnumerable<FxEffect>)new FxEffect[0];

        struct Live { public FxEffect e; public Transform at; public Vector3 pos; public float start, window, stop, scale, turn; public int id, seed; public bool mirror, follow; public Color32 room, player; }
        static MischiefFx me;
        readonly Dictionary<string, FxEffect> map = new Dictionary<string, FxEffect>(); readonly Live[] live = new Live[MaxLive]; int count, nextId = 1;
        readonly FxQuad[] quads = new FxQuad[MaxQuads]; readonly Vtx[] vtx = new Vtx[MaxQuads * 4];
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct Vtx { public Vector3 p; public Color32 c; public Vector4 uv0, uv1; }
        Mesh mesh; Material mat; MeshRenderer rend; static readonly int DimId = Shader.PropertyToID("_FxDim"); static readonly Color32 White = new Color32(255, 255, 255, 255);

        /// <summary>Вызвать за экраном загрузки: читает файлы и рисует один пустой кадр, чтобы шейдер был готов.</summary>
        public static void Warm() { if (me == null) { var go = new GameObject("MischiefFx"); me = go.AddComponent<MischiefFx>(); } }
        /// <summary>Эффект, привязанный к кости или вещи. window: длина окна разгрома для rampage_ring. Возвращает номер для Stop.</summary>
        public static int Play(string id, Transform at, Vector3 local = default, float window = 0f, Color? room = null, Color? player = null, bool mirror = false, float scale = 1f)
            => at == null ? 0 : Add(id, at, local, true, window, room, player, mirror, scale, 0f);
        /// <summary>Эффект в точке мира. turn: поворот вокруг вертикали для наклеек на полу, градусы, как transform.eulerAngles.y.</summary>
        public static int PlayAt(string id, Vector3 world, Color? room = null, Color? player = null, bool mirror = false, float scale = 1f, float turn = 0f) => Add(id, null, world, false, 0f, room, player, mirror, scale, turn);
        /// <summary>Убирает за 0,12 с. Петли без Stop живут, пока жив объект.</summary>
        public static void Stop(int handle) { if (me == null || handle == 0) return; for (int i = 0; i < me.count; i++) if (me.live[i].id == handle && me.live[i].stop <= 0f) me.live[i].stop = Time.time; }
        /// <summary>Конец смены, выход в меню, пропуск сцены.</summary>
        public static void StopAll() { if (me != null) me.count = 0; }

        static int Add(string id, Transform at, Vector3 pos, bool follow, float window, Color? room, Color? player, bool mirror, float scale, float turn)
        {
            Warm(); if (!me.map.TryGetValue(id, out var e)) { Debug.LogWarning("[Fx] нет эффекта " + id); return 0; }
            int slot = me.count;
            if (slot == MaxLive) { slot = -1; float old = float.MaxValue; for (int i = 0; i < MaxLive; i++) if (me.live[i].e.loop == 0 && me.live[i].start < old) { old = me.live[i].start; slot = i; } if (slot < 0) return 0; } else me.count++;
            int h = me.nextId++;
            me.live[slot] = new Live { e = e, at = at, pos = pos, follow = follow, start = Time.time, window = window, scale = scale, turn = turn, id = h, seed = h % 97 + 1, mirror = mirror, room = room ?? new Color(0.92f, 0.86f, 0.74f), player = player ?? new Color(0.93f, 0.55f, 0.16f) };
            return h;
        }

        void Awake()
        {
            me = this; var json = Resources.Load<TextAsset>("Fx/fx_timeline"); var table = JsonUtility.FromJson<FxTable>(json.text); FxEval.Link(table); foreach (var e in table.effects) map[e.id] = e;
            mat = new Material(Shader.Find("Cats/FxPaper")); mat.SetTexture("_TexA", Resources.Load<Texture2D>("Fx/T_Fx_A")); mat.SetTexture("_TexB", Resources.Load<Texture2D>("Fx/T_Fx_B")); mat.SetTexture("_TexS", Resources.Load<Texture2D>("Fx/T_Fx_Scraps"));
            mesh = new Mesh { name = "MischiefFx" }; mesh.MarkDynamic(); var ix = new ushort[MaxQuads * 6];
            for (int i = 0; i < MaxQuads; i++) { int v = i * 4, k = i * 6; ix[k] = (ushort)v; ix[k + 1] = (ushort)(v + 1); ix[k + 2] = (ushort)(v + 2); ix[k + 3] = (ushort)v; ix[k + 4] = (ushort)(v + 2); ix[k + 5] = (ushort)(v + 3); }
            mesh.SetVertexBufferParams(MaxQuads * 4, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4));
            Upload(MaxQuads); mesh.SetIndices(ix, MeshTopology.Triangles, 0, false); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; rend = gameObject.AddComponent<MeshRenderer>(); rend.sharedMaterial = mat; rend.shadowCastingMode = ShadowCastingMode.Off; rend.receiveShadows = false; rend.lightProbeUsage = LightProbeUsage.Off; rend.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
        void OnDestroy() { if (me == this) me = null; if (mesh != null) Destroy(mesh); if (mat != null) Destroy(mat); }

        void LateUpdate()
        {
            float now = Time.time; int n = 0;
            for (int i = 0; i < count; i++)
            {
                ref var L = ref live[i]; float t = now - L.start, fade = L.stop > 0f ? 1f - (now - L.stop) / 0.12f : 1f, len = L.window > 0f ? L.window : L.e.len;
                if (fade <= 0f || L.e.loop == 0 && t > len + 0.05f || L.follow && L.at == null) { live[i--] = live[--count]; live[count] = default; continue; }
                Vector3 p = L.follow ? L.at.TransformPoint(L.pos) : L.pos; int a = n; n = FxEval.Fill(L.e, t, L.window, Tier, L.seed, fade * L.scale, quads, n);
                for (int j = a; j < n; j++) Put(j, ref quads[j], p, ref L);
            }
            QuadsNow = n; rend.enabled = n > 0; if (n == 0) return;
            Shader.SetGlobalFloat(DimId, Dim); Upload(n); mesh.SetSubMesh(0, new SubMeshDescriptor(0, n * 6), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
        }

        void Upload(int n)
        {
            // the buffer keeps its size, only the first n quads are rewritten: SetVertices with a shorter count would cut the mesh under its own indices
            mesh.SetVertexBufferData(vtx, 0, 0, n * 4, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
        }

        void Put(int j, ref FxQuad q, Vector3 p, ref Live L)
        {
            float m = L.mirror ? -1f : 1f, a = -(q.rot * m + (q.floor ? L.turn : 0f)) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a), half = Mathf.Abs(q.size) * 0.5f, fl = (q.flips ? m : 1f) * (q.size < 0f ? -1f : 1f), cx = q.x * m, cy = q.y;
            if (q.ring > 0f) { half = q.size / 0.62f * q.ring / 0.75f * 0.5f; float dy = 1.06f * half; cx = -s * dy + q.x; cy = c * dy + q.y; }      // центр дуги нарисован на 0,53 клетки ниже её середины
            float g = 1f / q.grid, u0 = q.cell % q.grid * g, v1 = 1f - q.cell / q.grid * g, e = g * 0.004f; Color32 tint = q.tint == 1 ? L.room : q.tint >= 2 ? L.player : White; float far = q.ring > 0f ? 0f : 1f;
            for (int i = 0; i < 4; i++)
            {
                float x = i == 0 || i == 3 ? -1f : 1f, y = i < 2 ? -1f : 1f, px = x * half * fl, py = y * half; int v = j * 4 + i;
                ref var o = ref vtx[v]; o.p = p; o.uv0 = new Vector4(cx, cy, px * c - py * s, px * s + py * c); o.uv1 = new Vector4(x < 0f ? u0 + e : u0 + g - e, y < 0f ? v1 - g + e : v1 - e, q.tex, q.floor ? 1f : far * 0.5f); o.c = tint;
            }
        }
    }
}
