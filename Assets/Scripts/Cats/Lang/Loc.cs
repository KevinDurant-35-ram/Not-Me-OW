using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Two languages. The code speaks Russian: every line a player can read is written in Russian where it is used, and goes through T or F on its way to the screen.
    /// The English lines live in LocEnglish. A new line without a translation shows in Russian and says so once in the editor console.
    /// </summary>
    public static class Loc
    {
        const string Pref = "60sOfFun.lang";
        static int state = -1;                                                       // -1 = not read yet, 0 = Russian, 1 = English
        static readonly HashSet<string> missing = new HashSet<string>();
        /// <summary>The player switched: everything already on screen writes itself again.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { state = -1; Changed = null; missing.Clear(); }

        /// <summary>The first start follows the language of the computer.</summary>
        public static bool En
        {
            get
            {
                if (state < 0) state = PlayerPrefs.HasKey(Pref) ? PlayerPrefs.GetInt(Pref) : Native(Application.systemLanguage) ? 0 : 1;
                return state == 1;
            }
        }
        static bool Native(SystemLanguage l) => l == SystemLanguage.Russian || l == SystemLanguage.Ukrainian || l == SystemLanguage.Belarusian;

        public static void Use(bool english)
        {
            if (En == english) return;
            state = english ? 1 : 0; PlayerPrefs.SetInt(Pref, state); PlayerPrefs.Save(); Changed?.Invoke();
        }

        public static string T(string ru)
        {
            if (string.IsNullOrEmpty(ru) || !En) return ru;
            if (LocEnglish.Lines.TryGetValue(ru, out var en)) return en;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Cyrillic(ru) && missing.Add(ru)) Debug.LogWarning("[Loc] no English for: " + ru);
#endif
            return ru;
        }

        /// <summary>A line with holes: the holes may stand in another order in the other language.</summary>
        public static string F(string ru, params object[] a) => string.Format(T(ru), a);

        public static bool Cyrillic(string s) { if (s != null) foreach (char c in s) if (c >= '\u0400' && c <= '\u04FF') return true; return false; }
    }

    /// <summary>A label with a fixed line. If somebody has written something else into it since, it leaves that alone.</summary>
    public class LocText : MonoBehaviour
    {
        string ru, shown; Text text;
        public static void On(Text t, string ru) { if (!Loc.Cyrillic(ru)) return; var l = t.gameObject.AddComponent<LocText>(); l.text = t; l.ru = ru; l.shown = t.text; Loc.Changed += l.Again; }
        void Again() { if (text == null || text.text != shown) return; text.text = shown = Loc.T(ru); }
        void OnDestroy() => Loc.Changed -= Again;                                   // called for sleeping objects too, once they have been awake
    }
}
