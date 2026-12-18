using System;
using System.Collections.Generic;
using RiseToGlory.Core;
using UnityEngine;

namespace RiseToGlory.Game
{
    public enum Sound
    {
        Hover,      // pointer enters a button
        Click,      // ordinary button
        Confirm,    // primary / important button
        Back,       // back, menu, decline
        Select,     // choosing a row or toggle
        StatUp,     // an attribute went up
        OverallUp,  // overall rating went up
        Event,      // an event pops up
        Goal,       // crowd roar
        Whistle,    // single blast
        FullTime,   // three blasts
        Bad,        // injury, release, defeat
        Fanfare,    // end of season, big moment
        Chance,     // short crowd "ooh" for a near miss
    }

    /// <summary>
    /// Procedural sound effects: every clip is synthesised at start-up (no audio files).
    /// Each sound has several variants and is played with small random pitch/volume changes,
    /// and never the same variant twice in a row, so repeated clicks don't sound repetitive.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        const int SR = 44100;

        static Sfx instance;
        readonly Dictionary<Sound, List<AudioClip>> clips = new Dictionary<Sound, List<AudioClip>>();
        readonly Dictionary<Sound, int> lastVariant = new Dictionary<Sound, int>();
        readonly Dictionary<Sound, float> lastPlayed = new Dictionary<Sound, float>();
        AudioSource[] pool;
        int nextSource;
        System.Random rnd = new System.Random();

        /// <summary>Which volume slider a sound follows.</summary>
        public static SoundCategory CategoryOf(Sound s)
        {
            switch (s)
            {
                case Sound.Whistle: case Sound.FullTime: return SoundCategory.Whistle;
                case Sound.Goal: case Sound.Chance: return SoundCategory.Crowd;
                case Sound.StatUp: case Sound.OverallUp: case Sound.Event: case Sound.Bad: case Sound.Fanfare: return SoundCategory.Moments;
                default: return SoundCategory.UI;
            }
        }

        public static void Create(GameObject host)
        {
            if (instance != null) return;
            instance = host.AddComponent<Sfx>();
            if (FindAnyObjectByType<AudioListener>() == null) host.AddComponent<AudioListener>();
            instance.pool = new AudioSource[16];
            for (int i = 0; i < instance.pool.Length; i++)
            {
                var src = host.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                instance.pool[i] = src;
            }
            instance.BuildAll();
            foreach (var kv in instance.clips) instance.ownClips[kv.Key] = kv.Value;
        }

        /// <summary>Play the given theme's sound set from now on ("floodlit" is the game's own sounds). A set replaces
        /// some sounds (see Core/ThemeSounds.cs) and keeps the game's own for the rest; each set is built once.</summary>
        public static void UseSet(string set)
        {
            if (instance != null) instance.Switch(string.IsNullOrEmpty(set) ? "floodlit" : set);
        }

        readonly Dictionary<Sound, List<AudioClip>> ownClips = new Dictionary<Sound, List<AudioClip>>();
        readonly Dictionary<string, Dictionary<Sound, List<AudioClip>>> sets = new Dictionary<string, Dictionary<Sound, List<AudioClip>>>();
        string activeSet = "floodlit";

        void Switch(string set)
        {
            if (set == activeSet) return;
            activeSet = set;
            clips.Clear();
            foreach (var kv in ownClips) clips[kv.Key] = kv.Value;
            lastVariant.Clear();
            if (set == "floodlit") return;
            if (!sets.TryGetValue(set, out var replaced)) sets[set] = replaced = BuildSet(set);
            foreach (var kv in replaced) clips[kv.Key] = kv.Value;
        }

        static Dictionary<Sound, List<AudioClip>> BuildSet(string set)
        {
            var result = new Dictionary<Sound, List<AudioClip>>();
            foreach (ThemeSound kind in Enum.GetValues(typeof(ThemeSound)))
            {
                var sound = (Sound)Enum.Parse(typeof(Sound), kind.ToString());
                var list = new List<AudioClip>();
                for (int v = 0; v < 3; v++)
                {
                    var data = ThemeSounds.Make(set, kind, v, SR);
                    if (data == null) break;
                    var clip = AudioClip.Create($"{set}_{kind}_{v}", data.Length, 1, SR, false);
                    clip.SetData(data, 0);
                    list.Add(clip);
                }
                if (list.Count > 0) result[sound] = list;
            }
            return result;
        }

        /// <summary>Play a sound, optionally after a delay in seconds.</summary>
        /// <param name="skipping">True when the player is skipping a match: whistles and crowd stay quiet if the
        /// "quiet when skipping" setting is on.</param>
        public static void Play(Sound s, float delay = 0f, float volumeScale = 1f, bool skipping = false)
        {
            if (instance == null) return;
            instance.PlayInternal(s, delay, volumeScale, skipping);
        }

