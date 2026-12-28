using UnityEngine;
using UnityEngine.Rendering;

namespace SixtyFun.Cats
{
    /// <summary>A thing that hangs where cameras fly: it is not drawn for a camera that comes this close, so it never stands between a player and the cat. The other player still sees it.</summary>
    public class ShyProp : MonoBehaviour
    {
        public float near = 1.3f; Renderer[] all; Vector3 middle;
        void OnEnable() { all = GetComponentsInChildren<Renderer>(); if (all.Length == 0) return; var b = all[0].bounds; foreach (var r in all) b.Encapsulate(r.bounds); middle = b.center; RenderPipelineManager.beginCameraRendering += Before; RenderPipelineManager.endCameraRendering += After; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Before; RenderPipelineManager.endCameraRendering -= After; Hide(false); }
        void Before(ScriptableRenderContext c, Camera cam) { if (cam.cameraType == CameraType.Game) Hide((cam.transform.position - middle).sqrMagnitude < near * near); }
        void After(ScriptableRenderContext c, Camera cam) => Hide(false);
        void Hide(bool on) { if (all != null) foreach (var r in all) if (r != null && r.forceRenderingOff != on) r.forceRenderingOff = on; }
    }
}
