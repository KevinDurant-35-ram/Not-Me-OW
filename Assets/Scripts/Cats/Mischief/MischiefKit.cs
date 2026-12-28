using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Models of stage 1. Resources/Mischief/MischiefKit.asset, filled by the editor (MischiefSetup); the scene does not know about it.</summary>
    public class MischiefKit : ScriptableObject
    {
        public GameObject doorbell, can, lid, roller, hat, rag, tray;
        public Material toon;
    }
}
