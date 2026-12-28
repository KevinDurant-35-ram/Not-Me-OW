using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>One pair of ears for two cameras: halfway between the cats, closer to whoever the painter is after.</summary>
    public class SplitListener : MonoBehaviour
    {
        void LateUpdate()
        {
            var r = CatsRound.Instance; if (r == null || r.cats.Length == 0) return;
            if (r.finale != null && r.finale.cam.enabled) { transform.SetPositionAndRotation(r.finale.cam.transform.position, r.finale.cam.transform.rotation); return; }
            var a = r.cats[0]; var b = r.cats[r.cats.Length - 1];
            float k = r.painter.Target == a ? 0.25f : r.painter.Target == b ? 0.75f : 0.5f;
            Vector3 want = Vector3.Lerp(a.transform.position, b.transform.position, k) + Vector3.up;
            transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            transform.rotation = r.cameras[0].transform.rotation;
        }
    }
}
