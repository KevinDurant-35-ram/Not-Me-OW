using UnityEngine;
using UnityEngine.SceneManagement;

namespace SixtyFun
{
    public enum MapId { RetroFlat, SunnyLoft }

    /// <summary>
    /// The playable maps. Each one is its own generated scene (same systems, different flat); the main menu switches by
    /// loading the other scene. The choice is remembered between sessions.
    /// </summary>
    public static class MapCatalog
    {
        public static readonly string[] Names = { "RETRO FLAT", "SUNNY LOFT" };
        public static readonly string[] Taglines =
        {
            "Cosy 70s flat. Central hallway, five tight rooms, golden-hour light.",
            "Bright open-plan loft. Long corridor, big living room, bathtub and all.",
        };
        public static readonly string[] SceneNames = { "60sOfFun_RetroFlat", "60sOfFun_SunnyLoft" };
        public static readonly string[] PreviewSprites = { "map_retro", "map_loft" };
        const string PrefKey = "60sOfFun.Map";

        public static int Count => Names.Length;

        /// <summary>Map of the scene that is running right now.</summary>
        public static MapId Current => MapInfo.Instance != null ? MapInfo.Instance.id : MapId.RetroFlat;

        public static MapId Selected
        {
            get => (MapId)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, Count - 1);
            set { PlayerPrefs.SetInt(PrefKey, (int)value); PlayerPrefs.Save(); }
        }

        /// <summary>Remember the choice and switch scenes if needed. Returns true when a scene load was started.</summary>
        public static bool Choose(MapId id)
        {
            Selected = id;
            if (id == Current) return false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneNames[(int)id]);
            return true;
        }
    }
}
