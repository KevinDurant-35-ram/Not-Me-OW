using UnityEngine;

namespace SixtyFun
{
    /// <summary>Tags a generated scene with its map id and the few per-map facts runtime systems need.</summary>
    public class MapInfo : MonoBehaviour
    {
        public MapId id;
        public string displayName = "RETRO FLAT";
        [Tooltip("Spot the tutorial asks the player to walk to (inside the living room).")]
        public Transform tutorialMarker;

        public static MapInfo Instance { get; private set; }

        void Awake() { Instance = this; MapCatalog.Selected = id; }
        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
