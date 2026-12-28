using System;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>PC settings persisted in PlayerPrefs: sensitivity, FOV (70-105), volumes, screen shake, difficulty preset.</summary>
    [DefaultExecutionOrder(-300)]
    public class SettingsManager : MonoBehaviour
    {
        public static SettingsManager Instance { get; private set; }

        [Range(0.02f, 0.5f)] public float mouseSensitivity = 0.12f;
        [Range(70f, 105f)] public float fov = 85f;
        [Range(0, 1)] public float masterVolume = 0.9f;
        [Range(0, 1)] public float sfxVolume = 0.9f;
        [Range(0, 1)] public float musicVolume = 0.55f;
        public bool screenShake = true;
        /// <summary>Cats mode: vertical field of view of a player's camera, and its distance (1 = as designed).</summary>
        [Range(50f, 90f)] public float catFov = 66f;
        [Range(0.7f, 1.3f)] public float catDistance = 1f;
        /// <summary>Cats mode: the first-person scene when the painter catches a cat.</summary>
        public bool catchScene = true;
        /// <summary>Change it through SetFullscreen.</summary>
        public bool fullscreen = true;
        public DifficultyPreset difficulty = DifficultyPreset.Chaotic;

        /// <summary>0 = full, 1 = medium, 2 = light: the quality levels of the same order in Project Settings. Change it through SetGraphics.</summary>
        public int graphics; bool graphicsKnown;
        static readonly string[] Levels = { "PC", "PC Medium", "PC Low" };
        public static bool HasGraphics => Array.IndexOf(QualitySettings.names, Levels[2]) >= 0 && Array.IndexOf(QualitySettings.names, Levels[0]) >= 0 && Application.platform != RuntimePlatform.WebGLPlayer;
        /// <summary>Nobody has chosen and nothing has been measured yet.</summary>
        public bool GraphicsUnknown => HasGraphics && !graphicsKnown;
        /// <summary>0 = no limit.</summary>
        public static int FrameCap { get; private set; }

        public event Action Changed;
        const string Prefix = "60sOfFun.";

        void Awake()
        {
            Instance = this;
            Load();
#if !UNITY_EDITOR && !UNITY_WEBGL
            // more frames than the screen can show only heat the laptop up; vSync itself would halve the rate of a slower card
            Application.targetFrameRate = FrameCap = Mathf.Max(60, Mathf.CeilToInt((float)Screen.currentResolution.refreshRateRatio.value));
#endif
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Load()
        {
            mouseSensitivity = PlayerPrefs.GetFloat(Prefix + "sens", mouseSensitivity);
            fov = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "fov", fov), 70f, 105f);
            masterVolume = PlayerPrefs.GetFloat(Prefix + "master", masterVolume);
            sfxVolume = PlayerPrefs.GetFloat(Prefix + "sfx", sfxVolume);
            musicVolume = PlayerPrefs.GetFloat(Prefix + "music", musicVolume);
            screenShake = PlayerPrefs.GetInt(Prefix + "shake", screenShake ? 1 : 0) == 1;
            catFov = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "catFov", catFov), 50f, 90f);
            catDistance = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "catDist", catDistance), 0.7f, 1.3f);
            catchScene = PlayerPrefs.GetInt(Prefix + "catchScene", catchScene ? 1 : 0) == 1;
            graphicsKnown = PlayerPrefs.HasKey(Prefix + "graphics"); graphics = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "graphics", 0), 0, 2);
            if (Cats.CatsPerf.Has("-smoke")) { graphics = int.TryParse(Cats.CatsPerf.Value("-quality", "0"), out int q) ? Mathf.Clamp(q, 0, 2) : 0; graphicsKnown = true; }
            UseGraphics();
            fullscreen = Screen.fullScreen;                  // the player itself remembers the window mode between launches
            difficulty = (DifficultyPreset)PlayerPrefs.GetInt(Prefix + "difficulty", (int)difficulty);
        }

        void UseGraphics()
        {
#if !UNITY_EDITOR
            Cats.MischiefFx.Tier = HasGraphics ? 2 - graphics : 2;
            int i = HasGraphics ? Array.IndexOf(QualitySettings.names, Levels[graphics]) : -1; if (i >= 0 && QualitySettings.GetQualityLevel() != i) QualitySettings.SetQualityLevel(i, true);
#endif
        }
        /// <summary>The player's choice: takes effect at once, Apply saves it.</summary>
        public void SetGraphics(int level) { graphics = Mathf.Clamp(level, 0, 2); graphicsKnown = true; UseGraphics(); }
        /// <summary>First start: from the length of a frame with everything on. After that only the player changes it.</summary>
        public void SuggestGraphics(float ms) { SetGraphics(ms <= 16f ? 0 : ms <= 20f ? 1 : 2); PlayerPrefs.SetInt(Prefix + "graphics", graphics); PlayerPrefs.Save(); }

        /// <summary>Takes effect at once.</summary>
        public void SetFullscreen(bool on)
        {
            fullscreen = on;
            var d = Screen.currentResolution;
            if (on) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(Mathf.Min(1600, d.width * 4 / 5), Mathf.Min(900, d.height * 4 / 5), FullScreenMode.Windowed);
        }

        public void Save()
        {
            PlayerPrefs.SetFloat(Prefix + "sens", mouseSensitivity);
            PlayerPrefs.SetFloat(Prefix + "fov", fov);
            PlayerPrefs.SetFloat(Prefix + "master", masterVolume);
            PlayerPrefs.SetFloat(Prefix + "sfx", sfxVolume);
            PlayerPrefs.SetFloat(Prefix + "music", musicVolume);
            PlayerPrefs.SetFloat(Prefix + "catFov", catFov);
            PlayerPrefs.SetFloat(Prefix + "catDist", catDistance);
            PlayerPrefs.SetInt(Prefix + "catchScene", catchScene ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "shake", screenShake ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "difficulty", (int)difficulty);
            if (graphicsKnown && !Cats.CatsPerf.Has("-smoke")) PlayerPrefs.SetInt(Prefix + "graphics", graphics);
            PlayerPrefs.Save();
        }

        public void Apply()
        {
            var ms = MatchStateController.Instance;
            if (ms != null) ms.difficulty = difficulty;
            Save();
            Changed?.Invoke();
        }
    }
}
