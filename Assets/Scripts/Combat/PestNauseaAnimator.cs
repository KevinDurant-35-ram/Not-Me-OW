using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v7 "shaken, not stirred" (v9 tone pass: dizzy like after a carousel, never sick): after the vertical cartoon
    /// shake the pest is dizzy for 5.5s:
    ///  - figure-8 drunken sway (roll +-18 deg), head bob out of phase, wobbly crooked little steps;
    ///  - orbiting 3D dizzy stars and spinning spiral eyes (the green face, bubbles and hiccups were removed);
    ///  - woo-woo carousel warble + star twinkles.
    /// It cannot sabotage (it is a dizzy KO) and stays trivially grabbable / kickable.
    /// </summary>
    [DefaultExecutionOrder(105)]
    public class PestNauseaAnimator : MonoBehaviour
    {
        public static readonly Color NauseaGreen = new Color(0.46f, 0.86f, 0.32f);
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int NauseaId = Shader.PropertyToID("_NauseaTint");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        Transform headBone;

        public bool Active => remaining > 0f;
        public float Remaining => remaining;
        public float CurrentRoll { get; private set; }
        public float PeakRoll { get; private set; }
        public float TintAmount { get; private set; }
        public int BubblesSpawned { get; private set; }
        public int Hiccups { get; private set; }
        /// <summary>v9: dizzy star twinkles (the hiccups were removed in the tone pass).</summary>
        public int Twinkles { get; private set; }
        public bool VfxVisible => vfxRoot != null && vfxRoot.gameObject.activeSelf;

        PestBaseAI pest;
        float remaining, total, t, hiccupT, bubbleT, warbleT;
        Vector3 basePos, stepDir;
        Transform vfxRoot, starRing;
        readonly List<Transform> spirals = new List<Transform>();
        readonly List<(Transform t, float age, Vector3 drift)> bubbles = new List<(Transform, float, Vector3)>();
        readonly List<(Renderer r, int i, Color c)> tinted = new List<(Renderer, int, Color)>();
        MaterialPropertyBlock mpb;
        static Material bubbleMat, starMat, spiralMat;

        void Awake() { pest = GetComponent<PestBaseAI>(); mpb = new MaterialPropertyBlock(); }

        public void Begin(float seconds)
        {
            total = remaining = Mathf.Max(0.5f, seconds);
            t = 0f; hiccupT = 0.9f; bubbleT = 0f; warbleT = 0f;
            PeakRoll = 0f;
            basePos = transform.position;
            stepDir = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            EnsureVfx();
            vfxRoot.gameObject.SetActive(true);
            CacheTint();
            AudioManager.Play(Sfx.NauseaWarble, transform.position, 0.8f, 1f);
        }

        public void Stop()
        {
            if (remaining <= 0f && (vfxRoot == null || !vfxRoot.gameObject.activeSelf)) return;
            remaining = 0f;
            ApplyTint(0f);
            if (vfxRoot != null) vfxRoot.gameObject.SetActive(false);
            foreach (var b in bubbles) if (b.t != null) b.t.gameObject.SetActive(false);
            if (pest != null && pest.Anim != null) { pest.Anim.ExtraBodyEuler = Vector3.zero; pest.Anim.ExtraHeadEuler = Vector3.zero; }
            CurrentRoll = 0f;
        }

        void LateUpdate()
        {
            if (remaining <= 0f) return;
            if (pest == null || !pest.Nauseous || pest.State != PestState.Dizzy) { Stop(); return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            remaining -= dt;
            t += dt;
            float fade = Mathf.Clamp01(remaining / 0.6f) * Mathf.Clamp01(t / 0.25f);

            // ---- figure-8 drunken sway (lemniscate): roll swings +-18, pitch at double frequency
            float w = 2.6f;
            float roll = Mathf.Sin(t * w) * 18f * fade;
            float pitchSway = Mathf.Sin(t * w * 2f) * 7f * fade;
            CurrentRoll = roll;
            PeakRoll = Mathf.Max(PeakRoll, Mathf.Abs(roll));
            float yaw = transform.eulerAngles.y + Mathf.Sin(t * w * 0.5f) * 25f * dt;
            transform.rotation = Quaternion.Euler(pitchSway, yaw, roll);

            // ---- wobbly crooked steps: a tiny figure-8 stagger around where it dropped
            Vector3 side = Vector3.Cross(Vector3.up, stepDir);
            Vector3 stagger = stepDir * Mathf.Sin(t * w * 0.5f) * 0.22f + side * Mathf.Sin(t * w) * 0.12f;
            float hop = Mathf.Abs(Mathf.Sin(t * w * 2f)) * 0.025f * fade;
            transform.position = basePos + stagger * fade + Vector3.up * hop;

            if (pest.Anim != null)
            {
                pest.Anim.ExtraHeadEuler = new Vector3(Mathf.Sin(t * w * 2f + 1.6f) * 16f, Mathf.Sin(t * w + 2.4f) * 20f, -roll * 0.7f) * fade;
                pest.Anim.ExtraBodyEuler = new Vector3(0f, 0f, -roll * 0.25f);
            }

            // ---- v9 tone pass: NO green face any more (dizzy like after a carousel, not sick)
            TintAmount = 0f;
            if (vfxRoot.gameObject.activeSelf == Playtest.Greybox) vfxRoot.gameObject.SetActive(!Playtest.Greybox);   // D3: no stars

            // ---- VFX: orbiting stars, spiral eyes, bubbles
            Vector3 headPos = headBone != null ? headBone.position + Vector3.up * (pest.kind == PestKind.Cat ? 0.2f : 0.12f) : pest.CenterPosition + Vector3.up * (pest.centerHeight * 0.9f + 0.08f);
            vfxRoot.position = headPos;
            vfxRoot.rotation = Quaternion.identity;
            starRing.Rotate(Vector3.up, 300f * dt, Space.Self);
            starRing.localRotation = Quaternion.Euler(Mathf.Sin(t * 3f) * 12f, starRing.localEulerAngles.y, Mathf.Cos(t * 3f) * 12f);
            var cam = Camera.main;
            foreach (var s in spirals)
            {
                if (cam != null) s.rotation = Quaternion.LookRotation(s.position - cam.transform.position) * Quaternion.Euler(0f, 0f, -t * 540f);
            }
            // v9 tone pass: no nausea bubbles
            for (int i = bubbles.Count - 1; i >= 0; i--)
            {
                var b = bubbles[i];
                if (b.t == null || !b.t.gameObject.activeSelf) continue;
                float age = b.age + dt;
                b.t.position += (Vector3.up * 0.45f + b.drift) * dt;
                float sc = Mathf.Lerp(0.02f, 0.055f, Mathf.Clamp01(age / 0.5f)) * (age > 1f ? Mathf.Clamp01((1.3f - age) / 0.3f) : 1f);
                b.t.localScale = Vector3.one * Mathf.Max(0.001f, sc);
                if (age > 1.3f) { b.t.gameObject.SetActive(false); if (age < 1.3f + dt * 1.5f) JuiceVfxPool.Play(Vfx.SoapBubbles, b.t.position, Quaternion.identity, NauseaGreen, 0.15f); }
                bubbles[i] = (b.t, age, b.drift);
            }

            // ---- audio: woozy carousel warble + star twinkles (v9 tone pass: no hiccups)
            warbleT -= dt;
            if (warbleT <= 0f) { warbleT = 1.4f; AudioManager.Play(Sfx.NauseaWarble, transform.position, 0.5f, Random.Range(0.92f, 1.08f)); }
            hiccupT -= dt;
            if (hiccupT <= 0f)
            {
                hiccupT = Random.Range(0.8f, 1.3f);
                Twinkles++;
                AudioManager.Play(Sfx.StarTwinkle, transform.position + Vector3.up * 0.4f, 0.7f, Random.Range(0.95f, 1.15f));
                pest.Anim?.Kick(1.12f);
            }
            if (remaining <= 0f) Stop();
        }

        // ------------------------------------------------------------------ tint
        void CacheTint()
        {
            if (tinted.Count > 0) return;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || (vfxRoot != null && r.transform.IsChildOf(vfxRoot)) || r.name.StartsWith("Spiral") || r.name.StartsWith("Star") || r.name.StartsWith("Nausea")) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || m.name.Contains("__eye")) continue;
                    Color c = m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : m.HasProperty(ColorId) ? m.GetColor(ColorId) : Color.white;
                    tinted.Add((r, i, c));
                }
            }
        }

        void ApplyTint(float k)
        {
            foreach (var (r, i, c) in tinted)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb, i);
                if (k <= 0.001f) { mpb.Clear(); }
                else
                {
                    // sickly green: tint the base (works on textured parts too) and add a green emission wash
                    Color g = Color.Lerp(c, new Color(0.42f, 0.8f, 0.28f, c.a), k);
                    g.a = c.a;
                    mpb.SetColor(BaseColorId, g);
                    mpb.SetColor(ColorId, g);
                    mpb.SetColor(EmissionId, new Color(0.12f, 0.42f, 0.06f) * k);
                    mpb.SetFloat(NauseaId, k);
                }
                r.SetPropertyBlock(mpb, i);
            }
        }

        // ------------------------------------------------------------------ vfx
        static Material Mat(ref Material cache, string name, Color c, float emission)
        {
            if (cache != null) return cache;
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            cache = new Material(sh) { name = name };
            if (cache.HasProperty(BaseColorId)) cache.SetColor(BaseColorId, c);
            cache.color = c;
            return cache;
        }

        static Texture2D spiralTex;
        static Texture2D SpiralTexture()
        {
            if (spiralTex != null) return spiralTex;
            const int n = 64;
            spiralTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "SpiralEye", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Atan2(v, u);
                    bool inside = r < 0.96f;
                    float arm = Mathf.Repeat(r * 3.2f - a / (2f * Mathf.PI), 1f);
                    bool ink = inside && (arm < 0.34f || r > 0.86f);
                    px[y * n + x] = !inside ? new Color32(0, 0, 0, 0) : ink ? new Color32(0x1F, 0x1A, 0x17, 255) : new Color32(0xFA, 0xF3, 0xE0, 255);
                }
            spiralTex.SetPixels32(px);
            spiralTex.Apply();
            return spiralTex;
        }

        void EnsureVfx()
        {
            if (vfxRoot != null) return;
            vfxRoot = new GameObject("NauseaVfx").transform;
            vfxRoot.SetParent(transform, false);
            starRing = new GameObject("StarRing").transform;
            starRing.SetParent(vfxRoot, false);
            var sm = Mat(ref starMat, "NauseaStar", new Color(1f, 0.84f, 0.2f), 1f);
            float r = pest != null && pest.kind == PestKind.Mouse ? 0.06f : 0.1f;
            for (int i = 0; i < 3; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(s.GetComponent<Collider>());
                s.name = "Star" + i;
                s.transform.SetParent(starRing, false);
                float a = i * 120f * Mathf.Deg2Rad;
                s.transform.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a * 2f) * 0.15f, Mathf.Sin(a)) * r;
                s.transform.localScale = new Vector3(1f, 0.45f, 1f) * (r * 0.28f);
                var rend = s.GetComponent<Renderer>();
                rend.sharedMaterial = sm;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // spiral eyes: two billboards in front of the face
            if (spiralMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                spiralMat = new Material(sh) { name = "SpiralEyes", mainTexture = SpiralTexture() };
                if (spiralMat.HasProperty("_BaseMap")) spiralMat.SetTexture("_BaseMap", SpiralTexture());
                if (spiralMat.HasProperty("_Surface")) { spiralMat.SetFloat("_Surface", 1f); spiralMat.SetFloat("_AlphaClip", 1f); spiralMat.SetFloat("_Cutoff", 0.5f); spiralMat.EnableKeyword("_ALPHATEST_ON"); }
            }
            var head = SfUtil.FindDeep(transform, "Head_Pivot");
            headBone = head;
            // spiral eyes sit exactly on the eye sub-mesh (both eyes share one material slot)
            Transform eyeHost = head != null ? head : vfxRoot;
            Vector3 eyeC = new Vector3(0f, 0.06f, 0.09f), eyeE = new Vector3(0.05f, 0.02f, 0.014f);
            foreach (var mr in GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials; var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                for (int m = 0; m < mats.Length && m < mf.sharedMesh.subMeshCount; m++)
                    if (mats[m] != null && mats[m].name.Contains("__eye"))
                    {
                        var sb = mf.sharedMesh.GetSubMesh(m).bounds;
                        eyeHost = mr.transform; eyeC = sb.center; eyeE = sb.extents;
                    }
            }
            float eyeR = Mathf.Max(0.008f, eyeE.y);
            for (int i = 0; i < 2; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.name = "SpiralEye" + i;
                q.transform.SetParent(eyeHost, false);
                q.transform.localPosition = eyeC + new Vector3((i == 0 ? -1f : 1f) * Mathf.Max(eyeR, eyeE.x - eyeR), 0f, eyeE.z + 0.004f);
                q.transform.localScale = Vector3.one * eyeR * 3.1f;
                var rend = q.GetComponent<Renderer>();
                rend.sharedMaterial = spiralMat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                spirals.Add(q.transform);
                q.AddComponent<FollowActive>().source = vfxRoot;
            }
        }

        void SpawnBubble(Vector3 at)
        {
            Transform b = null;
            for (int i = 0; i < bubbles.Count; i++) if (bubbles[i].t != null && !bubbles[i].t.gameObject.activeSelf) { b = bubbles[i].t; bubbles.RemoveAt(i); break; }
            if (b == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(go.GetComponent<Collider>());
                go.name = "NauseaBubble";
                var rend = go.GetComponent<Renderer>();
                rend.sharedMaterial = Mat(ref bubbleMat, "NauseaBubble", NauseaGreen, 1f);
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                b = go.transform;
            }
            b.gameObject.SetActive(true);
            b.position = at + Random.insideUnitSphere * 0.08f;
            b.localScale = Vector3.one * 0.02f;
            bubbles.Add((b, 0f, new Vector3(Random.Range(-0.12f, 0.12f), 0f, Random.Range(-0.12f, 0.12f))));
            BubblesSpawned++;
        }

        void OnDisable() { Stop(); }
        void OnDestroy() { foreach (var b in bubbles) if (b.t != null) Destroy(b.t.gameObject); }

        /// <summary>Keeps the spiral eyes visible only while the nausea VFX root is on.</summary>
        class FollowActive : MonoBehaviour
        {
            public Transform source;
            Renderer r;
            void Awake() { r = GetComponent<Renderer>(); }
            void LateUpdate() { if (r != null && source != null) r.enabled = source.gameObject.activeInHierarchy; }
        }
    }
}
