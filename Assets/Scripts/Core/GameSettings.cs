using System;

namespace RiseToGlory.Core
{
    public enum SoundCategory { UI, Whistle, Crowd, Moments, Radio }

    public enum WindowMode { Fullscreen, Borderless, Windowed }

    /// <summary>Player settings, saved as JSON. Public fields so Unity's JsonUtility can read and write it.</summary>
    [Serializable]
    public class GameSettings
    {
        // Audio (0-1)
        public float master = 0.8f;
        public float ui = 0.7f;
        public float whistle = 0.5f;
        public float crowd = 0.8f;
        public float moments = 0.8f;
        public float radio = 0.6f;
        public bool quietWhenSkipping = true;

        // Gameplay
        public int tickerSpeed;          // 0 normal, 1 fast, 2 very fast
        public bool skipTicker;          // go straight to the match result
        public bool autosave = true;
        public int events = 2;           // how often events come: 0 off, 1 rare, 2 normal, 3 often

        /// <summary>The events setting as a multiplier on the weekly chance of an event.</summary>
        public float EventFrequency => events <= 0 ? 0f : events == 1 ? 0.5f : events == 2 ? 1f : 2f;

        // Display
        public WindowMode windowMode = WindowMode.Borderless;
        public int width;                // 0 = native resolution
        public int height;
        public bool hoverEffects = true;

        /// <summary>How loud a sound of this category plays: master x category. Whistles and crowd go
        /// silent while skipping a match, if "quiet when skipping" is on.</summary>
        public float Volume(SoundCategory c, bool skipping)
        {
            if (skipping && quietWhenSkipping && (c == SoundCategory.Whistle || c == SoundCategory.Crowd)) return 0f;
            return master * Category(c);
        }

        public float Category(SoundCategory c)
        {
            switch (c)
            {
                case SoundCategory.UI: return ui;
                case SoundCategory.Whistle: return whistle;
                case SoundCategory.Crowd: return crowd;
                case SoundCategory.Moments: return moments;
                default: return radio;
            }
        }

        public void SetCategory(SoundCategory c, float v)
        {
            v = Clamp01(v);
            switch (c)
            {
                case SoundCategory.UI: ui = v; break;
                case SoundCategory.Whistle: whistle = v; break;
                case SoundCategory.Crowd: crowd = v; break;
                case SoundCategory.Moments: moments = v; break;
                default: radio = v; break;
            }
        }

        /// <summary>Read settings with the given JSON parser. Missing or broken JSON gives the defaults;
        /// out-of-range values are clamped.</summary>
        public static GameSettings Load(string json, Func<string, GameSettings> parse)
        {
            GameSettings s = null;
            if (!string.IsNullOrWhiteSpace(json) && parse != null)
            {
                try { s = parse(json); } catch { s = null; }
            }
            s ??= new GameSettings();
            s.Sanitise();
            return s;
        }

        public void Sanitise()
        {
            events = Math.Max(0, Math.Min(3, events));
            master = Clamp01(master); ui = Clamp01(ui); whistle = Clamp01(whistle);
            crowd = Clamp01(crowd); moments = Clamp01(moments); radio = Clamp01(radio);
            tickerSpeed = Math.Max(0, Math.Min(2, tickerSpeed));
            if (!Enum.IsDefined(typeof(WindowMode), windowMode)) windowMode = WindowMode.Borderless;
            if (width < 0 || height < 0) width = height = 0;
        }

        static float Clamp01(float v) => float.IsNaN(v) ? 0f : Math.Max(0f, Math.Min(1f, v));
    }
}
