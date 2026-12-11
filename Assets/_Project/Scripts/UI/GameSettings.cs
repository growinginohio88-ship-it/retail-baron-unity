using UnityEngine;

namespace RetailBaron.UI
{
    /// <summary>
    /// Player settings, persisted in PlayerPrefs. Read by GameHud (toggles),
    /// JuiceDirector (reduced motion, vibration) and AudioDirector (sound/music).
    /// </summary>
    public static class GameSettings
    {
        static bool _loaded;
        static bool _sound = true, _music = true, _vibration = true, _reducedMotion;

        static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _sound = PlayerPrefs.GetInt("rb.sound", 1) != 0;
            _music = PlayerPrefs.GetInt("rb.music", 1) != 0;
            _vibration = PlayerPrefs.GetInt("rb.vibration", 1) != 0;
            _reducedMotion = PlayerPrefs.GetInt("rb.reducedMotion", 0) != 0;
        }

        static void Save(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool SoundOn { get { Load(); return _sound; } set { Load(); _sound = value; Save("rb.sound", value); } }
        public static bool MusicOn { get { Load(); return _music; } set { Load(); _music = value; Save("rb.music", value); } }
        public static bool VibrationOn { get { Load(); return _vibration; } set { Load(); _vibration = value; Save("rb.vibration", value); } }
        public static bool ReducedMotion { get { Load(); return _reducedMotion; } set { Load(); _reducedMotion = value; Save("rb.reducedMotion", value); } }
    }
}
