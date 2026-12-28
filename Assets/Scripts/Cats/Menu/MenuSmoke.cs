using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using K = UnityEngine.InputSystem.Key;

namespace SixtyFun.Cats.Menu
{
    /// <summary>
    /// Self-check of the menu in a built player: 60sOfFun_Cats.exe -menusmoke "folder". Virtual keyboard, mouse and gamepad go through every
    /// page, meow three times, start the game and come back. Writes report.txt and frames, puts the settings back, quits.
    /// </summary>
    public class MenuSmoke : MonoBehaviour
    {
        string dir; int bad, fails; Keyboard k; Mouse m; Gamepad g;
        static CatsMenu Menu => FindAnyObjectByType<CatsMenu>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, "-menusmoke");
            if (i < 0 || i + 1 >= args.Length) return;
            var go = new GameObject("MenuSmoke"); DontDestroyOnLoad(go); go.AddComponent<MenuSmoke>().dir = args[i + 1];
        }

        void Log(string s) => File.AppendAllText(Path.Combine(dir, "report.txt"), s + "\n");
        void Check(string what, bool ok) { if (!ok) fails++; Log((ok ? "ok    " : "FAIL  ") + what); }
        void Shot(string n) => ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png"));
        static string Focus { get { var e = EventSystem.current; return e != null && e.currentSelectedGameObject != null ? e.currentSelectedGameObject.name : "none"; } }
        static object S(float t) => new WaitForSecondsRealtime(t);

        IEnumerator Key(K key) { InputSystem.QueueStateEvent(k, new KeyboardState(key)); yield return null; yield return null; InputSystem.QueueStateEvent(k, new KeyboardState()); yield return S(0.25f); }
        IEnumerator Pad(GamepadButton b) { InputSystem.QueueStateEvent(g, new GamepadState(b)); yield return null; yield return null; InputSystem.QueueStateEvent(g, new GamepadState()); yield return S(0.25f); }

        IEnumerator Point(string name, bool click)
        {
            RectTransform rt = null; foreach (var i in FindObjectsByType<MenuLine>(FindObjectsSortMode.None)) if (i.name == name) rt = (RectTransform)i.transform;
            if (rt == null) { Check("find " + name, false); yield break; }
            Vector2 at = rt.TransformPoint(new Vector3(rt.rect.xMin + 30f, rt.rect.center.y)), from = m.position.ReadValue();
            for (int i = 1; i <= 3; i++) { InputSystem.QueueStateEvent(m, new MouseState { position = Vector2.Lerp(from, at, i / 3f), delta = new Vector2(8f, 8f) }); yield return null; }
            yield return null;
            if (click) { InputSystem.QueueStateEvent(m, new MouseState { position = at }.WithButton(MouseButton.Left)); yield return null; yield return null; InputSystem.QueueStateEvent(m, new MouseState { position = at }); }
            yield return S(0.25f);
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir); File.Delete(Path.Combine(dir, "report.txt"));
            Application.logMessageReceived += (msg, st, t) => { if (t == LogType.Error || t == LogType.Exception) { bad++; Log("ERROR " + msg + "\n" + st); } };
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var real = new List<InputDevice>(); foreach (var d in InputSystem.devices) if (d is Mouse || d is Keyboard || d is Gamepad) real.Add(d);
            foreach (var d in real) InputSystem.DisableDevice(d);                    // nobody bumps the test
            k = InputSystem.AddDevice<Keyboard>("SmokeKeys"); m = InputSystem.AddDevice<Mouse>("SmokeMouse"); k.MakeCurrent(); m.MakeCurrent();
            for (int i = 0; CatsMenuFlow.Busy && i < 150; i++) { if (Array.IndexOf(Environment.GetCommandLineArgs(), "-film") >= 0) Shot("boot_" + i.ToString("00")); yield return S(0.12f); }
            var s = SettingsManager.Instance; float vol = s.musicVolume;
            yield return S(1.5f); Shot("1_main");
            Check("starts on Play: " + Focus, Focus == "Играть");

            // keyboard
            yield return Key(K.DownArrow); Check("keys: down -> " + Focus, Focus == "Как играть");
            yield return Key(K.Enter); Check("keys: Enter opens " + Menu.Current, Menu.Current == CatsMenu.Page.HowTo); yield return S(0.3f); Shot("2_howto_keys"); yield return null;
            yield return Key(K.Escape); Check("keys: Esc back, focus " + Focus, Menu.Current == CatsMenu.Page.Main && Focus == "Как играть");
            yield return Key(K.DownArrow); yield return Key(K.Space); Check("keys: Space opens " + Menu.Current, Menu.Current == CatsMenu.Page.Settings);
            for (int i = 0; i < 6; i++) yield return Key(K.DownArrow);          // language, graphics, view, distance, mouse, master, music
            yield return Key(K.LeftArrow); yield return Key(K.LeftArrow);
            Check("keys: music " + vol.ToString("0.00") + " -> " + s.musicVolume.ToString("0.00"), s.musicVolume < vol); Shot("3_settings");
            yield return S(0.6f); Check("saved " + PlayerPrefs.GetFloat("60sOfFun.music").ToString("0.00"), Mathf.Abs(PlayerPrefs.GetFloat("60sOfFun.music") - s.musicVolume) < 0.001f);
            yield return Key(K.RightArrow); yield return Key(K.RightArrow); s.musicVolume = vol; s.Apply();
            yield return Key(K.Escape); Check("keys: back on " + Focus, Focus == "Настройки");

            // mouse
            yield return Point("Выход", false); Check("mouse: hover -> " + Focus, Focus == "Выход");
            yield return Point("Выход", true); Check("mouse: click opens " + Menu.Current, Menu.Current == CatsMenu.Page.Quit); yield return S(0.8f); Shot("4_quit"); yield return null;
            yield return Point("Остаться", true); Check("mouse: stay, focus under the cursor: " + Focus, Menu.Current == CatsMenu.Page.Main && Focus != "none");
            yield return Point("Настройки", true); yield return Point("Назад", true); Check("mouse: settings and back, focus " + Focus, Menu.Current == CatsMenu.Page.Main && Focus == "Настройки");

            // gamepad
            g = InputSystem.AddDevice<Gamepad>("SmokePad");
            yield return Pad(GamepadButton.DpadUp); Check("pad: up -> " + Focus, Focus == "Как играть");
            yield return Pad(GamepadButton.South); Check("pad: A opens " + Menu.Current, Menu.Current == CatsMenu.Page.HowTo); yield return S(0.3f); Shot("5_howto_pad"); yield return null;
            yield return Pad(GamepadButton.East); Check("pad: B back, focus " + Focus, Menu.Current == CatsMenu.Page.Main && Focus == "Как играть");

            // meow: three steps on three keys, then peace
            var st = Menu.stage; yield return S(0.5f);
            yield return Key(K.Q); yield return S(0.9f); Check("meow Q: " + st.MeowsInRow + " " + st.Sign, st.MeowsInRow == 1 && st.Sign == "question"); Shot("6_meow1"); yield return S(0.3f);
            yield return Key(K.Slash); yield return S(0.6f); Check("meow /: " + st.MeowsInRow + " " + st.Sign, st.MeowsInRow == 2 && st.Sign == "alert"); Shot("7_meow2"); yield return S(0.3f);
            yield return Pad(GamepadButton.North); yield return S(0.3f); Check("meow Y: " + st.MeowsInRow, st.MeowsInRow == 3 && Menu.Current == CatsMenu.Page.Main); Shot("8_meow3");
            yield return S(7.5f); Check("calm again: " + st.Scene, st.Calm);
            var seen = new HashSet<string>(); float loop = Time.realtimeSinceStartup; string was = ""; float since = 0f;
            while (seen.Count < 5 && Time.realtimeSinceStartup - loop < 32f)
            {
                if (st.Scene != was) { was = st.Scene; since = Time.realtimeSinceStartup; }
                if (Time.realtimeSinceStartup - since > 0.7f && seen.Add(was)) Shot("show_" + was);
                yield return null;
            }
            Check("show: " + string.Join(", ", seen) + " in " + (Time.realtimeSinceStartup - loop).ToString("0") + " s", seen.Count >= 5);

            // into the game and back
            yield return ToFlat("Enter", () => Key(K.Enter), Array.IndexOf(Environment.GetCommandLineArgs(), "-film") >= 0);
            yield return Key(K.Escape); yield return Arrive(CatsMenuFlow.MenuScene); Check("Esc returns to the menu, focus " + Focus, Menu != null && Focus == "Играть");
            Check("music went along: " + MenuMusic.Time.ToString("0.0") + " s", MenuMusic.Time > 2f);
            yield return ToFlat("A", () => Pad(GamepadButton.South), true);
            yield return Pad(GamepadButton.East); yield return Arrive(CatsMenuFlow.MenuScene); Check("B returns to the menu", Menu != null);
            yield return S(0.6f); Shot("9_back"); yield return S(0.3f);
            Log("fails=" + fails + " errors=" + bad + " screen=" + Screen.width + "x" + Screen.height);
            Application.Quit();
        }

        static IEnumerator Arrive(string scene)
        {
            float t = Time.realtimeSinceStartup;
            while ((SceneManager.GetActiveScene().name != scene || CatsMenuFlow.Busy) && Time.realtimeSinceStartup - t < 20f) yield return null;
            yield return S(0.7f);
        }

        IEnumerator ToFlat(string key, Func<IEnumerator> press, bool shoot)
        {
            for (int i = 0; i < 4 && Focus != "Играть"; i++) yield return Key(K.UpArrow);
            float t = Time.realtimeSinceStartup, tune = MenuMusic.Time;
            StartCoroutine(press());
            if (shoot) { yield return S(0.42f); Shot("a_leave"); yield return S(0.42f); Shot("b_curtain"); for (int i = 0; i < 14 && CatsMenuFlow.Busy; i++) { yield return S(0.25f); if (CatsMenuFlow.Busy) Shot("load_" + i.ToString("00")); } }
            while (SceneManager.GetActiveScene().name != CatsMenuFlow.FlatScene && Time.realtimeSinceStartup - t < 20f) yield return null;
            Log("      " + key + ": flat after " + (Time.realtimeSinceStartup - t).ToString("0.00") + " s");
            yield return Arrive(CatsMenuFlow.FlatScene);
            var r = CatsRound.Instance; Check(key + ": join screen, players " + (r != null ? r.inputs.Count : -1), r != null && r.Phase == CatsPhase.Join && r.inputs.Count == 1);
            var src = Array.Find(FindObjectsByType<AudioSource>(FindObjectsSortMode.None), a => a.isPlaying && a.clip != null && a.clip.name == "menu");
            Check("tune carried on: " + tune.ToString("0.0") + " -> " + (src != null ? src.time : -1f).ToString("0.0"), src != null && src.time > tune);
            if (shoot) { Shot("c_join"); yield return S(0.3f); }
        }
    }
}
