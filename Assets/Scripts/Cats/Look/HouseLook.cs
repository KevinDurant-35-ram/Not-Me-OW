using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Turns the new light on: keyword _SF_LOOK, dusk outside, the painter's lamps inside, the coats of the heroes, the grade. Runs before ApartmentLightingController,
    /// so a blackout remembers and restores these values. Shared assets are never written: what must differ is a copy that lives as long as the level.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public class HouseLook : MonoBehaviour
    {
        public static HouseLook Instance { get; private set; }
        public HouseLookData data;
        /// <summary>Lamps that belong to the job: they light the room, cast its shadow and die in a blackout.</summary>
        public Light[] workLights; public Renderer[] workBulbs;
        /// <summary>Old pieces a new one stands in for. Only the picture goes: their colliders stay, so jumps and paths do not change.</summary>
        public Renderer[] replaced;
        readonly List<Object> own = new List<Object>(); ApartmentLightingController rig; ColorAdjustments grade;

        static readonly int Paper = Shader.PropertyToID("_SF_Paper"), Dado = Shader.PropertyToID("_SF_Dado"), FloorG = Shader.PropertyToID("_SF_Floor"), TornLo = Shader.PropertyToID("_SF_TornLo"), TornHi = Shader.PropertyToID("_SF_TornHi"),
            BoardLo = Shader.PropertyToID("_SF_BoardLo"), BoardHi = Shader.PropertyToID("_SF_BoardHi"), RawLo = Shader.PropertyToID("_SF_RawLo"), RawHi = Shader.PropertyToID("_SF_RawHi"), Sheet = Shader.PropertyToID("_SF_Sheet"), DustLo = Shader.PropertyToID("_SF_DustLo"), DustHi = Shader.PropertyToID("_SF_DustHi"),
            Rim = Shader.PropertyToID("_SF_HeroRim"), Base = Shader.PropertyToID("_BaseColor"), Hero = Shader.PropertyToID("_Hero");

        /// <summary>Editor switch for before and after pictures.</summary>
        public const string OldLook = "60sOfFun.OldLook";

        void Awake()
        {
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool(OldLook, false)) { foreach (Transform t in transform) t.gameObject.SetActive(false); enabled = false; return; }
#endif
            if (data == null) { enabled = false; return; }
            Instance = this; Shader.EnableKeyword("_SF_LOOK"); LocArt.Begin();
            Shader.SetGlobalVector("_SF_Props", data.props); Shader.SetGlobalVector("_SF_Line", data.line); Shader.SetGlobalFloat("_SF_Calm", data.calm); SetRim(data.rimPower, data.heroLift);
            rig = FindAnyObjectByType<ApartmentLightingController>(); if (rig == null) return; rig.blackoutVignette = 0f;
            var sun = rig.sun; sun.transform.rotation = Quaternion.Euler(data.sunAngles); sun.color = data.sunColor; sun.intensity = data.sunPower; sun.shadowStrength = 1f;
            if (rig.fill != null) rig.fill.intensity = 0f;                                              // only a blackout needs light from nowhere
            RenderSettings.ambientSkyColor = data.sky; RenderSettings.ambientEquatorColor = data.side; RenderSettings.ambientGroundColor = data.ground;
            foreach (var l in rig.interiorLights) if (l != null) l.color = data.lamp;
            var lamps = GetComponent<HouseLamps>(); if (lamps != null) lamps.Begin(data, rig.interiorLights); else foreach (var l in rig.interiorLights) if (l != null) l.intensity *= data.glowNoLamp;
            foreach (var l in workLights) if (l != null) rig.interiorLights.Add(l);
            foreach (var r in replaced) if (r != null) r.enabled = false;
            foreach (var b in workBulbs) if (b != null) rig.bulbRenderers.Add(b);
            if (rig.backdrop != null) { var m = Copy(rig.backdrop.sharedMaterial); m.SetColor(Base, data.window); if (data.backdrop != null) { m.SetTexture("_BaseMap", data.backdrop); m.SetTextureScale("_BaseMap", new Vector2(2f, 1f)); } rig.backdrop.sharedMaterial = m; }
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) foreach (var m in r.sharedMaterials) if (m != null && m.name.EndsWith("__glass")) { r.shadowCastingMode = ShadowCastingMode.Off; break; }      // panes do not stop the moon
            Pale(); if (data.draught > 0f) Curtains(); foreach (Transform t in transform) if (t.name.StartsWith("Mug_") || t.name.StartsWith("Pots_")) MugSteam.Over(t);
            if (rig.volume != null)
            {
                var p = rig.volume.profile;                                                           // a copy made by Unity, the asset stays as it is
                if (p.TryGet<Tonemapping>(out var t)) t.mode.Override(TonemappingMode.Neutral);
                if (p.TryGet(out grade)) { grade.postExposure.Override(data.exposure); grade.contrast.Override(data.contrast); grade.saturation.Override(data.saturation); grade.colorFilter.Override(Color.white); }
                if (p.TryGet<Bloom>(out var b)) b.intensity.Override(data.bloom); if (p.TryGet<Vignette>(out var v)) v.intensity.Override(data.vignette);
            }
            foreach (var c in FindObjectsByType<PlayerCat>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Coat(c.gameObject, c.slot == 0 ? data.ginger : data.bordo, 1f, c.slot == 0 ? 0.27f : 0.21f);      // a dark cat on a dark spot loses its edge
            foreach (var p in FindObjectsByType<PainterBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Coat(p.gameObject, data.painter, data.painterRim, 0.46f);
            LocArt.Posters(Copy);
        }

        readonly List<(Transform t, float r)> feet = new List<(Transform, float)>(); readonly Vector4[] spots = new Vector4[4];
        /// <summary>Where the heroes stand, for the soft shadow under them (SF_Ground).</summary>
        void LateUpdate()
        {
            for (int i = 0; i < spots.Length; i++) { bool on = i < feet.Count && feet[i].t != null && feet[i].t.gameObject.activeInHierarchy; Vector3 p = on ? feet[i].t.position : Vector3.zero; spots[i] = new Vector4(p.x, p.y, p.z, on ? feet[i].r : 0f); }
            Shader.SetGlobalVectorArray("_SF_Feet", spots);
        }

        void OnDestroy() { if (Instance != this) return; Instance = null; Shader.DisableKeyword("_SF_LOOK"); foreach (var o in own) if (o != null) Destroy(o); }

        void Pale()
        {
            var made = new Dictionary<(Material, Vector4), Material>();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                bool linen = r.name.StartsWith("SM_Laundry_Clothesline_Sheet"), table = r.name.StartsWith("SM_Dining_Tablecloth"); if (!linen && !table && r.name != "SM_Shared_DropCloth_Floor" || r.sharedMaterial == null || !r.sharedMaterial.HasProperty("_Grade")) continue;
                if (linen && Application.isPlaying) SfUtil.GetOrAdd<ShySheet>(r.gameObject);
                var g = linen ? data.linen : table ? data.tablecloth : data.sheet; if (!linen && !table && ApartmentRoom.Locate(r.bounds.center) == RoomId.Living) continue;
                if (!made.TryGetValue((r.sharedMaterial, g), out var m)) { m = made[(r.sharedMaterial, g)] = Copy(r.sharedMaterial); m.SetVector("_Grade", g); }
                r.sharedMaterial = m;
            }
        }

        /// <summary>Every open curtain gets a copy of its material that knows where its rail is and which way the room lies.</summary>
        void Curtains()
        {
            var made = new Dictionary<(Material, int, int, int), Material>();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (r.name != "Kit_Curtain_Open" || r.sharedMaterial == null || !r.sharedMaterial.HasProperty("_Sway")) continue;
                Vector3 f = r.transform.parent.forward; float top = r.transform.parent.position.y; var key = (r.sharedMaterial, Mathf.RoundToInt(top * 20f), Mathf.RoundToInt(f.x), Mathf.RoundToInt(f.z));
                if (!made.TryGetValue(key, out var m)) { m = made[key] = Copy(r.sharedMaterial); m.SetVector("_Sway", new Vector4(data.draught, top, f.x, f.z)); }
                r.sharedMaterial = m;
            }
        }

        Material Copy(Material m) { var c = new Material(m); own.Add(c); return c; }
        void Coat(GameObject who, Color tint, float rim, float spot)
        {
            var made = new Dictionary<Material, Material>(); if (feet.Count < spots.Length) feet.Add((who.transform, spot));
            foreach (var r in who.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) { if (ms[i] == null || !ms[i].HasProperty(Hero)) continue; if (!made.TryGetValue(ms[i], out var c)) { c = made[ms[i]] = Copy(ms[i]); c.SetFloat(Hero, rim); c.SetColor(Base, ms[i].GetColor(Base) * tint); } ms[i] = c; }
                r.sharedMaterials = ms;
            }
        }
        void SetRim(float power, float lift) { var c = data.rim.linear * power; Shader.SetGlobalVector(Rim, new Vector4(c.r, c.g, c.b, lift)); }

        /// <summary>The colours of a room on one of its torn surfaces. Does nothing in the old look.</summary>
        public static void Paint(Material m, RoomId id, bool floor, bool main)
        {
            var k = Instance != null ? Instance.data.Of(id) : null; if (k == null) return;
            m.SetVector(Paper, k.fresh != null && !floor ? Vector4.one : k.paper); m.SetVector(Dado, k.dado); m.SetVector(FloorG, k.floor); m.SetColor(TornLo, k.tornLo); m.SetColor(TornHi, k.tornHi); m.SetColor(BoardLo, k.boardLo); m.SetColor(BoardHi, k.boardHi);
            m.SetColor(RawLo, k.rawLo); m.SetColor(RawHi, k.rawHi); m.SetColor(DustLo, k.dustLo); m.SetColor(DustHi, k.dustHi);
            if (k.sheet.x > 0.1f) m.SetVector(Sheet, floor ? new Vector4(k.sheet.z, k.sheet.w) : new Vector4(k.sheet.x, k.sheet.y, k.rawPanelling || k.rawSide != null && !main ? 1f : 0f, k.spread ? 1f : 0f));
            void Own(Texture2D t, string slot, int light, Color c) { if (t == null) return; LocArt.Put(m, Shader.PropertyToID(slot), t); c.a = 0f; m.SetColor(light, c); }
            if (floor) { Own(k.underFloor, "_TornTex", BoardHi, k.boardHi); Own(k.rawFloor, "_RawTex", DustHi, k.dustHi); }
            else { Own(main || k.underSide == null ? k.under : k.underSide, "_TornTex", TornHi, k.tornHi); Own(main || k.rawSide == null ? k.raw : k.rawSide, "_RawTex", RawHi, k.rawHi); }
        }
        /// <summary>The print of this room's wallpaper and its repeats per metre. False = the old small pattern.</summary>
        public static bool Print(RoomId id, out Texture2D sheet, out Vector2 perMetre)
        {
            var k = Instance != null ? Instance.data.Of(id) : null; sheet = k?.fresh; perMetre = new Vector2(1f / 2f, 1f / 3.05f); return sheet != null;
        }
        /// <summary>The same for a loose piece of paper or floor.</summary>
        public static Vector4 Grade(RoomId id, bool floor, bool panelling) { var k = Instance != null ? Instance.data.Of(id) : null; return k == null ? Vector4.one : floor ? k.floor : panelling ? k.dado : k.paper; }

        /// <summary>Lights out: the moon through the windows and cats' eyes. False = the old look handles it.</summary>
        public static bool Night(bool on)
        {
            var h = Instance; if (h == null) return false; var d = h.data; h.SetRim(on ? d.nightRim : d.rimPower, on ? d.nightHeroLift : d.heroLift); if (!on) return true;
            RenderSettings.ambientSkyColor = d.nightSky; RenderSettings.ambientEquatorColor = d.nightSide; RenderSettings.ambientGroundColor = d.nightGround;
            h.rig.sun.intensity = d.nightSunPower; if (h.rig.fill != null) { h.rig.fill.intensity = d.nightFill; h.rig.fill.color = d.nightSun; } if (h.grade != null) h.grade.postExposure.Override(d.nightExposure);
            return true;
        }
    }
}
