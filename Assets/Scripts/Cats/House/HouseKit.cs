using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Models of the cats' house. Resources/House/HouseKit.asset, filled by the editor (HouseSetup); the scene does not know about it. Order: roll, hat, roller, bucket, lamp.</summary>
    public class HouseKit : ScriptableObject
    {
        public GameObject[] things;
        public Material toon;
    }
}