        void PlayInternal(Sound s, float delay, float volumeScale, bool skipping)
        {
            float vol = Prefs.Current.Volume(CategoryOf(s), skipping);
            if (vol <= 0.001f || !clips.TryGetValue(s, out var list) || list.Count == 0) return;

            // Rapid repeats (sweeping the mouse across buttons) are thinned out
            float minGap = s == Sound.Hover ? 0.045f : 0.02f;
            if (delay <= 0f && lastPlayed.TryGetValue(s, out var t) && Time.unscaledTime - t < minGap) return;
            lastPlayed[s] = Time.unscaledTime;

            int idx = rnd.Next(list.Count);
            if (list.Count > 1 && lastVariant.TryGetValue(s, out var prev) && prev == idx) idx = (idx + 1 + rnd.Next(list.Count - 1)) % list.Count;
            lastVariant[s] = idx;

            var src = FreeSource();
            src.clip = list[idx];
            float pitchSpread = s == Sound.Goal || s == Sound.Chance || s == Sound.FullTime || s == Sound.Whistle ? 0.03f : 0.07f;
            src.pitch = 1f + (float)(rnd.NextDouble() * 2 - 1) * pitchSpread;
            src.volume = vol * BaseVolume(s) * volumeScale * (0.88f + (float)rnd.NextDouble() * 0.12f);
            if (delay > 0f) src.PlayDelayed(delay); else src.Play();
        }

        /// <summary>A source that isn't playing; failing that, the one nearest the end of its clip. Cutting a goal
        /// roar off mid-wave (the old round robin did, when hovers came quickly) gives a hard click.</summary>
        AudioSource FreeSource()
        {
            AudioSource best = null;
            float bestLeft = float.MaxValue;
            for (int i = 0; i < pool.Length; i++)
            {
                var src = pool[(nextSource + i) % pool.Length];
                if (!src.isPlaying) { nextSource = (nextSource + i + 1) % pool.Length; return src; }
                float left = src.clip == null ? 0 : src.clip.length - src.time;
                if (left < bestLeft) { bestLeft = left; best = src; }
            }
            best.Stop();
            return best;
        }

        static float BaseVolume(Sound s)
        {
            switch (s)
            {
                case Sound.Hover: return 0.22f;
                case Sound.Click: return 0.55f;
                case Sound.Select: return 0.5f;
                case Sound.Back: return 0.5f;
                case Sound.Goal: return 0.6f;
                case Sound.Whistle: case Sound.FullTime: return 0.3f;
                case Sound.Chance: return 0.38f;
                default: return 0.65f;
            }
        }

        // =====================================================================
        // Synthesis
        // =====================================================================

        void BuildAll()
        {
            var r = new System.Random(1234);

            for (int i = 0; i < 4; i++) Add(Sound.Hover, Hover(2100f + i * 260f, r));
            for (int i = 0; i < 5; i++) Add(Sound.Click, Click(480f + i * 70f, r));
            float[] roots = { 523.25f, 587.33f, 659.25f, 698.46f };
            foreach (var f in roots) Add(Sound.Confirm, Confirm(f, r));
            for (int i = 0; i < 3; i++) Add(Sound.Back, Back(440f + i * 50f, r));
            for (int i = 0; i < 4; i++) Add(Sound.Select, Pluck(720f + i * 90f, r));
            foreach (var f in new[] { 784f, 880f, 987.77f }) Add(Sound.StatUp, Arpeggio(f, 3, 0.065f, 0.7f, r));
            foreach (var f in new[] { 659.25f, 698.46f, 783.99f }) Add(Sound.OverallUp, Arpeggio(f, 5, 0.075f, 1.3f, r, shimmer: true));
            for (int i = 0; i < 3; i++) Add(Sound.Event, Notify(620f + i * 60f, r));
            for (int i = 0; i < 4; i++) Add(Sound.Goal, Crowd(2.6f + i * 0.3f, r));
            // Softer, lower, shorter whistles: the old ones were shrill when heard every week.
            for (int i = 0; i < 3; i++) Add(Sound.Whistle, Whistle(new[] { 0.3f }, 1850f + i * 70f, r));
            for (int i = 0; i < 2; i++) Add(Sound.FullTime, Whistle(new[] { 0.16f, 0.16f, 0.5f }, 1850f + i * 90f, r));
            for (int i = 0; i < 3; i++) Add(Sound.Bad, Thud(95f + i * 15f, r));
            for (int i = 0; i < 2; i++) Add(Sound.Fanfare, Fanfare(i == 0 ? 523.25f : 587.33f, r));
            for (int i = 0; i < 4; i++) Add(Sound.Chance, Crowd(1.0f + i * 0.18f, r));
        }

