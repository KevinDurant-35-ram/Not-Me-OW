using UnityEngine;

namespace SixtyFun.EditorTools
{
    public static partial class SixtySecondsPrototypeBuilder
    {
        /// <summary>v8 art tools (style board, art shots) read the per-map lighting rig without duplicating it.</summary>
        public struct MapLighting
        {
            public Color sun, sky, equator, ground;
            public float intensity;
            public Vector3 direction;
        }

        public static MapLighting LightingOf(string mapId)
        {
            MapLayout L = mapId == "SunnyLoft" ? (MapLayout)new SunnyLoft() : new RetroFlat();
            return new MapLighting
            {
                sun = L.sunColor, intensity = L.sunIntensity, direction = L.sunDirection,
                sky = L.ambientSky, equator = L.ambientEquator, ground = L.ambientGround,
            };
        }
    }
}
