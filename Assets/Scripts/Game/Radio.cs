using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RiseToGlory.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace RiseToGlory.Game
{
    /// <summary>
    /// The in-game radio: plays your own songs (.ogg, .mp3, .wav) from a Radio folder, shuffled.
    /// Folders: Assets/StreamingAssets/Radio in the project, and Radio in the game's save folder.
    /// No songs ship with the game.
    /// </summary>
    public class Radio : MonoBehaviour
    {
        static Radio instance;
        static readonly string[] Extensions = { ".ogg", ".mp3", ".wav" };

        AudioSource source;
        readonly List<string> songs = new List<string>();
        int index = -1;
        bool paused;
        bool loading;
        bool ducked;
        bool started;   // the current clip has been heard playing; only then does "not playing" mean "finished"
        string nowPlaying = "";
        readonly System.Random rnd = new System.Random();

        public static bool HasSongs => instance != null && instance.songs.Count > 0;
        public static bool Paused => instance == null || instance.paused;
        public static string NowPlaying => instance == null ? "" : instance.loading ? "Tuning in..." : instance.nowPlaying;

        public static string ProjectFolder => Path.Combine(Application.streamingAssetsPath, "Radio");
        public static string SaveFolder => Path.Combine(Application.persistentDataPath, "Radio");

        public static void Create(GameObject host)
        {
            if (instance != null) return;
            instance = host.AddComponent<Radio>();
            instance.source = host.AddComponent<AudioSource>();
            instance.source.playOnAwake = false;
            instance.source.loop = false;
            instance.source.spatialBlend = 0f;
            instance.Scan();
            ApplyVolume();
            if (instance.songs.Count > 0) instance.Next();
            else instance.paused = true;
        }

        /// <summary>Look for songs again (e.g. after adding files).</summary>
        public static void Rescan()
        {
            if (instance == null) return;
            bool wasEmpty = instance.songs.Count == 0;
            instance.Scan();
            if (wasEmpty && instance.songs.Count > 0) { instance.paused = false; instance.Next(); }
        }

        void Scan()
        {
            songs.Clear();
            foreach (var folder in new[] { ProjectFolder, SaveFolder })
            {
                try
                {
                    if (!Directory.Exists(folder))
                    {
                        if (folder == SaveFolder) Directory.CreateDirectory(folder);
                        continue;
                    }
                    songs.AddRange(Directory.GetFiles(folder)
                        .Where(f => Extensions.Contains(Path.GetExtension(f).ToLowerInvariant())));
                }
                catch (Exception e) { Debug.LogWarning($"Radio: could not read {folder}: {e.Message}"); }
            }
            // Shuffle once; Next() walks the shuffled list and reshuffles at the end.
            Shuffle();
            index = -1;
        }

        void Shuffle()
        {
            for (int i = songs.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                (songs[i], songs[j]) = (songs[j], songs[i]);
            }
        }

        public static void Toggle()
        {
            if (instance == null || instance.songs.Count == 0) return;
            instance.paused = !instance.paused;
            if (instance.paused) instance.source.Pause();
            else if (instance.source.clip != null) instance.source.UnPause();
            else instance.Next();
        }

        public static void Skip()
        {
            if (instance == null || instance.songs.Count == 0) return;
            instance.paused = false;
            instance.Next();
        }

        /// <summary>Quieter during the match ticker.</summary>
        public static void Duck(bool on)
        {
            if (instance == null || instance.ducked == on) return;
            instance.ducked = on;
            ApplyVolume();
        }

        public static void ApplyVolume()
        {
            if (instance == null) return;
            instance.source.volume = Prefs.Current.Volume(SoundCategory.Radio, false) * (instance.ducked ? 0.3f : 1f);
        }

        void Next()
        {
            if (songs.Count == 0 || loading) return;
            index++;
            if (index >= songs.Count) { Shuffle(); index = 0; }
            StartCoroutine(Load(songs[index], 0));
        }

        IEnumerator Load(string path, int failures)
        {
            loading = true;
            var type = AudioTypeOf(path);
            using (var req = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, type))
            {
                var handler = (DownloadHandlerAudioClip)req.downloadHandler;
                handler.streamAudio = false;   // local files: load whole, so the clip doesn't depend on the disposed request
                handler.compressed = true;     // keep songs compressed in memory
                yield return req.SendWebRequest();
                loading = false;
                AudioClip clip = null;
                if (req.result == UnityWebRequest.Result.Success)
                {
                    try { clip = DownloadHandlerAudioClip.GetContent(req); } catch { clip = null; }
                }
                if (clip == null)
                {
                    Debug.LogWarning($"Radio: could not play {Path.GetFileName(path)} ({req.error}).");
                    if (failures + 1 < songs.Count)   // try the next song, but never loop forever on a folder of bad files
                    {
                        index = (index + 1) % songs.Count;
                        StartCoroutine(Load(songs[index], failures + 1));
                    }
                    else { paused = true; nowPlaying = "Couldn't play these files"; }
                    yield break;
                }
                var old = source.clip;
                source.clip = clip;
                started = false;
                nowPlaying = Path.GetFileNameWithoutExtension(path).Replace('_', ' ');
                if (!paused) source.Play();
                if (old != null) Destroy(old);
            }
        }

        static AudioType AudioTypeOf(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".mp3": return AudioType.MPEG;
                case ".wav": return AudioType.WAV;
                default: return AudioType.OGGVORBIS;
            }
        }

        void Update()
        {
            // Song finished: next one.
            if (source.isPlaying) { started = true; return; }
            if (started && !paused && !loading && source.clip != null && Application.isFocused)
            {
                started = false;
                Next();
            }
        }
    }
}
