using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SixtyFun.Cats.Menu
{
    /// <summary>
    /// The menu in the light of the game (Docs/Visual_Style_Guide.md, "The painter's lamp"): blue evening, one warm work lamp on the ground, his giant shadow on the wall he paints.
    /// Reads the same numbers as HouseLook. Remove the object "MenuLook" from the scene to get the old sunset back.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class MenuLook : MonoBehaviour
    {
        public HouseLookData data; public Light sun, fill, beam; public Volume volume; public Renderer backdrop;
        [Tooltip("Multiplies the painted sunset: later than in the picture.")] public Color late = new Color(0.52f, 0.50f, 0.74f);
        public Color dusk = new Color(0.56f, 0.66f, 0.98f); public float duskPower = 0.85f, ambient = 0.9f, exposure = 0.42f, beamPower = 33f;
        readonly List<Object> own = new List<Object>(); readonly List<(Transform t, float r)> feet = new List<(Transform, float)>(); readonly Vector4[] spots = new Vector4[4]; float flicker;

        void Awake() => On();
        void Start() => On();                                                                      // the game scene we came from may have switched the look off after our Awake

        void On()
        {
            if (data == null) { enabled = false; return; }
            Shader.EnableKeyword("_SF_LOOK"); Shader.SetGlobalVector("_SF_Props", data.props); Shader.SetGlobalVector("_SF_Line", data.line); Shader.SetGlobalFloat("_SF_Calm", data.calm); var c = data.rim.linear * data.rimPower; Shader.SetGlobalVector("_SF_HeroRim", new Vector4(c.r, c.g, c.b, data.heroLift));
            RenderSettings.ambientSkyColor = data.sky * ambient; RenderSettings.ambientEquatorColor = data.side * ambient; RenderSettings.ambientGroundColor = data.ground * ambient;
            if (sun != null) { sun.color = dusk; sun.intensity = duskPower; sun.shadowStrength = 1f; } if (fill != null) fill.intensity = 0f;
            if (own.Count > 0) return;
            if (backdrop != null) { var m = Copy(backdrop.sharedMaterial); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * late); backdrop.sharedMaterial = m; }
            var cats = 0; foreach (var a in FindObjectsByType<MenuActor>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { bool man = a.name.StartsWith("Painter"), ginger = a.name.Contains("Ginger"); Coat(a.gameObject, man ? data.painter : ginger ? data.ginger : data.bordo, man ? data.painterRim : 1f, man ? 0.46f : 0.40f); cats++; }
            if (volume != null)
            {
                var p = volume.profile; if (p.TryGet<Tonemapping>(out var t)) t.mode.Override(TonemappingMode.Neutral);
                if (p.TryGet<ColorAdjustments>(out var g)) { g.postExposure.Override(exposure); g.contrast.Override(data.contrast); g.saturation.Override(data.saturation); g.colorFilter.Override(Color.white); }
                if (p.TryGet<Bloom>(out var b)) b.intensity.Override(data.bloom); if (p.TryGet<Vignette>(out var v)) v.intensity.Override(data.vignette + 0.05f);
            }
        }

        Material Copy(Material m) { var c = new Material(m); own.Add(c); return c; }
        void Coat(GameObject who, Color tint, float rim, float spot)
        {
            if (feet.Count < spots.Length) feet.Add((who.transform, spot)); var made = new Dictionary<Material, Material>();
            foreach (var r in who.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) { if (ms[i] == null || !ms[i].HasProperty("_Hero")) continue; if (!made.TryGetValue(ms[i], out var c)) { c = made[ms[i]] = Copy(ms[i]); c.SetFloat("_Hero", rim); c.SetColor("_BaseColor", ms[i].GetColor("_BaseColor") * tint); } ms[i] = c; } r.sharedMaterials = ms;
            }
        }

        void LateUpdate()
        {
            for (int i = 0; i < spots.Length; i++) { bool on = i < feet.Count && feet[i].t != null && feet[i].t.gameObject.activeInHierarchy; Vector3 p = on ? feet[i].t.position : Vector3.zero; spots[i] = new Vector4(p.x, p.y, p.z, on ? feet[i].r : 0f); }
            Shader.SetGlobalVectorArray("_SF_Feet", spots);
            if (beam == null) return; flicker = Mathf.Lerp(flicker, Mathf.PerlinNoise(Time.time * 3.1f, 0.4f) - 0.5f, 1f - Mathf.Exp(-9f * Time.deltaTime)); beam.intensity = beamPower * (1f + 0.10f * flicker);
        }

        void OnDestroy() { if (HouseLook.Instance == null) Shader.DisableKeyword("_SF_LOOK"); foreach (var o in own) if (o != null) Destroy(o); }
    }
}
