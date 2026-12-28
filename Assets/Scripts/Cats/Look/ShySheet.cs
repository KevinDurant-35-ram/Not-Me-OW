using UnityEngine;
using UnityEngine.Rendering;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Washing on the line: a player whose camera has it between itself and the cat sees through, its shadow stays on the wall. The other player still sees the sheet.
    /// Added by HouseLook to every sheet; picture only, colliders are not touched.
    /// </summary>
    public class ShySheet : MonoBehaviour
    {
        Renderer own; ShadowCastingMode was; readonly bool[] off = new bool[4];
        void OnEnable() { own = GetComponent<Renderer>(); if (own == null) { enabled = false; return; } was = own.shadowCastingMode; RenderPipelineManager.beginCameraRendering += Before; RenderPipelineManager.endCameraRendering += After; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Before; RenderPipelineManager.endCameraRendering -= After; if (own != null) own.shadowCastingMode = was; }

        void Before(ScriptableRenderContext x, Camera cam)
        {
            for (int i = 0; i < CatCamera.All.Count && i < off.Length; i++)
            {
                var c = CatCamera.All[i]; if (c == null || c.cam != cam || c.cat == null) continue;
                // a wider box to come back than to go: no flicker on the edge
                var b = own.bounds; b.Expand(off[i] ? 0.42f : 0.22f); Vector3 eye = cam.transform.position, to = c.cat.Mid - eye; float far = to.magnitude;
                off[i] = b.Contains(eye) || b.IntersectRay(new Ray(eye, to), out float d) && d < far; own.shadowCastingMode = off[i] ? ShadowCastingMode.ShadowsOnly : was; return;
            }
        }
        void After(ScriptableRenderContext x, Camera cam) { if (own.shadowCastingMode != was) own.shadowCastingMode = was; }
    }
}
