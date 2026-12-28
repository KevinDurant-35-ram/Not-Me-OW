using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>All clips of one character, collected from its FBX by the editor.</summary>
    public class CharacterClips : ScriptableObject
    {
        /// <summary>A generated walk cycle: at this ground speed the planted paws do not slide.</summary>
        [System.Serializable] public class Gait
        {
            public string clip;
            public float speed, stride;              // m/s at normal playback, metres per cycle
            public float[] land;                     // touchdown moments as a share of the cycle: back left, front left, back right, front right
        }

        public AnimationClip[] clips;
        public Gait[] gaits;                         // written by CharacterImporter from CatGaits.json
    }
}
