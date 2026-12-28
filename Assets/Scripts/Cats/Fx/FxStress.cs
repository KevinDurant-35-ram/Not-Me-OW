using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Самый тяжёлый момент смены для замера: двое громят в окне разгрома, маляр в срыве, рядом рвутся полосы. Сам себя не включает.
    /// new GameObject("FxStress").AddComponent&lt;FxStress&gt;(); убрать: Destroy. Всё появляется в 2,4 м перед каждой камерой.
    /// </summary>
    public class FxStress : MonoBehaviour
    {
        public string[] burst = { "rampage_claw", "wreck_strip" }; public float every = 0.35f;
        readonly Camera[] cams = new Camera[8]; readonly int[] loops = new int[16]; float next;
        public int Peak { get; private set; }

        void OnEnable() { MischiefFx.Warm(); next = 0f; Peak = 0; }
        void OnDisable() { for (int i = 0; i < loops.Length; i++) { MischiefFx.Stop(loops[i]); loops[i] = 0; } }
        void Update()
        {
            if (MischiefFx.QuadsNow > Peak) Peak = MischiefFx.QuadsNow;
            if (Time.time < next) return; next = Time.time + every; int n = Camera.GetAllCameras(cams);
            for (int i = 0; i < n && i < loops.Length / 2; i++)
            {
                var t = cams[i].transform; if (cams[i].targetTexture != null) continue;
                if (loops[i * 2] == 0) { loops[i * 2] = MischiefFx.Play("breakdown_loop", t, new Vector3(0.5f, 0.5f, 2.4f)); loops[i * 2 + 1] = MischiefFx.Play("rampage_ring", t, new Vector3(-0.4f, -0.7f, 2.4f), 3600f); }
                for (int k = 0; k < burst.Length; k++) MischiefFx.PlayAt(burst[k], t.TransformPoint(new Vector3(-0.5f + 0.5f * k, 0f, 2.4f)), new Color(0.45f, 0.24f, 0.27f));
            }
        }
    }
}
