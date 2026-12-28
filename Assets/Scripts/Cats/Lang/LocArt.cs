using System;
using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// The house speaks the chosen language too: notes under the wallpaper, posters, the banner. Materials remember their Russian sheet; the English twin of the same name lies in Resources/LookEn
    /// (made by Tools/Textures/english.py) and is loaded only when English is on. Works in the middle of a shift.
    /// </summary>
    public static class LocArt
    {
        struct Slot { public Material m; public int id; public Texture ru; }
        static readonly List<Slot> slots = new List<Slot>(); static readonly int Map = Shader.PropertyToID("_BaseMap");

        /// <summary>A new scene: forget the old walls.</summary>
        public static void Begin() { slots.Clear(); held.Clear(); Loc.Changed -= Again; Loc.Changed += Again; }

        /// <summary>Posters, notes and the painter's newspaper hat. copy = makes a material that lives as long as the scene. Call it after everybody else has dressed the characters.</summary>
        public static void Posters(Func<Material, Material> copy)
        {
            var made = new Dictionary<Material, Material>();
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue; var ms = r.sharedMaterials; bool any = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    var m = ms[i]; if (m == null || !m.name.StartsWith("MT_Jokes") && !m.name.StartsWith("M_Newspaper")) continue;
                    if (!made.TryGetValue(m, out var c)) { c = made[m] = copy(m); Put(c, Map, m.GetTexture(Map)); }
                    ms[i] = c; any = true;
                }
                if (any) r.sharedMaterials = ms;
            }
        }

        public static void Put(Material m, int id, Texture ru) { slots.Add(new Slot { m = m, id = id, ru = ru }); m.SetTexture(id, Twin(ru)); }

        static readonly List<Texture> held = new List<Texture>();
        /// <summary>The walls ask for their sheets when a shift begins, all of them in one frame. Loaded beforehand they only have to be handed over.</summary>
        public static void Preload(HouseLookData d)
        {
            if (d == null || d.rooms == null) return; var dot = RenderTexture.GetTemporary(4, 4, 0);
            foreach (var r in d.rooms) foreach (var t in new[] { r.under, r.underSide, r.raw, r.rawSide, r.underFloor, r.rawFloor, r.fresh })
            {
                var x = Twin(t); if (x == null) continue; if (x != t) held.Add(x);
                Graphics.Blit(x, dot);                     // the first use moves a sheet to the video card: now, not in the first frame of the shift
            }
            RenderTexture.ReleaseTemporary(dot);
        }

        static Texture Twin(Texture ru)
        {
            if (!Loc.En || ru == null) return ru; var en = Resources.Load<Texture2D>("LookEn/" + ru.name); return en != null ? en : ru;
        }

        static void Again()
        {
            foreach (var s in slots) if (s.m != null) s.m.SetTexture(s.id, Twin(s.ru));
            if (!Loc.En) { held.Clear(); Resources.UnloadUnusedAssets(); }
        }
    }
}
