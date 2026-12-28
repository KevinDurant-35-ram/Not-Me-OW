using System;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>The look of the house in numbers (Docs/Visual_Style_Guide.md, direction B "The painter's lamp"). Made by Tools/60s of Fun/Cats/Style - Set Up House Look.</summary>
    [CreateAssetMenu(menuName = "60s of Fun/House Look")]
    public class HouseLookData : ScriptableObject
    {
        /// <summary>Grades: x y z multiply the printed colour, w is its saturation. Pairs are the dark and the light end of a two-tone surface.</summary>
        [Serializable]
        public class Room
        {
            public RoomId room; public Vector4 paper = Vector4.one, dado = Vector4.one, floor = Vector4.one;
            public Color tornLo, tornHi, boardLo, boardHi, rawLo, rawHi, dustLo, dustHi;
            /// <summary>Sheets of its own in full colour, 4 x 3.05 m. Empty = the shared sheet in the two tones above. Side = the walls that are not the work wall.</summary>
            public Texture2D under, underSide, raw, underFloor, rawFloor;
            /// <summary>Metres one sheet covers: wall wide and high, floor long and deep. A long room needs long sheets, or its notes repeat.</summary>
            /// <summary>The raw state of the walls with panelling, in rooms where the work wall has none.</summary>
            public Texture2D rawSide;
            [Tooltip("The raw sheet also shows the panelling below the rail, not only the wall above it.")] public bool rawPanelling;
            [Tooltip("One long wall sheet for the whole room: south reads it from 0 m, west from 3.5 m, east from 6.9 m.")] public bool spread;
            public Vector4 sheet = new Vector4(4f, 3.05f, 4f, 3.05f);
            /// <summary>What he hangs here: one print 2 m wide and as high as the wall, in final colours. Empty = the small shared pattern with the grade above.</summary>
            public Texture2D fresh;
        }
        public Room[] rooms;
        [Header("Dusk outside")]
        public Vector3 sunAngles = new Vector3(30f, 212f, 0f); public Color sunColor = Color.white; public float sunPower = 0.8f; public Color sky, side, ground, window = Color.white; public Texture2D backdrop;
        [Header("Lamps")]
        public Color lamp = Color.white;
        /// <summary>What is left of the old bare point lights: a glow, not the light of the room. A room whose main lamp sleeps, or that has none, keeps more (HouseLamps).</summary>
        public float glow = 0.3f, glowNoLamp = 0.7f;
        [Header("Heroes")]
        public Color ginger = Color.white; public Color bordo = Color.white, painter = Color.white, rim = Color.white; public float rimPower = 1.8f, heroLift = 0.15f, painterRim = 1.7f;
        [Header("House")]
        public Vector4 props = Vector4.one, line = new Vector4(0.5f, 1f, 6f, 0.36f); [Range(0f, 1f)] public float calm = 0.25f;
        /// <summary>Two big pale things right behind the heroes: his dust sheets on the floor (the ginger cat works there) and the washing on the line (the painter stands there). The living room keeps its own.</summary>
        public Vector4 sheet = Vector4.one, linen = Vector4.one;
        /// <summary>The tablecloth lies right under the chandelier and burnt to plain white.</summary>
        public Vector4 tablecloth = Vector4.one;
        /// <summary>How far the hem of a curtain moves in the draught, metres.</summary>
        public float draught = 0.05f;
        [Header("Picture")]
        public float exposure = 0.3f; public float contrast = 10f, saturation = 10f, bloom = 0.5f, vignette = 0.22f;
        [Header("Blackout: moonlight")]
        public Color nightSky = Color.blue; public Color nightSide = Color.blue, nightGround = Color.blue, nightSun = Color.white; public float nightSunPower = 1.6f, nightFill = 0.5f, nightExposure = 0.2f, nightRim = 3f, nightHeroLift = 0.9f;

        public Room Of(RoomId id) { if (rooms != null) foreach (var r in rooms) if (r.room == id) return r; return null; }
    }
}
