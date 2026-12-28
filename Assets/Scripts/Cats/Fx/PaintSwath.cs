using UnityEngine;
using UnityEngine.Rendering;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Полоса краски на стене. Своя сетка в 1 см от обоев; шейдер стены не трогает. Объекты берутся из запаса, в игре новые не создаются.
    /// Порядок: Lay, потом каждый кадр Reveal по высоте валика, Wipe по ходу тряпки, Drop вместе с обоями.
    /// </summary>
    public class PaintSwath : MonoBehaviour
    {
        static readonly int RevealId = Shader.PropertyToID("_Reveal"), DripId = Shader.PropertyToID("_Drip"), WipeId = Shader.PropertyToID("_Wipe"), ColorId = Shader.PropertyToID("_Color");
        static Mesh quad; static Material mat; MaterialPropertyBlock block; MeshRenderer rend; float reveal, drip, wipe, fall; bool falling; Vector3 speed; Color color = Color.white;
        public bool Busy => rend != null && rend.enabled;

        public static PaintSwath Make(Transform parent)
        {
            if (quad == null)
            {
                quad = new Mesh { name = "Swath" }; quad.vertices = new[] { new Vector3(-0.5f, 0f), new Vector3(0.5f, 0f), new Vector3(0.5f, 1f), new Vector3(-0.5f, 1f) }; quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
                quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) }; quad.triangles = new[] { 0, 2, 1, 0, 3, 2 }; quad.RecalculateBounds();
                mat = new Material(Shader.Find("Cats/FxSwath")); mat.SetTexture("_MainTex", Resources.Load<Texture2D>("Fx/T_Fx_PinkSwath"));
            }
            var go = new GameObject("PaintSwath"); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = quad; var p = go.AddComponent<PaintSwath>(); p.block = new MaterialPropertyBlock();
            p.rend = go.AddComponent<MeshRenderer>(); p.rend.sharedMaterial = mat; p.rend.shadowCastingMode = ShadowCastingMode.Off; p.rend.enabled = false; return p;
        }
        /// <summary>foot: нижняя середина полосы на стене, normal: из стены в комнату. Размер по умолчанию 0,52 на 1,7 м.</summary>
        public void Lay(Vector3 foot, Vector3 normal, float width = 0.52f, float height = 1.7f) { transform.SetPositionAndRotation(foot + normal * 0.01f, Quaternion.LookRotation(-normal)); transform.localScale = new Vector3(width, height, 1f); reveal = drip = 0f; wipe = -1f; falling = false; color = Color.white; rend.enabled = true; Apply(); }
        /// <summary>0..1: на какой высоте полосы сейчас валик.</summary>
        public void Reveal(float k) { reveal = Mathf.Max(reveal, Mathf.Clamp01(k)); }
        /// <summary>0..1: сколько стёрто сверху. На единице полоса исчезает.</summary>
        public void Wipe(float k) { wipe = Mathf.Max(wipe, Mathf.Clamp01(k)); if (wipe >= 1f) rend.enabled = false; }
        /// <summary>Обои под полосой сорвали: она падает вместе с ними.</summary>
        public void Drop(Vector3 push) { if (!Busy || falling) return; falling = true; fall = 0f; speed = push; }
        public void Clear() { if (rend != null) rend.enabled = false; }
        /// <summary>Точка для брызг валика и пены.</summary>
        public Vector3 Edge(bool rag) => transform.TransformPoint(0f, rag ? 1f - Mathf.Max(0f, wipe) : reveal, -0.03f);

        void LateUpdate()
        {
            if (!Busy) return; float dt = Time.deltaTime; if (reveal > 0.15f) drip = Mathf.MoveTowards(drip, 1f, dt / 2.4f);
            if (falling) { fall += dt; speed += Vector3.down * 9.8f * dt; transform.position += speed * dt; transform.Rotate(70f * dt, 0f, 0f, Space.Self); if (fall > 0.8f) rend.enabled = false; }
            Apply();
        }
        void Apply() { block.SetFloat(RevealId, reveal); block.SetFloat(DripId, drip); block.SetFloat(WipeId, wipe); block.SetColor(ColorId, color); rend.SetPropertyBlock(block); }
    }
}