        void Add(Sound s, float[] data)
        {
            Normalise(data, s == Sound.Hover ? 0.6f : 0.85f);
            var clip = AudioClip.Create($"{s}_{(clips.TryGetValue(s, out var l) ? l.Count : 0)}", data.Length, 1, SR, false);
            clip.SetData(data, 0);
            if (!clips.TryGetValue(s, out var list)) clips[s] = list = new List<AudioClip>();
            list.Add(clip);
        }

        static float[] Buffer(float seconds) => new float[Mathf.Max(1, (int)(seconds * SR))];

        static float Env(float t, float attack, float decay)
        {
            if (t < 0) return 0;
            if (t < attack) return t / attack;
            return Mathf.Exp(-(t - attack) / decay);
        }

        static float Noise(System.Random r) => (float)(r.NextDouble() * 2 - 1);

        static void Normalise(float[] d, float peak)
        {
            float max = 0.0001f;
            foreach (var v in d) max = Mathf.Max(max, Mathf.Abs(v));
            float k = peak / max;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
            // tiny fade-out to avoid clicks at the end
            int fade = Mathf.Min(d.Length, SR / 200);
            for (int i = 0; i < fade; i++) d[d.Length - 1 - i] *= i / (float)fade;
        }

        // Soft high tick
        static float[] Hover(float f, System.Random r)
        {
            var d = Buffer(0.05f);
            float phase = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                phase += 2 * Mathf.PI * f * (1f - 0.15f * t / 0.05f) / SR;
                d[i] = Mathf.Sin(phase) * Env(t, 0.002f, 0.010f) + Noise(r) * 0.08f * Env(t, 0.0005f, 0.003f);
            }
            return d;
        }

        // Tactile click: noise transient + short pitched body that drops
        static float[] Click(float f, System.Random r)
        {
            var d = Buffer(0.09f);
            float phase = 0, prevNoise = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                phase += 2 * Mathf.PI * f * (1f - 0.35f * Mathf.Min(1f, t / 0.04f)) / SR;
                float n = Noise(r);
                float hp = n - prevNoise; // crude high-pass for a crisp transient
                prevNoise = n;
                d[i] = Mathf.Sin(phase) * 0.7f * Env(t, 0.001f, 0.022f)
                     + Mathf.Sin(phase * 2.01f) * 0.15f * Env(t, 0.001f, 0.012f)
                     + hp * 0.35f * Env(t, 0.0003f, 0.004f);
            }
            return d;
        }

        // Two rising notes with a soft bell tone
        static float[] Confirm(float root, System.Random r)
        {
            var d = Buffer(0.42f);
            AddNote(d, root, 0f, 0.003f, 0.09f, 0.8f);
            AddNote(d, root * 1.4983f, 0.085f, 0.003f, 0.16f, 1f);
            AddClickTransient(d, r, 0f);
            return d;
        }

        static float[] Back(float root, System.Random r)
        {
            var d = Buffer(0.3f);
            AddNote(d, root * 1.2599f, 0f, 0.003f, 0.06f, 0.7f);
            AddNote(d, root, 0.07f, 0.003f, 0.09f, 0.8f);
            AddClickTransient(d, r, 0f);
            return d;
        }

        static float[] Pluck(float f, System.Random r)
        {
            var d = Buffer(0.16f);
            AddNote(d, f, 0f, 0.002f, 0.04f, 1f);
            AddClickTransient(d, r, 0f);
            return d;
        }

        static float[] Notify(float f, System.Random r)
        {
            var d = Buffer(0.55f);
            AddNote(d, f, 0f, 0.01f, 0.12f, 0.8f);
            AddNote(d, f * 1.3348f, 0.11f, 0.01f, 0.22f, 1f);
            return d;
        }

        // Rising major arpeggio with bell partials
        static float[] Arpeggio(float root, int notes, float step, float length, System.Random r, bool shimmer = false)
        {
            float[] ratios = { 1f, 1.2599f, 1.4983f, 2f, 2.5198f, 2.9966f };
            var d = Buffer(length);
            for (int n = 0; n < notes; n++)
                AddNote(d, root * ratios[n % ratios.Length], n * step, 0.002f, 0.18f + n * 0.04f, 0.7f + 0.3f * n / notes, bell: true);
            if (shimmer)
            {
                float lp = 0;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)SR;
                    float n = Noise(r);
                    lp += 0.5f * (n - lp);
                    d[i] += (n - lp) * 0.06f * Env(t - notes * step * 0.5f, 0.05f, 0.25f) * (0.6f + 0.4f * Mathf.Sin(t * 40f));
                }
            }
            return d;
        }

        // Stadium roar: band-limited noise with crowd-like swells
        static float[] Crowd(float seconds, System.Random r)
        {
            var d = Buffer(seconds);
            float lpA = 0, lpB = 0, lpC = 0;
            float m1 = 2.3f + (float)r.NextDouble(), m2 = 4.1f + (float)r.NextDouble() * 2, m3 = 7.3f + (float)r.NextDouble() * 3;
            float p1 = (float)r.NextDouble() * 6, p2 = (float)r.NextDouble() * 6;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                float n = Noise(r);
                lpA += 0.06f * (n - lpA);   // low rumble
                lpB += 0.25f * (n - lpB);   // mid "voices"
                lpC += 0.6f * (n - lpC);
                float body = lpA * 2.2f + (lpB - lpA) * 1.4f + (lpC - lpB) * 0.12f;   // little hiss: it was harsh over the radio
                float swell = 0.78f + 0.12f * Mathf.Sin(2 * Mathf.PI * m1 * t + p1) + 0.07f * Mathf.Sin(2 * Mathf.PI * m2 * t + p2) + 0.03f * Mathf.Sin(2 * Mathf.PI * m3 * t);
                float env = Mathf.Clamp01(t / 0.35f) * (t < seconds * 0.45f ? 1f : Mathf.Exp(-(t - seconds * 0.45f) / (seconds * 0.22f)));
                d[i] = body * swell * env;
            }
            return d;
        }

        static float[] Whistle(float[] blasts, float f, System.Random r)
        {
            float gap = 0.11f, total = 0;
            foreach (var b in blasts) total += b + gap;
            var d = Buffer(total + 0.05f);
            float start = 0, phase = 0;
            foreach (var len in blasts)
            {
                int s0 = (int)(start * SR), s1 = Mathf.Min(d.Length, (int)((start + len) * SR));
                for (int i = s0; i < s1; i++)
                {
                    float t = (i - s0) / (float)SR;
                    float trill = Mathf.Sin(2 * Mathf.PI * 30f * t) * 45f;
                    phase += 2 * Mathf.PI * (f + trill) / SR;
                    float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((len - t) / 0.08f);   // soft attack and tail, no crack
                    d[i] += (Mathf.Sin(phase) + 0.08f * Mathf.Sin(phase * 2f) + Noise(r) * 0.07f) * env;
                }
                start += len + gap;
            }
            return d;
        }

        static float[] Thud(float f, System.Random r)
        {
            var d = Buffer(0.4f);
            float phase = 0, lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                phase += 2 * Mathf.PI * f * (1f - 0.4f * Mathf.Min(1f, t / 0.2f)) / SR;
                float n = Noise(r);
                lp += 0.1f * (n - lp);
                d[i] = Mathf.Sin(phase) * Env(t, 0.012f, 0.12f) + lp * 0.25f * Env(t, 0.006f, 0.05f);   // a soft thud, not a crack
            }
            return d;
        }

        static float[] Fanfare(float root, System.Random r)
        {
            var d = Buffer(1.5f);
            float[] seq = { 1f, 1.2599f, 1.4983f, 2f };
            float[] at = { 0f, 0.12f, 0.24f, 0.4f };
            for (int i = 0; i < seq.Length; i++)
            {
                AddNote(d, root * seq[i], at[i], 0.01f, i == seq.Length - 1 ? 0.45f : 0.12f, 0.8f, brass: true);
                AddNote(d, root * seq[i] * 0.5f, at[i], 0.01f, i == seq.Length - 1 ? 0.45f : 0.12f, 0.35f, brass: true);
            }
            return d;
        }

        static void AddNote(float[] d, float f, float start, float attack, float decay, float amp, bool bell = false, bool brass = false)
        {
            int s0 = (int)(start * SR);
            float phase = 0;
            for (int i = s0; i < d.Length; i++)
            {
                float t = (i - s0) / (float)SR;
                float e = Env(t, attack, decay);
                if (e < 0.0005f && t > attack) break;
                phase += 2 * Mathf.PI * f / SR;
                float v;
                if (bell) v = Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 2.76f) * Env(t, attack, decay * 0.4f) + 0.15f * Mathf.Sin(phase * 5.4f) * Env(t, attack, decay * 0.2f);
                else if (brass) v = Mathf.Sin(phase) + 0.5f * Mathf.Sin(phase * 2f) + 0.3f * Mathf.Sin(phase * 3f) + 0.15f * Mathf.Sin(phase * 4f);
                else v = Mathf.Sin(phase) + 0.25f * Mathf.Sin(phase * 2f) + 0.08f * Mathf.Sin(phase * 3f);
                d[i] += v * e * amp;
            }
        }

        static void AddClickTransient(float[] d, System.Random r, float start)
        {
            int s0 = (int)(start * SR);
            float prev = 0;
            for (int i = s0; i < Mathf.Min(d.Length, s0 + SR / 50); i++)
            {
                float t = (i - s0) / (float)SR;
                float n = Noise(r);
                d[i] += (n - prev) * 0.25f * Env(t, 0.0003f, 0.003f);
                prev = n;
            }
        }
    }
}
