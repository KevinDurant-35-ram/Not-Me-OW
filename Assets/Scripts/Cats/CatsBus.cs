using System;
using UnityEngine;

namespace SixtyFun.Cats
{
    public enum Noise { Scratch, Knock, Meow, Door, Rescue }
    public enum Gag { Glue, Slip, Bucket, Bonk }
    public enum Feat
    {
        Damage, Caught, Framed, Rescued, Blackout, Glued, Slipped, Bucketed, Bonked, Stole, Passed, Fooled, Escaped, Vent, DoorTrick, Sprayed, RoomWrecked, Charmed, Rang, Pinked, Broke, Housed, Tracked, Snapped, Smashed, Called, Blown, Rolled, Teased, Nerved, Rode, Posed, Parried, Tripped
    }

    /// <summary>Everything the mode announces. Painter senses, HUD, pranks and statistics only listen here.</summary>
    public static class CatsBus
    {
        /// <summary>Something audible: position, radius, kind, who did it.</summary>
        public static event Action<Vector3, float, Noise, PlayerCat> Heard;
        /// <summary>A visible crime at a point.</summary>
        public static event Action<Vector3, PlayerCat> Crime;
        /// <summary>A named achievement of a cat (amount = 1 unless it is a quantity, e.g. damaged m²).</summary>
        public static event Action<Feat, PlayerCat, float> Did;
        /// <summary>Short callout over a world point: shown on both halves.</summary>
        public static event Action<Vector3, string, Color> Callout;

        public static void Hear(Vector3 p, float radius, Noise n, PlayerCat by) => Heard?.Invoke(p, radius, n, by);
        public static void Commit(Vector3 p, PlayerCat by) => Crime?.Invoke(p, by);
        public static void Do(Feat f, PlayerCat by, float amount = 1f) => Did?.Invoke(f, by, amount);
        public static void Say(Vector3 p, string text, Color c) => Callout?.Invoke(p, Loc.T(text), c);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Heard = null; Crime = null; Did = null; Callout = null; }
    }
}
