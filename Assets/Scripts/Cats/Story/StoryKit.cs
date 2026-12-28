using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Models of stage 5 and the bones of the actors at rest. Resources/Story/StoryKit.asset, filled by the editor (StorySetup); the scene does not know about it.</summary>
    public class StoryKit : ScriptableObject
    {
        /// <summary>One character as it was bound: bone names, positions and turns in the space of its root.</summary>
        [System.Serializable] public class Rig { public string name; public string[] bones; public Vector3[] pos; public Quaternion[] rot; }

        public GameObject home, mat, bowl, spoon, van, window, bucket, roll, hat, rag, sheet, pencil;
        public Material toon;
        public Rig[] rigs;
        public Rig Of(string n) { foreach (var r in rigs) if (r.name == n) return r; return null; }
    }
}
