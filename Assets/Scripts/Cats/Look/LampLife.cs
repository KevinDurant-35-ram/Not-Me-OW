using UnityEngine;
using UnityEngine.Rendering;

namespace SixtyFun.Cats
{
    /// <summary>
    /// The painter's lamp is alive: a big rip shakes it and every shadow on the wall jumps, after a blackout it comes back with a stutter, dust hangs in its beam,
    /// and now and then a moth goes round it, small at the lamp and a metre wide on the wall. Picture only, it knows nothing about the rules.
    /// </summary>
    public class LampLife : MonoBehaviour
    {
        public Light beam; public Transform head;
        [Tooltip("Seconds between visits of the moth.")] public Vector2 mothEvery = new Vector2(13f, 21f);
        public float shake = 1f;
        /// <summary>1 = burns, 0 = asleep because no cat is near (HouseLamps).</summary>
        [System.NonSerialized] public float level = 1f;
        float power, tilt, tiltV, yaw, yawV, onAt = -9f, next, since = -1f, seed; bool was; Quaternion beam0, head0; Transform moth, wingL, wingR; Mesh wing; Material skin; ParticleSystem dust;

        void Start()
        {
            if (beam == null || HouseLook.Instance == null) { enabled = false; return; }
            power = beam.intensity; beam0 = beam.transform.localRotation; if (head != null) head0 = head.localRotation; was = beam.enabled; next = Time.time + Random.Range(5f, 9f);
            Wreckage.Ripped += Jolt; Moth(); Dust();
        }
        void OnDestroy() { Wreckage.Ripped -= Jolt; if (wing != null) Destroy(wing); if (skin != null) Destroy(skin); }

        void Jolt(PlayerCat who, Vector3 at, float share, RipSize size)
        {
            if (size == RipSize.Small || (at - transform.position).sqrMagnitude > 36f || SettingsManager.Instance != null && !SettingsManager.Instance.screenShake) return;
            float k = (size == RipSize.Wall ? 1f : 0.45f) * shake; tiltV += Random.Range(75f, 105f) * k * (Random.value < 0.5f ? -1f : 1f); yawV += Random.Range(-70f, 70f) * k;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.033f), t = Time.time; if (dt <= 0f) return;
            if (beam.enabled && !was) onAt = t; was = beam.enabled;
            float back = t - onAt, stutter = back > 0.75f ? 1f : back < 0.07f ? 0.9f : back < 0.20f ? 0.06f : back < 0.27f ? 0.7f : back < 0.44f ? 0.12f : Mathf.Lerp(0.5f, 1f, (back - 0.44f) / 0.31f);
            beam.intensity = power * level * stutter * (1f - Mathf.Clamp01(Mathf.Abs(tiltV) / 160f) * 0.18f);
            tiltV += (-tilt * 190f - tiltV * 6f) * dt; tilt += tiltV * dt; yawV += (-yaw * 160f - yawV * 6f) * dt; yaw += yawV * dt;
            var q = Quaternion.Euler(tilt, yaw, 0f); beam.transform.localRotation = beam0 * q; if (head != null) head.localRotation = head0 * q;
            if (dust != null) { var e = dust.emission; bool air = beam.enabled && level > 0.5f; if (e.enabled != air) e.enabled = air; }
            Flutter(t);
        }

        // ------------------------------------------------------------------ a moth
        void Moth()
        {
            wing = new Mesh { name = "MothWing" }; wing.vertices = new[] { Vector3.zero, new Vector3(0.026f, 0f, 0.012f), new Vector3(0.023f, 0f, -0.010f), new Vector3(0.006f, 0f, -0.014f) };
            wing.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 }; wing.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }; wing.RecalculateBounds();
            skin = new Material(Shader.Find("SixtyFun/ToonLit")) { name = "Moth" }; skin.SetColor("_BaseColor", new Color(0.82f, 0.74f, 0.60f)); skin.SetFloat("_OutlineWidth", 0f);
            moth = new GameObject("Moth").transform; moth.SetParent(transform, false);
            Transform Wing(float side) { var g = new GameObject("Wing"); g.transform.SetParent(moth, false); g.transform.localScale = new Vector3(side, 1f, 1f); g.AddComponent<MeshFilter>().sharedMesh = wing; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = skin; r.shadowCastingMode = ShadowCastingMode.TwoSided; return g.transform; }
            wingL = Wing(-1f); wingR = Wing(1f); moth.gameObject.SetActive(false);
        }

        void Flutter(float t)
        {
            const float Stay = 5.2f;
            if (since < 0f) { if (t < next || !beam.enabled || level < 0.5f) return; since = t; seed = Random.value * 50f; moth.gameObject.SetActive(true); }
            float k = (t - since) / Stay; if (k >= 1f || !beam.enabled) { since = -1f; next = t + Random.Range(mothEvery.x, mothEvery.y); moth.gameObject.SetActive(false); return; }
            // from the dark into the light, a few uneven rounds in front of the glass, away again
            float near = Mathf.SmoothStep(0f, 1f, Mathf.Min(k, 1f - k) * 5f), a = (t - since) * 4.6f + Mathf.Sin(t * 2.3f + seed) * 0.8f, r = Mathf.Lerp(0.95f, 0.15f + 0.05f * Mathf.Sin(t * 3.1f + seed), near);
            Vector3 p = beam.transform.localPosition + beam0 * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.8f + Mathf.Sin(t * 11f) * 0.012f, 0.30f + 0.07f * Mathf.Sin(a * 0.7f + seed)), d = p - moth.localPosition;
            moth.localPosition = p; if (d.sqrMagnitude > 1e-8f) moth.localRotation = Quaternion.LookRotation(d.normalized, beam0 * Vector3.back);
            float flap = Mathf.Sin(t * 62f) * 58f; wingR.localRotation = Quaternion.Euler(0f, 0f, flap); wingL.localRotation = Quaternion.Euler(0f, 0f, -flap);
        }

        // ------------------------------------------------------------------ dust in the beam
        void Dust()
        {
            var pool = JuiceVfxPool.Instance; if (pool == null || pool.additiveMaterial == null) return;
            var go = new GameObject("BeamDust"); go.transform.SetParent(beam.transform, false); go.transform.localPosition = new Vector3(0f, 0f, 1.35f); dust = go.AddComponent<ParticleSystem>(); dust.Stop();
            var m = dust.main; m.loop = true; m.prewarm = false; m.duration = 6f; m.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.5f); m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.015f); m.startColor = new Color(1f, 0.86f, 0.62f, 0.5f); m.maxParticles = 60; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = dust.emission; e.rateOverTime = 9f; var s = dust.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(1.3f, 1.0f, 2.0f);
            var n = dust.noise; n.enabled = true; n.strength = 0.05f; n.frequency = 0.5f; n.scrollSpeed = 0.1f;
            var c = dust.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) }); c.color = g;
            var x = dust.textureSheetAnimation; x.enabled = true; x.numTilesX = x.numTilesY = VfxAtlas.Tiles; x.frameOverTime = new ParticleSystem.MinMaxCurve(0f); x.startFrame = new ParticleSystem.MinMaxCurve((VfxAtlas.Dot + 0.5f) / (VfxAtlas.Tiles * VfxAtlas.Tiles));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = pool.additiveMaterial; r.shadowCastingMode = ShadowCastingMode.Off; dust.Play();
        }
    }
}
