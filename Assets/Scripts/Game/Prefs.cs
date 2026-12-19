using System.IO;
using RiseToGlory.Core;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>Loads, saves and applies the player's settings (persistentDataPath/settings.json).</summary>
    public static class Prefs
    {
        public static GameSettings Current { get; private set; } = new GameSettings();

        static string FilePath => Path.Combine(Application.persistentDataPath, "settings.json");

        public static void Load()
        {
            string json = null;
            try { if (File.Exists(FilePath)) json = File.ReadAllText(FilePath); } catch { json = null; }
            Current = GameSettings.Load(json, j => JsonUtility.FromJson<GameSettings>(j));
            Career.EventFrequency = Current.EventFrequency;

            if (json == null)
            {
                // First run with settings: carry over the old single volume and ticker speed.
                if (PlayerPrefs.HasKey("sfxVolume")) Current.master = Mathf.Clamp01(PlayerPrefs.GetFloat("sfxVolume", 0.8f));
                if (PlayerPrefs.HasKey("tickerSpeed")) Current.tickerSpeed = Mathf.Clamp(PlayerPrefs.GetInt("tickerSpeed", 0), 0, 2);
                Save();
            }
        }

        public static void Save()
        {
            try
            {
                Current.Sanitise();
                Career.EventFrequency = Current.EventFrequency;
                File.WriteAllText(FilePath, JsonUtility.ToJson(Current, true));
            }
            catch (System.Exception e) { Debug.LogWarning($"Could not save settings: {e.Message}"); }
        }

        /// <summary>Apply window mode and resolution. 0x0 means the monitor's native resolution
        /// (or 1600x900 in a window).</summary>
        public static void ApplyDisplay()
        {
            var s = Current;
            var native = Screen.currentResolution;
            int w = s.width, h = s.height;
            if (w <= 0 || h <= 0)
            {
                if (s.windowMode == WindowMode.Windowed) { w = Mathf.Min(1600, native.width); h = Mathf.Min(900, native.height); }
                else { w = native.width; h = native.height; }
            }
            Screen.SetResolution(w, h, ToUnity(s.windowMode));
        }

        public static FullScreenMode ToUnity(WindowMode m) =>
            m == WindowMode.Fullscreen ? FullScreenMode.ExclusiveFullScreen
            : m == WindowMode.Borderless ? FullScreenMode.FullScreenWindow
            : FullScreenMode.Windowed;
    }
}
