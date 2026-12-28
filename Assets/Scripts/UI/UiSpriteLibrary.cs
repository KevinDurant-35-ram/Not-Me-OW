using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>Catalog of forged UI sprites (assets written by the editor UiForge). Falls back to runtime painting.</summary>
    [CreateAssetMenu(menuName = "60s of Fun/UI Sprite Library", fileName = "UiSpriteLibrary")]
    public class UiSpriteLibrary : ScriptableObject
    {
        public List<Sprite> sprites = new List<Sprite>();
        Dictionary<string, Sprite> map;

        public Sprite Get(string n)
        {
            if (map == null)
            {
                map = new Dictionary<string, Sprite>();
                foreach (var s in sprites) if (s != null) map[s.name] = s;
            }
            return map.TryGetValue(n, out var sp) ? sp : null;
        }
    }

}
