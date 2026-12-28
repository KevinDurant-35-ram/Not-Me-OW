using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v9 tone pass: the props pests wear / carry after a gag (wired by the scene builder, primitives as a fallback):
    /// the fridge's ice cap, the laundry sock, and the roller a cat steals from the Painter.
    /// </summary>
    public class PestCostumeLibrary : MonoBehaviour
    {
        public static PestCostumeLibrary Instance { get; private set; }
        public GameObject iceCap, sockHat, stolenRoller;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
